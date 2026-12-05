using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Session
{
    /// <summary>Travel / Rest automation (R-019, R-010, F-023, ARCHITECTURE §4.5).</summary>
    public class AutomationTests
    {
        // ---- M1 acceptance criteria (full default rules; wilds/allies get a late Next so later AI cannot move them) ----

        [Test]
        public void F023_AC01_TravelAlongTheCorridorRow()
        {
            var b = new ScenarioBuilder(TestContent.Db);
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            StepResult first = s.Submit(Command.Travel(new Pos(15, 2)));
            StepResult rest = s.RunAuto();

            var steps = new List<CreatureMovedEvent>();
            steps.AddRange(SessionFixtures.Events<CreatureMovedEvent>(first.Events));
            steps.AddRange(SessionFixtures.Events<CreatureMovedEvent>(rest.Events));
            Assert.AreEqual(14, steps.Count, "14 steps");
            foreach (CreatureMovedEvent m in steps) Assert.AreEqual(2, m.To.Y, "every step stays on y = 2");
            Assert.AreEqual(new Pos(15, 2), s.World.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(14), s.World.Now);
            Assert.AreEqual(AutoStopReason.Arrived, rest.AutoStop);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        [Test]
        public void F023_AC02_StopsWhenANewWildComesIntoSight()
        {
            var b = new ScenarioBuilder(TestContent.Db);
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("frostcap", 1, Side.Wild, 14, 2).Ai(WildAiState.Sleeping);
            GameSession s = b.Build();

            s.Submit(Command.Travel(new Pos(15, 2)));
            StepResult r = s.RunAuto();

            Assert.AreEqual(AutoStopReason.NewWildSeen, r.AutoStop);
            Assert.AreEqual(new Pos(6, 2), s.World.Hero.Pos, "5 steps");
            Assert.AreEqual(GameTime.FromTurns(5), s.World.Now);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        [Test]
        public void F023_AC06_UnrememberedDestinationIsNoPath()
        {
            var b = new ScenarioBuilder(TestContent.Db);
            b.Room(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            string before = s.Fingerprint();

            StepResult r = s.Submit(Command.Travel(new Pos(15, 2)));

            Assert.AreEqual(RejectReason.NoPath, r.Reject);
            Assert.AreEqual(before, s.Fingerprint());
            Assert.AreEqual(GameTime.Zero, s.World.Now);
        }

        [Test]
        public void F023_AC07_AnAllyOnThePathIsSwappedAndTravelGoesOn()
        {
            var b = new ScenarioBuilder(TestContent.Db);
            b.RoomKnown(15, 3).Mode(PartyMode.Hold);
            b.Hero("sparknut", 1, 1, 2);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 3, 2).Next(100);
            GameSession s = b.Build();

            StepResult first = s.Submit(Command.Travel(new Pos(15, 2)));
            StepResult rest = s.RunAuto();

            var swaps = new List<CreatureMovedEvent>();
            foreach (CreatureMovedEvent m in SessionFixtures.Events<CreatureMovedEvent>(first.Events)) if (m.How == MoveKind.Swap) swaps.Add(m);
            foreach (CreatureMovedEvent m in SessionFixtures.Events<CreatureMovedEvent>(rest.Events)) if (m.How == MoveKind.Swap) swaps.Add(m);
            Assert.AreEqual(2, swaps.Count, "one swap = two CreatureMoved(Swap)");
            Assert.AreEqual(new Pos(2, 2), s.World.Get(ally.Id).Pos);
            Assert.AreEqual(new Pos(15, 2), s.World.Hero.Pos);
            Assert.AreEqual(AutoStopReason.Arrived, rest.AutoStop);
            Assert.AreEqual(GameTime.FromTurns(14), s.World.Now);
        }

        // ---- stop conditions with fake events (session-only rules) ----

        [TestCase("hurt", AutoStopReason.PartyHurt)]
        [TestCase("bad", AutoStopReason.PartyHurt)]
        [TestCase("dim", AutoStopReason.LightBand)]
        [TestCase("level", AutoStopReason.GrowthOrChoice)]
        [TestCase("evolve", AutoStopReason.GrowthOrChoice)]
        [TestCase("allyDown", AutoStopReason.GrowthOrChoice)]
        [TestCase("trap", AutoStopReason.TrapEvent)]
        [TestCase("trapHit", AutoStopReason.TrapEvent)]
        public void F023_StopConditionFromTheStepEvents(string what, AutoStopReason expected)
        {
            GameSession s = TravelWithEventAt2(what);

            StepResult r = s.RunAuto();

            Assert.AreEqual(expected, r.AutoStop);
            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos, "stopped after the step that ended at time 2");
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
        }

        [TestCase("good")]
        [TestCase("wildHurt")]
        [TestCase("lightNoCross")]
        public void F023_EventsThatDoNotStop(string what)
        {
            GameSession s = TravelWithEventAt2(what);

            StepResult r = s.RunAuto();

            Assert.AreEqual(AutoStopReason.Arrived, r.AutoStop);
        }

        [Test]
        public void F023_Cond7_NoNextStepStops()
        {
            // An icebound ally in a one-cell corridor cannot be swapped (Blocked) → no step.
            var b = SessionFixtures.SessionOnly();
            b.RoomKnown(5, 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Ally, 3, 1).Next(100).Status("icebound", 50);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Travel(new Pos(5, 1)));

            Assert.AreEqual(AutoStopReason.NoStep, r.AutoStop);
            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
        }

        [Test]
        public void F023_Cond7_ContinueChecksTheStepAgain()
        {
            var b = SessionFixtures.SessionOnly();
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.Submit(Command.Travel(new Pos(9, 1)));
            Assert.AreEqual(SessionState.AutoActive, s.State);
            // A wild appears in the corridor between steps (it is already visible, so only the path is blocked).
            s.Testing.Spawn("clodpup", 1, Side.Wild, 5, 1).Next(100);

            StepResult r = s.Continue();

            Assert.AreEqual(AutoStopReason.NoStep, r.AutoStop);
            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos, "no step was taken");
        }

        [Test]
        public void F023_Cond2_AWildBecomingAdjacentStops()
        {
            var b = SessionFixtures.SessionOnly();
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("frostcap", 1, Side.Wild, 5, 1).Next(100); // visible from the start: no condition 1
            GameSession s = b.Build();

            s.Submit(Command.Travel(new Pos(9, 2)));
            StepResult r = s.RunAuto();

            Assert.AreEqual(AutoStopReason.WildAdjacent, r.AutoStop);
            Assert.AreEqual(new Pos(4, 2), s.World.Hero.Pos);
        }

        [Test]
        public void R019_ArrivingOnAnItemPicksItUp()
        {
            var pick = new FakePickUpHandler();
            var b = SessionFixtures.SessionOnly(r => r.CommandHandlers[CommandKind.PickUp] = pick);
            b.RoomKnown(5, 1).Item(4, 1, "glow_fruit");
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            s.Submit(Command.Travel(new Pos(4, 1)));
            StepResult r = s.RunAuto();

            Assert.AreEqual(1, pick.Calls);
            Assert.AreEqual(1, s.World.Bag.Count("glow_fruit"));
            Assert.AreEqual(GameTime.FromTurns(4), s.World.Now, "3 steps + PickUp 1.0");
            Assert.AreEqual(AutoStopReason.Arrived, r.AutoStop);
        }

        // ---- Rest (R-010) ----

        [Test]
        public void R010_RestWithFullHpEndsAfterOneWait()
        {
            var b = SessionFixtures.SessionOnly();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Rest());

            Assert.AreEqual(AutoStopReason.RestFull, r.AutoStop);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
        }

        [Test]
        public void R010_RestStopsAtTheTurnLimit()
        {
            var b = SessionFixtures.SessionOnly(); // nothing heals without P09
            b.Room(5, 5).Time(10);
            b.Hero("sparknut", 1, 1, 1).Hp(5);
            GameSession s = b.Build();

            StepResult first = s.Submit(Command.Rest());
            Assert.AreEqual(SessionState.AutoActive, first.State);
            StepResult r = s.RunAuto();

            Assert.AreEqual(AutoStopReason.RestLimit, r.AutoStop);
            Assert.AreEqual(GameTime.FromTurns(210), s.World.Now, "T0 + 200");
        }

        [Test]
        public void R010_RestStopsWhenAWildComesIntoSight()
        {
            var b = SessionFixtures.SessionOnly(r => r.TimePhases.Add(new RecordingPhase("spawn", 400, null, (w, t) =>
            {
                if (t == GameTime.FromTurns(3)) w.AddCreature(new CreatureInit("clodpup", 1, Side.Wild, new Pos(5, 5), t + GameTime.FromTurns(100)));
            })));
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(5);
            GameSession s = b.Build();

            s.Submit(Command.Rest());
            StepResult r = s.RunAuto();

            Assert.AreEqual(AutoStopReason.NewWildSeen, r.AutoStop);
            Assert.AreEqual(GameTime.FromTurns(3), s.World.Now);
        }

        // ---- StopAuto / Submit during automation ----

        [Test]
        public void ARCH45_StopAutoChangesNothingAndReportsInterrupted()
        {
            var b = SessionFixtures.SessionOnly();
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.Submit(Command.Travel(new Pos(9, 1)));
            string before = s.Fingerprint();

            s.StopAuto();

            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.AreEqual(before, s.Fingerprint());
            Assert.AreEqual(AutoStopReason.Interrupted, s.LastResult.AutoStop);
            Assert.AreEqual(EventKind.AutoStopped, s.LastResult.Events[0].Kind);
            Assert.Throws<InvalidOperationException>(() => s.Continue());
            s.StopAuto(); // no automation: nothing happens
        }

        [Test]
        public void ARCH45_SubmitDuringTravelStopsItFirst()
        {
            var b = SessionFixtures.SessionOnly();
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.Submit(Command.Travel(new Pos(9, 1)));

            StepResult r = s.Submit(Command.Wait());

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
            // Review L2: the interruption is part of the Submit result (host observers see it), not lost.
            Assert.AreEqual(EventKind.AutoStopped, r.Events[0].Kind);
            Assert.AreEqual(AutoStopReason.Interrupted, ((AutoStoppedEvent)r.Events[0]).Reason);
            Assert.AreEqual(AutoStopReason.Interrupted, r.AutoStop);
            Assert.AreSame(r, s.LastResult);
        }

        [Test]
        public void ARCH45_ARejectedSubmitDuringTravelStillReportsTheInterruption()
        {
            var b = SessionFixtures.SessionOnly();
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.Submit(Command.Travel(new Pos(9, 1)));
            int logLines = s.World.Log.Lines.Count;

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.IsFalse(r.Accepted);
            Assert.AreEqual(RejectReason.Blocked, r.Reject);
            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
            CollectionAssert.AreEqual(
                new[] { EventKind.AutoStopped, EventKind.CommandRejected, EventKind.LogLine, EventKind.LogLine },
                Kinds(r.Events));
            Assert.AreEqual(AutoStopReason.Interrupted, r.AutoStop);
            Assert.AreEqual(logLines, s.World.Log.Lines.Count, "interrupt and reject lines stay out of World.Log");
        }

        private static List<EventKind> Kinds(IReadOnlyList<GameEvent> events)
        {
            var k = new List<EventKind>();
            foreach (GameEvent e in events) k.Add(e.Kind);
            return k;
        }

        /// <summary>Room*(15,3) Travel (1,2) → (15,2) with a phase that emits one event at time 2.</summary>
        private static GameSession TravelWithEventAt2(string what)
        {
            var b = SessionFixtures.SessionOnly(r => r.TimePhases.Add(new RecordingPhase("emit", 100, null, (w, t) =>
            {
                if (t != GameTime.FromTurns(2)) return;
                GameEvent e = EventFor(w, what);
                if (e != null) w.Emit(e);
            })));
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Wild, 15, 3).Next(1000); // #2, never in sight on this trip ("wildHurt" targets it)
            GameSession s = b.Build();
            s.Submit(Command.Travel(new Pos(4, 2)));
            return s;
        }

        private static GameEvent EventFor(World w, string what)
        {
            GameTime t = w.Now;
            switch (what)
            {
                case "hurt": return new HpChangedEvent(t, 1, -1, 19, 20, HpCause.Burn);
                case "bad": return new StatusAppliedEvent(t, 1, "slowed", 3, false);
                case "good": return new StatusAppliedEvent(t, 1, "hasted", 3, false);
                case "dim": return new LightChangedEvent(t, 100, LightBand.Dim, true);
                case "lightNoCross": return new LightChangedEvent(t, 99, LightBand.Dim, false);
                case "level": return new LeveledUpEvent(t, 1, 2, 4);
                case "evolve": return new EvolvedEvent(t, 1, "sparknut", "hearthtail");
                case "allyDown": return new CreatureFaintedEvent(t, 77, "clodpup", Side.Ally, new Pos(1, 1), HpCause.Attack);
                case "trap": return new TrapRevealedEvent(t, new Pos(9, 9), "trap_spike", RevealReason.Manual);
                case "trapHit": return new TrapTriggeredEvent(t, new Pos(9, 9), "trap_spike", 1);
                case "wildHurt": return new HpChangedEvent(t, 2, -3, 10, 13, HpCause.Burn);
                default: throw new ArgumentException(what);
            }
        }
    }
}
