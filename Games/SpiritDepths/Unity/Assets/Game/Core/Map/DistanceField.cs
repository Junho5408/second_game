using System;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Map
{
    /// <summary>
    /// 8-direction BFS distance to a goal (diagonal cost 1, 공통 약속 "걸음 거리"). Reusable buffer: one instance per grid size,
    /// <see cref="Compute"/> overwrites the previous result. Cells not reached (or outside the grid) read <see cref="Unreachable"/>.
    /// </summary>
    public sealed class DistanceField
    {
        public const int Unreachable = int.MaxValue;

        private readonly int[] _dist;
        private readonly int[] _queue;

        public DistanceField(int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            Width = width;
            Height = height;
            _dist = new int[checked(width * height)];
            _queue = new int[_dist.Length];
            for (int i = 0; i < _dist.Length; i++) _dist[i] = Unreachable;
        }

        public int Width { get; }

        public int Height { get; }

        /// <summary>
        /// Distances from <paramref name="goal"/> (0) through cells where <paramref name="passable"/> is true.
        /// The goal is the start regardless of <paramref name="passable"/>. With <paramref name="stopWhenReached"/>, the search
        /// finishes the layer of distance d(stop) + 1 and then stops (cells beyond read <see cref="Unreachable"/>).
        /// </summary>
        public void Compute(Pos goal, Func<Pos, bool> passable, Pos? stopWhenReached = null)
        {
            if (passable == null) throw new ArgumentNullException(nameof(passable));
            Run(goal, passable, null, stopWhenReached);
        }

        /// <summary>Distance from the goal to <paramref name="p"/>; outside the grid → <see cref="Unreachable"/>.</summary>
        public int this[Pos p] => InBounds(p) ? _dist[p.Y * Width + p.X] : Unreachable;

        /// <summary>
        /// StepPlanner form (no closure allocation): passable(p) = p == mover || (terrain passable && !blocked(p)).
        /// Stops after the layer d(mover) + 1.
        /// </summary>
        internal void ComputeForStep(TileGrid grid, Pos goal, Func<Pos, bool> blocked, Pos mover)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (blocked == null) throw new ArgumentNullException(nameof(blocked));
            CheckSize(grid);
            Run(goal, null, new StepFilter(grid, blocked, mover), mover);
        }

        /// <summary>Walking-distance form: only Wall and SecretDoor (hidden secret door) block (공통 약속 "걸음 거리").</summary>
        internal void ComputeWalk(TileGrid grid, Pos goal, Pos? stopWhenReached)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            CheckSize(grid);
            Run(goal, null, new StepFilter(grid, null, goal), stopWhenReached);
        }

        private void CheckSize(TileGrid grid)
        {
            if (grid.Width != Width || grid.Height != Height)
                throw new ArgumentException("grid " + grid.Width + "x" + grid.Height + " != field " + Width + "x" + Height, nameof(grid));
        }

        private bool InBounds(Pos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        private void Run(Pos goal, Func<Pos, bool> passable, StepFilter filter, Pos? stopWhenReached)
        {
            for (int i = 0; i < _dist.Length; i++) _dist[i] = Unreachable;
            if (!InBounds(goal)) return;
            int head = 0;
            int tail = 0;
            int g = goal.Y * Width + goal.X;
            _dist[g] = 0;
            _queue[tail++] = g;
            // stopLayer = d(stop) + 1: cells of that distance are still assigned, but not expanded.
            int stopLayer = Unreachable;
            bool haveStop = stopWhenReached.HasValue && InBounds(stopWhenReached.Value);
            int stopIndex = haveStop ? stopWhenReached.Value.Y * Width + stopWhenReached.Value.X : -1;
            if (stopIndex == g) stopLayer = 1;
            while (head < tail)
            {
                int cur = _queue[head++];
                int d = _dist[cur];
                if (d >= stopLayer) break;
                int cx = cur % Width;
                int cy = cur / Width;
                for (int k = 0; k < 8; k++)
                {
                    Dir dir = Dirs.All[k];
                    int nx = cx + Dirs.Dx(dir);
                    int ny = cy + Dirs.Dy(dir);
                    if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                    int n = ny * Width + nx;
                    if (_dist[n] != Unreachable) continue;
                    var np = new Pos(nx, ny);
                    bool ok = filter != null ? filter.Passable(np) : passable(np);
                    if (!ok) continue;
                    _dist[n] = d + 1;
                    _queue[tail++] = n;
                    if (n == stopIndex) stopLayer = d + 2;
                }
            }
        }

        private sealed class StepFilter
        {
            private readonly TileGrid _grid;
            private readonly Func<Pos, bool> _blocked;
            private readonly Pos _mover;

            internal StepFilter(TileGrid grid, Func<Pos, bool> blocked, Pos mover)
            {
                _grid = grid;
                _blocked = blocked;
                _mover = mover;
            }

            internal bool Passable(Pos p)
            {
                if (_blocked == null) return Tiles.Passable(_grid[p]);
                if (p == _mover) return true;
                return Tiles.Passable(_grid[p]) && !_blocked(p);
            }
        }
    }
}
