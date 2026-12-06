using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>
    /// SPIRITDEPTHS-033 (AD-44 ①, review 032 W-3): the wild "한 칸 다가가기" with the path buffer's blocked-cell snapshot
    /// (<c>AiActions.ApproachWild</c>) gives the same <see cref="StepDecision"/> as the plain
    /// <c>MovementRules.Approach(w, c, goal, MovePolicy.ForWild(w, c))</c> in every case: random rooms with walls, doors and
    /// hidden secret doors, random creatures of every side, every goal kind (own cell, neighbour with or without a creature,
    /// wall, far cell, outside the grid), boxed-in movers, a creature sharing the mover's cell (mid-swap), a creature off the
    /// grid, terrain changed after the snapshot. No shortcut answers NoCandidate before the BFS: Arrived (mover on its goal,
    /// or next to a goal held by another creature) is decided by the same StepPlanner code as before.
    /// </summary>
    public sealed class ApproachWildEquivalenceTests
    {
        [Test]
        public void RandomWorlds_EveryMoverAndManyGoals_SameDecisionAsApproachWithForWild()
        {
            var rng = Pcg32.Seed(33, 1);
            int compared = 0;
            var kinds = new Dictionary<StepKind, int>();
            for (int round = 0; round < 120; round++)
            {
                GameSession s = RandomWorld(rng, out int rw, out int rh);
                World w = s.World;
                MaybeOddPositions(w, rng);
                foreach (Creature mover in new List<Creature>(w.Creatures))
                {
                    if (mover.Side != Side.Wild) continue;
                    for (int t = 0; t < 12; t++)
                    {
                        Pos goal = Goal(w, mover, rng, rw, rh, t);
                        string before = s.Fingerprint();
                        StepDecision fast = AiActions.ApproachWild(w, mover, goal);
                        Assert.AreEqual(before, s.Fingerprint(), "the decision changes no state");
                        StepDecision plain = MovementRules.Approach(w, mover, goal, MovePolicy.ForWild(w, mover));
                        string tag = "round " + round + " mover #" + mover.Id + " at " + mover.Pos + " goal " + goal;
                        Assert.AreEqual(plain.Kind, fast.Kind, tag);
                        Assert.AreEqual(plain.Dir, fast.Dir, tag);
                        Assert.AreEqual(plain.To, fast.To, tag);
                        kinds.TryGetValue(plain.Kind, out int n);
                        kinds[plain.Kind] = n + 1;
                        compared++;
                    }
                }
            }
            Assert.Greater(compared, 3000);
            Assert.Greater(kinds[StepKind.Step], 300, "steps");
            Assert.Greater(kinds[StepKind.Arrived], 100, "arrived (own cell / held goal next to it)");
            Assert.Greater(kinds[StepKind.NoCandidate], 100, "no candidate (boxed in, goal cut off, wall goal, outside)");
        }

        [Test]
        public void TerrainChangedAfterTheSnapshot_TheBfsReadsTheCurrentTerrain()
        {
            // Snapshot taken, then a wall opens on the only way: the BFS must see the opened cell (terrain is read live /
            // the terrain snapshot is rebuilt on the new Version), exactly like the policy closure would.
            var b = AiFixtures.Builder();
            b.Room(7, 3);
            b.Wall((4, 1), (4, 2), (4, 3));
            b.Hero("sparknut", 1, 7, 3);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 1, 2);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = w.Get(wild.Id);
            var goal = new Pos(6, 2);
            Assert.AreEqual(StepKind.NoCandidate, AiActions.ApproachWild(w, c, goal).Kind);
            DistanceField buffer = w.PathBuffer;
            System.Func<Pos, bool> blocked = buffer.BeginBlockedSnapshot(w.Floor.Grid);
            w.Floor.Grid.SetTile(new Pos(4, 2), Tile.Floor);
            StepDecision viaSnapshot = StepPlanner.Next(w.Floor.Grid, c.Pos, goal, blocked, false, buffer);
            StepDecision plain = MovementRules.Approach(w, c, goal, MovePolicy.ForWild(w, c));
            Assert.AreEqual(StepKind.Step, plain.Kind);
            Assert.AreEqual(plain.Kind, viaSnapshot.Kind);
            Assert.AreEqual(plain.Dir, viaSnapshot.Dir);
            Assert.AreEqual(plain.Kind, AiActions.ApproachWild(w, c, goal).Kind);
        }

        [Test]
        public void MoverOnItsGoal_Arrived_NoTimeSpent_AlsoIcebound()
        {
            // W-3: a wild already on its goal is Arrived (no BFS, no NoCandidate), whatever surrounds it.
            var b = AiFixtures.Builder();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 2);
            b.Put("clodpup", 1, Side.Wild, 3, 3);
            b.Put("clodpup", 1, Side.Wild, 1, 3);
            b.Put("clodpup", 1, Side.Wild, 3, 1);
            b.Put("clodpup", 1, Side.Ally, 2, 1);
            b.Put("clodpup", 1, Side.Wild, 1, 2);
            b.Put("clodpup", 1, Side.Wild, 3, 2);
            b.Put("clodpup", 1, Side.Wild, 2, 3);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = w.Get(wild.Id);
            Assert.AreEqual(StepKind.Arrived, AiActions.ApproachWild(w, c, c.Pos).Kind);
            Assert.AreEqual(StepKind.NoCandidate, AiActions.ApproachWild(w, c, new Pos(0, 0)).Kind, "boxed in, wall goal");
            GameTime next = c.NextTime;
            Assert.AreEqual(StepOutcome.Arrived, AiActions.StepToward(w, c, c.Pos));
            Assert.AreEqual(next, c.NextTime);

            var b2 = AiFixtures.Builder();
            b2.Room(4, 1);
            b2.Hero("sparknut", 1, 4, 1);
            PutSpec ice = b2.Put("clodpup", 1, Side.Wild, 1, 1).Status("icebound", 3);
            World w2 = b2.Build().World;
            Creature ic = w2.Get(ice.Id);
            Assert.IsTrue(ic.HasStatus("icebound"));
            Assert.AreEqual(StepOutcome.Arrived, AiActions.StepToward(w2, ic, ic.Pos));
            Assert.AreEqual(StepOutcome.Frozen, AiActions.StepToward(w2, ic, new Pos(3, 1)));
        }

