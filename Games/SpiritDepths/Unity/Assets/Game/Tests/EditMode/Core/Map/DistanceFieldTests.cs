using System;
using NUnit.Framework;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Map
{
    public class DistanceFieldTests
    {
        [Test]
        public void CommonRule_WalkDistanceDiagonalCostsOne()
        {
            TileGrid g = MapGrids.Room(9, 5);
            Assert.AreEqual(4, WalkDistance.Between(g, new Pos(1, 1), new Pos(5, 3)));
            Assert.AreEqual(4, WalkDistance.Between(g, new Pos(5, 3), new Pos(1, 1)));
            Assert.AreEqual(0, WalkDistance.Between(g, new Pos(2, 2), new Pos(2, 2)));
        }

        [Test]
        public void CommonRule_WalkDistanceGoesAroundWalls()
        {
            // A wall column with a gap at the bottom: (1,1) → (5,1) must detour through (3,3).
            TileGrid g = MapGrids.Parse(
                "#######",
                "#..#..#",
                "#..#..#",
                "#.....#",
                "#######");
            Assert.AreEqual(4, WalkDistance.Between(g, new Pos(1, 1), new Pos(5, 1)));
            Assert.AreEqual(2, WalkDistance.Between(g, new Pos(2, 1), new Pos(3, 3)));
        }

        [Test]
        public void CommonRule_WalkDistanceBlockedOnlyByWallAndHiddenSecretDoor()
        {
            // Corridor split by a hidden secret door → no path (∞).
            TileGrid secret = MapGrids.Parse(
                "#######",
                "#..S..#",
                "#######");
            Assert.AreEqual(DistanceField.Unreachable, WalkDistance.Between(secret, new Pos(1, 1), new Pos(5, 1)));

            // Closed door, tall grass, water, stairs, spring: all walkable for the measurement (creatures/traps are not even inputs).
            TileGrid open = MapGrids.Parse(
                "#########",
                "#.+\"~<>*#",
                "#########");
            Assert.AreEqual(6, WalkDistance.Between(open, new Pos(1, 1), new Pos(7, 1)));

            // Revealed secret door (becomes Door) opens the path.
            secret.SetTile(new Pos(3, 1), Tile.Door);
            Assert.AreEqual(4, WalkDistance.Between(secret, new Pos(1, 1), new Pos(5, 1)));
        }

        [Test]
        public void CommonRule_WalkDistanceOutsideGridIsUnreachable()
        {
            TileGrid g = MapGrids.Room(3, 3);
            Assert.AreEqual(DistanceField.Unreachable, WalkDistance.Between(g, new Pos(1, 1), new Pos(-1, 0)));
        }

        [Test]
        public void IC06_DistanceFieldBfsWithPassableFunction()
        {
            TileGrid g = MapGrids.Room(5, 5);
            var f = new DistanceField(g.Width, g.Height);
            // (3,2) and (3,3) blocked by the caller (e.g. creatures).
            f.Compute(new Pos(1, 3), p => Tiles.Passable(g[p]) && p != new Pos(3, 2) && p != new Pos(3, 3) && p != new Pos(3, 4));
            Assert.AreEqual(0, f[new Pos(1, 3)]);
            Assert.AreEqual(1, f[new Pos(2, 2)]);
            Assert.AreEqual(DistanceField.Unreachable, f[new Pos(3, 3)]);
            Assert.AreEqual(3, f[new Pos(4, 2)], "around the blocked column through (3,1)");
            Assert.AreEqual(4, f[new Pos(4, 3)]);
            Assert.AreEqual(DistanceField.Unreachable, f[new Pos(0, 0)], "border wall");
            Assert.AreEqual(DistanceField.Unreachable, f[new Pos(99, 0)], "outside the field");
        }

        [Test]
        public void IC06_GoalIsTheStartEvenIfNotPassable()
        {
            TileGrid g = MapGrids.Room(5, 1);
            var f = new DistanceField(g.Width, g.Height);
            var goal = new Pos(3, 1);
            f.Compute(goal, p => Tiles.Passable(g[p]) && p != goal);
            Assert.AreEqual(0, f[goal]);
            Assert.AreEqual(2, f[new Pos(1, 1)]);
        }

        [Test]
        public void IC06_StopWhenReachedFinishesTheNextLayer()
        {
            TileGrid g = MapGrids.Room(9, 1);
            var f = new DistanceField(g.Width, g.Height);
            f.Compute(new Pos(1, 1), p => Tiles.Passable(g[p]), new Pos(3, 1));
            Assert.AreEqual(2, f[new Pos(3, 1)]);
            Assert.AreEqual(3, f[new Pos(4, 1)], "layer d(stop) + 1 is still filled");
            Assert.AreEqual(DistanceField.Unreachable, f[new Pos(5, 1)], "then the search stops");

            // A second Compute overwrites the buffer.
            f.Compute(new Pos(9, 1), p => Tiles.Passable(g[p]));
            Assert.AreEqual(8, f[new Pos(1, 1)]);
            Assert.AreEqual(0, f[new Pos(9, 1)]);
        }

        [Test]
        public void IC06_TileGridBasics()
        {
            var g = new TileGrid(4, 3, Tile.Floor);
            Assert.AreEqual(0, g.Version);
            Assert.AreEqual(9, g.Index(new Pos(1, 2)));
            Assert.AreEqual(new Pos(1, 2), g.PosOf(9));
            g.SetTile(new Pos(1, 2), Tile.Wall);
            g.SetTile(new Pos(1, 2), Tile.Wall);
            Assert.AreEqual(2, g.Version, "every SetTile bumps the version");
            Assert.IsFalse(g.InBounds(new Pos(4, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => g.Index(new Pos(4, 0)));
            TileGrid c = g.Clone();
            c.SetTile(new Pos(0, 0), Tile.Water);
            Assert.AreEqual(Tile.Floor, g[new Pos(0, 0)], "clone is independent");
            Assert.AreEqual(Tile.Wall, c[new Pos(1, 2)]);
        }
    }
}
