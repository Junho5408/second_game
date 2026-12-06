using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Qa.Qa012;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 012 save round-trip fuzz (F-019 AC-01·02, R-028, IC-14b): real generated floors 1..10 and live boss fights on the
    /// real floor-5 / floor-10 maps (phase 2, summons alive, the party focus on a summon, the defeat reward and stairs, the
    /// victory). After every step <c>Decode(Encode(w))</c> must be Ok and encode to the same fingerprint. At random points
    /// the run is saved and loaded (directly or through <see cref="GameHost"/> SaveNow → new host → ContinueRun) and the
    /// loaded session is driven in lock-step with the original — same command, same acceptance, same state, same event
    /// kinds, same fingerprint after every step.
    /// Light companion (AD-22): two seeds per scenario. The heavy loop is <c>Qa012SaveFuzzSimTests</c> (dotnet only):
    /// <c>dotnet test --filter "TestCategory=Sim&amp;FullyQualifiedName~Qa012"</c>.
    /// </summary>
    public sealed class Qa012SaveFuzzTests
    {
        [Test]
        public void SaveFuzz_RealFloors_TwoSeeds()
        {
            var stats = new Stats();
            var fails = new List<string>();
            for (uint seed = 1; seed <= 2; seed++) RunRealFloor(seed, 1 + (int)(seed * 4 % 10), 120, fails, stats);
            TestContext.WriteLine(stats.Report());
            Assert.IsEmpty(fails, string.Join("\n", fails));
            Assert.Greater(stats.Reloads, 0, "the fuzz reloads");
        }

        [Test]
        public void SaveFuzz_MoundmotherFight_TwoSeeds()
        {
            var stats = new Stats();
            var fails = new List<string>();
            for (uint seed = 1; seed <= 2; seed++) RunBoss(seed, 5, 220, fails, stats);
            TestContext.WriteLine(stats.Report());
            Assert.IsEmpty(fails, string.Join("\n", fails));
            Assert.Greater(stats.Phase2Checks, 0, "round trips in phase 2");
            Assert.Greater(stats.SummonChecks, 0, "round trips with summons alive");
            Assert.Greater(stats.ReloadsWithSummons, 0, "lock-step reloads with summons alive");
        }

        [Test]
        public void SaveFuzz_BellcrabFight_TwoSeeds()
        {
            var stats = new Stats();
            var fails = new List<string>();
            for (uint seed = 1; seed <= 2; seed++) RunBoss(seed, 10, 220, fails, stats);
            TestContext.WriteLine(stats.Report());
            Assert.IsEmpty(fails, string.Join("\n", fails));
            Assert.Greater(stats.Phase2Checks, 0, "round trips in phase 2");
        }

        /// <summary>A deterministic mid-fight state: moundmother in phase 2, two summons alive, the focus on a summon — save,
        /// load through the host, then 40 lock-step waits.</summary>
        [Test]
        public void SaveFuzz_FocusOnASummonInPhase2_LoadsAndPlaysInLockStep()
        {
            ScenarioBuilder b = FromNewRun(4, "puddlit", 5);
            b.FindFirst("moundmother").Hp(80).Phase(2).Hunting(10, 9).Status("guarded", 6);
            b.MoveHero(10, 9);
            PutSpec s1 = b.Put("clodpup", 5, Side.Wild, 10, 6).Summon().Hunting(10, 9);
            b.Put("clodpup", 5, Side.Wild, 11, 6).Summon().Hunting(10, 9);
            b.Put("frostcap", 4, Side.Ally, 9, 10);
            GameSession a = b.Build();
            a.World.Hero.Override = new StatOverride(500, 30, 30, null);
            a.World.Hero.Hp = 500;
            Assert.IsTrue(a.Submit(Command.Focus(s1.Id)).Accepted, "focus the summon");
            Assert.AreEqual(s1.Id, a.World.Party.FocusId);
            Assert.AreEqual(2, Summons(a.World).Count);
            Assert.IsNull(RoundTripProblem(a.World));

            var store = new MemorySaveStore();
            GameHost.Attach(a, store).SaveNow();
            var h = new GameHost(Db, store, DefaultRules);
            LoadResult r = h.ContinueRun();
            Assert.IsTrue(r.Ok, r.Message);
            Assert.AreEqual(a.Fingerprint(), h.Session.Fingerprint());
            Assert.AreEqual(s1.Id, h.Session.World.Party.FocusId);
            for (int i = 0; i < 40 && !a.World.Run.Ended; i++)
            {
                StepResult ra = a.Submit(Command.Wait());
                StepResult rb = h.Submit(Command.Wait());
                Assert.AreEqual(EventKinds(ra), EventKinds(rb), "events at wait " + i);
                Assert.AreEqual(a.Fingerprint(), h.Session.Fingerprint(), "wait " + i);
            }
        }

        // ------------------------------------------------------------------ driver

        internal sealed class Stats
        {
            internal int Runs, Steps, Checks, Reloads, HostReloads, LockSteps, Phase2Checks, SummonChecks, FocusOnSummonChecks,
                ReloadsWithSummons, ReloadsInPhase2, BossDefeats, Victories, Defeats, Descends, PendingChecks;

            internal string Report()
            {
                var sb = new StringBuilder();
                sb.Append("runs ").Append(Runs).Append(", steps ").Append(Steps).Append(", round trips ").Append(Checks)
                  .Append(" (phase 2 ").Append(Phase2Checks).Append(", summons alive ").Append(SummonChecks)
                  .Append(", focus on a summon ").Append(FocusOnSummonChecks).Append(", pending choice ").Append(PendingChecks)
                  .Append("), reloads ").Append(Reloads).Append(" (host ").Append(HostReloads).Append(", in phase 2 ")
                  .Append(ReloadsInPhase2).Append(", with summons ").Append(ReloadsWithSummons).Append("), lock-step steps ")
                  .Append(LockSteps).Append(", boss defeats ").Append(BossDefeats).Append(", victories ").Append(Victories)
                  .Append(", defeats ").Append(Defeats).Append(", descends ").Append(Descends);
                return sb.ToString();
            }
        }

        internal static void RunRealFloor(uint seed, int floor, int steps, List<string> fails, Stats stats)
        {
            string starter = Db.Starters[(int)(seed % (uint)Db.Starters.Count)].Id;
            string tag = "real seed " + seed + " floor " + floor;
            GameSession s;
            try
            {
                ScenarioBuilder b = FromNewRun(seed, starter, floor);
                AddItems(b);
                s = b.Build();
                // Survive long enough to see several floors; stats through the saved override.
                s.World.Hero.Override = new StatOverride(250, 18, 14, null);
                s.World.Hero.Hp = 250;
            }
            catch (Exception e)
            {
                fails.Add(tag + " setup: " + e);
                return;
            }
            Drive(s, seed, steps, tag, fails, stats, false);
        }

        internal static void RunBoss(uint seed, int floor, int steps, List<string> fails, Stats stats)
        {
            string starter = Db.Starters[(int)(seed % (uint)Db.Starters.Count)].Id;
            string tag = "boss seed " + seed + " floor " + floor;
            GameSession s;
            try
            {
                ScenarioBuilder b = FromNewRun(seed, starter, floor);
                bool mound = floor == 5;
                // A few HP above the phase-2 threshold, awake, hero two cells south (the first hits bring phase 2).
                b.FindFirst(mound ? "moundmother" : "bellcrab").Hp(mound ? 96 : 190).Hunting(10, mound ? 9 : 10);
                b.MoveHero(10, mound ? 9 : 10);
                b.Put("clodpup", 6, Side.Ally, 9, mound ? 10 : 11);
                b.Put("frostcap", 6, Side.Ally, 11, mound ? 10 : 11);
                AddItems(b);
                s = b.Build();
                s.World.Hero.Override = new StatOverride(600, mound ? 22 : 30, mound ? 24 : 60, null);
                s.World.Hero.Hp = 600;
            }
            catch (Exception e)
            {
                fails.Add(tag + " setup: " + e);
                return;
            }
            Drive(s, seed, steps, tag, fails, stats, true);
        }

        /// <summary>Items whose use opens a pending item choice (charm_temper, charm_identify) and a few others.</summary>
        private static void AddItems(ScenarioBuilder b)
        {
            b.Bag("charm_temper", 3).Bag("charm_identify", 2).Bag("dew_heal", 4).Bag("bond_ribbon", 2).Bag("glow_fruit", 2)
             .Bag("charm_dread", 1).Bag("sturdy_knot", 1);
        }

        /// <summary>The fuzz loop shared by the light and the Sim tests.</summary>
        internal static void Drive(GameSession a, uint seed, int steps, string tag, List<string> fails, Stats stats, bool bossBias)
        {
            stats.Runs++;
            Pcg32 rng = Pcg32.Seed(seed, 0x0012);
            GameSession b = null;
            GameHost bHost = null;
            int lockLeft = 0;
            for (int step = 0; step < steps; step++)
            {
                World w = a.World;
                if (w.Run.Ended) break;
                string at = tag + " step " + step + " t " + w.Now + " floor " + w.Floor.Number;
                stats.Checks++;
                Creature boss = Boss(w);
                int summons = Summons(w).Count;
                bool focusOnSummon = w.Party.FocusId.HasValue && w.Get(w.Party.FocusId.Value) != null && w.Get(w.Party.FocusId.Value).IsSummon;
                if (boss != null && boss.BossPhase == 2) stats.Phase2Checks++;
                if (summons > 0) stats.SummonChecks++;
                if (focusOnSummon) stats.FocusOnSummonChecks++;
                if (w.Pending.Any) stats.PendingChecks++;
                string problem;
                try
                {
                    problem = RoundTripProblem(w);
                }
                catch (Exception e)
                {
                    problem = "round trip threw " + e;
                }
                if (problem != null)
                {
                    fails.Add(at + ": " + problem);
                    return;
                }

                if (b == null && a.State != SessionState.AutoActive && rng.NextBelow(9) == 0)
                {
                    try
                    {
                        if (rng.NextBelow(2) == 0)
                        {
                            var store = new MemorySaveStore();
                            GameHost.Attach(a, store).SaveNow();
                            bHost = new GameHost(Db, store, a.World.Rules);
                            LoadResult r = bHost.ContinueRun();
                            if (!r.Ok)
                            {
                                fails.Add(at + ": host ContinueRun " + r.Error + " " + r.Message);
                                return;
                            }
                            b = bHost.Session;
                            stats.HostReloads++;
                        }
                        else
                        {
                            b = Reload(a);
                            bHost = null;
                        }
                    }
                    catch (Exception e)
                    {
                        fails.Add(at + ": reload threw " + e);
                        return;
                    }
                    stats.Reloads++;
                    if (summons > 0) stats.ReloadsWithSummons++;
                    if (boss != null && boss.BossPhase == 2) stats.ReloadsInPhase2++;
                    if (b.State != a.State)
                    {
                        fails.Add(at + ": loaded state " + b.State + " vs " + a.State);
                        return;
                    }
                    if (b.Fingerprint() != a.Fingerprint())
                    {
                        fails.Add(at + ": loaded fingerprint differs " + FirstDiff(a.Fingerprint(), b.Fingerprint()));
                        return;
                    }
                    lockLeft = 10 + rng.NextBelow(40);
                }

                // Floor changes (save on arrival, boss floors): now and then the hero is put on the down stairs (internal setter,
                // AD-21 — exploring there is not the point). Only outside a lock-step window: the copy would not get it.
                if (b == null && a.State == SessionState.AwaitingCommand && w.Hero != null && w.Floor.StairsDown.HasValue &&
                    w.CreatureAt(w.Floor.StairsDown.Value) == null && rng.NextBelow(30) == 0)
                    w.Hero.Pos = w.Floor.StairsDown.Value;
                Command c = Pick(a, rng);
                if (bossBias && c != null && a.State == SessionState.AwaitingCommand && rng.NextBelow(5) == 0)
                {
                    foreach (Creature sm in Summons(w))
                    {
                        if (w.Hero != null && w.Sees(w.Hero, sm) && w.Party.FocusId != sm.Id)
                        {
                            c = Command.Focus(sm.Id);
                            break;
                        }
                    }
                }
                int floorBefore = w.Floor.Number;
                StepResult ra;
                try
                {
                    ra = Step(a, c);
                }
                catch (Exception e)
                {
                    fails.Add(at + ": " + (c == null ? "Continue" : c.ToString()) + " threw " + e);
                    return;
                }
                stats.Steps++;
                if (Of<BossDefeatedEvent>(ra.Events).Count > 0) stats.BossDefeats++;
                if (w.Floor.Number != floorBefore) stats.Descends++;
                if (w.Run.Ended)
                {
                    if (w.Run.Result == RunResult.Victory) stats.Victories++;
                    else stats.Defeats++;
                }

                if (b == null) continue;
                StepResult rb;
                try
                {
                    rb = bHost != null ? Step(bHost, c) : Step(b, c);
                }
                catch (Exception e)
                {
                    fails.Add(at + ": loaded copy " + (c == null ? "Continue" : c.ToString()) + " threw " + e);
                    return;
                }
                stats.LockSteps++;
                string cmd = c == null ? "Continue" : c.ToString();
                if (ra.Accepted != rb.Accepted || ra.Reject != rb.Reject)
                {
                    fails.Add(at + ": " + cmd + " accepted " + ra.Accepted + "/" + ra.Reject + " vs loaded " + rb.Accepted + "/" + rb.Reject);
                    return;
                }
                if (a.State != b.State)
                {
                    fails.Add(at + ": " + cmd + " state " + a.State + " vs loaded " + b.State);
                    return;
                }
                if (EventKinds(ra) != EventKinds(rb))
                {
                    fails.Add(at + ": " + cmd + " events " + EventKinds(ra) + " vs loaded " + EventKinds(rb));
                    return;
                }
                if (a.Fingerprint() != b.Fingerprint())
                {
                    fails.Add(at + ": " + cmd + " fingerprint " + FirstDiff(a.Fingerprint(), b.Fingerprint()));
                    return;
                }
                if (--lockLeft <= 0)
                {
                    b = null;
                    bHost = null;
                }
            }
        }

        internal static string EventKinds(StepResult r)
        {
            var sb = new StringBuilder();
            foreach (GameEvent e in r.Events)
            {
                // GuideTriggered is host-observer output (F-021, per profile), not simulation: a plain session never has it.
                if (e.Kind == EventKind.GuideTriggered) continue;
                if (e is LogLineEvent l) sb.Append("Log[").Append(l.Text).Append("] ");
                else sb.Append(e.Kind).Append(' ');
            }
            return sb.ToString();
        }
    }
}