#if !UNITY_5_3_OR_NEWER
        /// <summary>CODING_CONVENTION / ARCHITECTURE §11: the wild step decision and the wander candidate lookup allocate
        /// nothing per call once the buffers exist (dotnet only — the allocation counter is a .NET runtime API).</summary>
        [Test]
        public void ApproachWild_AndWalkCandidates_AllocateNothingPerCall()
        {
            var b = AiFixtures.Builder();
            b.Room(20, 12);
            b.Wall((10, 1), (10, 2), (10, 3), (10, 4), (10, 5), (10, 6), (10, 7), (10, 8), (10, 9), (10, 10));
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 3, 5);
            b.Put("clodpup", 1, Side.Wild, 15, 6);
            b.Put("clodpup", 1, Side.Ally, 2, 1);
            World w = b.Build().World;
            Creature c = w.Get(wild.Id);
            TileGrid g = w.Floor.Grid;
            DistanceField buffer = w.PathBuffer;
            var goals = new[] { new Pos(18, 10), new Pos(4, 6), c.Pos, new Pos(0, 0), new Pos(15, 6) };
            int sink = 0;
            for (int i = 0; i < 3; i++) // warm-up: JIT, buffers, terrain snapshot, the snapshot function
            {
                foreach (Pos goal in goals) sink += (int)AiActions.ApproachWild(w, c, goal).Kind;
                sink += buffer.WalkCandidateCount(g, c.Pos) + buffer.WalkCandidateAt(g, c.Pos, 0).X;
            }
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++)
            {
                foreach (Pos goal in goals) sink += (int)AiActions.ApproachWild(w, c, goal).Kind;
                sink += buffer.WalkCandidateCount(g, c.Pos) + buffer.WalkCandidateAt(g, c.Pos, i % 50).X;
            }
            long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, allocated, "bytes allocated by 1000 decisions + 200 lookups");
            Assert.AreNotEqual(int.MinValue, sink);
        }
#endif

        // =====================================================================================

        private static GameSession RandomWorld(Pcg32 rng, out int rw, out int rh)
        {
            rw = 3 + rng.NextBelow(12);
            rh = 2 + rng.NextBelow(8);
            ScenarioBuilder b = AiFixtures.Builder();
            b.Room(rw, rh);
            var free = new List<Pos>();
            int wallPct = rng.NextBelow(40);
            for (int y = 1; y <= rh; y++)
            {
                for (int x = 1; x <= rw; x++)
                {
                    int r = rng.NextBelow(100);
                    if (r < wallPct) b.Wall((x, y));
                    else if (r < wallPct + 3) b.SecretDoor((x, y));
                    else if (r < wallPct + 7) { b.Door((x, y)); free.Add(new Pos(x, y)); }
                    else if (r < wallPct + 10) { b.Grass((x, y)); free.Add(new Pos(x, y)); }
                    else free.Add(new Pos(x, y));
                }
            }
            if (free.Count == 0)
            {
                b.Door((1, 1)); // keep one cell for the hero (a door is passable)
                free.Add(new Pos(1, 1));
            }
            int creatures = 1 + rng.NextBelow(System.Math.Min(free.Count, 14));
            for (int i = 0; i < creatures; i++)
            {
                int at = rng.NextBelow(free.Count);
                Pos p = free[at];
                free.RemoveAt(at);
                if (i == 0) b.Hero("sparknut", 1, p.X, p.Y);
                else b.Put("clodpup", 1, rng.NextBelow(4) == 0 ? Side.Ally : Side.Wild, p.X, p.Y);
            }
            return b.Build();
        }

        /// <summary>Sometimes a creature off the grid (allies before R-019 placement) or sharing a wild's cell (mid-swap).</summary>
        private static void MaybeOddPositions(World w, Pcg32 rng)
        {
            IReadOnlyList<Creature> all = w.Creatures;
            if (all.Count < 3) return;
            int roll = rng.NextBelow(6);
            Creature a = all[1 + rng.NextBelow(all.Count - 1)];
            if (roll == 0) a.Pos = new Pos(-3, 2);
            if (roll == 1)
            {
                Creature b = all[1 + rng.NextBelow(all.Count - 1)];
                if (b != a) b.Pos = a.Pos;
            }
        }

        private static Pos Goal(World w, Creature mover, Pcg32 rng, int rw, int rh, int t)
        {
            switch (t)
            {
                case 0:
                    return mover.Pos; // own cell
                case 1:
                case 2:
                    return mover.Pos.Step(Dirs.All[rng.NextBelow(Dirs.All.Count)]); // a neighbour (creature, wall or free)
                case 3:
                {
                    IReadOnlyList<Creature> all = w.Creatures;
                    return all[rng.NextBelow(all.Count)].Pos; // a creature's cell (the hunt target case)
                }
                case 4:
                    return new Pos(-1 + rng.NextBelow(rw + 4), -1 + rng.NextBelow(rh + 4)); // walls, border, outside
                default:
                    return new Pos(1 + rng.NextBelow(rw), 1 + rng.NextBelow(rh));
            }
        }
    }
}
