using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Map
{
    /// <summary>
    /// SPIRITDEPTHS-033 (AD-44 ②): <c>DistanceField.WalkCandidateCount/WalkCandidateAt</c> (terrain snapshot of walking
    /// components) must give exactly the R-017 돌아다님 candidates of the plain form — <see cref="DistanceField.ComputeWalk"/>
    /// from the cell, then floor-like cells ≠ the cell with a finite distance, (y, x) order. Random grids with every tile kind,
    /// every start cell, every k; the snapshot must follow SetTile (Version) and a different grid object of the same size.
    /// </summary>
    public class WalkCandidateTests
    {
        private static readonly IReadOnlyList<Tile> Kinds = Array.AsReadOnly(new[]
        {
            Tile.Floor, Tile.ShortGrass, Tile.TallGrass, Tile.Water, Tile.Ash, Tile.Spring, Tile.SpringDry,
            Tile.Wall, Tile.SecretDoor, Tile.Door, Tile.StairsDown, Tile.StairsUp,
        });

        private static TileGrid RandomGrid(Pcg32 rng, int w, int h)
        {
            var g = new TileGrid(w, h, Tile.Floor);
            int wallPct = rng.NextBelow(60);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int r = rng.NextBelow(100);
                    if (r < wallPct) g.SetTile(new Pos(x, y), rng.NextBelow(5) == 0 ? Tile.SecretDoor : Tile.Wall);
                    else g.SetTile(new Pos(x, y), Kinds[rng.NextBelow(Kinds.Count)]);
                }
            }
            return g;
        }

        /// <summary>The plain form (pre-033 PickWanderGoal): BFS, then the (y, x) scan.</summary>
        private static List<Pos> Reference(TileGrid g, Pos from)
        {
            var walk = new DistanceField(g.Width, g.Height);
            walk.ComputeWalk(g, from, null);
            var list = new List<Pos>();
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (p != from && Tiles.IsFloorLike(g[p]) && walk[p] != DistanceField.Unreachable) list.Add(p);
                }
            }
            return list;
        }

        private static void AssertSame(DistanceField f, TileGrid g, Pos from, string tag)
        {
            List<Pos> expected = Reference(g, from);
            int count = f.WalkCandidateCount(g, from);
            if (g.InBounds(from) && !Tiles.Passable(g[from]))
            {
                Assert.AreEqual(-1, count, tag + ": impassable start is left to the BFS");
                return;
            }
            Assert.AreEqual(expected.Count, count, tag + ": count");
            for (int k = 0; k < count; k++) Assert.AreEqual(expected[k], f.WalkCandidateAt(g, from, k), tag + ": k=" + k);
        }

        [Test]
        public void RandomGrids_EveryStartAndEveryK_MatchBfsAndScan()
        {
            var rng = Pcg32.Seed(33, 2);
            for (int round = 0; round < 60; round++)
            {
                int w = 1 + rng.NextBelow(14);
                int h = 1 + rng.NextBelow(11);
                TileGrid g = RandomGrid(rng, w, h);
                var f = new DistanceField(w, h);
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++) AssertSame(f, g, new Pos(x, y), "round " + round + " from (" + x + "," + y + ")");
                }
            }
        }

        [Test]
        public void SnapshotFollowsSetTile_AndAnotherGridOfTheSameSize()
        {
            var rng = Pcg32.Seed(33, 3);
            TileGrid g = RandomGrid(rng, 12, 9);
            var f = new DistanceField(12, 9);
            for (int edit = 0; edit < 80; edit++)
            {
                var from = new Pos(rng.NextBelow(12), rng.NextBelow(9));
                AssertSame(f, g, from, "edit " + edit);
                Assert.IsTrue(f.TerrainSnapshotCurrentForTests(g) || !Tiles.Passable(g[from]));
                // Change one cell (walls appear and disappear, grass is trampled, secret doors open): Version moves on.
                g.SetTile(new Pos(rng.NextBelow(12), rng.NextBelow(9)), Kinds[rng.NextBelow(Kinds.Count)]);
                Assert.IsFalse(f.TerrainSnapshotCurrentForTests(g), "SetTile makes the snapshot stale");
            }
            // A clone has the same Version but is another object (e.g. a later floor of the same size): rebuilt for it.
            TileGrid other = g.Clone();
            other.SetTile(new Pos(0, 0), Tile.Wall);
            TileGrid same = other.Clone();
            AssertSame(f, g, new Pos(5, 4), "original");
            Assert.IsFalse(f.TerrainSnapshotCurrentForTests(same));
            for (int y = 0; y < 9; y++)
            {
                for (int x = 0; x < 12; x++) AssertSame(f, same, new Pos(x, y), "clone (" + x + "," + y + ")");
            }
        }

        [Test]
        public void OutsideTheGrid_NoCandidates_ImpassableStart_NotAnswered()
        {
            var g = new TileGrid(5, 4, Tile.Floor);
            g.SetTile(new Pos(2, 2), Tile.Wall);
            g.SetTile(new Pos(3, 2), Tile.SecretDoor);
            var f = new DistanceField(5, 4);
            Assert.AreEqual(0, f.WalkCandidateCount(g, new Pos(-1, 0)));
            Assert.AreEqual(0, f.WalkCandidateCount(g, new Pos(5, 0)));
            Assert.AreEqual(-1, f.WalkCandidateCount(g, new Pos(2, 2)));
            Assert.AreEqual(-1, f.WalkCandidateCount(g, new Pos(3, 2)));
            Assert.AreEqual(17, f.WalkCandidateCount(g, new Pos(0, 0)), "20 cells − 2 impassable − itself");
            Assert.Throws<ArgumentOutOfRangeException>(() => f.WalkCandidateAt(g, new Pos(0, 0), 17));
            Assert.Throws<ArgumentOutOfRangeException>(() => f.WalkCandidateAt(g, new Pos(0, 0), -1));
            Assert.Throws<ArgumentException>(() => f.WalkCandidateCount(new TileGrid(4, 4, Tile.Floor), new Pos(0, 0)));
        }

        [Test]
        public void NonFloorLikeStart_IsNotSkipped_AndNonFloorLikeCellsAreNoCandidates()
        {
            // Door / stairs are passable but not floor-like: they connect, but are never goals; a wild on a door counts every
            // floor-like cell of its component.
            var g = new TileGrid(5, 1, Tile.Floor);
            g.SetTile(new Pos(1, 0), Tile.Door);
            g.SetTile(new Pos(3, 0), Tile.StairsDown);
            var f = new DistanceField(5, 1);
            Assert.AreEqual(3, f.WalkCandidateCount(g, new Pos(1, 0)));
            Assert.AreEqual(new Pos(0, 0), f.WalkCandidateAt(g, new Pos(1, 0), 0));
            Assert.AreEqual(new Pos(2, 0), f.WalkCandidateAt(g, new Pos(1, 0), 1));
            Assert.AreEqual(new Pos(4, 0), f.WalkCandidateAt(g, new Pos(1, 0), 2));
            Assert.AreEqual(2, f.WalkCandidateCount(g, new Pos(2, 0)));
            Assert.AreEqual(new Pos(0, 0), f.WalkCandidateAt(g, new Pos(2, 0), 0));
            Assert.AreEqual(new Pos(4, 0), f.WalkCandidateAt(g, new Pos(2, 0), 1));
        }

        [Test]
        public void ComputationsBetweenQueries_DoNotDisturbTheSnapshot()
        {
            var rng = Pcg32.Seed(33, 4);
            TileGrid g = RandomGrid(rng, 10, 8);
            var f = new DistanceField(10, 8);
            for (int i = 0; i < 40; i++)
            {
                var from = new Pos(rng.NextBelow(10), rng.NextBelow(8));
                AssertSame(f, g, from, "query " + i);
                f.ComputeWalk(g, new Pos(rng.NextBelow(10), rng.NextBelow(8)), null);
                f.ComputeForStep(g, new Pos(rng.NextBelow(10), rng.NextBelow(8)), p => rng.NextBelow(4) == 0, from);
            }
        }
    }
}
