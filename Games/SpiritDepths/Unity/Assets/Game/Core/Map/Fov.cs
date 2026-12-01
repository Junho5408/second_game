using System;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Map
{
    /// <summary>
    /// Symmetric shadowcasting (re-implementation of Albert Ford's public description, AD-14, R-004).
    /// Slopes are exact integer fractions (no floating point, AD-15), so the result is symmetric for non-blocking cells:
    /// if A sees B then B sees A. Blocking cells (walls, closed doors, tall grass) are visible themselves but hide what lies
    /// behind them. Cells outside the grid count as blocking and are never visible.
    /// </summary>
    public static class Fov
    {
        /// <summary>
        /// Marks every visible cell with d² ≤ <paramref name="radiusSq"/> (origin included) in <paramref name="visibleOut"/>
        /// (index = <see cref="TileGrid.Index"/>, length must be W×H; cleared to false first).
        /// </summary>
        public static void Compute(TileGrid grid, ISightBlocker blocker, Pos origin, int radiusSq, bool[] visibleOut)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (blocker == null) throw new ArgumentNullException(nameof(blocker));
            if (visibleOut == null) throw new ArgumentNullException(nameof(visibleOut));
            if (visibleOut.Length != grid.Width * grid.Height)
                throw new ArgumentException("visibleOut length " + visibleOut.Length + " != " + grid.Width * grid.Height, nameof(visibleOut));
            if (!grid.InBounds(origin)) throw new ArgumentOutOfRangeException(nameof(origin), "origin " + origin + " is outside the grid");
            Array.Clear(visibleOut, 0, visibleOut.Length);
            visibleOut[grid.Index(origin)] = true;
            if (radiusSq <= 0) return;

            var scan = new Scan(grid, blocker, origin, radiusSq, ISqrt(radiusSq), visibleOut);
            for (int quadrant = 0; quadrant < 4; quadrant++)
            {
                scan.Row(quadrant, 1, -1, 1, 1, 1);
            }
        }

        private static int ISqrt(int n)
        {
            int r = 0;
            while ((long)(r + 1) * (r + 1) <= n) r++;
            return r;
        }

        /// <summary>floor(a / b) for b &gt; 0.</summary>
        private static long FloorDiv(long a, long b)
        {
            long q = a / b;
            if (a % b != 0 && a < 0) q--;
            return q;
        }

        private static long CeilDiv(long a, long b) => -FloorDiv(-a, b);

        private sealed class Scan
        {
            private const int None = 0;
            private const int Open = 1;
            private const int Blocked = 2;

            private readonly TileGrid _grid;
            private readonly ISightBlocker _blocker;
            private readonly Pos _origin;
            private readonly int _radiusSq;
            private readonly int _maxDepth;
            private readonly bool[] _out;

            internal Scan(TileGrid grid, ISightBlocker blocker, Pos origin, int radiusSq, int maxDepth, bool[] output)
            {
                _grid = grid;
                _blocker = blocker;
                _origin = origin;
                _radiusSq = radiusSq;
                _maxDepth = maxDepth;
                _out = output;
            }

            /// <summary>One row at <paramref name="depth"/> between slopes sNum/sDen and eNum/eDen (denominators &gt; 0).</summary>
            internal void Row(int quadrant, int depth, long sNum, long sDen, long eNum, long eDen)
            {
                if (depth > _maxDepth) return; // every cell of a deeper row has d² > radiusSq
                // min_col = round_ties_up(depth × start) = floor(depth × s + 1/2)
                long minCol = FloorDiv(2 * depth * sNum + sDen, 2 * sDen);
                // max_col = round_ties_down(depth × end) = ceil(depth × e − 1/2)
                long maxCol = CeilDiv(2 * depth * eNum - eDen, 2 * eDen);
                int prev = None;
                for (long col = minCol; col <= maxCol; col++)
                {
                    Pos p = Transform(quadrant, depth, (int)col);
                    bool blocked = IsBlocked(p);
                    // is_symmetric: depth × start ≤ col ≤ depth × end
                    bool symmetric = col * sDen >= depth * sNum && col * eDen <= depth * eNum;
                    if (blocked || symmetric) Reveal(p);
                    if (prev == Blocked && !blocked)
                    {
                        // start slope = slope(tile) = (2col − 1) / (2depth)
                        sNum = 2 * col - 1;
                        sDen = 2L * depth;
                    }
                    if (prev == Open && blocked)
                    {
                        Row(quadrant, depth + 1, sNum, sDen, 2 * col - 1, 2L * depth);
                    }
                    prev = blocked ? Blocked : Open;
                }
                if (prev == Open) Row(quadrant, depth + 1, sNum, sDen, eNum, eDen);
            }

            private Pos Transform(int quadrant, int depth, int col)
            {
                switch (quadrant)
                {
                    case 0: return new Pos(_origin.X + col, _origin.Y - depth); // north
                    case 1: return new Pos(_origin.X + depth, _origin.Y + col); // east
                    case 2: return new Pos(_origin.X + col, _origin.Y + depth); // south
                    default: return new Pos(_origin.X - depth, _origin.Y + col); // west
                }
            }

            private bool IsBlocked(Pos p) => !_grid.InBounds(p) || _blocker.BlocksSight(p);

            private void Reveal(Pos p)
            {
                if (!_grid.InBounds(p)) return;
                if (Pos.DistSq(p, _origin) > _radiusSq) return;
                _out[p.Y * _grid.Width + p.X] = true;
            }
        }
    }
}
