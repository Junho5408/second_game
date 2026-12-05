using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Rules.Movement
{
    /// <summary>M1 acceptance criteria of F-002/F-003 that P04 owns (R-003, R-004) — full default rules.
    /// Wilds/allies that must stay put get a late Next so that AI installed later cannot move them.</summary>
    public class MovementRulesTests
    {
        [Test]
        public void F003_AC01_EightDirectionsFromTheCentreAndCornerNorthWestBlocked()
        {
            var expected = new[]
            {
                (Dir.N, 2, 1), (Dir.NE, 3, 1), (Dir.E, 3, 2), (Dir.SE, 3, 3),
                (Dir.S, 2, 3), (Dir.SW, 1, 3), (Dir.W, 1, 2), (Dir.NW, 1, 1),
            };
            foreach ((Dir d, int x, int y) in expected)
            {
                var b = MovementFixtures.Default();
                b.Room(3, 3);
                b.Hero("sparknut", 1, 2, 2);
                GameSession s = b.Build();

                StepResult r = s.Submit(Command.Move(d));

                Assert.IsTrue(r.Accepted, d.ToString());
                Assert.AreEqual(new Pos(x, y), s.World.Hero.Pos, d.ToString());
                Assert.AreEqual(GameTime.FromTurns(1), s.World.Hero.NextTime, d + ": 1.0 each");
                Assert.AreEqual(GameTime.FromTurns(1), s.World.Now, d.ToString());
            }

            var corner = MovementFixtures.Default();
            corner.Room(3, 3);
            corner.Hero("sparknut", 1, 1, 1);
            GameSession c = corner.Build();
            string before = c.Fingerprint();

            StepResult blocked = c.Submit(Command.Move(Dir.NW));

            Assert.IsFalse(blocked.Accepted);
            Assert.AreEqual(RejectReason.Blocked, blocked.Reject);
            Assert.AreEqual(before, c.Fingerprint());
        }

        [Test]
        public void F003_AC02_DiagonalBetweenTwoWallsIsAllowed()
        {
            var b = MovementFixtures.Default();
            b.Room(3, 3).Wall((2, 1), (1, 2));
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.SE));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos);
        }

        [Test]
        public void F003_AC03_MovingIntoAnAllySwapsAndOnlyTheHeroPays()
        {
            var b = MovementFixtures.Default();
            b.Room(5, 3);
            b.Hero("sparknut", 1, 2, 2);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 3, 2).Next(5);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos);
            Assert.AreEqual(new Pos(2, 2), s.World.Get(ally.Id).Pos);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Hero.NextTime, "hero time +1");
            Assert.AreEqual(GameTime.FromTurns(5), s.World.Get(ally.Id).NextTime, "ally next time unchanged");
            var moved = MovementFixtures.Events<CreatureMovedEvent>(r.Events);
            Assert.AreEqual(2, moved.Count);
            Assert.AreEqual(MoveKind.Swap, moved[0].How);
            Assert.AreEqual(MoveKind.Swap, moved[1].How);
        }

        [Test]
        public void F003_AC05_CircularVisionRadius()
        {
            var b = MovementFixtures.Default();
            b.Room(21, 21);
            b.Hero("sparknut", 1, 11, 11);
            GameSession s = b.Build();
            World w = s.World;

            Assert.IsTrue(w.IsPartyVisible(new Pos(19, 11)), "(19,11) d²=64");
            Assert.IsTrue(w.IsPartyVisible(new Pos(17, 17)), "(17,17) d²=72");
            Assert.IsTrue(w.IsPartyVisible(new Pos(18, 15)), "(18,15) d²=65");
            Assert.IsFalse(w.IsPartyVisible(new Pos(20, 11)), "(20,11) d²=81");
            Assert.IsFalse(w.IsPartyVisible(new Pos(18, 16)), "(18,16) d²=74");
        }

        [Test]
        public void F003_AC06_ClosedDoorHidesTheWildUntilTheHeroStandsInIt()
        {
            // Room(7,3) split by a wall column x=4 with a door at (4,2). Hero (3,2), wild (6,2).
            var b = MovementFixtures.Default();
            b.Room(7, 3).Wall((4, 1), (4, 3)).Door((4, 2));
            b.Hero("sparknut", 1, 3, 2);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 6, 2).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            Pos wildPos = w.Get(wild.Id).Pos;
            Assert.IsFalse(w.IsPartyVisible(wildPos), "closed door blocks sight");

            StepResult into = s.Submit(Command.Move(Dir.E));
            Assert.IsTrue(into.Accepted);
            Assert.AreEqual(new Pos(4, 2), w.Hero.Pos);
            Assert.IsTrue(w.IsPartyVisible(wildPos), "standing in the door opens it");
            var opened = MovementFixtures.Events<DoorChangedEvent>(into.Events);
            Assert.AreEqual(1, opened.Count);
            Assert.IsTrue(opened[0].Open);

            StepResult back = s.Submit(Command.Move(Dir.W));
            Assert.IsTrue(back.Accepted);
            var closed = MovementFixtures.Events<DoorChangedEvent>(back.Events);
            Assert.AreEqual(1, closed.Count);
            Assert.AreEqual(new Pos(4, 2), closed[0].Cell);
            Assert.IsFalse(closed[0].Open, "the empty door closes");
            Assert.IsFalse(w.IsPartyVisible(wildPos), "closed again → hidden");
        }

        [Test]
        public void F003_AC07_TallGrassBlocksSightUntilTrampled()
        {
            var b = MovementFixtures.Default();
            b.Room(7, 1).Grass((3, 1));
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            World w = s.World;
            Assert.IsTrue(w.IsPartyVisible(new Pos(3, 1)), "the grass cell itself is visible");
            Assert.IsFalse(w.IsPartyVisible(new Pos(5, 1)), "the cell behind the grass is hidden");

            s.Submit(Command.Move(Dir.E));
            StepResult r = s.Submit(Command.Move(Dir.E));

            Assert.AreEqual(new Pos(3, 1), w.Hero.Pos);
            Assert.AreEqual(Tile.ShortGrass, w.Floor.Grid[new Pos(3, 1)]);
            var changed = MovementFixtures.Events<TileChangedEvent>(r.Events);
            Assert.AreEqual(1, changed.Count);
            Assert.AreEqual(Tile.ShortGrass, changed[0].NewTile);
            Assert.IsTrue(w.IsPartyVisible(new Pos(5, 1)));
        }

        [Test]
        public void F003_AC09_WildSeenOnlyByTheAllyIsInPartyVision()
        {
            // Wall column x=3 (y=1..4) hides (5,1) from the hero at (1,1); the ally at (4,5) sees it.
            var b = MovementFixtures.Default();
            b.Room(5, 5).Wall((3, 1), (3, 2), (3, 3), (3, 4));
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 4, 5).Next(100);
            PutSpec wild = b.Put("frostcap", 1, Side.Wild, 5, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            Creature hero = w.Hero;
            Creature a = w.Get(ally.Id);
            Creature x = w.Get(wild.Id);

            Assert.IsFalse(w.SeesFromMember(hero, x.Pos), "the hero cannot see around the corner");
            Assert.IsTrue(w.SeesFromMember(a, x.Pos), "the ally sees it");
            Assert.IsTrue(w.IsPartyVisible(x.Pos), "party vision = union");
        }

        [Test]
        public void F003_AC10_SeenCellsStayRemembered()
        {
            var b = MovementFixtures.Default();
            b.Room(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            World w = s.World;
            var far = new Pos(15, 2);
            Assert.IsFalse(w.IsRemembered(far), "not remembered at the start");

            s.Testing.Repeat(Command.Move(Dir.E), 7);
            Assert.AreEqual(new Pos(8, 2), w.Hero.Pos);
            Assert.IsTrue(w.IsRemembered(far), "seen from (8,2)");

            s.Testing.Repeat(Command.Move(Dir.W), 7);
            Assert.AreEqual(new Pos(1, 2), w.Hero.Pos);
            Assert.IsFalse(w.IsPartyVisible(far));
            Assert.IsTrue(w.IsRemembered(far), "still remembered out of sight");
        }

        [Test]
        public void F002_AC06_MoveIntoAWallIsRejectedWithoutChange()
        {
            var b = MovementFixtures.Default();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 2, 1);
            GameSession s = b.Build();
            string before = s.Fingerprint();
            Pos pos = s.World.Hero.Pos;
            GameTime now = s.World.Now;

            StepResult r = s.Submit(Command.Move(Dir.N));

            Assert.AreEqual(RejectReason.Blocked, r.Reject);
            Assert.AreEqual(pos, s.World.Hero.Pos);
            Assert.AreEqual(now, s.World.Now);
            Assert.AreEqual(GameTime.Zero, s.World.Hero.NextTime);
            Assert.AreEqual(before, s.Fingerprint());
        }
    }
}
