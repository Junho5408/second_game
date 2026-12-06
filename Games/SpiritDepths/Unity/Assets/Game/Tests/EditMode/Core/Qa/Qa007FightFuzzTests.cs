using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 007: determinism of a 200-step scripted fight (R-001: same seed + same commands → same fingerprints and events)
    /// and randomized fights (fixed seeds) checking invariants after every step: HP in [0, MaxHp], no exception, RunEnded at
    /// most once, PendingFaints empty between steps, rejections change nothing, status immunities hold, time never goes back.
    /// Allies and wilds use <see cref="Qa007FuzzBrain"/> (random valid moves, basic attacks, steps).
    /// The 500-fight run is [Explicit, Category("Sim")]: dotnet test --filter "TestCategory=Sim".
    /// </summary>
    public class Qa007FightFuzzTests
    {
        private static readonly string[] Plain =
        {
            "sparknut", "hearthtail", "puddlit", "wellfawn", "frostbun", "iciclehare", "clodpup", "cairnhound",
            "staticfluff", "stormjelly", "frostcap", "diverbug", "foxfire", "flickfinch",
        };

        private sealed class Fight
        {
            internal GameSession Session;
            internal Pcg32 Rng;
            internal Qa007FuzzBrain Brain;
        }

        /// <summary>Random arena from <paramref name="seed"/>: room 9×7 with some walls/water/grass, a hero, 0–2 allies,
        /// 1–4 wilds (sometimes a boss), default or random moves, sometimes starting statuses. <paramref name="tough"/>
        /// (determinism runs): 2 allies, 4 wilds, everyone with a large HP override so the fight lasts.</summary>
        private static Fight Arena(uint seed, bool tough = false)
        {
            var rng = Pcg32.Seed(seed, 0x5eed);
            var brain = new Qa007FuzzBrain();
            ScenarioBuilder b = Qa007.Builder(r =>
            {
                r.Brains["wild"] = brain;
                r.Brains["ally"] = brain;
                r.Brains["boss"] = brain;
            });
            b.Room(9, 7).Seed(seed);
            var used = new HashSet<Pos>();
            Func<Pos> free = () =>
            {
                while (true)
                {
                    var p = new Pos(1 + rng.NextBelow(9), 1 + rng.NextBelow(7));
                    if (used.Add(p)) return p;
                }
            };
            int deco = rng.NextBelow(5);
            for (int i = 0; i < deco; i++)
            {
                Pos p = free();
                switch (rng.NextBelow(3))
                {
                    case 0: b.Wall((p.X, p.Y)); break;
                    case 1: b.Water((p.X, p.Y)); break;
                    default: b.Grass((p.X, p.Y)); break;
                }
            }
            IReadOnlyList<MoveDef> all = Qa007.Db.MoveList;
            Action<PutSpec> moves = spec =>
            {
                if (rng.NextBelow(2) == 0) return; // R-021 default moves
                var ids = new List<string>();
                int n = rng.NextBelow(4);
                for (int i = 0; i < n; i++)
                {
                    string id = all[rng.NextBelow(all.Count)].Id;
                    if (id != MoveDef.BumpId && !ids.Contains(id)) ids.Add(id);
                }
                spec.Moves(ids.ToArray());
            };
            string[] statuses = { "burn", "icebound", "soaked", "dazed", "slowed", "asleep", "empowered", "guarded", "hasted", "regrowth", "scared" };
            Action<PutSpec, bool> maybeStatus = (spec, wild) =>
            {
                // through the R-009 rules at Start (ApplyAt t ≤ start), so immunities apply (PutSpec.Status bypasses them)
                if (rng.NextBelow(4) != 0) return;
                b.ApplyAt(0, spec, statuses[rng.NextBelow(statuses.Length)], 1 + rng.NextBelow(4));
            };

            Pos hp = free();
            PutSpec hero = b.Hero(Plain[rng.NextBelow(Plain.Length)], 1 + rng.NextBelow(15), hp.X, hp.Y);
            moves(hero);
            if (tough) hero.Stats(400, null, null, null);
            maybeStatus(hero, false);
            int allies = tough ? 2 : rng.NextBelow(3);
            for (int i = 0; i < allies; i++)
            {
                Pos p = free();
                PutSpec a = b.Put(Plain[rng.NextBelow(Plain.Length)], 1 + rng.NextBelow(15), Side.Ally, p.X, p.Y);
                moves(a);
                if (tough) a.Stats(150, null, null, null);
                maybeStatus(a, false);
            }
            int wilds = tough ? 4 : 1 + rng.NextBelow(4);
            for (int i = 0; i < wilds; i++)
            {
                Pos p = free();
                PutSpec wsp;
                int bossRoll = rng.NextBelow(12);
                if (bossRoll == 0) wsp = b.Put("moundmother", 8, Side.Wild, p.X, p.Y);
                else if (bossRoll == 1) wsp = b.Put("bellcrab", 15, Side.Wild, p.X, p.Y);
                else
                {
                    wsp = b.Put(Plain[rng.NextBelow(Plain.Length)], 1 + rng.NextBelow(15), Side.Wild, p.X, p.Y);
                    moves(wsp);
                    if (rng.NextBelow(6) == 0) wsp.Ai(WildAiState.Sleeping);
                }
                if (tough) wsp.Stats(150, null, null, null);
                maybeStatus(wsp, true);
            }
            return new Fight { Session = b.Build(), Rng = rng, Brain = brain };
        }

        /// <summary>A state-aware random hero command (aims at creatures most of the time so moves are accepted).</summary>
        private static Command RandomCommand(World w, Pcg32 rng)
        {
            int k = rng.NextBelow(10);
            if (k == 0) return Command.Wait();
            if (k <= 3) return Command.Move((Dir)rng.NextBelow(8));
            int slot = 1 + rng.NextBelow(3);
            int aim = rng.NextBelow(4);
            if (aim == 0) return Command.UseMove(slot);
            if (aim == 1) return Command.UseMove(slot, new Pos(rng.NextBelow(11), rng.NextBelow(9)));
            Creature c = w.Creatures[rng.NextBelow(w.Creatures.Count)];
            return Command.UseMove(slot, c.Pos);
        }

        /// <summary>Invariants after a step; returns failures (empty = fine).</summary>
        private static void CheckInvariants(GameSession s, StepResult r, GameTime before, string fpBefore, ref int runEnded, string tag, List<string> fails)
        {
            World w = s.World;
            if (w.PendingFaints.Count != 0) fails.Add(tag + ": PendingFaints " + w.PendingFaints.Count);
            if (w.Now < before) fails.Add(tag + ": time went back " + before + " → " + w.Now);
            runEnded += Qa007.Of<RunEndedEvent>(r.Events).Count;
            if (runEnded > 1) fails.Add(tag + ": RunEnded " + runEnded + " times");
            if (w.Run.Ended && runEnded != 1) fails.Add(tag + ": run ended without exactly one RunEnded (" + runEnded + ")");
            if (w.Run.Ended != (s.State == SessionState.RunEnded)) fails.Add(tag + ": Run.Ended " + w.Run.Ended + " vs state " + s.State);
            if (!r.Accepted && fpBefore != null && fpBefore != s.Fingerprint()) fails.Add(tag + ": rejected " + r.Reject + " changed the world");
            foreach (Creature c in w.Creatures)
            {
                int max = c.MaxHp;
                if (c.Hp < 0 || c.Hp > max) fails.Add(tag + ": #" + c.Id + " HP " + c.Hp + "/" + max);
                if (c.Hp == 0 && !w.Run.Ended) fails.Add(tag + ": #" + c.Id + " at 0 HP still in the world");
                var seen = new HashSet<string>();
                foreach (StatusInstance st in c.Statuses)
                {
                    if (!seen.Add(st.StatusId)) fails.Add(tag + ": #" + c.Id + " has " + st.StatusId + " twice");
                    StatusDef d = w.Content.Status(st.StatusId);
                    if (d.ImmuneElementId == c.ElementId) fails.Add(tag + ": #" + c.Id + " (" + c.ElementId + ") has immune " + st.StatusId);
                    if (c.IsBoss && d.BossImmune) fails.Add(tag + ": boss has " + st.StatusId);
                    if (d.WildOnly && c.Side != Side.Wild) fails.Add(tag + ": party member has " + st.StatusId);
                    if (d.Timing == StatusTiming.Turns && st.EndsAt <= w.TimeEventsDoneAt && !w.Run.Ended)
                        fails.Add(tag + ": #" + c.Id + " " + st.StatusId + " outlived its end " + st.EndsAt + " at " + w.Now);
                    if (d.Timing == StatusTiming.Actions && st.ActionsLeft < 1) fails.Add(tag + ": #" + c.Id + " " + st.StatusId + " with 0 actions");
                }
                if (c.Side == Side.Hero && w.Hero != c) fails.Add(tag + ": hero mismatch");
            }
            foreach (HpChangedEvent e in Qa007.Of<HpChangedEvent>(r.Events))
                if (e.HpAfter < 0 || e.HpAfter > e.MaxHp) fails.Add(tag + ": HpChanged " + e.HpAfter + "/" + e.MaxHp);
            foreach (AttackResolvedEvent e in Qa007.Of<AttackResolvedEvent>(r.Events))
            {
                MoveDef m = w.Content.Move(e.MoveId);
                if (e.Hit && m.Power > 0 && e.Damage < 1) fails.Add(tag + ": hit " + e.MoveId + " for " + e.Damage);
                if (!e.Hit && e.Damage != 0) fails.Add(tag + ": miss with damage");
            }
        }

        private struct FightStats
        {
            internal int Steps, Accepted, Attacks, Faints, Defeats, Statuses;
        }

        private static FightStats RunFight(uint seed, int maxSteps, List<string> fails, bool checkFingerprints)
        {
            var stats = new FightStats();
            Fight f;
            try
            {
                f = Arena(seed);
            }
            catch (Exception e)
            {
                fails.Add("seed " + seed + " build: " + e.GetType().Name + " " + e.Message);
                return stats;
            }
            GameSession s = f.Session;
            int runEnded = Qa007.Of<RunEndedEvent>(s.LastResult.Events).Count;
            var faintedOnce = new HashSet<int>();
            for (int step = 0; step < maxSteps; step++)
            {
                if (s.State != SessionState.AwaitingCommand) break;
                bool anyWild = false;
                foreach (Creature c in s.World.Creatures) anyWild |= c.Side == Side.Wild;
                if (!anyWild) break;
                Command cmd = RandomCommand(s.World, f.Rng);
                GameTime before = s.World.Now;
                string fp = checkFingerprints ? s.Fingerprint() : null;
                StepResult r;
                try
                {
                    r = s.Submit(cmd);
                }
                catch (Exception e)
                {
                    fails.Add("seed " + seed + " step " + step + " " + cmd + ": " + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace);
                    return stats;
                }
                stats.Steps++;
                if (r.Accepted) stats.Accepted++;
                stats.Attacks += Qa007.Of<AttackResolvedEvent>(r.Events).Count;
                stats.Statuses += Qa007.Of<StatusAppliedEvent>(r.Events).Count;
                foreach (CreatureFaintedEvent e in Qa007.Of<CreatureFaintedEvent>(r.Events))
                {
                    stats.Faints++;
                    if (!faintedOnce.Add(e.Id)) fails.Add("seed " + seed + " step " + step + ": #" + e.Id + " fainted twice");
                }
                CheckInvariants(s, r, before, fp, ref runEnded, "seed " + seed + " step " + step + " " + cmd, fails);
                if (fails.Count > 50) return stats;
            }
            if (s.World.Run.Ended)
            {
                stats.Defeats++;
                StepResult after = s.Submit(Command.Wait());
                if (after.Accepted || after.Reject != RejectReason.RunEnded) fails.Add("seed " + seed + ": command accepted after the end");
                if (Qa007.Of<RunEndedEvent>(after.Events).Count != 0) fails.Add("seed " + seed + ": second RunEnded");
            }
            return stats;
        }

        private static void RunMany(uint first, int fights, int maxSteps, bool fingerprints)
        {
            var fails = new List<string>();
            var total = new FightStats();
            for (uint seed = first; seed < first + fights; seed++)
            {
                FightStats st = RunFight(seed, maxSteps, fails, fingerprints);
                total.Steps += st.Steps;
                total.Accepted += st.Accepted;
                total.Attacks += st.Attacks;
                total.Faints += st.Faints;
                total.Defeats += st.Defeats;
                total.Statuses += st.Statuses;
                if (fails.Count > 50) break;
            }
            TestContext.Out.WriteLine("fights " + fights + " steps " + total.Steps + " accepted " + total.Accepted + " attacks " + total.Attacks
                + " faints " + total.Faints + " defeats " + total.Defeats + " status applications " + total.Statuses);
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(15, fails.Count))));
            Assert.Greater(total.Attacks, fights, "the fuzz actually fights");
            Assert.Greater(total.Faints, 0);
            Assert.Greater(total.Defeats, 0, "some runs end in defeat");
        }

        [Test]
        public void Fuzz_40RandomFightsKeepTheInvariants() => RunMany(1, 40, 120, true);

        [Test, Explicit, Category("Sim")]
        public void Sim_500RandomFightsKeepTheInvariants() => RunMany(1000, 500, 200, true);

        // ------------------------------------------------------------------ determinism

        private static List<Command> Script(uint seed, int n)
        {
            // a fixed command list (independent of the state): aims inside the arena, all slots, steps, waits
            var rng = Pcg32.Seed(seed, 77);
            var list = new List<Command>(n);
            for (int i = 0; i < n; i++)
            {
                int k = rng.NextBelow(10);
                if (k == 0) list.Add(Command.Wait());
                else if (k <= 3) list.Add(Command.Move((Dir)rng.NextBelow(8)));
                else if (k == 4) list.Add(Command.UseMove(1 + rng.NextBelow(3)));
                else list.Add(Command.UseMove(1 + rng.NextBelow(3), new Pos(1 + rng.NextBelow(9), 1 + rng.NextBelow(7))));
            }
            return list;
        }

        private static List<string> Play(uint arenaSeed, List<Command> script, out int attacks, uint? progressSeed = null)
        {
            Fight f = Arena(arenaSeed, tough: true);
            GameSession s = f.Session;
            if (progressSeed.HasValue) s.World.Progress = new RngStream(s.World.Progress.Kind, Pcg32.Seed(progressSeed.Value, 3));
            var trace = new List<string>();
            attacks = 0;
            foreach (GameEvent e in s.LastResult.Events) trace.Add(Qa007.Describe(e));
            trace.Add(s.Fingerprint());
            foreach (Command c in script)
            {
                StepResult r = s.Submit(c);
                trace.Add(c + " → " + r.Accepted + "/" + r.Reject + "/" + r.State);
                foreach (GameEvent e in r.Events) trace.Add(Qa007.Describe(e));
                attacks += Qa007.Of<AttackResolvedEvent>(r.Events).Count;
                trace.Add(s.Fingerprint());
            }
            return trace;
        }

        [TestCase(11u)]
        [TestCase(23u)]
        [TestCase(1234u)]
        public void R001_SameSeedAndCommandsGiveTheSameFingerprintsAndEvents(uint seed)
        {
            List<Command> script = Script(seed, 200);
            List<string> a = Play(seed, script, out int attacks);
            List<string> b = Play(seed, script, out _);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i], b[i], "first difference at trace line " + i);
            Assert.Greater(attacks, 20, "the scripted fight really fights (" + attacks + " attack resolutions)");

            // sensitivity: another progress seed with the same arena layout diverges
            List<string> other = Play(seed, script, out _, seed + 1000);
            Assert.AreNotEqual(string.Join("\n", a), string.Join("\n", other));
        }
    }
}
