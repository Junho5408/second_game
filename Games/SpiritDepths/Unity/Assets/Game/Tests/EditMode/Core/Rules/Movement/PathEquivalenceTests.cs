using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Rules.Movement
{
    /// <summary>
    /// SPIRITDEPTHS-027: the optimised <see cref="DistanceField"/> (generation stamps, each cell evaluated once per
    /// computation) and <see cref="StepPlanner"/> must give exactly the results of the plain definitions — a BFS that clears
    /// the whole field and evaluates passability on every look, and 공통 약속 steps 1–3 written out naively. Random grids,
    /// random blocked sets, one reused buffer per size (so stale stamps of earlier computations are present).
    /// </summary>
    public class PathEquivalenceTests
    {
        private const int Unreachable = DistanceField.Unreachable;

        private sealed class Case
        {
            internal TileGrid Grid;
            internal bool[] Blocked; // policy-blocked cells (creatures / traps)
            internal int Width => Grid.Width;

            internal bool IsBlocked(Pos p) => Blocked[p.Y * Width + p.X];
        }

        private static Case RandomCase(Pcg32 rng, int w, int h)
        {
            var g = new TileGrid(w, h, Tile.Floor);
            var blocked = new bool[w * h];
            int wallPct = rng.NextBelow(45);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int r = rng.NextBelow(100);
                    if (r < wallPct) g.SetTile(new Pos(x, y), rng.NextBelow(6) == 0 ? Tile.SecretDoor : Tile.Wall);
                    else if (r < wallPct + 5) g.SetTile(new Pos(x, y), Tile.Door);
                    else if (rng.NextBelow(8) == 0) blocked[y * w + x] = true;
                }
            }
            return new Case { Grid = g, Blocked = blocked };
        }

        /// <summary>Reference BFS (the pre-027 algorithm): full clear, passability evaluated on every look.</summary>
        private static int[] ReferenceBfs(int w, int h, Pos goal, Func<Pos, bool> passable, Pos? stop)
        {
            var dist = new int[w * h];
            for (int i = 0; i < dist.Length; i++) dist[i] = Unreachable;
            if (goal.X < 0 || goal.Y < 0 || goal.X >= w || goal.Y >= h) return dist;
            var queue = new Queue<int>();
            int g = goal.Y * w + goal.X;
            dist[g] = 0;
            queue.Enqueue(g);
            int stopLayer = Unreachable;
            int stopIndex = stop.HasValue && stop.Value.X >= 0 && stop.Value.Y >= 0 && stop.Value.X < w && stop.Value.Y < h
                ? stop.Value.Y * w + stop.Value.X : -1;
            if (stopIndex == g) stopLayer = 1;
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                int d = dist[cur];
                if (d >= stopLayer) break;
                for (int k = 0; k < 8; k++)
                {
                    Dir dir = Dirs.All[k];
                    int nx = cur % w + Dirs.Dx(dir);
                    int ny = cur / w + Dirs.Dy(dir);
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int n = ny * w + nx;
                    if (dist[n] != Unreachable) continue;
                    if (!passable(new Pos(nx, ny))) continue;
                    dist[n] = d + 1;
                    queue.Enqueue(n);
                    if (n == stopIndex) stopLayer = d + 2;
                }
            }
            return dist;
        }

        private static string Compare(DistanceField f, int[] want, int w, int h, string tag)
        {
            for (int y = -1; y <= h; y++)
            {
                for (int x = -1; x <= w; x++)
                {
                    bool inside = x >= 0 && y >= 0 && x < w && y < h;
                    int expected = inside ? want[y * w + x] : Unreachable;
                    int got = f[new Pos(x, y)];
                    if (got != expected) return tag + ": cell (" + x + "," + y + ") got " + got + ", expected " + expected;
                }
            }
            return null;
        }

        private static Pos RandomCell(Pcg32 rng, int w, int h, bool allowOutside)
        {
            if (allowOutside && rng.NextBelow(20) == 0) return new Pos(rng.NextBelow(w + 2) - 1, rng.NextBelow(h + 2) - 1);
            return new Pos(rng.NextBelow(w), rng.NextBelow(h));
        }

        [Test]
        public void DistanceField_AllForms_EqualTheReferenceBfs_OnReusedBuffers()
        {
            var rng = Pcg32.Seed(2027, 5);
            int[][] sizes = { new[] { 7, 5 }, new[] { 20, 12 }, new[] { 40, 30 }, new[] { 1, 9 }, new[] { 13, 1 } };
            var fields = new DistanceField[sizes.Length];
            for (int i = 0; i < sizes.Length; i++) fields[i] = new DistanceField(sizes[i][0], sizes[i][1]);
            int computations = 0;
            for (int round = 0; round < 1500; round++)
            {
                int s = rng.NextBelow(sizes.Length);
                int w = sizes[s][0];
                int h = sizes[s][1];
                DistanceField f = fields[s];
                Case c = RandomCase(rng, w, h);
                Pos goal = RandomCell(rng, w, h, true);
                Pos mover = RandomCell(rng, w, h, true);
                Pos? stop = rng.NextBelow(3) == 0 ? (Pos?)null : RandomCell(rng, w, h, true);
                TileGrid g = c.Grid;
                string tag = "round " + round + " size " + w + "x" + h + " goal " + goal + " mover " + mover + " stop " + stop;

                // Compute(passable) — any predicate.
                Func<Pos, bool> pred = p => Tiles.Passable(g[p]) && !c.IsBlocked(p);
                f.Compute(goal, pred, stop);
                Assert.IsNull(Compare(f, ReferenceBfs(w, h, goal, pred, stop), w, h, "Compute " + tag));

                // ComputeWalk — walls and hidden secret doors only.
                f.ComputeWalk(g, goal, stop);
                Assert.IsNull(Compare(f, ReferenceBfs(w, h, goal, p => Tiles.Passable(g[p]), stop), w, h, "Walk " + tag));

                // ComputeForStep — the mover's own cell is always passable; stops after layer d(mover) + 1.
                f.ComputeForStep(g, goal, c.IsBlocked, mover);
                int[] want = ReferenceBfs(w, h, goal, p => p == mover || (Tiles.Passable(g[p]) && !c.IsBlocked(p)), mover);
                Assert.IsNull(Compare(f, want, w, h, "Step " + tag));
                computations += 3;
            }
            Assert.AreEqual(4500, computations);
        }

        [Test]
        public void DistanceField_FreshBuffer_ReadsUnreachableEverywhere()
        {
            var f = new DistanceField(6, 4);
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 6; x++) Assert.AreEqual(Unreachable, f[new Pos(x, y)]);
            }
        }

        [Test]
        public void DistanceField_GenerationWrapAround_KeepsResultsExact()
        {
            var rng = Pcg32.Seed(77, 1);
            var f = new DistanceField(12, 9);
            f.GenerationForTests = int.MaxValue - 3;
            for (int i = 0; i < 10; i++)
            {
                Case c = RandomCase(rng, 12, 9);
                Pos goal = RandomCell(rng, 12, 9, false);
                Pos? stop = i % 2 == 0 ? (Pos?)null : RandomCell(rng, 12, 9, false);
                f.ComputeWalk(c.Grid, goal, stop);
                int[] want = ReferenceBfs(12, 9, goal, p => Tiles.Passable(c.Grid[p]), stop);
                Assert.IsNull(Compare(f, want, 12, 9, "computation " + i + " generation " + f.GenerationForTests));
            }
            Assert.That(f.GenerationForTests, Is.InRange(1, 100), "the generation wrapped back to small positive values");
        }

        /// <summary>
        /// Review 027 W-02: the wrap-around must clear the marks. One low-generation computation (generation 2) on an open
        /// grid stamps every cell; the generation then jumps near int.MaxValue keeping that mark (as after ~2^31 real
        /// computations). Two computations that evaluate only a corner (generations int.MaxValue and, wrapped, 1) leave the
        /// stale marks in place, and the following computations run with generation 2, 3, … — without the clear, the stale
        /// marks would read as "already evaluated in this computation" and the results would be wrong.
        /// </summary>
        [Test]
        public void DistanceField_GenerationWrapAround_WithStaleLowMarks_KeepsResultsExact()
        {
            const int w = 12;
            const int h = 9;
            var f = new DistanceField(w, h);
            var open = new TileGrid(w, h, Tile.Floor);
            var stale = new Pos(7, 4);
            f.ComputeWalk(open, stale, null);
            Assert.IsNull(Compare(f, ReferenceBfs(w, h, stale, p => true, null), w, h, "low computation"));
            Assert.AreEqual(2, f.GenerationForTests, "the low computation used generation 2");

            f.JumpGenerationKeepingMarksForTests(int.MaxValue - 1);
            var walls = new TileGrid(w, h, Tile.Wall);
            var corner = new Pos(0, 0);
            int[] cornerOnly = ReferenceBfs(w, h, corner, p => false, null);
            f.ComputeWalk(walls, corner, null);
            Assert.AreEqual(int.MaxValue, f.GenerationForTests);
            Assert.IsNull(Compare(f, cornerOnly, w, h, "corner computation at int.MaxValue"));
            f.ComputeWalk(walls, corner, null);
            Assert.AreEqual(1, f.GenerationForTests, "the generation wrapped to 1");
            Assert.IsNull(Compare(f, cornerOnly, w, h, "corner computation after the wrap"));

            var rng = Pcg32.Seed(31, 2);
            for (int i = 0; i < 10; i++)
            {
                Case c = i == 0 ? new Case { Grid = open, Blocked = new bool[w * h] } : RandomCase(rng, w, h);
                Pos goal = i == 0 ? new Pos(2, 6) : RandomCell(rng, w, h, false); // i = 0: open grid, another goal than the stale one
                Pos? stop = i % 3 == 2 ? RandomCell(rng, w, h, false) : (Pos?)null;
                Func<Pos, bool> pred = p => Tiles.Passable(c.Grid[p]) && !c.IsBlocked(p);
                f.Compute(goal, pred, stop);
                Assert.IsNull(Compare(f, ReferenceBfs(w, h, goal, pred, stop), w, h, "computation " + i + " generation " + f.GenerationForTests));
            }
            Assert.That(f.GenerationForTests, Is.InRange(1, 100), "the generation wrapped back to small positive values");
        }

        /// <summary>공통 약속 1–3 written out with the reference BFS (no early stop, so it also checks the bounded search).</summary>
        private static StepDecision ReferenceStep(TileGrid grid, Pos mover, Pos goal, Func<Pos, bool> blocked, bool goalHasBlockingCreature)
        {
            if (mover == goal) return new StepDecision(StepKind.Arrived, Dir.N, mover);
            if (goalHasBlockingCreature && Pos.Chebyshev(mover, goal) == 1) return new StepDecision(StepKind.Arrived, Dir.N, mover);
            if (!grid.InBounds(mover) || !grid.InBounds(goal)) return new StepDecision(StepKind.NoCandidate, Dir.N, mover);
            int w = grid.Width;
            int[] dist = ReferenceBfs(w, grid.Height, goal, p => p == mover || (Tiles.Passable(grid[p]) && !blocked(p)), null);
            int dm = dist[mover.Y * w + mover.X];
            if (dm == Unreachable) return new StepDecision(StepKind.NoCandidate, Dir.N, mover);
            bool found = false;
            Dir bestDir = Dir.N;
            Pos bestPos = mover;
            int bestD2 = int.MaxValue;
            foreach (Dir d in Dirs.All)
            {
                Pos n = mover.Step(d);
                if (!grid.InBounds(n) || !Tiles.Passable(grid[n])) continue;
                if (n == goal ? goalHasBlockingCreature : blocked(n)) continue;
                if (dist[n.Y * w + n.X] != dm - 1) continue;
                int d2 = Pos.DistSq(n, goal);
                if (d2 < bestD2)
                {
                    bestD2 = d2;
                    bestDir = d;
                    bestPos = n;
                    found = true;
                }
            }
            return found ? new StepDecision(StepKind.Step, bestDir, bestPos) : new StepDecision(StepKind.NoCandidate, Dir.N, mover);
        }

        [Test]
        public void StepPlanner_EqualsTheNaiveDefinition_RandomGridsAndPolicies()
        {
            var rng = Pcg32.Seed(4040, 9);
            var buffers = new Dictionary<int, DistanceField>();
            var kinds = new Dictionary<StepKind, int>();
            for (int round = 0; round < 3000; round++)
            {
                int w = 3 + rng.NextBelow(30);
                int h = 3 + rng.NextBelow(20);
                Case c = RandomCase(rng, w, h);
                int key = w * 1000 + h;
                if (!buffers.TryGetValue(key, out DistanceField buffer))
                {
                    buffer = new DistanceField(w, h);
                    buffers[key] = buffer;
                }
                Pos mover = RandomCell(rng, w, h, true);
                Pos goal = rng.NextBelow(4) == 0 && mover.X >= 0 && mover.X < w && mover.Y >= 0 && mover.Y < h
                    ? mover.Step(Dirs.All[rng.NextBelow(8)])
                    : RandomCell(rng, w, h, true);
                bool goalBlocking = rng.NextBelow(3) == 0;
                StepDecision got = StepPlanner.Next(c.Grid, mover, goal, c.IsBlocked, goalBlocking, buffer);
                StepDecision want = ReferenceStep(c.Grid, mover, goal, c.IsBlocked, goalBlocking);
                string tag = "round " + round + " " + w + "x" + h + " mover " + mover + " goal " + goal + " blocking " + goalBlocking;
                Assert.AreEqual(want.Kind, got.Kind, tag);
                Assert.AreEqual(want.Dir, got.Dir, tag);
                Assert.AreEqual(want.To, got.To, tag);
                kinds.TryGetValue(got.Kind, out int k);
                kinds[got.Kind] = k + 1;
            }
            Assert.Greater(kinds.ContainsKey(StepKind.Step) ? kinds[StepKind.Step] : 0, 500, "enough real steps");
            Assert.Greater(kinds.ContainsKey(StepKind.NoCandidate) ? kinds[StepKind.NoCandidate] : 0, 50, "enough no-candidate cases");
            Assert.Greater(kinds.ContainsKey(StepKind.Arrived) ? kinds[StepKind.Arrived] : 0, 20, "enough arrivals");
        }
    }
}
