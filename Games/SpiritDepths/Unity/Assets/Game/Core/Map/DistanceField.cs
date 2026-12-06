using System;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Map
{
    /// <summary>
    /// 8-direction BFS distance to a goal (diagonal cost 1, 공통 약속 "걸음 거리"). Reusable buffer: one instance per grid size,
    /// <see cref="Compute"/> overwrites the previous result. Cells not reached (or outside the grid) read <see cref="Unreachable"/>.
    /// <para>Performance (SPIRITDEPTHS-027, ARCHITECTURE §11): a computation does not clear the whole buffer — every cell it
    /// looks at is stamped with the computation's generation and cells without the current stamp read
    /// <see cref="Unreachable"/>. Each cell's passability is evaluated at most once per computation (the callbacks are pure
    /// predicates of the current state), so the number of callback invocations is not part of the contract; the distances
    /// are exactly those of a plain BFS.</para>
    /// </summary>
    public sealed class DistanceField
    {
        public const int Unreachable = int.MaxValue;

        // Neighbour offsets in the fixed direction order (N, NE, E, SE, S, SW, W, NW). Per instance (built once in the
        // constructor) rather than static: CODING_CONVENTION §1.4 allows static fields only for immutable values.
        private readonly int[] _dx;
        private readonly int[] _dy;
        private readonly int[] _dist;
        private readonly int[] _queue;
        // _mark[i] == _gen ⇔ cell i was evaluated by the current computation (its _dist entry is then valid: a distance or
        // Unreachable for a rejected cell). Any other mark reads Unreachable.
        private readonly int[] _mark;
        private int _gen;

        public DistanceField(int width, int height)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            Width = width;
            Height = height;
            _dist = new int[checked(width * height)];
            _queue = new int[_dist.Length];
            _mark = new int[_dist.Length];
            _dx = BuildOffsets(true);
            _dy = BuildOffsets(false);
            _gen = 1; // marks are 0 ≠ _gen: before the first computation every cell reads Unreachable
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
            Run(goal, Mode.Predicate, null, passable, -1, stopWhenReached);
        }

        /// <summary>Distance from the goal to <paramref name="p"/>; outside the grid → <see cref="Unreachable"/>.</summary>
        public int this[Pos p]
        {
            get
            {
                if (p.X < 0 || p.Y < 0 || p.X >= Width || p.Y >= Height) return Unreachable;
                int i = p.Y * Width + p.X;
                return _mark[i] == _gen ? _dist[i] : Unreachable;
            }
        }

        /// <summary>
        /// StepPlanner form (no closure allocation): passable(p) = p == mover || (terrain passable && !blocked(p)).
        /// Stops after the layer d(mover) + 1.
        /// </summary>
        internal void ComputeForStep(TileGrid grid, Pos goal, Func<Pos, bool> blocked, Pos mover)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (blocked == null) throw new ArgumentNullException(nameof(blocked));
            CheckSize(grid);
            int moverIndex = InBounds(mover) ? mover.Y * Width + mover.X : -1;
            Run(goal, Mode.Step, grid, blocked, moverIndex, mover);
        }

        /// <summary>Walking-distance form: only Wall and SecretDoor (hidden secret door) block (공통 약속 "걸음 거리").</summary>
        internal void ComputeWalk(TileGrid grid, Pos goal, Pos? stopWhenReached)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            CheckSize(grid);
            Run(goal, Mode.Walk, grid, null, -1, stopWhenReached);
        }

        /// <summary>Test hook: the current generation stamp (set near int.MaxValue to exercise the wrap-around).
        /// Setting it clears every mark (every cell then reads Unreachable); values below 1 are rejected.</summary>
        internal int GenerationForTests
        {
            get => _gen;
            set
            {
                if (value < 1) throw new ArgumentOutOfRangeException(nameof(value));
                Array.Clear(_mark, 0, _mark.Length);
                _gen = value;
            }
        }

        /// <summary>Test hook: jumps the generation stamp without clearing the marks, so marks of earlier (low-generation)
        /// computations stay behind as they would after ~2^31 real computations. Only for values above every existing mark
        /// (the current generation or more); values below 1 are rejected.</summary>
        internal void JumpGenerationKeepingMarksForTests(int value)
        {
            if (value < _gen) throw new ArgumentOutOfRangeException(nameof(value), "must not go below the current generation " + _gen);
            _gen = value;
        }

        private enum Mode
        {
            /// <summary>passable(p) of <see cref="Compute"/>.</summary>
            Predicate,
            /// <summary>Tiles.Passable(grid[p]).</summary>
            Walk,
            /// <summary>p == mover || (Tiles.Passable(grid[p]) && !blocked(p)).</summary>
            Step,
        }

        private void CheckSize(TileGrid grid)
        {
            if (grid.Width != Width || grid.Height != Height)
                throw new ArgumentException("grid " + grid.Width + "x" + grid.Height + " != field " + Width + "x" + Height, nameof(grid));
        }

        private bool InBounds(Pos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        /// <summary>Starts a new computation: every cell reads Unreachable until stamped.</summary>
        private void NextGeneration()
        {
            if (_gen == int.MaxValue)
            {
                Array.Clear(_mark, 0, _mark.Length);
                _gen = 0;
            }
            _gen++;
        }

        /// <summary>
        /// Plain BFS from <paramref name="goal"/>. <paramref name="fn"/> = passable (Predicate) or blocked (Step).
        /// stopLayer = d(stop) + 1: cells of that distance are still assigned, but not expanded.
        /// </summary>
        private void Run(Pos goal, Mode mode, TileGrid grid, Func<Pos, bool> fn, int moverIndex, Pos? stopWhenReached)
        {
            NextGeneration();
            if (!InBounds(goal)) return;
            int width = Width;
            int height = Height;
            int gen = _gen;
            int[] dist = _dist;
            int[] mark = _mark;
            int[] queue = _queue;
            int[] dx = _dx;
            int[] dy = _dy;
            int head = 0;
            int tail = 0;
            int g = goal.Y * width + goal.X;
            dist[g] = 0;
            mark[g] = gen;
            queue[tail++] = g;
            int stopLayer = Unreachable;
            bool haveStop = stopWhenReached.HasValue && InBounds(stopWhenReached.Value);
            int stopIndex = haveStop ? stopWhenReached.Value.Y * width + stopWhenReached.Value.X : -1;
            if (stopIndex == g) stopLayer = 1;
            while (head < tail)
            {
                int cur = queue[head++];
                int d = dist[cur];
                if (d >= stopLayer) break;
                int cx = cur % width;
                int cy = cur / width;
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + dx[k];
                    int ny = cy + dy[k];
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    int n = ny * width + nx;
                    if (mark[n] == gen) continue; // already assigned or already rejected in this computation
                    mark[n] = gen;
                    bool ok;
                    switch (mode)
                    {
                        case Mode.Walk:
                            ok = Tiles.Passable(grid[new Pos(nx, ny)]);
                            break;
                        case Mode.Step:
                            ok = n == moverIndex || (Tiles.Passable(grid[new Pos(nx, ny)]) && !fn(new Pos(nx, ny)));
                            break;
                        default:
                            ok = fn(new Pos(nx, ny));
                            break;
                    }
                    if (!ok)
                    {
                        dist[n] = Unreachable;
                        continue;
                    }
                    dist[n] = d + 1;
                    queue[tail++] = n;
                    if (n == stopIndex) stopLayer = d + 2;
                }
            }
        }

        private static int[] BuildOffsets(bool x)
        {
            var a = new int[8];
            for (int k = 0; k < 8; k++) a[k] = x ? Dirs.Dx(Dirs.All[k]) : Dirs.Dy(Dirs.All[k]);
            return a;
        }
    }
}
