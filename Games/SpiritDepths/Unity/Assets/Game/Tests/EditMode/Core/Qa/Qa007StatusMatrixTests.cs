using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 007: every status of the real data (R-009, CONTENT §4) — immunity per element / boss / wild-only, apply → tick →
    /// expire timing (whole and fractional t0), re-application, actions-timed statuses and the daze immunity window, the
    /// numeric effects, and boss halving / boss burn.
    /// </summary>
    public class Qa007StatusMatrixTests
    {
        /// <summary>R-009 transcription: immune element (null = none), boss immune, boss halved, wild only, actions-timed, ticks.</summary>
        private static readonly Dictionary<string, (string immune, bool bossImmune, bool bossHalf, bool wildOnly, bool actions, bool ticks, bool bad)> Spec =
            new Dictionary<string, (string, bool, bool, bool, bool, bool, bool)>
            {
                ["burn"] = ("fire", false, false, false, false, true, true),
                ["icebound"] = ("ice", false, true, false, false, false, true),
                ["soaked"] = ("water", false, false, false, false, false, true),
                ["dazed"] = ("electric", true, false, false, true, false, true),
                ["slowed"] = ("earth", false, true, false, false, false, true),
                ["asleep"] = (null, true, false, false, true, false, true),
                ["empowered"] = (null, false, false, false, false, false, false),
                ["guarded"] = (null, false, false, false, false, false, false),
                ["hasted"] = (null, false, false, false, false, false, false),
                ["regrowth"] = (null, false, false, false, false, true, false),
                ["scared"] = (null, true, false, true, false, false, true),
            };

        private static readonly string[] ElementSpecies = { "puddlit", "sparknut", "frostbun", "clodpup", "staticfluff" };

        public static IEnumerable<string> AllStatusIds()
        {
            foreach (string id in Spec.Keys) yield return id;
        }

        [Test]
        public void Content4_StatusDataMatchesR009()
        {
            Assert.AreEqual(11, Qa007.Db.StatusList.Count);
            foreach (StatusDef d in Qa007.Db.StatusList)
            {
                Assert.IsTrue(Spec.ContainsKey(d.Id), d.Id);
                var s = Spec[d.Id];
                Assert.AreEqual(s.immune, d.ImmuneElementId, d.Id + " immune element");
                Assert.AreEqual(s.bossImmune, d.BossImmune, d.Id + " boss immune");
                Assert.AreEqual(s.bossHalf, d.BossHalvedDuration, d.Id + " boss halved");
                Assert.AreEqual(s.wildOnly, d.WildOnly, d.Id + " wild only");
                Assert.AreEqual(s.actions, d.Timing == StatusTiming.Actions, d.Id + " timing");
                Assert.AreEqual(s.bad, d.IsBad, d.Id + " polarity");
            }
        }

        [TestCaseSource(nameof(AllStatusIds))]
        public void R009_ImmunityByElementSideAndBoss(string id)
        {
            var spec = Spec[id];
            foreach (Side side in new[] { Side.Hero, Side.Ally, Side.Wild })
            {
                foreach (string sp in ElementSpecies)
                {
                    ScenarioBuilder b = Qa007.Builder();
                    b.Room(5, 5);
                    PutSpec who = side == Side.Hero ? b.Hero(sp, 3, 1, 1) : b.Put(sp, 3, side, 3, 3);
                    if (side != Side.Hero) b.Hero("sparknut", 1, 1, 1);
                    World w = b.Build().World;
                    Creature c = w.Get(who.Id);
                    w.TakeEvents();
                    bool immune = spec.immune == Qa007.Species[sp].el || (spec.wildOnly && side != Side.Wild);
                    StatusApplyResult r = w.Rules.Status.Apply(w, c, id, 3, null);
                    Assert.AreEqual(immune ? StatusApplyResult.Immune : StatusApplyResult.Applied, r, id + " on " + side + " " + sp);
                    Assert.AreEqual(!immune, c.HasStatus(id));
                    Assert.AreEqual(immune, w.Rules.Status.IsImmune(w, c, id));
                    List<StatusResistedEvent> res = Qa007.Of<StatusResistedEvent>(w.PendingEvents);
                    Assert.AreEqual(immune ? 1 : 0, res.Count);
                    if (immune) Assert.AreEqual(ResistReason.Immune, res[0].Reason);
                }
            }
            // bosses: moundmother (earth), bellcrab (electric, phase 1)
            foreach (string boss in new[] { "moundmother", "bellcrab" })
            {
                ScenarioBuilder b = Qa007.Builder();
                b.Room(9, 9);
                b.Hero("sparknut", 1, 1, 1);
                PutSpec bp = b.Put(boss, 8, Side.Wild, 5, 5);
                World w = b.Build().World;
                Creature c = w.Get(bp.Id);
                string el = boss == "moundmother" ? "earth" : "electric";
                bool immune = spec.bossImmune || spec.immune == el;
                StatusApplyResult r = w.Rules.Status.Apply(w, c, id, 3, null);
                Assert.AreEqual(immune ? StatusApplyResult.Immune : StatusApplyResult.Applied, r, id + " on " + boss);
                if (!immune)
                {
                    StatusInstance s = c.FindStatus(id);
                    if (spec.actions) Assert.AreEqual(3, s.ActionsLeft);
                    else Assert.AreEqual(spec.bossHalf ? 1 : 3, s.Duration, id + " boss duration floor(3/2) = 1");
                }
            }
        }

        [Test]
        public void R009_BossHalvingIsFloorHalfAtLeastOne()
        {
            foreach (string id in new[] { "icebound", "slowed" })
            {
                foreach (int d in new[] { 1, 2, 3, 4, 5, 7 })
                {
                    ScenarioBuilder b = Qa007.Builder();
                    b.Room(9, 9);
                    b.Hero("sparknut", 1, 1, 1);
                    PutSpec bp = b.Put("bellcrab", 15, Side.Wild, 5, 5); // electric: neither ice nor earth
                    World w = b.Build().World;
                    Creature c = w.Get(bp.Id);
                    Assert.AreEqual(StatusApplyResult.Applied, w.Rules.Status.Apply(w, c, id, d, null));
                    Assert.AreEqual(System.Math.Max(1, d / 2), c.FindStatus(id).Duration, id + " d=" + d);
                }
            }
        }

        /// <summary>A wild (non-immune for the status) gets the status at t0 through ApplyAt; the hero waits to t0 + d + 2.
        /// Checks presence over time, tick times (t0 + 1 … t0 + d, ticking statuses only), expiry at t0 + d.</summary>
        [TestCaseSource(nameof(AllStatusIds))]
        public void R009_TurnsStatusLifecycleWholeAndFractionalStart(string id)
        {
            if (Spec[id].actions) Assert.Pass("actions-timed: see the actions tests");
            foreach (double t0 in new[] { 0.0, 1.0, 2.5, 3.25 })
            {
                foreach (int d in new[] { 1, 3 })
                {
                    ScenarioBuilder b = Qa007.Builder();
                    b.Room(5, 5);
                    b.Hero("sparknut", 1, 1, 1).Stats(500, null, null, null);
                    // clodpup is earth: immune to slowed → use staticfluff for slowed, clodpup otherwise
                    PutSpec wild = b.Put(id == "slowed" ? "staticfluff" : "clodpup", 1, Side.Wild, 4, 4).Stats(200, null, null, null).Hp(id == "regrowth" ? 1 : 200);
                    b.ApplyAt(t0, wild, id, d);
                    GameSession s = b.Build();
                    var all = new List<GameEvent>(s.LastResult.Events);
                    GameTime end = GameTime.FromDouble(t0) + GameTime.FromTurns(d);
                    Creature c = s.World.Get(wild.Id);
                    while (s.World.Now < end + GameTime.FromTurns(2))
                    {
                        StepResult r = s.Submit(Command.Wait());
                        all.AddRange(r.Events);
                        GameTime now = s.World.Now;
                        bool expect = now >= GameTime.FromDouble(t0) && now < end;
                        Assert.AreEqual(expect, c.HasStatus(id), id + " t0=" + t0 + " d=" + d + " at " + now);
                    }
                    var ticks = new List<GameTime>();
                    foreach (StatusTickedEvent e in Qa007.Of<StatusTickedEvent>(all))
                        if (e.Id == wild.Id && e.StatusId == id) ticks.Add(e.Time);
                    var expectedTicks = new List<GameTime>();
                    if (Spec[id].ticks)
                        for (int k = 1; k <= d; k++) expectedTicks.Add(GameTime.FromDouble(t0) + GameTime.FromTurns(k));
                    CollectionAssert.AreEqual(expectedTicks, ticks, id + " ticks t0=" + t0 + " d=" + d);
                    var removed = new List<StatusRemovedEvent>();
                    foreach (StatusRemovedEvent e in Qa007.Of<StatusRemovedEvent>(all))
                        if (e.Id == wild.Id && e.StatusId == id) removed.Add(e);
                    Assert.AreEqual(1, removed.Count, id + " removed once");
                    Assert.AreEqual(RemoveReason.Expired, removed[0].Reason);
                    Assert.AreEqual(end, removed[0].Time, id + " expires at t0 + d");
                    if (id == "burn") Assert.AreEqual(200 - d * 10, c.Hp, "burn tick = max(1, floor(200 × 5/100)) = 10");
                    if (id == "regrowth") Assert.AreEqual(1 + d * 10, c.Hp, "regrowth tick = 10");
                }
            }
        }

        [Test]
        public void R009_TickMinimumIsOneAndRegrowthStopsAtMax()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec small = b.Put("clodpup", 1, Side.Wild, 4, 4).Stats(19, null, null, null).Hp(19).Status("burn", 2);  // floor(19×5/100)=0 → 1
            PutSpec healer = b.Put("clodpup", 1, Side.Wild, 4, 1).Stats(40, null, null, null).Hp(37).Status("regrowth", 3); // +2 per tick, capped
            GameSession s = b.Build();
            s.Testing.WaitUntil(3);
            Assert.AreEqual(17, s.World.Get(small.Id).Hp);
            Assert.AreEqual(40, s.World.Get(healer.Id).Hp);
        }

        [Test]
        public void R009_BossBurnTickIsTwoPercent()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(9, 9);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec mother = b.Put("moundmother", 8, Side.Wild, 5, 5).Status("burn", 1);
            PutSpec crab = b.Put("bellcrab", 15, Side.Wild, 7, 7).Status("burn", 1);
            GameSession s = b.Build();
            s.Submit(Command.Wait());
            Assert.AreEqual(180 - 3, s.World.Get(mother.Id).Hp, "둔덕어미 3");
            Assert.AreEqual(360 - 7, s.World.Get(crab.Id).Hp, "벼락종게 7");
        }

        [Test]
        public void R009_ReapplyTurnsStatusRestartsOnlyWhenLonger()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 4, 4).Stats(300, null, null, null);
            b.ApplyAt(0, wild, "burn", 2);    // ticks 1, 2 … unless restarted
            b.ApplyAt(1.5, wild, "burn", 1);  // remaining 0.5 → 1 > 0.5 → restart at 1.5: ticks 2.5, ends 2.5
            b.ApplyAt(2, wild, "burn", 1);    // remaining 0.5 → restart at 2: ticks 3, ends 3
            b.ApplyAt(2.25, wild, "burn", 1); // remaining 0.75 → 1 > 0.75 → restart at 2.25: tick 3.25
            b.ApplyAt(2.5, wild, "burn", 1);  // remaining 0.75 = … 1 > 0.75 → restart at 2.5: tick 3.5
            b.ApplyAt(3, wild, "burn", 1);    // remaining 0.5 → restart at 3: tick 4
            b.ApplyAt(3.5, wild, "burn", 1);  // remaining 0.5 → restart at 3.5: tick 4.5
            b.ApplyAt(4, wild, "burn", 1);    // remaining 0.5 → restart at 4 → tick 5
            GameSession s = b.Build();
            var all = new List<GameEvent>(s.LastResult.Events);
            while (s.World.Now < GameTime.FromTurns(7)) all.AddRange(s.Submit(Command.Wait()).Events);
            var ticks = new List<string>();
            foreach (StatusTickedEvent e in Qa007.Of<StatusTickedEvent>(all)) ticks.Add(e.Time.ToString());
            var expected = new List<string>();
            foreach (double t in new[] { 1.0, 5.0 }) expected.Add(GameTime.FromDouble(t).ToString());
            // 1: first instance; every restart moves the phase so that no tick is due before the next restart; 5 = last restart + 1
            CollectionAssert.AreEqual(expected, ticks);

            // equal duration → nothing changes (Weaker), longer → restarted at Now
            ScenarioBuilder b2 = Qa007.Builder();
            b2.Room(5, 5);
            b2.Hero("sparknut", 1, 1, 1);
            PutSpec w2 = b2.Put("staticfluff", 1, Side.Wild, 4, 4);
            World w = b2.Build().World;
            Creature c = w.Get(w2.Id);
            Assert.AreEqual(StatusApplyResult.Applied, w.Rules.Status.Apply(w, c, "slowed", 3, null));
            w.SetNow(GameTime.FromTurns(1));
            Assert.AreEqual(StatusApplyResult.IgnoredWeaker, w.Rules.Status.Apply(w, c, "slowed", 2, null), "2 = remaining 2");
            Assert.AreEqual(GameTime.Zero, c.FindStatus("slowed").AppliedAt);
            Assert.AreEqual(StatusApplyResult.IgnoredWeaker, w.Rules.Status.Apply(w, c, "slowed", 1, null));
            Assert.AreEqual(StatusApplyResult.Restarted, w.Rules.Status.Apply(w, c, "slowed", 3, null));
            Assert.AreEqual(GameTime.FromTurns(1), c.FindStatus("slowed").AppliedAt);
            Assert.AreEqual(GameTime.FromTurns(4), c.FindStatus("slowed").EndsAt);
            Assert.AreEqual(1, CountStatuses(c, "slowed"), "no stacking");
        }

        [Test]
        public void R009_ActionsStatusesKeepTheLargerCountAndForceWaits()
        {
            foreach (string id in new[] { "dazed", "asleep" })
            {
                ScenarioBuilder b = Qa007.Builder();
                b.Room(5, 5);
                PutSpec hero = b.Hero("sparknut", 1, 1, 1).Status(id, 2);
                b.Put("clodpup", 1, Side.Wild, 4, 4);
                GameSession s = b.Build(); // hero turns at 0 and 1 are forced waits
                Assert.AreEqual(GameTime.FromTurns(2), s.World.Now, id + ": two forced waits passed without commands");
                Assert.IsFalse(s.World.Hero.HasStatus(id));
                World w = s.World;
                Creature h = w.Hero;
                if (id == "dazed")
                {
                    Assert.AreEqual(GameTime.FromTurns(1), h.DazeImmuneFrom, "S = the start of the last dazed action");
                    continue;
                }
                Assert.AreEqual(StatusApplyResult.Applied, w.Rules.Status.Apply(w, h, id, 2, null));
                Assert.AreEqual(StatusApplyResult.IgnoredWeaker, w.Rules.Status.Apply(w, h, id, 1, null));
                Assert.AreEqual(StatusApplyResult.IgnoredWeaker, w.Rules.Status.Apply(w, h, id, 2, null));
                Assert.AreEqual(StatusApplyResult.Restarted, w.Rules.Status.Apply(w, h, id, 4, null));
                Assert.AreEqual(4, h.FindStatus(id).ActionsLeft);
                Assert.AreEqual(1, CountStatuses(h, id));
            }
        }

        [Test]
        public void R009_DazeImmunityWindowBoundaries()
        {
            // dazed 1 at start: forced wait at 0 → S = 0. [0, 5) immune, 5 → applies.
            ScenarioBuilder b = Qa007.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Status("dazed", 1);
            b.Put("clodpup", 1, Side.Wild, 4, 4);
            b.ApplyAt(0.25, hero, "dazed", 1);
            b.ApplyAt(4.75, hero, "dazed", 1);
            b.ApplyAt(5, hero, "dazed", 2);
            GameSession s = b.Build();
            var all = new List<GameEvent>(s.LastResult.Events);
            while (s.World.Now < GameTime.FromTurns(9)) all.AddRange(s.Submit(Command.Wait()).Events);
            var resisted = new List<string>();
            foreach (StatusResistedEvent e in Qa007.Of<StatusResistedEvent>(all)) resisted.Add(e.Time + ":" + e.Reason);
            CollectionAssert.AreEqual(new[] { GameTime.FromDouble(0.25) + ":DazeImmune", GameTime.FromDouble(4.75) + ":DazeImmune" }, resisted);
            var applied = new List<string>();
            foreach (StatusAppliedEvent e in Qa007.Of<StatusAppliedEvent>(all)) if (e.StatusId == "dazed") applied.Add(e.Time + ":" + e.Amount);
            CollectionAssert.AreEqual(new[] { GameTime.FromTurns(5) + ":2" }, applied, "the start status is not an event; 5 applies");
            // dazed 2 at 5: forced at 5 and 6 → S = 6
            Assert.AreEqual(GameTime.FromTurns(6), s.World.Hero.DazeImmuneFrom);
            Assert.IsTrue(s.World.Rules.Status.IsImmune(s.World, s.World.Hero, "dazed"), "still inside [6, 11) at " + s.World.Now);

            // removal by other means (Remove) also starts the window at Now
            World w = s.World;
            w.SetNow(GameTime.FromTurns(20));
            Assert.AreEqual(StatusApplyResult.Applied, w.Rules.Status.Apply(w, w.Hero, "dazed", 1, null));
            w.SetNow(GameTime.FromDouble(20.5));
            w.Rules.Status.Remove(w, w.Hero, "dazed", RemoveReason.Item);
            Assert.AreEqual(GameTime.FromDouble(20.5), w.Hero.DazeImmuneFrom);
            w.SetNow(GameTime.FromDouble(25.25));
            Assert.AreEqual(StatusApplyResult.DazeImmune, w.Rules.Status.Apply(w, w.Hero, "dazed", 1, null));
            w.SetNow(GameTime.FromDouble(25.5));
            Assert.AreEqual(StatusApplyResult.Applied, w.Rules.Status.Apply(w, w.Hero, "dazed", 1, null));
            // the immunity window does not affect other statuses
            w.SetNow(GameTime.FromDouble(25.75));
            Assert.AreEqual(StatusApplyResult.Applied, w.Rules.Status.Apply(w, w.Hero, "asleep", 1, null));
        }

        [Test]
        public void R009_NumericEffects()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("frostcap", 1, 1, 1); // AGI 3 → soaked 0 (min 0)
            PutSpec wild = b.Put("clodpup", 9, Side.Wild, 4, 4); // ATK floor(6+1.3×8)=16 → ×0.7 = 11; DEF floor(6+1.3×8)=16
            World w = b.Build().World;
            Creature h = w.Get(hero.Id), c = w.Get(wild.Id);
            Assert.AreEqual(3, StatCalculator.Get(w, h, StatKind.Agi));
            w.Rules.Status.Apply(w, h, "soaked", 3, null);
            Assert.AreEqual(0, StatCalculator.Get(w, h, StatKind.Agi));
            Assert.AreEqual(11, StatCalculator.Get(w, c, StatKind.Atk));
            w.Rules.Status.Apply(w, c, "empowered", 3, null);
            Assert.AreEqual(14, StatCalculator.Get(w, c, StatKind.Atk), "floor(11 × 1.3) = 14");
            Assert.AreEqual(16, StatCalculator.Get(w, c, StatKind.Def));
            w.Rules.Status.Apply(w, c, "guarded", 3, null);
            Assert.AreEqual(24, StatCalculator.Get(w, c, StatKind.Def));

            // soaked removes burn (reason Soaked)
            w.Rules.Status.Apply(w, c, "burn", 3, null);
            w.TakeEvents();
            w.Rules.Status.Apply(w, c, "soaked", 3, null);
            Assert.IsFalse(c.HasStatus("burn"));
            List<StatusRemovedEvent> rm = Qa007.Of<StatusRemovedEvent>(w.PendingEvents);
            Assert.AreEqual(1, rm.Count);
            Assert.AreEqual(RemoveReason.Soaked, rm[0].Reason);
        }

        [Test]
        public void R002_R009_CostMultipliers()
        {
            // (status set, species, command) → time spent
            var cases = new (string[] st, string sp, bool move, double cost)[]
            {
                (new string[0], "sparknut", false, 1.0),
                (new[] { "hasted" }, "sparknut", false, 0.5),
                (new[] { "slowed" }, "sparknut", false, 2.0),
                (new[] { "hasted", "slowed" }, "sparknut", false, 1.0),
                (new[] { "hasted" }, "staticfluff", true, 0.25),
                (new[] { "slowed" }, "foxfire", true, 1.0),
                (new[] { "hasted", "slowed" }, "flickfinch", true, 0.5),
            };
            foreach (var k in cases)
            {
                ScenarioBuilder b = Qa007.Builder();
                b.Room(5, 5);
                PutSpec hero = b.Hero(k.sp, 1, 1, 1);
                foreach (string st in k.st) hero.Status(st, 10);
                GameSession s = b.Build();
                StepResult r = s.Submit(k.move ? Command.Move(Dir.E) : Command.Wait());
                Assert.IsTrue(r.Accepted, string.Join("+", k.st));
                Assert.AreEqual(GameTime.FromDouble(k.cost), s.World.Hero.NextTime, k.sp + " " + string.Join("+", k.st) + (k.move ? " move" : " wait"));
            }
        }

        [Test]
        public void R003_R009_IceboundBlocksMoveButNotBumpAndAsleepEndsOnDamage()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Status("icebound", 3);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 2).Stats(99, null, null, null).Status("asleep", 3);
            b.Put("puddlit", 1, Side.Ally, 1, 2);
            GameSession s = b.Build();
            string fp = s.Fingerprint();
            StepResult r = s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(RejectReason.Icebound, r.Reject);
            r = s.Submit(Command.Move(Dir.S)); // swap with the ally
            Assert.AreEqual(RejectReason.Icebound, r.Reject);
            Assert.AreEqual(fp, s.Fingerprint());
            s.Testing.Roll(100); // V only: asleep → always hit (no hit roll)
            r = s.Submit(Command.Move(Dir.SE));
            Assert.IsTrue(r.Accepted, "the basic attack is allowed while icebound");
            List<AttackResolvedEvent> ar = Qa007.Of<AttackResolvedEvent>(r.Events);
            Assert.IsTrue(ar[0].Hit && ar[0].AlwaysHit);
            Assert.IsFalse(s.World.Get(wild.Id).HasStatus("asleep"), "damage ≥ 1 wakes it");
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void R017_ScaredIsWildOnlyAndBossImmune()
        {
            ScenarioBuilder b = Qa007.Builder();
            b.Room(9, 9);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5);
            PutSpec boss = b.Put("moundmother", 8, Side.Wild, 7, 7);
            World w = b.Build().World;
            Assert.AreEqual(StatusApplyResult.Immune, w.Rules.Status.Apply(w, w.Get(hero.Id), "scared", 3, null));
            Assert.AreEqual(StatusApplyResult.Immune, w.Rules.Status.Apply(w, w.Get(ally.Id), "scared", 3, null));
            Assert.AreEqual(StatusApplyResult.Applied, w.Rules.Status.Apply(w, w.Get(wild.Id), "scared", 3, null));
            Assert.AreEqual(StatusApplyResult.Immune, w.Rules.Status.Apply(w, w.Get(boss.Id), "scared", 3, null));
        }

        private static int CountStatuses(Creature c, string id)
        {
            int n = 0;
            foreach (StatusInstance s in c.Statuses) if (s.StatusId == id) n++;
            return n;
        }
    }
}
