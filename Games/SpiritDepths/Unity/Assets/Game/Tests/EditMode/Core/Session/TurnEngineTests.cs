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
    /// <summary>ARCHITECTURE §4.2 turn engine (R-002) with fake phases, brains and status rules.</summary>
    public class TurnEngineTests
    {
        [Test]
        public void R002_SameTime_TimeEventsThenHeroThenAlliesThenWildsByCreationOrder()
        {
            var log = new List<string>();
            var b = SessionFixtures.SessionOnly(r =>
            {
                r.TimePhases.Add(new RecordingPhase("phase", RuleOrder.StatusTicks, log));
                r.Brains["ally"] = new RecordingBrain("ally", log);
                r.Brains["wild"] = new RecordingBrain("wild", log);
            });
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 5, 5).Next(1);   // #2
            b.Put("frostcap", 1, Side.Ally, 3, 3).Next(1);  // #3
            b.Put("diverbug", 1, Side.Wild, 5, 1).Next(1);  // #4
            GameSession s = b.Build();

            s.Submit(Command.Wait()); // hero 0 → 1
            CollectionAssert.AreEqual(new[] { "phase@1" }, log, "time events of 1 run, then the hero acts first at 1");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);

            s.Submit(Command.Wait()); // hero 1 → 2; the others act at 1 after the hero
            CollectionAssert.AreEqual(new[] { "phase@1", "ally#3@1", "wild#2@1", "wild#4@1", "phase@2" }, log);
        }

        [Test]
        public void R002_SameTime_AlliesActInRecruitOrderNotIdOrder()
        {
            // Review F4: recruit order differs from Id order (#3 recruited before #2).
            var log = new List<string>();
            var b = SessionFixtures.SessionOnly(r => r.Brains["ally"] = new RecordingBrain("ally", log));
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec first = b.Put("clodpup", 1, Side.Wild, 5, 5).Next(1);  // #2
            PutSpec second = b.Put("frostcap", 1, Side.Wild, 5, 4).Next(1); // #3
            GameSession s = b.BuildWithoutStart();
            World w = s.World;
            // Recruiting has no public construction API before P08: internal World.SetSide (AD-21, WorldTests pattern).
            w.SetSide(w.Get(second.Id), Side.Ally);
            w.SetSide(w.Get(first.Id), Side.Ally);
            CollectionAssert.AreEqual(new[] { 3, 2 }, w.Party.AllyIds);
            s.Start();

            s.Submit(Command.Wait());
            s.Submit(Command.Wait());

            CollectionAssert.AreEqual(new[] { "ally#3@1", "ally#2@1" }, log);
        }

        [Test]
        public void R002_ACreatureAddedAtTActsFirstAtTPlusOne()
        {
            var log = new List<string>();
            var b = SessionFixtures.SessionOnly(r => r.Brains["wild"] = new RecordingBrain("wild", log));
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.Submit(Command.Wait());
            s.Submit(Command.Wait()); // now 2

            PutSpec spawned = s.Testing.Spawn("clodpup", 1, Side.Wild, 5, 5);
            Assert.AreEqual(GameTime.FromTurns(3), s.World.Get(spawned.Id).NextTime);

            s.Submit(Command.Wait()); // hero 2 → 3: the new wild does not act at 2
            CollectionAssert.IsEmpty(log);
            s.Submit(Command.Wait()); // at 3: hero first, then the wild
            CollectionAssert.AreEqual(new[] { "wild#2@3" }, log);
        }

        [Test]
        public void F002_AC05_Part_DescendKeepsTimesAndNewFloorWildsWaitOneTurn()
        {
            // _Part: P07 owns the full AC with the real generator ("새 층의 모든 생성 야생 38.5"); here a fake builder adds the
            // wild at now + 1.0 and the engine must keep every time (Descend = time 0, R-002).
            var log = new List<string>();
            var b = SessionFixtures.SessionOnly(r =>
            {
                r.Floors = new OneWildFloorBuilder();
                r.Brains["wild"] = new RecordingBrain("wild", log);
                r.Brains["ally"] = new RecordingBrain("ally", log);
            });
            b.Room(5, 5).Stairs(3, 3).Time(37.5);
            b.Hero("sparknut", 1, 3, 3);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 4, 3).Next(38);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Descend());

            World w = s.World;
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(2, w.Floor.Number);
            Assert.AreEqual(GameTime.FromDouble(37.5), w.Now, "arrival time 37.5");
            Assert.AreEqual(GameTime.FromDouble(37.5), w.Hero.NextTime);
            Assert.AreEqual(GameTime.FromTurns(38), w.Get(ally.Id).NextTime);
            Creature wild = w.Creatures[w.Creatures.Count - 1];
            Assert.AreEqual(Side.Wild, wild.Side);
            Assert.AreEqual(GameTime.FromDouble(38.5), wild.NextTime);
            CollectionAssert.IsEmpty(log, "nobody acted before the hero's turn");
            List<EventKind> kinds = SessionFixtures.RuleKinds(r.Events);
            Assert.AreEqual(EventKind.FloorEntered, kinds[kinds.Count - 1], "FloorEntered is the last rule event");
        }

        [Test]
        public void AD19_TheStartTimesEventsCountAsDone()
        {
            var log = new List<string>();
            var b = SessionFixtures.SessionOnly(r => r.TimePhases.Add(new RecordingPhase("phase", 100, log)));
            b.Room(3, 3).Time(5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            CollectionAssert.IsEmpty(log, "no time events at the start time 5");
            Assert.AreEqual(GameTime.FromTurns(5), s.World.TimeEventsDoneAt);
            s.Submit(Command.Wait());
            CollectionAssert.AreEqual(new[] { "phase@6" }, log);
        }

        [Test]
        public void AD19_NewRunHasNoTimeEventsAtZero()
        {
            var log = new List<string>();
            RuleSet rules = SessionFixtures.Rules(r => r.TimePhases.Add(new RecordingPhase("phase", 100, log)));
            GameSession s = GameSession.NewRun(SessionFixtures.Db, 1, "sparknut", rules);

            CollectionAssert.IsEmpty(log);
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        [Test]
        public void C06_ApplyAtRunsBeforeTheTimePhasesOfItsTime()
        {
            var log = new List<string>();
            var status = new ScriptedStatusRules(log);
            var b = SessionFixtures.SessionOnly(r =>
            {
                r.Status = status;
                r.TimePhases.Add(new RecordingPhase("phase", RuleOrder.StatusTicks, log));
            });
            b.Room(3, 3);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            b.ApplyAt(0, hero, "dazed", 1);   // at the start time: applied at once
            b.ApplyAt(2, hero, "burn", 3);
            b.ApplyAt(2.5, hero, "slowed", 2); // a non-integer hook time is an event time of its own
            GameSession s = b.Build();

            s.Testing.WaitUntil(3);

            CollectionAssert.AreEqual(new[]
            {
                "apply:dazed#1@0",
                "phase@1",
                "apply:burn#1@2", "phase@2",
                "apply:slowed#1@2.5", "phase@2.5",
                "phase@3",
            }, log);
        }

        [Test]
        public void R002_NonIntegerPhaseTimesAreEventTimes()
        {
            var log = new List<string>();
            var b = SessionFixtures.SessionOnly(r => r.TimePhases.Add(new RecordingPhase("tick", 100, log, null, 1.25, 2.5)));
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            s.Testing.WaitUntil(3);

            CollectionAssert.AreEqual(new[] { "tick@1", "tick@1.25", "tick@2", "tick@2.5", "tick@3" }, log);
        }

        [Test]
        public void R002_WhenTheHeroFallsDuringTimeEventsTheRestIsSkipped()
        {
            var log = new List<string>();
            var b = SessionFixtures.SessionOnly(r =>
            {
                r.TimePhases.Add(new RecordingPhase("burn", RuleOrder.StatusTicks, log, (w, t) =>
                {
                    w.Run.Result = RunResult.Defeat;
                    w.Emit(new RunEndedEvent(t, RunResult.Defeat, "그을음"));
                }));
                r.TimePhases.Add(new RecordingPhase("regen", RuleOrder.Regen, log));
                r.Brains["wild"] = new RecordingBrain("wild", log);
            });
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 3, 3).Next(1);
            GameSession s = b.Build();

            StepResult r1 = s.Submit(Command.Wait());

            CollectionAssert.AreEqual(new[] { "burn@1" }, log, "regen and the wild's action are not processed");
            Assert.AreEqual(SessionState.RunEnded, r1.State);
            Assert.AreEqual(RejectReason.RunEnded, s.Submit(Command.Wait()).Reject);
        }

        [Test]
        public void R002_ForcedWaitsOfTheHeroRunWithoutCommands()
        {
            var log = new List<string>();
            var status = new ScriptedStatusRules(log);
            var b = SessionFixtures.SessionOnly(r => r.Status = status);
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.BuildWithoutStart();
            status.ForcedWaits[1] = 2;

            StepResult r = s.Start();

            CollectionAssert.AreEqual(new[] { "forced#1@0", "forced#1@1" }, log);
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now, "the command is asked at 2.0");
            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
        }

        [Test]
        public void R017_WithoutABrainANonHeroWaits()
        {
            var b = SessionFixtures.SessionOnly();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 3, 3);
            GameSession s = b.Build();

            s.Submit(Command.Wait());
            s.Submit(Command.Wait());

            Assert.AreEqual(new Pos(3, 3), s.World.Get(wild.Id).Pos);
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Get(wild.Id).NextTime);
        }

        [Test]
        public void IC08_ABrainThatSpendsNoTimeIsABug()
        {
            var b = SessionFixtures.SessionOnly(r => r.Brains["wild"] = new IdleBrain());
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 3, 3);
            GameSession s = b.Build();

            Assert.Throws<InvalidOperationException>(() => s.Submit(Command.Wait()));
        }

        [Test]
        public void IC09c_StartTwiceAndSubmitBeforeStartThrow()
        {
            var b = SessionFixtures.SessionOnly();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.BuildWithoutStart();

            Assert.Throws<InvalidOperationException>(() => s.Submit(Command.Wait()));
            Assert.IsNull(s.LastResult);
            s.Start();
            Assert.Throws<InvalidOperationException>(() => s.Start());
            Assert.Throws<InvalidOperationException>(() => s.Continue(), "Continue without Travel/Rest");
        }
    }
}
