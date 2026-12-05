using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA pass SPIRITDEPTHS-006: Travel/Rest automation edge cases (F-023, R-010, R-019, R-027, ARCHITECTURE §4.5) —
    /// review warning W1, stop-condition priority, re-entering wilds, run end during Travel, partial RunAuto.
    /// </summary>
    public class QaAutomationEdgeTests
    {
        // ---- review W1: the R-027 guard in AutoPickUp ----

        [Test]
        public void R027_W1_NoQueueProcessingAfterAnAutoPickUpEndedTheRun()
        {
            var log = new List<string>();
            var pick = new QaRunEndingPickUpHandler();
            var b = QaFixtures.SessionOnly(r =>
            {
                r.Growth = new QaGrowth(log);
                r.CommandHandlers[CommandKind.PickUp] = pick;
            });
            b.RoomKnown(5, 1).Item(3, 1, "glow_fruit");
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            log.Clear();

            s.Submit(Command.Travel(new Pos(3, 1))); // step 1: (2,1), now 1
            StepResult r = s.RunAuto();              // step 2: (3,1), now 2 → Arrived → PickUp ends the run

            Assert.AreEqual(1, pick.Calls, "R-019: the arrival picks the item up");
            Assert.AreEqual(new Pos(3, 1), s.World.Hero.Pos);
            Assert.AreEqual(SessionState.RunEnded, r.State);
            Assert.AreEqual(SessionState.RunEnded, s.State);
            CollectionAssert.AreEqual(new[] { "process@0", "process@1", "process@1", "process@2" }, log,
                "after the run-ending PickUp the learn queue is not processed again (R-027, review W1)");
            Assert.Throws<InvalidOperationException>(() => s.Continue());
            // AD-35 (QA 025): the end is announced once, as the last rule event, after AutoStopped(Arrived)
            List<RunEndedEvent> ended = QaFixtures.Events<RunEndedEvent>(r.Events);
            Assert.AreEqual(1, ended.Count);
            Assert.AreEqual("가시 함정", ended[0].Cause);
            List<EventKind> kinds = QaFixtures.RuleKinds(r.Events);
            Assert.AreEqual(EventKind.RunEnded, kinds[kinds.Count - 1]);
            Assert.AreEqual(EventKind.AutoStopped, kinds[kinds.Count - 2]);
            Assert.AreEqual(AutoStopReason.Arrived, r.AutoStop);
            Assert.IsFalse(s.World.Run.EndPending);
        }

        // ---- F-023 stop-condition priority (lowest number wins) ----

        [Test]
        public void F023_Condition1BeatsCondition2_ANewWildThatIsAlsoAdjacent()
        {
            var b = QaFixtures.SessionOnly();
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            s.Submit(Command.Travel(new Pos(9, 2))); // (2,2)
            Assert.AreEqual(SessionState.AutoActive, s.State);
            s.Testing.Spawn("clodpup", 1, Side.Wild, 4, 1).Next(100); // off the path, adjacent to (3,2)

            StepResult r = s.Continue();

            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos);
            Assert.AreEqual(AutoStopReason.NewWildSeen, r.AutoStop, "condition 1 (new) before 2 (adjacent)");
            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
        }

        [Test]
        public void F023_Condition2BeatsCondition3_AnAdjacentWildAndAHurtHero()
        {
            var b = QaFixtures.SessionOnly(r => r.MovementListeners.Add(new QaEnterAction(100, (w, c, to) =>
            {
                if (c.Side == Side.Hero && to == new Pos(3, 2))
                    w.Emit(new HpChangedEvent(w.Now, c.Id, -1, c.Hp, c.MaxHp, HpCause.Trap));
            })));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Wild, 4, 1).Next(100); // seen at the start: never condition 1
            GameSession s = b.Build();

            s.Submit(Command.Travel(new Pos(9, 2)));
            StepResult r = s.RunAuto();

            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos);
            Assert.AreEqual(AutoStopReason.WildAdjacent, r.AutoStop);
        }

        [TestCase("trap+hurt", AutoStopReason.PartyHurt)]
        [TestCase("trap+light", AutoStopReason.LightBand)]
        [TestCase("trap+level", AutoStopReason.GrowthOrChoice)]
        public void F023_AmongStepEventsTheLowestConditionWinsWhateverTheEventOrder(string what, AutoStopReason expected)
        {
            var b = QaFixtures.SessionOnly(r => r.MovementListeners.Add(new QaEnterAction(100, (w, c, to) =>
            {
                if (c.Side != Side.Hero || to != new Pos(3, 1)) return;
                w.Emit(new TrapTriggeredEvent(w.Now, to, "trap_spike", c.Id)); // condition 6 first
                if (what == "trap+hurt") w.Emit(new HpChangedEvent(w.Now, c.Id, -2, c.Hp, c.MaxHp, HpCause.Trap));
                if (what == "trap+light") w.Emit(new LightChangedEvent(w.Now, 100, LightBand.Dim, true));
                if (what == "trap+level") w.Emit(new LeveledUpEvent(w.Now, c.Id, 2, 4));
            })));
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            s.Submit(Command.Travel(new Pos(9, 1)));
            StepResult r = s.RunAuto();

            Assert.AreEqual(new Pos(3, 1), s.World.Hero.Pos);
            Assert.AreEqual(expected, r.AutoStop);
        }

        // ---- F-023 AC-10 / edge "보였다가 사라졌다 다시 보이는 야생" ----

        [TestCase(true, AutoStopReason.Arrived)]
        [TestCase(false, AutoStopReason.NewWildSeen)]
        public void F023_AC10_AWildSeenAtTheStartThatLeavesAndReturnsDoesNotStop(bool visibleAtStart, AutoStopReason expected)
        {
            var near = new Pos(9, 1);  // hero (1,2): dx 8, dy 1 → d² 65 ≤ 72 visible
            var far = new Pos(29, 3);  // out of sight for the whole Travel
            var b = QaFixtures.SessionOnly(r => r.Brains["wild"] = new QaBrain("wild", new List<string>(),
                (w, self) => self.Pos = self.Pos == near ? far : near)); // toggles every turn, then waits 1.0
            b.RoomKnown(30, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Wild, visibleAtStart ? near.X : far.X, visibleAtStart ? near.Y : far.Y);
            GameSession s = b.Build();

            s.Submit(Command.Travel(new Pos(6, 2)));
            StepResult r = s.RunAuto();

            Assert.AreEqual(expected, r.AutoStop);
            if (visibleAtStart)
            {
                Assert.AreEqual(new Pos(6, 2), s.World.Hero.Pos, "out of sight at the hero's turns 1, 3, 5 and back in sight at 2, 4 — never condition 1");
                Assert.AreEqual(GameTime.FromTurns(5), s.World.Now);
            }
            else
            {
                Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos, "first seen after the first step");
                Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            }
        }

        // ---- run end during Travel, Travel onto an ally, partial RunAuto, StopAuto without automation ----

        [Test]
        public void R027_ARunEndingStepDuringTravelEndsTheAutomation()
        {
            var b = QaFixtures.SessionOnly(r => r.MovementListeners.Add(new QaEnterAction(100, (w, c, to) =>
            {
                if (c.Side == Side.Hero && to == new Pos(3, 1)) w.EndInDefeat(HpCause.Trap, null, "trap_spike");
            })));
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            s.Submit(Command.Travel(new Pos(9, 1)));
            StepResult r = s.RunAuto();

            Assert.AreEqual(SessionState.RunEnded, r.State);
            Assert.AreEqual(new Pos(3, 1), s.World.Hero.Pos);
            List<RunEndedEvent> ended = QaFixtures.Events<RunEndedEvent>(r.Events); // AD-35 (QA 025)
            Assert.AreEqual(1, ended.Count);
            Assert.AreEqual("가시 함정", ended[0].Cause);
            Assert.AreEqual("가시 함정", s.World.Run.DeathCause);
            Assert.Throws<InvalidOperationException>(() => s.Continue(), "no automation after the run ended");
            Assert.AreSame(s.LastResult, s.RunAuto(), "RunAuto has nothing to do");
            string fp = s.Fingerprint();
            Assert.AreEqual(RejectReason.RunEnded, s.Submit(Command.Travel(new Pos(9, 1))).Reject);
            Assert.AreEqual(fp, s.Fingerprint());
        }

        [Test]
        public void R019_TravelOntoAnAllysCellSwapsAndArrives()
        {
            var b = QaFixtures.SessionOnly();
            b.RoomKnown(5, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 5, 1).Next(100);
            GameSession s = b.Build();

            s.Submit(Command.Travel(new Pos(5, 1)));
            StepResult r = s.RunAuto();

            Assert.AreEqual(AutoStopReason.Arrived, r.AutoStop);
            Assert.AreEqual(new Pos(5, 1), s.World.Hero.Pos, "Travel arrives only by standing on the destination");
            Assert.AreEqual(new Pos(4, 1), s.World.Get(ally.Id).Pos);
            Assert.AreEqual(GameTime.FromTurns(4), s.World.Now);
            Assert.AreEqual(GameTime.FromTurns(100), s.World.Get(ally.Id).NextTime, "R-003: the ally's time is unchanged");
        }

        [Test]
        public void ARCH45_RunAutoWithAStepLimitLeavesTheTravelActive()
        {
            var b = QaFixtures.SessionOnly();
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.Submit(Command.Travel(new Pos(9, 1)));

            StepResult part = s.RunAuto(2);
            Assert.AreEqual(SessionState.AutoActive, part.State);
            Assert.IsNull(part.AutoStop);
            Assert.AreEqual(new Pos(4, 1), s.World.Hero.Pos);

            StepResult zero = s.RunAuto(0);
            Assert.AreSame(s.LastResult, zero);
            Assert.AreEqual(SessionState.AutoActive, s.State);

            StepResult rest = s.RunAuto();
            Assert.AreEqual(AutoStopReason.Arrived, rest.AutoStop);
            Assert.AreEqual(new Pos(9, 1), s.World.Hero.Pos);
            Assert.Throws<ArgumentOutOfRangeException>(() => s.RunAuto(-1));
        }

        [Test]
        public void ARCH45_StopAutoWithoutAutomationChangesNothing()
        {
            var b = QaFixtures.SessionOnly();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            StepResult last = s.Submit(Command.Wait());
            string fp = s.Fingerprint();

            s.StopAuto();

            Assert.AreSame(last, s.LastResult);
            Assert.AreEqual(fp, s.Fingerprint());
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        [Test]
        public void R010_RestStopsOnAPartyHurtTimeEvent()
        {
            var b = QaFixtures.SessionOnly(r => r.TimePhases.Add(new QaPhase("hurt", 100, null, (w, t) =>
            {
                if (t != GameTime.FromTurns(3)) return;
                Creature h = w.Hero;
                h.Hp -= 1;
                w.Emit(new HpChangedEvent(t, h.Id, -1, h.Hp, h.MaxHp, HpCause.Burn));
            })));
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(10);
            GameSession s = b.Build();

            s.Submit(Command.Rest());
            StepResult r = s.RunAuto();

            Assert.AreEqual(AutoStopReason.PartyHurt, r.AutoStop, "R-010: F-023 condition 3 also ends Rest");
            Assert.AreEqual(GameTime.FromTurns(3), s.World.Now);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        [TestCase("own")]
        [TestCase("wall")]
        [TestCase("outside")]
        [TestCase("walledOff")]
        public void R019_TravelStartChecksAreNoPathAndChangeNothing(string what)
        {
            var b = QaFixtures.SessionOnly();
            b.RoomKnown(7, 3).Wall((5, 1), (5, 2), (5, 3));
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            Pos dest = what == "own" ? new Pos(1, 2)
                : what == "wall" ? new Pos(5, 2)
                : what == "outside" ? new Pos(40, 2)
                : new Pos(7, 2); // remembered, but the wall column cuts it off
            string fp = s.Fingerprint();
            int lines = s.World.Log.Lines.Count;

            StepResult r = s.Submit(Command.Travel(dest));

            Assert.AreEqual(RejectReason.NoPath, r.Reject);
            Assert.AreEqual(fp, s.Fingerprint());
            Assert.AreEqual(lines, s.World.Log.Lines.Count);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }
    }
}
