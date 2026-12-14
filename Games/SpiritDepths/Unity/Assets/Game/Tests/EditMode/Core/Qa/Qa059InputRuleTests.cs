using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Inventory;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA SPIRITDEPTHS-059 (review 059 W-4, W-5 and edge cases): the R-031 ① (d) pending-choice half, condition A "대상 놓침" when the
    /// Approach target faints or becomes an ally mid-way, a teleport that lands on another item pile (R-031 ① (a) on its own), and
    /// a stairs click whose stairs hold an ally (F-028 edge "동료가 계단 위 — 자리 바꾸고 내려감").
    /// </summary>
    public class Qa059InputRuleTests
    {
        private static ContentDb Db => TestContent.Db;

        private static ScenarioBuilder Builder() => new ScenarioBuilder(Db, RuleSetFactory.CreateDefault());

        private static List<GameEvent> Auto(GameSession s, Command c)
        {
            var events = new List<GameEvent>(s.Submit(c).Events);
            if (s.State == SessionState.AutoActive) events.AddRange(s.RunAuto().Events);
            return events;
        }

        private static int Dew(GameSession s, Pos p)
        {
            ItemPile pile = s.World.Floor.PileAt(p);
            return pile != null && pile.Top != null && pile.Top.ItemId == "dew_heal" ? pile.Top.Count : 0;
        }

        // ================================================================== W-4: R-031 ① (d) — a pending choice

        /// <summary>Growth fake: every GiveExp queues one move to learn; with <see cref="Choice"/> the queue waits for a choice
        /// (R-013 learn choice), otherwise it learns at once.</summary>
        private sealed class LearnGrowth : IGrowthRules
        {
            internal bool Choice;

            public void GiveExp(World w, Creature member, int amount)
            {
                member.Exp += amount;
                w.Emit(new ExpGainedEvent(w.Now, member.Id, amount, member.Exp));
                w.Pending.EnqueueLearn(new LearnRequest(member.Id, "cinder_nip"));
            }

            public void ProcessLearnQueue(World w)
            {
                while (w.Pending.LearnQueue.Count > 0 && !w.Pending.LearnWaiting)
                {
                    LearnRequest r = w.Pending.LearnQueue[0];
                    if (Choice)
                    {
                        w.Pending.LearnWaiting = true;
                        w.Emit(new LearnChoiceRequiredEvent(w.Now, r.MemberId, r.MoveId));
                        return;
                    }
                    w.Pending.DequeueLearn();
                }
            }
        }

        /// <summary>Session rules + the real PickUp handler + the growth fake + a listener: the hero entering (2,1) gains
        /// experience (as a kill reward inside the step would) — so the step itself leaves a learn choice pending.</summary>
        private static GameSession LearnOnEntering(bool choice)
        {
            var growth = new LearnGrowth { Choice = choice };
            ScenarioBuilder b = QaFixtures.SessionOnly(r =>
            {
                r.CommandHandlers[CommandKind.PickUp] = new PickUpHandler();
                r.Growth = growth;
                r.MovementListeners.Add(new QaEnterAction(100, (w, c, to) =>
                {
                    if (c.Side == Side.Hero && to == new Pos(2, 1)) w.Rules.Growth.GiveExp(w, c, 5);
                }));
            });
            b.Room(5, 5).Item(2, 1, "dew_heal");
            b.Hero("sparknut", 1, 1, 1);
            return b.Build();
        }

        /// <summary>R-031 ① (d) / IC-19f: a Move(d, pickup) whose step leaves a learn choice pending picks nothing up — no
        /// ItemPickedUp, no reject, the pile stays, no extra time. Control: the same step without the choice picks it up.</summary>
        [Test]
        public void R031_1_d_NoPickUpWhileALearnChoiceIsPending()
        {
            GameSession control = LearnOnEntering(false);
            control.Submit(Command.Move(Dir.E, true));
            Assert.AreEqual(1, control.World.Bag.Count("dew_heal"), "premise: without a choice the step picks the dew up");

            GameSession s = LearnOnEntering(true);
            StepResult r = s.Submit(Command.Move(Dir.E, true));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, r.State, "premise: the step left a learn choice pending");
            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            Assert.AreEqual(0, s.World.Bag.Count("dew_heal"), "(d): a pending choice → no pick-up");
            Assert.AreEqual(1, Dew(s, new Pos(2, 1)), "the pile stays");
            Assert.AreEqual(0, QaFixtures.Events<ItemPickedUpEvent>(r.Events).Count);
            Assert.AreEqual(0, QaFixtures.Events<CommandRejectedEvent>(r.Events).Count, "a false condition does nothing at all");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Hero.NextTime, "the move's 1.0 only (no pick-up 1.0)");
        }

        // ================================================================== W-4: condition A when the target faints / becomes an ally

        private static ScenarioBuilder ApproachSetup(out PutSpec pup)
        {
            ScenarioBuilder b = Builder().RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            pup = b.Put("clodpup", 1, Side.Wild, 6, 2).Moves().Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        /// <summary>
        /// R-031 ③ condition A / IC-19c 3: after the first step the target is (a) gone (fainted and removed), (b) still on the floor
        /// with HP 0, or (c) an ally → the next step stops as TargetLost: one AutoStopped, the CONTENT §16.7 line once, no step taken,
        /// no attack on it.
        /// </summary>
        [TestCase("fainted")]
        [TestCase("hp0")]
        [TestCase("ally")]
        public void F028_AC16_TargetLostWhenTheTargetFaintsOrBecomesAnAllyMidApproach(string how)
        {
            GameSession s = ApproachSetup(out PutSpec pup).Build();
            StepResult first = s.Submit(Command.Approach(pup.Id));
            Assert.AreEqual(SessionState.AutoActive, first.State, "premise: the Approach walks");
            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos);
            Creature target = s.World.Get(pup.Id);
            int hpBefore = target.Hp;
            switch (how)
            {
                case "fainted": s.Testing.Remove(pup.Id); break;
                case "hp0": target.Hp = 0; break;
                default: s.World.SetSide(target, Side.Ally); break;
            }

            StepResult r = s.Continue();

            Assert.AreEqual(AutoStopReason.TargetLost, r.AutoStop, how);
            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
            List<AutoStoppedEvent> stops = QaFixtures.Events<AutoStoppedEvent>(r.Events);
            Assert.AreEqual(1, stops.Count);
            Assert.AreEqual(AutoStopReason.TargetLost, stops[0].Reason);
            int lines = 0;
            foreach (LogLineEvent l in QaFixtures.Events<LogLineEvent>(r.Events))
            {
                if (l.Text == "노리던 정령을 놓쳐서 멈췄다.") lines++;
            }
            Assert.AreEqual(1, lines, "CONTENT §16.7 line once");
            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos, "no further step");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now, "no time spent by the stop");
            if (how == "ally")
            {
                Assert.AreEqual(hpBefore, s.World.Get(pup.Id).Hp, "the new ally is not attacked");
                Assert.AreEqual(new Pos(6, 2), s.World.Get(pup.Id).Pos, "and not swapped with");
            }
        }

        /// <summary>R-031 ③ / F-028 edge "대상이 쓰러짐" played by the rules: an ally in Fight mode knocks the target out after the
        /// hero's first step (target HP 1, asleep — a surprise hit) → TargetLost at the hero's next turn (the kill itself is not a
        /// stop condition: no party member was hurt, nobody levelled up).</summary>
        [Test]
        public void F028_AC16_TargetKnockedOutByAnAllyIsTargetLost()
        {
            ScenarioBuilder b = Builder().RoomKnown(9, 3).Mode(PartyMode.Fight).Roll(100, 100, 100, 100);
            b.Hero("sparknut", 1, 1, 2);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 6, 2).Moves().Ai(WildAiState.Sleeping).Next(100).Hp(1);
            b.Put("puddlit", 1, Side.Ally, 6, 1);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Approach(pup.Id));

            Assert.IsNull(s.World.Get(pup.Id), "premise: the ally knocked the target out");
            List<AutoStoppedEvent> stops = QaFixtures.Events<AutoStoppedEvent>(events);
            Assert.AreEqual(1, stops.Count);
            Assert.AreEqual(AutoStopReason.TargetLost, stops[0].Reason);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        // ================================================================== W-5: R-031 ① (a) on its own

        /// <summary>F-028 AC-07 / R-031 ① (a): the warp trap on the entered dew cell moves the hero onto another cell that also holds
        /// dew → still nothing is picked up (the pick-up cell is the entered one, not the hero's cell of now). Every floor cell has dew,
        /// so wherever the warp lands, a "pick up where the hero stands" rule would pick something up.</summary>
        [Test]
        public void F028_AC07_a_TheWarpLandsOnAnotherPileAndStillNothingIsPickedUp()
        {
            ScenarioBuilder b = Builder().Room(5, 5).Light(500).Trap("trap_warp", 2, 1, true);
            for (int y = 1; y <= 5; y++)
            {
                for (int x = 1; x <= 5; x++) b.Item(x, y, "dew_heal");
            }
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E, true));

            Assert.IsTrue(r.Accepted);
            Pos landed = s.World.Hero.Pos;
            Assert.AreNotEqual(new Pos(2, 1), landed, "premise: warped away");
            Assert.AreEqual(1, Dew(s, landed), "premise: the landing cell holds dew");
            Assert.AreEqual(1, Dew(s, new Pos(2, 1)), "the entered cell's dew stays");
            Assert.AreEqual(0, s.World.Bag.Count("dew_heal"), "R-031 ① (a): nothing picked up");
            Assert.AreEqual(0, QaFixtures.Events<ItemPickedUpEvent>(r.Events).Count);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
        }

        // ================================================================== F-028 edge: an ally on the stairs

        /// <summary>F-028 edge "동료가 계단 위(자리 바꾸고 내려감)": the stairs click arrives by swapping with the ally standing on the
        /// stairs, then descends; the ally comes along (R-019).</summary>
        [Test]
        public void F028_StairsClickSwapsWithAnAllyOnTheStairsAndDescends()
        {
            ScenarioBuilder b = Builder().RoomKnown(9, 3).Stairs(9, 2);
            b.Hero("sparknut", 1, 1, 2);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 9, 2).Next(100);
            GameSession s = b.Build();

            List<GameEvent> events = Auto(s, Command.Travel(new Pos(9, 2), true));

            Assert.AreEqual(2, s.World.Floor.Number, "descended");
            Assert.AreEqual(GameTime.FromTurns(8), s.World.Now);
            Assert.IsNotNull(s.World.Get(ally.Id), "the ally came along");
            bool swapped = false;
            foreach (CreatureMovedEvent m in QaFixtures.Events<CreatureMovedEvent>(events))
            {
                if (m.How == MoveKind.Swap && m.Id == ally.Id) swapped = true;
            }
            Assert.IsTrue(swapped, "the last step swapped with the ally on the stairs");
            Assert.AreEqual(AutoStopReason.Arrived, QaFixtures.Events<AutoStoppedEvent>(events)[0].Reason);
        }
    }
}
