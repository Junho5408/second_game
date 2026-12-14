using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Session
{
    /// <summary>
    /// SPIRITDEPTHS-059 (IC-19c, IC-19f): the input rules of R-031 — stepping onto an item picks it up (①), the stairs click
    /// Travel(cell, descend) (②), Approach(wild) (③) — with the default rule set. Names carry the FEATURE_SPECS F-028 [Core] AC.
    /// </summary>
    public class InputRuleTests
    {
        private static ContentDb Db => TestContent.Db;

        private static ScenarioBuilder Builder() => new ScenarioBuilder(Db, RuleSetFactory.CreateDefault());

        // ------------------------------------------------------------------ helpers

        private static List<T> Of<T>(IEnumerable<GameEvent> events) where T : GameEvent
        {
            var list = new List<T>();
            foreach (GameEvent e in events)
            {
                if (e is T t) list.Add(t);
            }
            return list;
        }

        private static List<EventKind> RuleKinds(IEnumerable<GameEvent> events)
        {
            var list = new List<EventKind>();
            foreach (GameEvent e in events)
            {
                if (e.Kind != EventKind.LogLine) list.Add(e.Kind);
            }
            return list;
        }

        /// <summary>Submit and, while an automation runs, Continue to its end; every event in order.</summary>
        private static List<GameEvent> Auto(GameSession s, Command c)
        {
            var events = new List<GameEvent>(s.Submit(c).Events);
            if (s.State == SessionState.AutoActive) events.AddRange(s.RunAuto().Events);
            return events;
        }

        private static List<Pos> HeroPath(GameSession s, IEnumerable<GameEvent> events)
        {
            var list = new List<Pos>();
            foreach (CreatureMovedEvent m in Of<CreatureMovedEvent>(events))
            {
                if (m.Id == s.World.Hero.Id) list.Add(m.To);
            }
            return list;
        }

        private static void AssertRejected(GameSession s, Command c, RejectReason reason)
        {
            string before = s.Fingerprint();
            GameTime now = s.World.Now;
            StepResult r = s.Submit(c);
            Assert.IsFalse(r.Accepted, c + " should be rejected");
            Assert.AreEqual(reason, r.Reject, c.ToString());
            Assert.AreEqual(before, s.Fingerprint(), "a rejection changes nothing: " + c);
            Assert.AreEqual(now, s.World.Now, "time unchanged: " + c);
        }

        private static int DewOnFloor(GameSession s, Pos p)
        {
            ItemPile pile = s.World.Floor.PileAt(p);
            return pile != null && pile.Top != null && pile.Top.ItemId == "dew_heal" ? pile.Top.Count : 0;
        }

        /// <summary>F-028 AC-01~08 common setup: Room(5,5), hero sparknut Lv1 (1,1), time 0, light 500, (2,1) healing dew 1, bag empty.</summary>
        private static ScenarioBuilder StepSetup()
        {
            ScenarioBuilder b = Builder().Room(5, 5).Light(500).Item(2, 1, "dew_heal");
            b.Hero("sparknut", 1, 1, 1);
            return b;
        }

        // ================================================================== ① Move(dir, pickup) — R-031 ①

        [Test]
        public void F028_AC01_StepOntoAnItemPicksItUpAtTheNextCommandRequest()
        {
            GameSession s = StepSetup().Build();

            StepResult r = s.Submit(Command.Move(Dir.E, true));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            Assert.AreEqual(1, s.World.Bag.Count("dew_heal"), "picked up");
            Assert.IsNull(s.World.Floor.PileAt(new Pos(2, 1)), "the floor is empty");
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now, "move 1.0 + pick-up 1.0");
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Hero.NextTime);
            List<EventKind> kinds = RuleKinds(r.Events);
            int moved = kinds.IndexOf(EventKind.CreatureMoved);
            int picked = kinds.IndexOf(EventKind.ItemPickedUp);
            Assert.IsTrue(moved >= 0 && picked > moved, "move → item picked up: " + string.Join(",", kinds));
            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
            Assert.IsNull(r.AutoStop);
        }

        [Test]
        public void F028_AC02_c_AVisibleWildMeansNoPickUp()
        {
            ScenarioBuilder b = StepSetup();
            b.Put("frostcap", 1, Side.Wild, 5, 5).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(5, 5)), "seen from the start (d² 32)");

            StepResult r = s.Submit(Command.Move(Dir.E, true));

            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            Assert.AreEqual(0, s.World.Bag.Count("dew_heal"), "R-031 ① (c)");
            Assert.AreEqual(1, DewOnFloor(s, new Pos(2, 1)));
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.AreEqual(0, Of<CommandRejectedEvent>(r.Events).Count, "a condition that fails does nothing at all");

            Assert.IsTrue(s.Submit(Command.PickUp()).Accepted);
            Assert.AreEqual(1, s.World.Bag.Count("dew_heal"));
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
        }

        [Test]
        public void F028_AC03_AFullBagLeavesOnlyTheBagFullReason()
        {
            GameSession s = StepSetup().FillBag("glow_fruit").Build();

            StepResult r = s.Submit(Command.Move(Dir.E, true));

            Assert.IsTrue(r.Accepted, "the move itself is accepted");
            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            List<CommandRejectedEvent> rejects = Of<CommandRejectedEvent>(r.Events);
            Assert.AreEqual(1, rejects.Count);
            Assert.AreEqual(RejectReason.BagFull, rejects[0].Reason);
            Assert.AreEqual(CommandKind.PickUp, rejects[0].Command.Kind);
            Assert.AreEqual(1, DewOnFloor(s, new Pos(2, 1)));
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now, "a rejected pick-up spends no time");
        }

        [Test]
        public void F028_AC04_TheBotsMoveAndTravelNeverPickUpOnTheWay()
        {
            GameSession s = StepSetup().Build();
            s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            Assert.AreEqual(0, s.World.Bag.Count("dew_heal"), "Move(d) = Move(d, false)");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);

            ScenarioBuilder b = Builder().RoomKnown(5, 1).Item(3, 1, "dew_heal");
            b.Hero("sparknut", 1, 1, 1);
            GameSession t = b.Build();
            List<GameEvent> events = Auto(t, Command.Travel(new Pos(5, 1)));
            Assert.AreEqual(new Pos(5, 1), t.World.Hero.Pos);
            Assert.AreEqual(1, DewOnFloor(t, new Pos(3, 1)), "Travel's middle cells are never picked up");
            Assert.AreEqual(GameTime.FromTurns(4), t.World.Now);
            Assert.AreEqual(0, Of<ItemPickedUpEvent>(events).Count);
        }

        [Test]
        public void F028_AC05_ASwapIntoTheItemCellPicksItUp()
        {
            ScenarioBuilder b = StepSetup();
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 1).Next(100);
            GameSession s = b.Build();

            s.Submit(Command.Move(Dir.E, true));

            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            Assert.AreEqual(new Pos(1, 1), s.World.Get(ally.Id).Pos);
            Assert.AreEqual(1, s.World.Bag.Count("dew_heal"));
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
        }

        [Test]
        public void F028_AC06_ABasicAttackEntersNothingAndPicksUpNothing()
        {
            ScenarioBuilder b = StepSetup().Roll(100);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            int hp = s.World.Get(wild.Id).Hp;

            s.Submit(Command.Move(Dir.E, true));

            Assert.AreEqual(hp - 6, s.World.Get(wild.Id).Hp, "surprise attack, V 100 → 6");
            Assert.AreEqual(new Pos(1, 1), s.World.Hero.Pos);
            Assert.AreEqual(0, s.World.Bag.Count("dew_heal"));
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
        }

        [Test]
        public void F028_AC07_a_ATeleportTrapMovesTheHeroAwaySoNothingIsPickedUp()
        {
            GameSession s = StepSetup().Trap("trap_warp", 2, 1, true).Build();

            StepResult r = s.Submit(Command.Move(Dir.E, true));

            Assert.IsTrue(r.Accepted);
            Assert.AreNotEqual(new Pos(2, 1), s.World.Hero.Pos, "warped away (R-031 ① (a))");
            Assert.AreEqual(1, DewOnFloor(s, new Pos(2, 1)));
            Assert.AreEqual(0, s.World.Bag.Count("dew_heal"));
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
        }

        [Test]
        public void F028_AC08_AnIceboundHeroIsRejected()
        {
            ScenarioBuilder b = Builder().Room(5, 5).Light(500).Item(2, 1, "dew_heal");
            b.Hero("sparknut", 1, 1, 1).Status("icebound", 3);
            GameSession s = b.Build();

            AssertRejected(s, Command.Move(Dir.E, true), RejectReason.Icebound);
            Assert.AreEqual(1, DewOnFloor(s, new Pos(2, 1)));
        }

        /// <summary>R-031 ① (d): the step that ends the run picks nothing up (hidden spike trap under the item, hero HP 1).</summary>
        [Test]
        public void R031_1_d_NoPickUpWhenTheStepEndsTheRun()
        {
            ScenarioBuilder b = Builder().Room(5, 5).Item(2, 1, "dew_heal").Trap("trap_spike", 2, 1, true);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E, true));

            Assert.AreEqual(SessionState.RunEnded, r.State, "the spike trap took the last HP");
            Assert.AreEqual(0, s.World.Bag.Count("dew_heal"));
            Assert.AreEqual(0, Of<ItemPickedUpEvent>(r.Events).Count);
            Assert.AreEqual(0, Of<CommandRejectedEvent>(r.Events).Count);
        }

        /// <summary>R-031 ① (b): no pile → nothing (no reject event, no time).</summary>
        [Test]
        public void R031_1_b_AnEmptyCellIsJustAMove()
        {
            ScenarioBuilder b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E, true));

            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.AreEqual(0, Of<CommandRejectedEvent>(r.Events).Count);
        }

        // ================================================================== ② Travel(cell, descend) — R-031 ②

        /// <summary>F-028 AC-09 / AC-12 setup: Room*(9,3), down stairs (9,2), hero sparknut (1,2), ally clodpup (1,1), no wild.</summary>
        private static ScenarioBuilder StairsSetup(out PutSpec ally)
        {
            ScenarioBuilder b = Builder().RoomKnown(9, 3).Stairs(9, 2);
            b.Hero("sparknut", 1, 1, 2);
            ally = b.Put("clodpup", 1, Side.Ally, 1, 1);
            return b;
        }

        [Test]
        public void F028_AC09_AStairsClickArrivesAndDescends()
        {
            GameSession s = StairsSetup(out PutSpec ally).Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(9, 2), true));

            Assert.AreEqual(2, s.World.Floor.Number, "floor + 1");
            Assert.AreEqual(GameTime.FromTurns(8), s.World.Now, "arrival time 8");
            Assert.IsNotNull(s.World.Get(ally.Id), "the ally came along (R-019)");
            List<EventKind> kinds = RuleKinds(events);
            int stop = kinds.IndexOf(EventKind.AutoStopped);
            int floor = kinds.IndexOf(EventKind.FloorEntered);
            Assert.IsTrue(stop >= 0 && floor > stop, "AutoStopped(Arrived) → FloorEntered: " + string.Join(",", kinds));
            Assert.AreEqual(AutoStopReason.Arrived, Of<AutoStoppedEvent>(events)[0].Reason);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        [Test]
        public void F028_AC10_AWildSeenFromTheStartStopsAtTheStairs()
        {
            ScenarioBuilder b = Builder().RoomKnown(9, 5).Stairs(9, 3);
            b.Hero("sparknut", 1, 1, 3);
            b.Put("clodpup", 1, Side.Wild, 5, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(9, 3), true));

            Assert.AreEqual(new Pos(9, 3), s.World.Hero.Pos);
            Assert.AreEqual(1, s.World.Floor.Number, "no descent: a wild is visible");
            Assert.AreEqual(GameTime.FromTurns(8), s.World.Now);
            Assert.AreEqual(AutoStopReason.Arrived, Of<AutoStoppedEvent>(events)[0].Reason);
            Assert.AreEqual(0, Of<FloorEnteredEvent>(events).Count);

            Assert.IsTrue(s.Submit(Command.Descend()).Accepted);
            Assert.AreEqual(2, s.World.Floor.Number);
        }

        [Test]
        public void F028_AC11_AlreadyOnTheStairsDescendsAtOnceEvenWithAWildInSight()
        {
            ScenarioBuilder b = Builder().RoomKnown(9, 5).Stairs(9, 3);
            b.Hero("sparknut", 1, 9, 3);
            b.Put("clodpup", 1, Side.Wild, 5, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Travel(new Pos(9, 3), true));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(2, s.World.Floor.Number);
            Assert.AreEqual(GameTime.Zero, s.World.Now, "Descend is time 0");
            Assert.AreEqual(SessionState.AwaitingCommand, r.State, "no automation");
            Assert.AreEqual(0, Of<AutoStoppedEvent>(r.Events).Count);
            List<EventKind> kinds = RuleKinds(r.Events);
            Assert.AreEqual(EventKind.FloorEntered, kinds[kinds.Count - 1], "= Command.Descend()");
        }

        [Test]
        public void F028_AC12_APlainTravelAndAKeyMoveOntoTheStairsDoNotDescend()
        {
            GameSession s = StairsSetup(out _).Build();
            List<GameEvent> events = Auto(s, Command.Travel(new Pos(9, 2)));
            Assert.AreEqual(new Pos(9, 2), s.World.Hero.Pos);
            Assert.AreEqual(1, s.World.Floor.Number);
            Assert.AreEqual(GameTime.FromTurns(8), s.World.Now);
            Assert.AreEqual(AutoStopReason.Arrived, Of<AutoStoppedEvent>(events)[0].Reason);

            ScenarioBuilder b = Builder().RoomKnown(9, 3).Stairs(9, 2);
            b.Hero("sparknut", 1, 8, 2);
            GameSession k = b.Build();
            k.Submit(Command.Move(Dir.E, true));
            Assert.AreEqual(new Pos(9, 2), k.World.Hero.Pos);
            Assert.AreEqual(1, k.World.Floor.Number);
        }

        [Test]
        public void F028_AC13_ADescendFlagOffTheStairsIsAPlainTravel()
        {
            string Play(Command c)
            {
                ScenarioBuilder b = Builder().RoomKnown(9, 3).Stairs(9, 2);
                b.Hero("sparknut", 1, 1, 2);
                GameSession s = b.Build();
                List<GameEvent> events = Auto(s, c);
                Assert.AreEqual(AutoStopReason.Arrived, Of<AutoStoppedEvent>(events)[0].Reason);
                Assert.AreEqual(1, s.World.Floor.Number);
                return s.Fingerprint();
            }

            Assert.AreEqual(Play(Command.Travel(new Pos(5, 2))), Play(Command.Travel(new Pos(5, 2), true)));
        }

        [Test]
        public void F028_AC24_TheStairsItemIsPickedUpThenTheHeroDescends()
        {
            GameSession s = StairsSetup(out _).Item(9, 2, "dew_heal").Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(9, 2), true));

            Assert.AreEqual(2, s.World.Floor.Number);
            Assert.AreEqual(1, s.World.Bag.Count("dew_heal"));
            Assert.AreEqual(GameTime.FromTurns(9), s.World.Now, "arrival 8 + pick-up 1");
            Assert.AreEqual(GameTime.FromTurns(9), Of<FloorEnteredEvent>(events)[0].Time);
            List<EventKind> kinds = RuleKinds(events);
            int stop = kinds.IndexOf(EventKind.AutoStopped), pick = kinds.IndexOf(EventKind.ItemPickedUp), floor = kinds.IndexOf(EventKind.FloorEntered);
            Assert.IsTrue(stop >= 0 && pick > stop && floor > pick, "AutoStopped → ItemPickedUp → FloorEntered: " + string.Join(",", kinds));
        }

        [Test]
        public void F028_AC24_AFullBagStillDescends()
        {
            GameSession s = StairsSetup(out _).Item(9, 2, "dew_heal").FillBag("glow_fruit").Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(9, 2), true));

            Assert.AreEqual(2, s.World.Floor.Number, "BagFull does not stop the descent");
            Assert.AreEqual(0, s.World.Bag.Count("dew_heal"), "the dew stays on the floor left behind");
            Assert.AreEqual(GameTime.FromTurns(8), s.World.Now);
            List<EventKind> kinds = RuleKinds(events);
            int stop = kinds.IndexOf(EventKind.AutoStopped), reject = kinds.IndexOf(EventKind.CommandRejected), floor = kinds.IndexOf(EventKind.FloorEntered);
            Assert.IsTrue(stop >= 0 && reject > stop && floor > reject, "AutoStopped → reject(BagFull) → FloorEntered: " + string.Join(",", kinds));
            Assert.AreEqual(RejectReason.BagFull, Of<CommandRejectedEvent>(events)[0].Reason);
        }

        /// <summary>Review 057 R-15 (F-028 rule 4): a stairs click next to the hero arrives on the first step — the arrival, the pick-up
        /// and the descent are all in the Submit result.</summary>
        [Test]
        public void R15_AnAdjacentStairsClickDescendsInsideTheSubmitResult()
        {
            ScenarioBuilder b = Builder().RoomKnown(9, 3).Stairs(9, 2).Item(9, 2, "dew_heal");
            b.Hero("sparknut", 1, 8, 2);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Travel(new Pos(9, 2), true));

            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
            Assert.AreEqual(AutoStopReason.Arrived, r.AutoStop);
            Assert.AreEqual(2, s.World.Floor.Number);
            List<EventKind> kinds = RuleKinds(r.Events);
            int stop = kinds.IndexOf(EventKind.AutoStopped), pick = kinds.IndexOf(EventKind.ItemPickedUp), floor = kinds.IndexOf(EventKind.FloorEntered);
            Assert.IsTrue(stop >= 0 && pick > stop && floor > pick, string.Join(",", kinds));
        }

        // ================================================================== ③ Approach(wild) — R-031 ③

        /// <summary>F-028 AC-14 setup: Room*(9,3), hero sparknut Lv1 (1,2), wild clodpup Lv1 (6,2) Moves[] asleep Next 100.</summary>
        private static ScenarioBuilder ApproachSetup(out PutSpec pup)
        {
            ScenarioBuilder b = Builder().RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            pup = b.Put("clodpup", 1, Side.Wild, 6, 2).Moves().Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        [Test]
        public void F028_AC14_ApproachWalksThenAttacksOnceWithoutAStopEvent()
        {
            GameSession s = ApproachSetup(out PutSpec pup).Roll(100).Build();
            int hp = s.World.Get(pup.Id).Hp;

            StepResult first = s.Submit(Command.Approach(pup.Id));
            Assert.AreEqual(SessionState.AutoActive, first.State, "an automation like Travel");
            var events = new List<GameEvent>(first.Events);
            StepResult last = null;
            while (s.State == SessionState.AutoActive)
            {
                last = s.Continue();
                events.AddRange(last.Events);
            }

            CollectionAssert.AreEqual(new[] { new Pos(2, 2), new Pos(3, 2), new Pos(4, 2), new Pos(5, 2) }, HeroPath(s, events));
            Assert.AreEqual(hp - 6, s.World.Get(pup.Id).Hp, "one basic attack (surprise, V 100)");
            Assert.AreEqual(WildAiState.Hunting, s.World.Get(pup.Id).Ai, "woken by the hit");
            Assert.AreEqual(GameTime.FromTurns(5), s.World.Now, "four steps, the attack at 4, next request 5.0");
            Assert.AreEqual(0, Of<AutoStoppedEvent>(events).Count, "ended by the attack: no AutoStopped");
            Assert.IsNull(last.AutoStop);
            Assert.AreEqual(SessionState.AwaitingCommand, last.State);
        }

        [Test]
        public void F028_AC15_ApproachFollowsAMovingTarget()
        {
            ScenarioBuilder b = Builder().RoomKnown(9, 1).Roll(100, 1, 100);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 9, 1).Moves().Ai(WildAiState.Hunting);
            GameSession s = b.Build();
            int hp = s.World.Get(pup.Id).Hp;

            List<GameEvent> events = Auto(s, Command.Approach(pup.Id));

            Assert.AreEqual(new Pos(5, 1), s.World.Hero.Pos);
            Assert.AreEqual(new Pos(6, 1), s.World.Get(pup.Id).Pos);
            Assert.AreEqual(hp - 6, s.World.Get(pup.Id).Hp, "the hero's attack at 4 hit (Roll 1, V 100)");
            AttackResolvedEvent wildAt3 = null;
            foreach (AttackResolvedEvent a in Of<AttackResolvedEvent>(events))
            {
                if (a.UserId == pup.Id && a.Time == GameTime.FromTurns(3)) wildAt3 = a;
            }
            Assert.IsNotNull(wildAt3, "the wild attacked at 3");
            Assert.IsFalse(wildAt3.Hit, "the wild's attack at 3 missed (Roll 100)");
            AttackResolvedEvent heroAt4 = null;
            foreach (AttackResolvedEvent a in Of<AttackResolvedEvent>(events))
            {
                if (a.UserId == s.World.Hero.Id && heroAt4 == null) heroAt4 = a;
            }
            Assert.IsNotNull(heroAt4, "the hero attacked");
            Assert.AreEqual(GameTime.FromTurns(4), heroAt4.Time, "the attack request came at 4 (after the step at 3)");
            Assert.AreEqual(GameTime.FromTurns(5), s.World.Now);
            Assert.AreEqual(0, Of<AutoStoppedEvent>(events).Count, "the target next to the hero is not condition 2");
        }

        [Test]
        public void F028_AC16_LosingSightOfTheTargetStopsAsTargetLost()
        {
            ScenarioBuilder b = Builder().RoomKnown(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec fluff = b.Put("staticfluff", 1, Side.Wild, 8, 1).Moves().Ai(WildAiState.Fleeing);
            GameSession s = b.BuildWithoutStart();
            s.World.Get(fluff.Id).FleeUntil = GameTime.FromTurns(100); // 도망(특성, 끝 100)
            s.Start();

            List<GameEvent> events = Auto(s, Command.Approach(fluff.Id));

            Assert.AreEqual(new Pos(3, 1), s.World.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
            List<AutoStoppedEvent> stops = Of<AutoStoppedEvent>(events);
            Assert.AreEqual(1, stops.Count);
            Assert.AreEqual(AutoStopReason.TargetLost, stops[0].Reason);
            Assert.AreEqual(AutoStopReason.TargetLost, s.LastResult.AutoStop);
            int lines = 0;
            foreach (LogLineEvent l in Of<LogLineEvent>(events))
            {
                if (l.Text == "노리던 정령을 놓쳐서 멈췄다.") lines++;
            }
            Assert.AreEqual(1, lines, "CONTENT §16.7 log line");
        }

        [Test]
        public void F028_AC17_AnotherWildNextToTheHeroIsCondition2()
        {
            ScenarioBuilder b = ApproachSetup(out PutSpec pup);
            b.Put("frostcap", 1, Side.Wild, 3, 3).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            int hp = s.World.Get(pup.Id).Hp;

            List<GameEvent> events = Auto(s, Command.Approach(pup.Id));

            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.AreEqual(AutoStopReason.WildAdjacent, Of<AutoStoppedEvent>(events)[0].Reason);
            Assert.AreEqual(hp, s.World.Get(pup.Id).Hp);
        }

        [Test]
        public void F028_AC18_a_ATargetOutOfSightIsNoTarget()
        {
            ScenarioBuilder b = Builder().RoomKnown(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec far = b.Put("clodpup", 1, Side.Wild, 15, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(15, 1)), "d² 196");

            AssertRejected(s, Command.Approach(far.Id), RejectReason.NoTarget);
            AssertRejected(s, Command.Approach(999), RejectReason.NoTarget);
        }

        [Test]
        public void F028_AC18_b_AnAllyIsNoTarget()
        {
            ScenarioBuilder b = ApproachSetup(out _);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 1, 1);
            GameSession s = b.Build();

            AssertRejected(s, Command.Approach(ally.Id), RejectReason.NoTarget);
            AssertRejected(s, Command.Approach(s.World.Hero.Id), RejectReason.NoTarget);
        }

        [Test]
        public void F028_AC18_c_AVisibleWildWithNoWayIsNoPath()
        {
            ScenarioBuilder b = Builder().RoomKnown(9, 1).Trap("trap_spike", 3, 1, false);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 6, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(6, 1)), "traps do not block sight");

            AssertRejected(s, Command.Approach(pup.Id), RejectReason.NoPath);
            Assert.IsFalse(s.World.Floor.TrapAt(new Pos(3, 1)).Hidden);
        }

        [Test]
        public void F028_AC18_d_AnIceboundHeroCannotWalk()
        {
            ScenarioBuilder b = Builder().RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2).Status("icebound", 3);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 6, 2).Moves().Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();

            AssertRejected(s, Command.Approach(pup.Id), RejectReason.Icebound);
        }

        /// <summary>F-028 AC-18 (e) and review 057 R-1: a target already next to the hero gets one basic attack at once (no
        /// automation), also when the hero is icebound.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void F028_AC18_e_ATargetNextToTheHeroIsAttackedAtOnce(bool icebound)
        {
            ScenarioBuilder b = Builder().RoomKnown(9, 3).Roll(100);
            PutSpec hero = b.Hero("sparknut", 1, 1, 2);
            if (icebound) hero.Status("icebound", 3);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 2, 2).Moves().Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            int hp = s.World.Get(pup.Id).Hp;

            StepResult r = s.Submit(Command.Approach(pup.Id));

            Assert.IsTrue(r.Accepted, "icebound does not stop a basic attack (R-003)");
            Assert.AreEqual(SessionState.AwaitingCommand, r.State, "no automation");
            Assert.AreEqual(new Pos(1, 2), s.World.Hero.Pos);
            Assert.AreEqual(hp - 6, s.World.Get(pup.Id).Hp);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.IsNull(r.AutoStop);
            Assert.AreEqual(0, Of<AutoStoppedEvent>(r.Events).Count);
        }

        /// <summary>F-028 AC-25, Core part (the stop). The Runtime clause "이어 가기 자리에 Approach(흙강아지)가 들어간다" is
        /// PlayMode <c>Qa059InputRuleRuntimeTests.F028_AC25_AnApproachStoppedByCondition2IsStoredAndRResendsIt</c>
        /// (CODING_CONVENTION §2 C-01 — QA 059, review 059 W-1 (d)).</summary>
        [Test]
        public void F028_AC25_Part_AWildNextToTheHeroFromTheStartStopsAfterTheFirstStep()
        {
            ScenarioBuilder b = ApproachSetup(out PutSpec pup);
            b.Put("frostcap", 1, Side.Wild, 2, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            int hp = s.World.Get(pup.Id).Hp;

            List<GameEvent> events = Auto(s, Command.Approach(pup.Id));

            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos, "(2,1) holds a creature; (2,2) d² 16 < (2,3) d² 17");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            List<AutoStoppedEvent> stops = Of<AutoStoppedEvent>(events);
            Assert.AreEqual(1, stops.Count);
            Assert.AreEqual(AutoStopReason.WildAdjacent, stops[0].Reason);
            Assert.AreEqual(hp, s.World.Get(pup.Id).Hp);
        }

        /// <summary>The Approach target is never saved (AD-72): a running Approach is stopped before saving and the save holds no
        /// trace of it; old fields and the run save version are unchanged.</summary>
        [Test]
        public void AD72_TheApproachTargetIsNotInTheWorldState()
        {
            GameSession a = ApproachSetup(out PutSpec pup).Build();
            GameSession b = ApproachSetup(out _).Build();

            a.Submit(Command.Approach(pup.Id));
            b.Submit(Command.Move(Dir.E));

            Assert.AreEqual(SessionState.AutoActive, a.State);
            Assert.AreEqual(b.Fingerprint(), a.Fingerprint(), "the first Approach step = one Move step; no saved target id");
        }
    }
}
