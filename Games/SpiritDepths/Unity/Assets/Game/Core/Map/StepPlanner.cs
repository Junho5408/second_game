using System;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Map
{
    /// <summary>
    /// 공통 약속 "한 칸 다가가기" (steps 1–4) and "도착" as a pure function. Shared by ally/wild AI and Travel; the movement
    /// policy (which creatures/traps block, AD-09) is the caller's <c>blocked</c> function.
    /// </summary>
    public static class StepPlanner
    {
        /// <summary>
        /// One step toward <paramref name="goal"/>.
        /// <para><paramref name="blocked"/>(p) = step 1 blocked cells (walls, hidden secret doors, creatures and traps per policy).
        /// The goal cell itself is never blocked for the path, and the mover's own cell is always passable.
        /// Wall/SecretDoor terrain is treated as blocked even if <paramref name="blocked"/> forgets it.</para>
        /// <para><paramref name="goalHasBlockingCreature"/> = another creature that blocks under step 1 stands on the goal.</para>
        /// Arrived: mover == goal, or goalHasBlockingCreature and Chebyshev(mover, goal) == 1.
        /// Step: candidates = neighbours (fixed direction order) that are not blocked, are not a goal holding a blocking creature,
        /// and have path distance dist(mover) − 1; pick minimal d² to the goal, ties → earlier direction (N, NE, E, …).
        /// NoCandidate: none (the caller waits 1.0).
        /// </summary>
        public static StepDecision Next(TileGrid grid, Pos mover, Pos goal, Func<Pos, bool> blocked,
                                        bool goalHasBlockingCreature, DistanceField buffer)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (blocked == null) throw new ArgumentNullException(nameof(blocked));
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (mover == goal) return new StepDecision(StepKind.Arrived, Dir.N, mover);
            if (goalHasBlockingCreature && Pos.Chebyshev(mover, goal) == 1) return new StepDecision(StepKind.Arrived, Dir.N, mover);
            if (!grid.InBounds(mover) || !grid.InBounds(goal)) return new StepDecision(StepKind.NoCandidate, Dir.N, mover);

            buffer.ComputeForStep(grid, goal, blocked, mover);
            int dm = buffer[mover];
            if (dm == DistanceField.Unreachable) return new StepDecision(StepKind.NoCandidate, Dir.N, mover);

            bool found = false;
            Dir bestDir = Dir.N;
            Pos bestPos = mover;
            int bestD2 = int.MaxValue;
            for (int i = 0; i < Dirs.All.Count; i++)
            {
                Dir d = Dirs.All[i];
                Pos n = mover.Step(d);
                if (!grid.InBounds(n)) continue;
                if (!Tiles.Passable(grid[n])) continue;
                if (n == goal)
                {
                    if (goalHasBlockingCreature) continue;
                }
                else if (blocked(n))
                {
                    continue;
                }
                if (buffer[n] != dm - 1) continue;
                int d2 = Pos.DistSq(n, goal);
                // 공통 약속 3단계: smallest d², ties → fixed direction order (strict < keeps the earlier direction).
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
    }
}
