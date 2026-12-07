using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Survival;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Rules.Survival
{
    /// <summary>R-011 light gauge (IC-10g LightPhase 300, SurvivalRules.AddLight, the glow fruits) and the light parts of
    /// F-001, F-013, F-016 and F-023.</summary>
    public class LightGaugeTests
    {
        // ---------------------------------------------------------------- new run / per turn

        /// <summary>F-001 AC-01 (light / bag part): a new run starts with light 500 and the bag {bond ribbon 1, small glow
        /// fruit 1, sturdy dew 2 (unidentified), tempering charm 3 (unidentified)} in that slot order (CONTENT §9 start bag,
        /// SPIRITDEPTHS-043). The other AC-01 items are checked by the P07 test F001_AC01_Part.</summary>
        [Test]
        public void F001_AC01_Part_NewRunStartsWithLight500AndRibbonPlusSmallGlowFruit()
        {
            World w = GameSession.NewRun(Db, 1, "sparknut", RuleSetFactory.CreateDefault()).World;

            Assert.AreEqual(500, w.Light);
            Assert.AreEqual(1, w.Bag.Count("bond_ribbon"));
            Assert.AreEqual(1, w.Bag.Count("small_glow_fruit"));
            Assert.AreEqual(2, w.Bag.Count("dew_sturdy"));
            Assert.AreEqual(3, w.Bag.Count("charm_temper"));
            string[] order = { "bond_ribbon", "small_glow_fruit", "dew_sturdy", "charm_temper" };
            for (int i = 0; i < order.Length; i++) Assert.AreEqual(order[i], w.Bag[i].ItemId, "slot " + i);
            Assert.IsFalse(w.Identify.IsIdentified("dew_sturdy"), "the start-bag dew is unidentified (R-023)");
            Assert.IsFalse(w.Identify.IsIdentified("charm_temper"), "the start-bag charm is unidentified (R-023)");
            Assert.AreEqual(Bag.Slots - 4, w.Bag.FreeSlots, "nothing else in the bag");
        }

        [Test]
        public void F016_AC01_HundredWaitsFrom500Give400()
        {
            var b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            Assert.AreEqual(500, s.World.Light);

            s.Testing.Repeat(Command.Wait(), 100);

            Assert.AreEqual(GameTime.FromTurns(100), s.World.Now);
            Assert.AreEqual(400, s.World.Light);
        }

        /// <summary>F-016 AC-02: light 0, HP 10/20 → HP 9, 8, 7 at times 5, 10, 15 (no natural regen at 10).</summary>
        [Test]
        public void F016_AC02_LightOutCostsOneHpEveryFiveTurnsAndStopsRegen()
        {
            var b = Builder().Room(5, 5).Light(0);
            b.Hero("sparknut", 1, 1, 1).Stats(20, null, null, null).Hp(10); // AC-02: max HP 20 (sparknut Lv1 is 24 since 043)
            GameSession s = b.Build();

            int[] expected = { 10, 10, 10, 10, 9, 9, 9, 9, 9, 8, 8, 8, 8, 8, 7 };
            for (int t = 1; t <= 15; t++)
            {
                s.Submit(Command.Wait());
                Assert.AreEqual(GameTime.FromTurns(t), s.World.Now);
                Assert.AreEqual(expected[t - 1], s.World.Hero.Hp, "HP at time " + t);
            }
            Assert.AreEqual(0, s.World.Light);
        }

        /// <summary>F-001 AC-09 / AD-35: light 0 and HP 1 → HP 0 at the next multiple of 5 → defeat with cause "빛이 꺼짐"
        /// (Combat ends the run, the Session writes the sentence — the light phase only applies the damage).</summary>
        [Test]
        public void F001_AC09_LightOutKillsTheHeroWithCauseLightOut()
        {
            var b = Builder().Room(5, 5).Light(0).Time(2);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            GameSession s = b.Build();

            var events = new List<GameEvent>();
            for (int i = 0; i < 3; i++) events.AddRange(s.Submit(Command.Wait()).Events);

            Assert.AreEqual(GameTime.FromTurns(5), s.World.Now);
            Assert.AreEqual(0, s.World.Hero.Hp);
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            Assert.AreEqual(Texts.LightOut, s.World.Run.DeathCause);
            Assert.AreEqual("빛이 꺼짐", s.World.Run.DeathCause);
            Assert.AreEqual(SessionState.RunEnded, s.State);
            Assert.AreEqual(1, Of<RunEndedEvent>(events).Count);
            HpChangedEvent hit = Of<HpChangedEvent>(events)[0];
            Assert.AreEqual(HpCause.Light, hit.Cause);
            Assert.AreEqual(-1, hit.Delta);
            AssertRejected(s, Command.Wait(), RejectReason.RunEnded);
        }

        [Test]
        public void LightChangedReportsTheBandAndCrossesOnlyAtTheBoundaries()
        {
            // lightDim 150 (R-011, SPIRITDEPTHS-043).
            var b = Builder().Room(5, 5).Light(152);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            List<LightChangedEvent> a = Of<LightChangedEvent>(s.Testing.Repeat(Command.Wait(), 3).Events);

            Assert.AreEqual(3, a.Count);
            Assert.AreEqual(151, a[0].Value);
            Assert.AreEqual(LightBand.Normal, a[0].Band);
            Assert.IsFalse(a[0].Crossed);
            Assert.AreEqual(150, a[1].Value);
            Assert.AreEqual(LightBand.Dim, a[1].Band);
            Assert.IsTrue(a[1].Crossed, "151 → 150 crosses into dim");
            Assert.AreEqual(149, a[2].Value);
            Assert.IsFalse(a[2].Crossed);
        }

        [Test]
        public void LightReachingZeroCrossesIntoOutAndStaysAtZeroWithoutFurtherEvents()
        {
            var b = Builder().Room(5, 5).Light(1).Time(1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult first = s.Submit(Command.Wait());
            List<LightChangedEvent> a = Of<LightChangedEvent>(first.Events);
            Assert.AreEqual(1, a.Count);
            Assert.AreEqual(0, a[0].Value);
            Assert.AreEqual(LightBand.Out, a[0].Band);
            Assert.IsTrue(a[0].Crossed);

            StepResult second = s.Submit(Command.Wait());
            Assert.AreEqual(0, s.World.Light);
            Assert.AreEqual(0, Of<LightChangedEvent>(second.Events).Count, "an unchanged gauge sends nothing");
        }

        /// <summary>The whole time at which the light reaches 0 already counts (t = 5 multiple → 1 damage).</summary>
        [Test]
        public void LightReachingZeroOnAMultipleOfFiveHurtsAtOnce()
        {
            var b = Builder().Room(5, 5).Light(1).Time(4);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(GameTime.FromTurns(5), s.World.Now);
            Assert.AreEqual(0, s.World.Light);
            Assert.AreEqual(23, s.World.Hero.Hp, "sparknut Lv1 max 24 − 1");
            Assert.AreEqual(HpCause.Light, Of<HpChangedEvent>(r.Events)[0].Cause);
        }

        /// <summary>AD-42: the turn engine calls time phases at fractional times too — nothing happens there.</summary>
        [Test]
        public void AD42_LightAndRegenIgnoreFractionalTimesAndAnEndedRun()
        {
            var b = Builder().Room(5, 5).Light(0).Time(10);
            b.Hero("sparknut", 1, 1, 1).Hp(5);
            GameSession s = b.Build();
            World w = s.World;
            string before = s.Fingerprint();

            new LightPhase().Run(w, GameTime.FromDouble(10.5));
            new RegenPhase().Run(w, GameTime.FromDouble(10.5));
            Assert.AreEqual(before, s.Fingerprint(), "fractional time: no change");

            w.SetLight(50);
            new RegenPhase().Run(w, GameTime.FromDouble(10.25));
            Assert.AreEqual(5, w.Hero.Hp);

            w.EndInDefeat(HpCause.Attack, null, null);
            string ended = s.Fingerprint();
            new LightPhase().Run(w, GameTime.FromTurns(15));
            new RegenPhase().Run(w, GameTime.FromTurns(20));
            Assert.AreEqual(ended, s.Fingerprint(), "ended run: no change");
        }

        // ---------------------------------------------------------------- glow fruits (F-013 AC-03)

        // F-013 AC-03 (glow fruit +200 since SPIRITDEPTHS-043): 200 → 400, 400 → 500 (cut), small 450 → 500, small 100 → 250,
        // 100 → 300.
        [TestCase("glow_fruit", 200, 400)]
        [TestCase("glow_fruit", 400, 500)]
        [TestCase("small_glow_fruit", 450, 500)]
        [TestCase("small_glow_fruit", 100, 250)]
        [TestCase("glow_fruit", 100, 300)]
        public void F013_AC03_GlowFruitsAddLightCutAt500(string fruit, int light, int expected)
        {
            var b = Builder().Room(9, 9).Light(light).Bag(fruit, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.IsTrue(r.Accepted);
            List<LightChangedEvent> changes = Of<LightChangedEvent>(r.Events);
            Assert.AreEqual(expected, changes[0].Value, "the gauge right after eating");
            Assert.AreEqual(0, s.World.Bag.Count(fruit));
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now, "eating costs 1.0");
            Assert.AreEqual(expected - 1, s.World.Light, "then time 1's decrease");
            Assert.AreEqual(2, changes.Count);
        }

        [Test]
        public void FruitCrossingBackToNormalIsReportedAsCrossed()
        {
            var b = Builder().Room(5, 5).Light(80).Bag("small_glow_fruit", 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            LightChangedEvent e = Of<LightChangedEvent>(s.Submit(Command.UseItem(0)).Events)[0];

            Assert.AreEqual(230, e.Value);
            Assert.AreEqual(LightBand.Normal, e.Band);
            Assert.IsTrue(e.Crossed);
        }

        [Test]
        public void FruitTargetIsTheHeroOnly()
        {
            var b = Builder().Room(5, 5).Bag("glow_fruit", 1).Light(100);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 2, 1);
            GameSession s = b.Build();

            AssertRejected(s, Command.UseItem(0, TargetRef.Creature(ally.Id)), RejectReason.InvalidItemTarget);
            AssertRejected(s, Command.UseItem(0, TargetRef.At(new Pos(2, 1))), RejectReason.InvalidItemTarget);
            StepResult r = s.Submit(Command.UseItem(0, TargetRef.Creature(hero.Id)));
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(300, Of<LightChangedEvent>(r.Events)[0].Value, "100 + glow fruit 200");
        }

        // ---------------------------------------------------------------- automation (F-023)

        /// <summary>F-023 AC-08: Travel stops on the step at which the light goes 151 → 150 (condition 4, lightDim 150).</summary>
        [Test]
        public void F023_AC08_TravelStopsWhenTheLightReaches150()
        {
            var b = Builder().RoomKnown(15, 3).Light(153);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(15, 2)));

            Assert.AreEqual(150, s.World.Light);
            Assert.AreEqual(GameTime.FromTurns(3), s.World.Now);
            Assert.AreEqual(new Pos(4, 2), s.World.Hero.Pos);
            List<AutoStoppedEvent> stops = Of<AutoStoppedEvent>(events);
            Assert.AreEqual(1, stops.Count);
            Assert.AreEqual(AutoStopReason.LightBand, stops[0].Reason);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        /// <summary>
        /// F-023 AC-13: arrival on an item cell (no condition 1~6) → automatic PickUp (+1.0) → in the following progress the
        /// light-out damage at time 5 takes the last HP → defeat "빛이 꺼짐". AutoStopped(Arrived) comes before RunEnded and
        /// RunEnded is the last rule event (where the Session puts AutoStopped relative to the pickup is not asserted).
        /// </summary>
        [Test]
        public void F023_AC13_AutoPickupThenLightOutDefeat_ArrivedComesBeforeRunEnded()
        {
            var b = Builder().RoomKnown(15, 3).Light(0).Item(5, 2, "dew_heal");
            b.Hero("sparknut", 1, 1, 2).Hp(1);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(5, 2)));

            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos);
            Assert.AreEqual(1, s.World.Bag.Count("dew_heal"), "picked up");
            Assert.IsNull(s.World.Floor.PileAt(new Pos(5, 2)));
            Assert.AreEqual(GameTime.FromTurns(5), s.World.Now);
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            Assert.AreEqual("빛이 꺼짐", s.World.Run.DeathCause);
            Assert.AreEqual(SessionState.RunEnded, s.State);

            List<AutoStoppedEvent> stops = Of<AutoStoppedEvent>(events);
            Assert.AreEqual(1, stops.Count);
            Assert.AreEqual(AutoStopReason.Arrived, stops[0].Reason);
            List<EventKind> kinds = RuleKinds(events);
            int stop = kinds.IndexOf(EventKind.AutoStopped);
            int end = kinds.IndexOf(EventKind.RunEnded);
            Assert.IsTrue(kinds.Contains(EventKind.ItemPickedUp));
            Assert.IsTrue(stop >= 0 && end > stop, "AutoStopped(Arrived) before RunEnded: " + string.Join(",", kinds));
            Assert.AreEqual(EventKind.RunEnded, kinds[kinds.Count - 1], "RunEnded is the last rule event");
            Assert.AreEqual(1, Of<RunEndedEvent>(events).Count);
        }

        // ---------------------------------------------------------------- F-016 AC-12 / AC-13 (R-011 판정 시점·표시, design 034)

        /// <summary>One Wait; returns its events. Each Wait of an unhindered hero is exactly one whole time step.</summary>
        private static List<GameEvent> WaitOnce(GameSession s) => new List<GameEvent>(s.Submit(Command.Wait()).Events);

        /// <summary>F-016 AC-12 (a): Room(5,5), hero sparknut Lv1 HP=10 (max 24), <c>Light=10</c>, waits only. Time 5: light 5,
        /// HP 10. Time 10: regen first (the light is still 1) HP 11 → light 0 → light-out damage HP 10, in that event order.
        /// Time 15: HP 9. Time 20: no regen, HP 8.</summary>
        [Test]
        public void F016_AC12_a_LightReachingZeroAtTimeTen_RegenFirstThenTheDamage()
        {
            var b = Builder().Room(5, 5).Light(10);
            b.Hero("sparknut", 1, 1, 1).Hp(10);
            GameSession s = b.Build();
            World w = s.World;
            var at10 = new List<GameEvent>();

            for (int t = 1; t <= 20; t++)
            {
                List<GameEvent> ev = WaitOnce(s);
                Assert.AreEqual(GameTime.FromTurns(t), w.Now);
                if (t == 5)
                {
                    Assert.AreEqual(5, w.Light);
                    Assert.AreEqual(10, w.Hero.Hp);
                }
                if (t == 10) at10 = ev;
                if (t == 15) Assert.AreEqual(9, w.Hero.Hp);
            }

            Assert.AreEqual(8, w.Hero.Hp, "time 20: no regen, light-out −1");
            var order = new List<string>();
            foreach (GameEvent e in at10)
            {
                if (e is HpChangedEvent h) order.Add(h.Cause + ":" + h.Delta);
                else if (e is LightChangedEvent l) order.Add("light:" + l.Value);
            }
            CollectionAssert.AreEqual(new[] { HpCause.NaturalRegen + ":1", "light:0", HpCause.Light + ":-1" }, order);
        }

        /// <summary>F-016 AC-12 (b): <c>Light=8</c> → light 0 at time 8 (not a multiple of 5, HP 10). Time 10: no regen, light-out
        /// damage HP 9.</summary>
        [Test]
        public void F016_AC12_b_LightReachingZeroAtTimeEight_NoRegenAtTen()
        {
            var b = Builder().Room(5, 5).Light(8);
            b.Hero("sparknut", 1, 1, 1).Hp(10);
            GameSession s = b.Build();
            World w = s.World;

            for (int t = 1; t <= 8; t++) WaitOnce(s);
            Assert.AreEqual(0, w.Light);
            Assert.AreEqual(10, w.Hero.Hp);

            WaitOnce(s);
            List<GameEvent> at10 = WaitOnce(s);

            Assert.AreEqual(GameTime.FromTurns(10), w.Now);
            Assert.AreEqual(9, w.Hero.Hp);
            List<HpChangedEvent> hp = Of<HpChangedEvent>(at10);
            Assert.AreEqual(1, hp.Count, "no regen while the light is out");
            Assert.AreEqual(HpCause.Light, hp[0].Cause);
        }

        /// <summary>F-016 AC-13 (R-011 표시): <c>Light=1</c>, hero sparknut Lv1, five Waits. Time 1: light 0 — one LightChanged
        /// (value 0, entering Out) and one "꺼져감" log line. Times 2–4: no LightChanged, no light line. Time 5: HP 23 and one
        /// light-out damage line, no LightChanged. The light shown stays 0 throughout.</summary>
        [Test]
        public void F016_AC13_LightOutShowsOnceThenOnlyTheDamage()
        {
            var b = Builder().Room(5, 5).Light(1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            World w = s.World;

            List<GameEvent> t1 = WaitOnce(s);
            List<LightChangedEvent> lc = Of<LightChangedEvent>(t1);
            Assert.AreEqual(1, lc.Count);
            Assert.AreEqual(0, lc[0].Value);
            Assert.AreEqual(LightBand.Out, lc[0].Band);
            Assert.IsTrue(lc[0].Crossed);
            Assert.AreEqual(1, CountLines(t1, "빛이 꺼져"), "one 꺼져감 line");
            Assert.AreEqual(1, Of<LogLineEvent>(t1).Count);

            for (int t = 2; t <= 4; t++)
            {
                List<GameEvent> ev = WaitOnce(s);
                Assert.AreEqual(0, Of<LightChangedEvent>(ev).Count, "time " + t);
                Assert.AreEqual(0, Of<LogLineEvent>(ev).Count, "time " + t);
                Assert.AreEqual(0, w.Light);
            }

            List<GameEvent> t5 = WaitOnce(s);
            Assert.AreEqual(GameTime.FromTurns(5), w.Now);
            Assert.AreEqual(23, w.Hero.Hp, "max 24 − 1");
            Assert.AreEqual(0, Of<LightChangedEvent>(t5).Count);
            Assert.AreEqual(HpCause.Light, Of<HpChangedEvent>(t5).Single().Cause);
            Assert.AreEqual(1, Of<LogLineEvent>(t5).Count, "one light-out damage line");
            Assert.AreEqual(1, CountLines(t5, "어둠 속에서"));
            Assert.AreEqual(0, w.Light);
        }
    }
}
