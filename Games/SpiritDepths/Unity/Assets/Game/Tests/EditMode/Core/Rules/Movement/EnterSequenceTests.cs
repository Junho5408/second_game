using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Rules.Movement
{
    /// <summary>IC-09b entering order and the AD-26 listener-loop rule, with fake listeners (P09 owns the real ones).</summary>
    public class EnterSequenceTests
    {
        [Test]
        public void IC09b_EnteringOrder_DoorGrassWaterVisionThenListeners()
        {
            var seen = new List<string>();
            var status = new FakeStatusRules();
            // The listener runs last: it sees every earlier effect already applied and emitted.
            var probe = new RecordingListener("probe", 100, seen, (w, c, to) =>
            {
                var kinds = new List<string>();
                foreach (GameEvent e in w.PendingEvents) kinds.Add(e.Kind.ToString());
                seen.Add(string.Join(",", kinds));
                seen.Add("remembered=" + w.IsRemembered(new Pos(5, 1)));
            });
            var b = MovementFixtures.SessionOnly(r =>
            {
                r.Status = status;
                r.MovementListeners.Add(probe);
            });
            b.Room(5, 1).Water((2, 1));
            b.Hero("sparknut", 1, 1, 1).Status("burn", 3);
            GameSession s = b.Build();

            StepResult r1 = s.Submit(Command.Move(Dir.E));

            Assert.IsTrue(r1.Accepted);
            CollectionAssert.AreEqual(new[] { "#1:burn:Water" }, status.Removed, "shallow water removes burn");
            Assert.AreEqual("probe:#1@(2,1)(Step)", seen[0]);
            Assert.AreEqual("CreatureMoved,StatusRemoved,VisionChanged", seen[1], "position → water (burn) → vision, all before listeners");
            Assert.AreEqual("remembered=True", seen[2]);
        }

        [Test]
        public void IC09b_DoorOpensThenGrassTurnsShort()
        {
            var b = MovementFixtures.SessionOnly();
            b.Room(4, 1).Door((2, 1)).Grass((3, 1));
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult into = s.Submit(Command.Move(Dir.E));
            StepResult onto = s.Submit(Command.Move(Dir.E));

            var k1 = Kinds(into.Events);
            Assert.AreEqual(new[] { EventKind.CreatureMoved, EventKind.DoorChanged, EventKind.VisionChanged }, k1.ToArray());
            var k2 = Kinds(onto.Events);
            Assert.AreEqual(new[] { EventKind.CreatureMoved, EventKind.DoorChanged, EventKind.TileChanged, EventKind.VisionChanged }, k2.ToArray());
            Assert.IsFalse(MovementFixtures.Events<DoorChangedEvent>(onto.Events)[0].Open, "the left door closes");
        }

        [Test]
        public void AD26_ListenersRunInOrderOnEveryStep()
        {
            var log = new List<string>();
            var b = MovementFixtures.SessionOnly(r =>
            {
                r.MovementListeners.Add(new RecordingListener("shrine", RuleOrder.Shrine, log));
                r.MovementListeners.Add(new RecordingListener("trap", RuleOrder.Trap, log));
                r.MovementListeners.Add(new RecordingListener("discovery", RuleOrder.ManualDiscovery, log));
            });
            b.Room(3, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            s.Submit(Command.Move(Dir.E));

            CollectionAssert.AreEqual(new[] { "trap:#1@(2,1)(Step)", "shrine:#1@(2,1)(Step)", "discovery:#1@(2,1)(Step)" }, log);
        }

        [Test]
        public void AD26_TeleportInsideAListenerRunsTheArrivalCellOnceAndStopsTheOuterLoop()
        {
            var log = new List<string>();
            var warpCell = new Pos(2, 1);
            var arrival = new Pos(5, 3);
            var b = MovementFixtures.SessionOnly(r =>
            {
                r.MovementListeners.Add(new RecordingListener("trap", RuleOrder.Trap, log, (w, c, to) =>
                {
                    if (to == warpCell) MovementRules.Teleport(w, c, arrival);
                }));
                r.MovementListeners.Add(new RecordingListener("shrine", RuleOrder.Shrine, log));
                r.MovementListeners.Add(new RecordingListener("discovery", RuleOrder.ManualDiscovery, log));
            });
            b.Room(5, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r1 = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(arrival, s.World.Hero.Pos);
            CollectionAssert.AreEqual(new[]
            {
                "trap:#1@(2,1)(Step)",
                "trap:#1@(5,3)(Teleport)",
                "shrine:#1@(5,3)(Teleport)",
                "discovery:#1@(5,3)(Teleport)",
            }, log, "shrine/discovery only at the arrival cell, once each");
            var moved = MovementFixtures.Events<CreatureMovedEvent>(r1.Events);
            Assert.AreEqual(MoveKind.Teleport, moved[1].How);
        }

        [Test]
        public void AD26_ListenerLoopStopsWhenTheCreatureFaints()
        {
            var log = new List<string>();
            var b = MovementFixtures.SessionOnly(r =>
            {
                r.MovementListeners.Add(new RecordingListener("trap", RuleOrder.Trap, log, (w, c, to) => c.Hp = 0));
                r.MovementListeners.Add(new RecordingListener("shrine", RuleOrder.Shrine, log));
            });
            b.Room(3, 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Ally, 3, 1).Next(50);
            GameSession s = b.Build();
            Creature ally = s.World.Get(2);

            MovementRules.Step(s.World, ally, Dir.W);

            CollectionAssert.AreEqual(new[] { "trap:#2@(2,1)(Step)" }, log);
        }

        [Test]
        public void AD26_ListenerLoopStopsWhenTheRunEnds()
        {
            var log = new List<string>();
            var b = MovementFixtures.SessionOnly(r =>
            {
                r.MovementListeners.Add(new RecordingListener("trap", RuleOrder.Trap, log, (w, c, to) => w.Run.Result = RunResult.Defeat));
                r.MovementListeners.Add(new RecordingListener("shrine", RuleOrder.Shrine, log));
            });
            b.Room(3, 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r1 = s.Submit(Command.Move(Dir.E));

            CollectionAssert.AreEqual(new[] { "trap:#1@(2,1)(Step)" }, log);
            Assert.AreEqual(SessionState.RunEnded, r1.State);
        }

        [Test]
        public void IC09b_SwapRunsTheEnteringSequenceForBothCreatures()
        {
            var log = new List<string>();
            var b = MovementFixtures.SessionOnly(r => r.MovementListeners.Add(new RecordingListener("l", 100, log)));
            b.Room(3, 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Ally, 2, 1).Next(50);
            GameSession s = b.Build();

            s.Submit(Command.Move(Dir.E));

            CollectionAssert.AreEqual(new[] { "l:#1@(2,1)(Swap)", "l:#2@(1,1)(Swap)" }, log);
        }

        [Test]
        public void IC09b_StepChecksTerrainOccupancyAndIcebound()
        {
            var b = MovementFixtures.SessionOnly();
            b.Room(5, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 3, 1).Next(50);
            PutSpec frozen = b.Put("frostcap", 1, Side.Wild, 5, 1).Next(50).Status("icebound", 3);
            GameSession s = b.Build();
            World w = s.World;
            Creature ca = w.Get(a.Id);
            Creature cf = w.Get(frozen.Id);

            Assert.IsTrue(MovementRules.Step(w, ca, Dir.W), "free floor");
            Assert.AreEqual(new Pos(2, 1), ca.Pos);
            Assert.IsFalse(MovementRules.Step(w, ca, Dir.W), "the hero stands there");
            Assert.IsFalse(MovementRules.Step(w, cf, Dir.E), "wall");
            Assert.IsFalse(MovementRules.Step(w, cf, Dir.W), "icebound cannot move");
            Assert.AreEqual(new Pos(5, 1), cf.Pos);
        }

        private static List<EventKind> Kinds(IReadOnlyList<GameEvent> events)
        {
            var k = new List<EventKind>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind != EventKind.LogLine) k.Add(events[i].Kind);
            }
            return k;
        }
    }
}
