using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA pass SPIRITDEPTHS-006: Descend + R-019 arrival placement through the session (several allies in recruit order,
    /// coordinates left over from the old floor, hidden traps and floor-built wilds on the new floor), last floor.
    /// </summary>
    public class QaDescendArrivalTests
    {
        [Test]
        public void R019_TwoAlliesArriveInRecruitOrderIgnoringTheirOldFloorCoordinates()
        {
            var b = QaFixtures.SessionOnly();
            b.Room(5, 5).Stairs(3, 3).Time(4);
            b.Hero("sparknut", 1, 3, 3);                                   // #1
            PutSpec second = b.Put("clodpup", 1, Side.Wild, 2, 1).Next(4.5); // #2 — old coords = the new floor's best cell
            PutSpec first = b.Put("frostcap", 1, Side.Wild, 1, 2).Next(5);   // #3
            PutSpec wild = b.Put("diverbug", 1, Side.Wild, 5, 5).Next(50);   // #4 stays behind
            GameSession s = b.BuildWithoutStart();
            World w = s.World;
            // Recruit order #3 then #2 (no public recruit API before P08: internal SetSide, as in TurnEngineTests).
            w.SetSide(w.Get(first.Id), Side.Ally);
            w.SetSide(w.Get(second.Id), Side.Ally);
            w.Party.FocusId = wild.Id;
            s.Start();

            StepResult r = s.Submit(Command.Descend());

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(2, w.Floor.Number);
            Assert.AreEqual(new Pos(1, 1), w.Hero.Pos, "the entrance");
            Assert.AreEqual(new Pos(2, 1), w.Get(first.Id).Pos, "first recruited: walk 1, d² 1, y 1");
            Assert.AreEqual(new Pos(1, 2), w.Get(second.Id).Pos, "second: walk 1, d² 1, y 2");
            Assert.AreEqual(GameTime.FromTurns(4), w.Now);
            Assert.AreEqual(GameTime.FromTurns(4), w.Hero.NextTime);
            Assert.AreEqual(GameTime.FromDouble(4.5), w.Get(second.Id).NextTime, "R-002: Descend keeps the allies' times");
            Assert.AreEqual(GameTime.FromTurns(5), w.Get(first.Id).NextTime);
            Assert.IsNull(w.Get(wild.Id));
            Assert.IsNull(w.Party.FocusId);
            CollectionAssert.AreEqual(new[] { 3, 2 }, w.Party.AllyIds, "the recruit order survives the floor change");

            var places = new List<int>();
            foreach (CreatureMovedEvent m in QaFixtures.Events<CreatureMovedEvent>(r.Events))
            {
                if (m.How == MoveKind.Place) places.Add(m.Id);
            }
            CollectionAssert.AreEqual(new[] { 1, 3, 2 }, places, "hero, then allies in recruit order");
            Assert.AreEqual(0, QaFixtures.Events<CreatureRemovedEvent>(r.Events).Count, "the old floor's wilds leave silently");
            var focus = QaFixtures.Events<FocusChangedEvent>(r.Events);
            Assert.AreEqual(1, focus.Count);
            Assert.IsNull(focus[0].TargetId);
            List<EventKind> kinds = QaFixtures.RuleKinds(r.Events);
            Assert.AreEqual(EventKind.FloorEntered, kinds[kinds.Count - 1]);
            Assert.AreEqual(EventKind.VisionChanged, kinds[kinds.Count - 2]);
            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
        }

        [Test]
        public void R019_ArrivalSkipsAHiddenTrapAndAFloorBuiltWild()
        {
            var b = QaFixtures.SessionOnly(r => r.Floors = new QaTrapAndWildFloorBuilder());
            b.Room(5, 5).Stairs(3, 3);
            b.Hero("sparknut", 1, 3, 3);
            PutSpec a = b.Put("clodpup", 1, Side.Ally, 4, 4).Next(10);  // #2, recruited first
            PutSpec c = b.Put("frostcap", 1, Side.Ally, 2, 2).Next(10); // #3 — old coords (2,2) = #2's new cell
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Descend());

            World w = s.World;
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(new Pos(1, 1), w.Hero.Pos);
            Assert.AreEqual(new Pos(2, 2), w.Get(a.Id).Pos, "(2,1) hidden trap and (1,2) wild are not candidates → walk 1, d² 2");
            Assert.AreEqual(new Pos(3, 1), w.Get(c.Id).Pos, "walk 2: (3,1) and (1,3) tie on d² 4 → smaller y");
            Assert.IsNotNull(w.Floor.TrapAt(new Pos(2, 1)));
            Assert.IsTrue(w.Floor.TrapAt(new Pos(2, 1)).Hidden);
        }

        [Test]
        public void R019_TheLastFloorHasNoWayDown()
        {
            GameSession s = ScenarioBuilder.FromNewRun(TestContent.Db, 1, "sparknut", floor: 10, rules: QaFixtures.Rules()).Build();
            string fp = s.Fingerprint();

            StepResult r = s.Submit(Command.Descend());

            Assert.AreEqual(10, s.World.Floor.Number);
            Assert.AreEqual(RejectReason.NotOnStairs, r.Reject);
            Assert.IsNull(s.World.Floor.StairsDown);
            Assert.AreEqual(fp, s.Fingerprint());
        }

        [Test]
        public void R019_WalkingDownEveryFloorKeepsTimeAndRaisesTheMaxFloor()
        {
            GameSession s = GameSession.NewRun(TestContent.Db, 9, "puddlit", QaFixtures.Rules());
            World w = s.World;
            for (int floor = 2; floor <= 10; floor++)
            {
                // Fallback floor: entrance (1,1), stairs (9,9) — 8 diagonal moves.
                StepResult moved = s.Testing.Repeat(Command.Move(Dir.SE), 8);
                Assert.IsTrue(moved.Accepted, "floor " + (floor - 1));
                GameTime before = w.Now;
                StepResult r = s.Submit(Command.Descend());
                Assert.IsTrue(r.Accepted, "Descend to " + floor);
                Assert.AreEqual(floor, w.Floor.Number);
                Assert.AreEqual(floor, w.Run.MaxFloorReached);
                Assert.AreEqual(before, w.Now, "Descend is time 0");
                Assert.AreEqual(new Pos(1, 1), w.Hero.Pos);
            }
            Assert.AreEqual(GameTime.FromTurns(72), w.Now, "9 floors × 8 moves");
            Assert.AreEqual(RejectReason.NotOnStairs, s.Submit(Command.Descend()).Reject);
        }
    }
}
