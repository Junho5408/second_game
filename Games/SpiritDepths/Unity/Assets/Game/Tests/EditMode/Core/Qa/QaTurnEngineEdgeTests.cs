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
    /// QA pass SPIRITDEPTHS-006: turn engine edge cases (R-002, ARCHITECTURE §4.2, AD-19, C-06) beyond the developer's tests —
    /// non-integer ties, event/actor interleaving, run end in the middle of a step, several ApplyAt hooks at one time.
    /// </summary>
    public class QaTurnEngineEdgeTests
    {
        [Test]
        public void R002_NonIntegerTies_EventFirstThenAlliesThenWilds_EarlierQuartersFirst()
        {
            var log = new List<string>();
            var b = QaFixtures.SessionOnly(r =>
            {
                r.TimePhases.Add(new QaPhase("ph", RuleOrder.StatusTicks, log, null, 0.5));
                r.Brains["ally"] = new QaBrain("ally", log);
                r.Brains["wild"] = new QaBrain("wild", log);
            });
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 5, 5).Next(0.5);   // #2
            b.Put("frostcap", 1, Side.Ally, 3, 3).Next(0.5);  // #3
            b.Put("diverbug", 1, Side.Wild, 5, 1).Next(0.25); // #4
            GameSession s = b.Build();
            CollectionAssert.IsEmpty(log, "the hero acts first at 0");

            s.Submit(Command.Wait()); // hero 0 → 1
            CollectionAssert.AreEqual(new[] { "wild#4@0.25", "ph@0.5", "ally#3@0.5", "wild#2@0.5", "ph@1" }, log,
                "0.25 before 0.5; at 0.5 the time event, then the ally, then the wild; at 1 the event before the hero");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);

            log.Clear();
            s.Submit(Command.Wait()); // hero 1 → 2
            CollectionAssert.AreEqual(new[] { "wild#4@1.25", "ally#3@1.5", "wild#2@1.5", "ph@2" }, log);
        }

        [Test]
        public void R002_TheHeroActsBeforeAWildWithALowerIdAtTheSameTime()
        {
            var log = new List<string>();
            var b = QaFixtures.SessionOnly(r => r.Brains["wild"] = new QaBrain("wild", log));
            b.Room(5, 5);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5); // #1, next = start 0
            b.Hero("sparknut", 1, 1, 1);                          // #2, next = start 0
            GameSession s = b.Build();

            Assert.AreEqual(1, wild.Id);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            CollectionAssert.IsEmpty(log, "hero ▸ wild regardless of Id");

            s.Submit(Command.Wait());
            CollectionAssert.AreEqual(new[] { "wild#1@0" }, log);
        }

        [Test]
        public void R027_ARunEndedByAWildStopsTheLaterActorsAndTimeEventsAtOnce()
        {
            var log = new List<string>();
            var b = QaFixtures.SessionOnly(r =>
            {
                r.Brains["wild"] = new QaBrain("wild", log, (w, self) =>
                {
                    if (self.Id == 2) w.EndInDefeat(HpCause.Attack, self.SpeciesId, "bump");
                });
                r.TimePhases.Add(new QaPhase("ph", 100, log));
            });
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 5, 5).Next(0.5); // #2 ends the run
            b.Put("clodpup", 1, Side.Wild, 5, 4).Next(0.5); // #3 same time, would act after #2
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(SessionState.RunEnded, r.State);
            Assert.AreEqual(SessionState.RunEnded, s.State);
            CollectionAssert.AreEqual(new[] { "wild#2@0.5" }, log, "#3 and the time events of 1 never run");
            Assert.AreEqual(GameTime.FromDouble(0.5), s.World.Now);
            List<RunEndedEvent> ended = QaFixtures.Events<RunEndedEvent>(r.Events); // AD-35 (QA 025)
            Assert.AreEqual(1, ended.Count);
            Assert.AreEqual("흙강아지 · 기본 공격", ended[0].Cause);
            Assert.AreEqual(GameTime.FromDouble(0.5), ended[0].Time);
            Assert.Throws<InvalidOperationException>(() => s.Continue());

            string fp = s.Fingerprint();
            StepResult again = s.Submit(Command.Wait());
            Assert.AreEqual(RejectReason.RunEnded, again.Reject);
            Assert.AreEqual(fp, s.Fingerprint());
            CollectionAssert.AreEqual(new[] { "wild#2@0.5" }, log);
        }

        [Test]
        public void R002_ARunEndedDuringTimeEventsSkipsTheLaterPhasesAndEveryActorOfThatTime()
        {
            var log = new List<string>();
            var b = QaFixtures.SessionOnly(r =>
            {
                r.Brains["wild"] = new QaBrain("wild", log);
                r.TimePhases.Add(new QaPhase("a", 100, log, (w, t) =>
                {
                    if (t == GameTime.FromTurns(2)) w.EndInDefeat(HpCause.Light, null, null);
                }));
                r.TimePhases.Add(new QaPhase("b", 200, log));
            });
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 5, 5).Next(1); // #2
            GameSession s = b.Build();

            s.Submit(Command.Wait()); // events of 1, hero at 1
            CollectionAssert.AreEqual(new[] { "a@1", "b@1" }, log);

            StepResult r = s.Submit(Command.Wait()); // wild at 1, events of 2: "a" ends the run
            CollectionAssert.AreEqual(new[] { "a@1", "b@1", "wild#2@1", "a@2" }, log,
                "no phase b at 2, no wild turn at 2 (R-002 남은 시각 사건과 행동은 처리하지 않는다)");
            Assert.AreEqual(SessionState.RunEnded, r.State);
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
            List<RunEndedEvent> ended = QaFixtures.Events<RunEndedEvent>(r.Events); // AD-35 (QA 025)
            Assert.AreEqual(1, ended.Count);
            Assert.AreEqual(Texts.LightOut, ended[0].Cause);
        }

        [Test]
        public void C06_ApplyAtHooksAtOneTimeKeepInsertionOrder_AFractionalHookIsItsOwnEventTime()
        {
            var log = new List<string>();
            var b = QaFixtures.SessionOnly(r =>
            {
                r.Status = new QaStatusRules(log);
                r.TimePhases.Add(new QaPhase("ph", 100, log));
            });
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5).Next(50);
            b.ApplyAt(1, wild, "slowed", 2);
            b.ApplyAt(1, hero, "burn", 3);
            GameSession s = b.Build();
            s.Testing.ApplyAt(1.5, hero.Id, "dazed", 1);
            s.Testing.ApplyAt(1, hero.Id, "icebound", 1); // added after the builder's two, same time
            CollectionAssert.IsEmpty(log, "nothing before time 1");

            s.Submit(Command.Wait()); // 0 → 1
            CollectionAssert.AreEqual(new[] { "apply:slowed#2@1", "apply:burn#1@1", "apply:icebound#1@1", "ph@1" }, log,
                "every hook of t in insertion order, then the time phases of t");

            log.Clear();
            s.Submit(Command.Wait()); // 1 → 2
            CollectionAssert.AreEqual(new[] { "apply:dazed#1@1.5", "ph@1.5", "ph@2" }, log,
                "the 1.5 hook is an event time of its own (§4.2 tEvt includes ApplyAt) and the whole turn 2 still runs");
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
            Assert.AreEqual(GameTime.FromTurns(2), s.World.TimeEventsDoneAt);
        }

        [Test]
        public void AD19_AFractionalStartTimeHasNoEventsAndTheNextEventIsTheNextWholeTurn()
        {
            var log = new List<string>();
            var b = QaFixtures.SessionOnly(r => r.TimePhases.Add(new QaPhase("ph", 100, log)));
            b.Room(3, 3).Time(2.5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            CollectionAssert.IsEmpty(log);
            Assert.AreEqual(GameTime.FromDouble(2.5), s.World.TimeEventsDoneAt);
            Assert.AreEqual(GameTime.FromDouble(2.5), s.World.Hero.NextTime, "Put default = the start time");

            s.Submit(Command.Wait()); // 2.5 → 3.5
            CollectionAssert.AreEqual(new[] { "ph@3" }, log);
            Assert.AreEqual(GameTime.FromDouble(3.5), s.World.Now);
        }

        [Test]
        public void R002_ForcedHeroWaitsInterleaveWithTimeEventsAndOtherActors()
        {
            var log = new List<string>();
            QaStatusRules status = null;
            var b = QaFixtures.SessionOnly(r =>
            {
                status = new QaStatusRules(log);
                r.Status = status;
                r.TimePhases.Add(new QaPhase("ph", 100, log));
                r.Brains["wild"] = new QaBrain("wild", log);
            });
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 5, 5).Next(0.5); // #2
            status.ForcedWaits[1] = 2;
            GameSession s = b.Build();

            // Start: forced wait at 0, wild 0.5, events 1, forced wait at 1, wild 1.5, events 2, hero's command at 2.
            CollectionAssert.AreEqual(new[] { "forced#1@0", "wild#2@0.5", "ph@1", "forced#1@1", "wild#2@1.5", "ph@2" }, log);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
        }
    }
}
