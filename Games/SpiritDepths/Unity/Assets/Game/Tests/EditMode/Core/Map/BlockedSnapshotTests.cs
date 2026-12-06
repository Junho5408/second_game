using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Map
{
    /// <summary>
    /// SPIRITDEPTHS-033 (AD-44 ①): <c>DistanceField.BeginBlockedSnapshot/MarkBlocked</c>. The snapshot function answers
    /// "outside || impassable terrain || marked", and <see cref="DistanceField.ComputeForStep"/> with it (array fast path) must
    /// give exactly the distances of the same predicate passed as a plain lambda — on reused buffers with stale stamps, after
    /// terrain edits, across the generation wrap-around and when the function is handed to another buffer.
    /// </summary>
    public class BlockedSnapshotTests
    {
        private static TileGrid RandomGrid(Pcg32 rng, int w, int h)
        {
            var g = new TileGrid(w, h, Tile.Floor);
            int wallPct = rng.NextBelow(45);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int r = rng.NextBelow(100);
                    if (r < wallPct) g.SetTile(new Pos(x, y), rng.NextBelow(5) == 0 ? Tile.SecretDoor : Tile.Wall);
                    else if (r < wallPct + 5) g.SetTile(new Pos(x, y), Tile.Door);
                    else if (r < wallPct + 10) g.SetTile(new Pos(x, y), Tile.TallGrass);
                }
            }
            return g;
        }

        private static Pos RandomPos(Pcg32 rng, int w, int h) => new Pos(-1 + rng.NextBelow(w + 2), -1 + rng.NextBelow(h + 2));

        private static void AssertSameField(DistanceField expected, DistanceField actual, int w, int h, string tag)
        {
            for (int y = -1; y <= h; y++)
            {
                for (int x = -1; x <= w; x++) Assert.AreEqual(expected[new Pos(x, y)], actual[new Pos(x, y)], tag + " at (" + x + "," + y + ")");
            }
        }

        [Test]
        public void SnapshotFastPath_SameDistancesAsThePlainPredicate()
        {
            var rng = Pcg32.Seed(33, 11);
            for (int round = 0; round < 40; round++)
            {
                int w = 1 + rng.NextBelow(16);
                int h = 1 + rng.NextBelow(12);
                TileGrid g = RandomGrid(rng, w, h);
                var fast = new DistanceField(w, h);
                var plain = new DistanceField(w, h);
                for (int q = 0; q < 25; q++)
                {
                    Func<Pos, bool> snap = fast.BeginBlockedSnapshot(g);
                    var marks = new HashSet<Pos>();
                    int n = rng.NextBelow(w * h / 3 + 2);
                    for (int i = 0; i < n; i++)
                    {
                        Pos p = RandomPos(rng, w, h); // some outside: ignored, blocked anyway
                        fast.MarkBlocked(p);
                        marks.Add(p);
                    }
                    Func<Pos, bool> reference = p => !g.InBounds(p) || !Tiles.Passable(g[p]) || marks.Contains(p);
                    for (int y = -1; y <= h; y++)
                    {
                        for (int x = -1; x <= w; x++) Assert.AreEqual(reference(new Pos(x, y)), snap(new Pos(x, y)), "snapshot function");
                    }
                    Pos goal = RandomPos(rng, w, h);
                    Pos mover = RandomPos(rng, w, h);
                    fast.ComputeForStep(g, goal, snap, mover);
                    plain.ComputeForStep(g, goal, reference, mover);
                    AssertSameField(plain, fast, w, h, "round " + round + " query " + q);
                    if (rng.NextBelow(4) == 0) g.SetTile(new Pos(rng.NextBelow(w), rng.NextBelow(h)), rng.NextBelow(2) == 0 ? Tile.Wall : Tile.ShortGrass);
                    if (rng.NextBelow(3) == 0) fast.ComputeWalk(g, RandomPos(rng, w, h), null); // stale stamps of other modes
                }
            }
        }

        [Test]
        public void TerrainEditBetweenSnapshotAndBfs_IsSeen()
        {
            var g = new TileGrid(5, 1, Tile.Floor);
            g.SetTile(new Pos(2, 0), Tile.Wall);
            var f = new DistanceField(5, 1);
            Func<Pos, bool> snap = f.BeginBlockedSnapshot(g);
            f.ComputeForStep(g, new Pos(4, 0), snap, new Pos(0, 0));
            Assert.AreEqual(DistanceField.Unreachable, f[new Pos(0, 0)]);
            g.SetTile(new Pos(2, 0), Tile.Floor); // Version moves: the terrain snapshot is rebuilt
            f.ComputeForStep(g, new Pos(4, 0), snap, new Pos(0, 0));
            Assert.AreEqual(4, f[new Pos(0, 0)]);
            Assert.IsFalse(snap(new Pos(2, 0)));
            f.MarkBlocked(new Pos(2, 0));
            Assert.IsTrue(snap(new Pos(2, 0)));
            f.ComputeForStep(g, new Pos(4, 0), snap, new Pos(0, 0));
            Assert.AreEqual(DistanceField.Unreachable, f[new Pos(0, 0)]);
        }

        [Test]
        public void NewSnapshotForgetsOldMarks_AlsoAcrossTheGenerationWrapAround()
        {
            var g = new TileGrid(4, 1, Tile.Floor);
            var f = new DistanceField(4, 1);
            Func<Pos, bool> snap = f.BeginBlockedSnapshot(g);
            f.MarkBlocked(new Pos(1, 0));
            Assert.IsTrue(snap(new Pos(1, 0)));
            Assert.AreSame(snap, f.BeginBlockedSnapshot(g), "one function object per buffer (no allocation per call)");
            Assert.IsFalse(snap(new Pos(1, 0)), "a new snapshot starts empty");

            f.BlockedSnapshotGenerationForTests = int.MaxValue - 1;
            f.BeginBlockedSnapshot(g); // generation int.MaxValue
            Assert.AreEqual(int.MaxValue, f.BlockedSnapshotGenerationForTests);
            f.MarkBlocked(new Pos(2, 0));
            Assert.IsTrue(snap(new Pos(2, 0)));
            f.BeginBlockedSnapshot(g); // wraps: marks cleared, generation 1
            Assert.AreEqual(1, f.BlockedSnapshotGenerationForTests);
            Assert.IsFalse(snap(new Pos(2, 0)), "the int.MaxValue mark does not survive the wrap-around");
            f.ComputeForStep(g, new Pos(3, 0), snap, new Pos(0, 0));
            Assert.AreEqual(3, f[new Pos(0, 0)]);
            Assert.Throws<ArgumentOutOfRangeException>(() => f.BlockedSnapshotGenerationForTests = 0);
        }

        [Test]
        public void SnapshotFunctionOnAnotherBufferOrGrid_UsesThePlainPath_SameAnswers()
        {
            var rng = Pcg32.Seed(33, 12);
            TileGrid g = RandomGrid(rng, 9, 7);
            TileGrid other = RandomGrid(rng, 9, 7);
            var owner = new DistanceField(9, 7);
            var stranger = new DistanceField(9, 7);
            var plain = new DistanceField(9, 7);
            Func<Pos, bool> snap = owner.BeginBlockedSnapshot(g);
            owner.MarkBlocked(new Pos(3, 3));
            owner.MarkBlocked(new Pos(4, 4));
            Func<Pos, bool> reference = p => !g.InBounds(p) || !Tiles.Passable(g[p]) || p == new Pos(3, 3) || p == new Pos(4, 4);
            stranger.ComputeForStep(g, new Pos(1, 1), snap, new Pos(7, 5));
            plain.ComputeForStep(g, new Pos(1, 1), reference, new Pos(7, 5));
            AssertSameField(plain, stranger, 9, 7, "another buffer");
            // Same buffer, another grid: the function still answers for its own grid, read through the plain path.
            owner.ComputeForStep(other, new Pos(1, 1), snap, new Pos(7, 5));
            plain.ComputeForStep(other, new Pos(1, 1), reference, new Pos(7, 5));
            AssertSameField(plain, owner, 9, 7, "another grid");
        }

        [Test]
        public void MarkBeforeAnySnapshot_Throws_WrongSize_Throws()
        {
            var f = new DistanceField(3, 3);
            Assert.Throws<InvalidOperationException>(() => f.MarkBlocked(new Pos(1, 1)));
            Assert.Throws<ArgumentException>(() => f.BeginBlockedSnapshot(new TileGrid(4, 3, Tile.Floor)));
            Assert.Throws<ArgumentNullException>(() => f.BeginBlockedSnapshot(null));
        }
    }
}
