using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Session
{
    /// <summary>
    /// AD-31: the learn queue (ARCHITECTURE §4.1 step 4, §4.2) and Exp(파티원, n) only call <c>Rules.Growth</c>. A fake growth slot
    /// checks call timing, order and that its events reach the step result — the R-012/R-013 results are P08's.
    /// </summary>
    public class GrowthDelegationTests
    {
        [Test]
        public void AD31_TheQueueIsProcessedAfterTheHeroCommandAndAfterEveryOtherAction()
        {
            var log = new List<string>();
            var growth = new FakeGrowth(log);
            var b = SessionFixtures.SessionOnly(r =>
            {
                r.Growth = growth;
                r.Brains["wild"] = new RecordingBrain("wild", log);
            });
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 3, 3);
            GameSession s = b.Build();
            log.Clear();

            s.Submit(Command.Wait());

            CollectionAssert.AreEqual(new[]
            {
                "process@0",       // §4.1 step 4: after the hero's command
                "wild#2@0", "process@0", // after the wild's action
                "process@1",       // after the time events of 1
            }, log);
        }

        [Test]
        public void AD31_AFullQueueStopsBeforeTheNextActorAndOnlyLearnChoiceIsAccepted()
        {
            var log = new List<string>();
            var growth = new FakeGrowth(log) { SlotsFull = true };
            var b = SessionFixtures.SessionOnly(r =>
            {
                r.Growth = growth;
                // The first wild's action queues a move for the hero (as a kill reward would).
                r.Brains["wild"] = new RecordingBrain("wild", log, (w, self) =>
                {
                    if (self.Id == 2) w.Pending.EnqueueLearn(new LearnRequest(1, "cinder_nip"));
                });
                r.CommandHandlers[CommandKind.LearnChoice] = new FakeLearnChoiceHandler();
            });
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 3, 3); // #2
            b.Put("frostcap", 1, Side.Wild, 3, 1); // #3
            GameSession s = b.Build();
            log.Clear();

            StepResult r1 = s.Submit(Command.Wait());

            Assert.AreEqual(SessionState.AwaitingLearnChoice, r1.State);
            CollectionAssert.AreEqual(new[] { "process@0", "wild#2@0", "process@0:1" }, log, "wild #3 has not acted");
            var required = SessionFixtures.Events<LearnChoiceRequiredEvent>(r1.Events);
            Assert.AreEqual(1, required.Count, "the slot's event is passed on");
            Assert.AreEqual("cinder_nip", required[0].MoveId);

            string before = s.Fingerprint();
            StepResult rejected = s.Submit(Command.Wait());
            Assert.AreEqual(RejectReason.LearnPending, rejected.Reject);
            Assert.AreEqual(before, s.Fingerprint());

            growth.SlotsFull = false;
            StepResult r2 = s.Submit(Command.LearnChoice(1, Command.LearnSkip));
            Assert.IsTrue(r2.Accepted);
            Assert.AreEqual(SessionState.AwaitingCommand, r2.State);
            CollectionAssert.Contains(log, "wild#3@0", "the engine resumes with the next actor");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now, "no time passed while waiting");
        }

        [Test]
        public void AD31_QueueFilledByATimeEventStopsBeforeTheHero()
        {
            var log = new List<string>();
            var growth = new FakeGrowth(log) { SlotsFull = true };
            var b = SessionFixtures.SessionOnly(r =>
            {
                r.Growth = growth;
                r.TimePhases.Add(new RecordingPhase("phase", 100, log, (w, t) =>
                {
                    if (t == GameTime.FromTurns(1)) w.Pending.EnqueueLearn(new LearnRequest(1, "cinder_nip"));
                }));
            });
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            log.Clear();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(SessionState.AwaitingLearnChoice, r.State);
            CollectionAssert.AreEqual(new[] { "process@0", "phase@1", "process@1:1" }, log);
        }

        [TestCase("command")]
        [TestCase("wild")]
        [TestCase("time")]
        public void R027_NoQueueProcessingAfterTheRunEnded(string endedBy)
        {
            // Review L1: once the run is over (R-027 "즉시 런 종료"), the learn queue is not processed any more.
            var log = new List<string>();
            var b = SessionFixtures.SessionOnly(r =>
            {
                r.Growth = new FakeGrowth(log);
                if (endedBy == "command") r.CommandHandlers[CommandKind.Search] = new EndRunHandler();
                if (endedBy == "wild") r.Brains["wild"] = new RecordingBrain("wild", log, (w, self) => w.EndInDefeat(HpCause.Attack, self.SpeciesId, "bump"));
                if (endedBy == "time") r.TimePhases.Add(new RecordingPhase("end", 100, log, (w, t) => w.EndInDefeat(HpCause.Burn, null, null)));
            });
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            if (endedBy == "wild") b.Put("clodpup", 1, Side.Wild, 3, 3);
            GameSession s = b.Build();
            log.Clear();

            StepResult r1 = s.Submit(endedBy == "command" ? Command.Search() : Command.Wait());

            Assert.AreEqual(SessionState.RunEnded, r1.State);
            string[] expected = endedBy == "command" ? new string[0]
                : endedBy == "wild" ? new[] { "process@0", "wild#2@0" }
                : new[] { "process@0", "end@1" };
            CollectionAssert.AreEqual(expected, log);
        }

        [TestCase(false, SessionState.AwaitingCommand)]
        [TestCase(true, SessionState.AwaitingLearnChoice)]
        public void F023_Cond5_GiveExpDuringTravelStopsIt(bool fullSlots, SessionState expected)
        {
            // Review L3: a level-up (or a learn choice) from Exp(파티원, n) during Travel stops it like condition 5.
            var growth = new FakeGrowth(new List<string>()) { LevelUp = true, SlotsFull = fullSlots, LearnMove = fullSlots ? "cinder_nip" : null };
            var b = SessionFixtures.SessionOnly(r => r.Growth = growth);
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.Submit(Command.Travel(new Pos(9, 1)));
            Assert.AreEqual(SessionState.AutoActive, s.State);

            StepResult r = s.Testing.GiveExp(1, 10);

            Assert.AreEqual(expected, r.State);
            Assert.AreEqual(AutoStopReason.GrowthOrChoice, r.AutoStop);
            var stopped = SessionFixtures.Events<AutoStoppedEvent>(r.Events);
            Assert.AreEqual(1, stopped.Count);
            Assert.AreEqual(AutoStopReason.GrowthOrChoice, stopped[0].Reason);
            Assert.Throws<InvalidOperationException>(() => s.Continue());
        }

        [Test]
        public void AD31_GiveExpCallsTheSlotThenTheQueueWithoutTime()
        {
            var log = new List<string>();
            var growth = new FakeGrowth(log) { LearnMove = "cinder_nip" };
            var b = SessionFixtures.SessionOnly(r => r.Growth = growth);
            b.Room(3, 3);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            log.Clear();

            StepResult r = s.Testing.GiveExp(hero.Id, 12);

            CollectionAssert.AreEqual(new[] { "give#1:12@0", "process@0:1" }, log);
            List<EventKind> kinds = SessionFixtures.RuleKinds(r.Events);
            CollectionAssert.AreEqual(new[] { EventKind.ExpGained, EventKind.MoveLearned }, kinds);
            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            Assert.AreSame(r, s.LastResult);
        }

        [Test]
        public void AD31_GiveExpIntoAFullMoveSetWaitsForTheChoice()
        {
            var log = new List<string>();
            var growth = new FakeGrowth(log) { LearnMove = "cinder_nip", SlotsFull = true };
            var b = SessionFixtures.SessionOnly(r => r.Growth = growth);
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 2);
            GameSession s = b.Build();

            StepResult r = s.Testing.GiveExp(ally.Id, 5);

            Assert.AreEqual(SessionState.AwaitingLearnChoice, r.State);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, s.State);
            Assert.AreEqual(1, SessionFixtures.Events<LearnChoiceRequiredEvent>(r.Events).Count);
        }

        [Test]
        public void AD31_GiveExpWithoutAGrowthSlotThrows()
        {
            var b = SessionFixtures.SessionOnly(); // session install only: the bare growth slot
            b.Room(3, 3);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            Assert.Throws<InvalidOperationException>(() => s.Testing.GiveExp(hero.Id, 10));
            Assert.Throws<ArgumentException>(() => s.Testing.GiveExp(99, 10), "not a party member");
        }
    }
}
