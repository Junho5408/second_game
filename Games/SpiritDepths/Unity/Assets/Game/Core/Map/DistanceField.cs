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
    /// <para>SPIRITDEPTHS-033 (AD-44): the buffer also keeps two workspaces of the same kind — a terrain snapshot (walking
    /// components per grid object and <see cref="TileGrid.Version"/>, for <see cref="WalkCandidateCount"/> and the snapshot
    /// BFS) and a blocked-cell snapshot (<see cref="BeginBlockedSnapshot"/>). Both only answer what the plain computation
    /// would answer, faster; neither is state. (A grid whose Version wrapped around after 2^32 SetTile calls is not
    /// considered.)</para>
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

        // ---- terrain snapshot (SPIRITDEPTHS-033): walking components of one grid at one TileGrid.Version ----
        // Built on first use and rebuilt whenever the grid object or its Version differs (every SetTile bumps Version), so
        // it always describes the grid's current terrain. Not state: never saved, not in the fingerprint.
        // _comp[i] = walking component of cell i (8-neighbour connectivity over Tiles.Passable cells), NotPassable for walls
        // and hidden secret doors. _compFloorCells holds the floor-like passable cells grouped by component, each group in
        // ascending index = (y, x) order; group c is [_compFloorStart[c], _compFloorStart[c + 1]).
        private const int NotPassable = -1;
        private int[] _comp;
        private int[] _compFloorStart;
        private int[] _compFloorCells;
        private TileGrid _terrainGrid;
        private int _terrainVersion;

        // ---- blocked-cell snapshot (SPIRITDEPTHS-033): _marked[i] == _markedGen ⇔ cell i marked since BeginBlockedSnapshot ----
        private int[] _marked;
        private int _markedGen;
        private TileGrid _snapshotGrid;
        private Func<Pos, bool> _snapshotBlocked;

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
            if (ReferenceEquals(blocked, _snapshotBlocked) && ReferenceEquals(grid, _snapshotGrid))
            {
                // Our own snapshot function on its own grid (SPIRITDEPTHS-033): read the same answers from the arrays instead
                // of calling it per cell. EnsureTerrain first — it uses _queue, so not inside Run.
                EnsureTerrain(grid);
                Run(goal, Mode.StepSnapshot, grid, null, moverIndex, mover);
                return;
            }
            Run(goal, Mode.Step, grid, blocked, moverIndex, mover);
        }

        /// <summary>
        /// Starts a blocked-cell snapshot for "한 칸 다가가기" on <paramref name="grid"/> (SPIRITDEPTHS-033, AD-44 ①) and returns
        /// its function: blocked(p) = p outside the grid, or Tiles.Passable(grid[p]) is false (read live), or p was marked by
        /// <see cref="MarkBlocked"/> since this call. The caller marks the cells it wants blocked (the wild policy, AD-09:
        /// every creature other than the mover), then passes the function to <see cref="StepPlanner.Next"/> with this buffer.
        /// <see cref="ComputeForStep"/> recognises the function (same object, same grid) and reads the marks and the terrain
        /// snapshot directly instead of calling it per cell — same answers, so the same distances.
        /// <para>The marks are a snapshot: valid until the next call of this method; nothing may move in between. The returned
        /// function is created once per buffer (no allocation per call).</para>
        /// </summary>
        internal Func<Pos, bool> BeginBlockedSnapshot(TileGrid grid)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            CheckSize(grid);
            if (_marked == null) _marked = new int[_dist.Length];
            if (_markedGen == int.MaxValue)
            {
                Array.Clear(_marked, 0, _marked.Length);
                _markedGen = 0;
            }
            _markedGen++;
            _snapshotGrid = grid;
            if (_snapshotBlocked == null) _snapshotBlocked = SnapshotBlocked;
            return _snapshotBlocked;
        }

        /// <summary>Marks <paramref name="p"/> blocked in the current snapshot (<see cref="BeginBlockedSnapshot"/>). Cells
        /// outside the grid are ignored (they are blocked anyway).</summary>
        internal void MarkBlocked(Pos p)
        {
            if (_marked == null) throw new InvalidOperationException("BeginBlockedSnapshot first");
            if (InBounds(p)) _marked[p.Y * Width + p.X] = _markedGen;
        }

        private bool SnapshotBlocked(Pos p)
        {
            TileGrid g = _snapshotGrid;
            if (!g.InBounds(p) || !Tiles.Passable(g[p])) return true;
            return _marked[p.Y * Width + p.X] == _markedGen;
        }

        /// <summary>Walking-distance form: only Wall and SecretDoor (hidden secret door) block (공통 약속 "걸음 거리").</summary>
        internal void ComputeWalk(TileGrid grid, Pos goal, Pos? stopWhenReached)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            CheckSize(grid);
            Run(goal, Mode.Walk, grid, null, -1, stopWhenReached);
        }

        /// <summary>
        /// R-017 돌아다님 candidates without a search (SPIRITDEPTHS-033, AD-44 ②): the number of floor-like cells other than
        /// <paramref name="from"/> with a finite walking distance from <paramref name="from"/> — exactly the cells
        /// <see cref="ComputeWalk"/>(grid, from, null) reaches, filtered by <see cref="Tiles.IsFloorLike"/> and ≠ from.
        /// From outside the grid → 0 (ComputeWalk reaches nothing). From an impassable cell (wall, hidden secret door — no
        /// creature stands there) → −1: not answered here, the caller runs the BFS. Uses the terrain snapshot (rebuilt only
        /// when the grid or its Version changed); no allocation after the first call per grid size.
        /// </summary>
        internal int WalkCandidateCount(TileGrid grid, Pos from)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            CheckSize(grid);
            if (!InBounds(from)) return 0;
            EnsureTerrain(grid);
            int i = from.Y * Width + from.X;
            int c = _comp[i];
            if (c == NotPassable) return -1;
            int count = _compFloorStart[c + 1] - _compFloorStart[c];
            return Tiles.IsFloorLike(grid[from]) ? count - 1 : count;
        }

        /// <summary>
        /// The <paramref name="k"/>-th (0-based, (y, x) order) of the <see cref="WalkCandidateCount"/> cells. Requires
        /// 0 ≤ k &lt; WalkCandidateCount(grid, from) (otherwise <see cref="ArgumentOutOfRangeException"/>).
        /// </summary>
        internal Pos WalkCandidateAt(TileGrid grid, Pos from, int k)
        {
            int count = WalkCandidateCount(grid, from);
            if (k < 0 || k >= count) throw new ArgumentOutOfRangeException(nameof(k), "candidate " + k + " of " + count);
            int self = from.Y * Width + from.X;
            int c = _comp[self];
            int lo = _compFloorStart[c];
            int hi = _compFloorStart[c + 1];
            // The group is sorted; `from` is in it iff it is floor-like. Skip it: candidates before it keep their place,
            // the ones after it move down by one.
            if (Tiles.IsFloorLike(grid[from]))
            {
                int at = Array.BinarySearch(_compFloorCells, lo, hi - lo, self);
                if (k >= at - lo) k++;
            }
            int cell = _compFloorCells[lo + k];
            return new Pos(cell % Width, cell / Width);
        }

        /// <summary>Test hook: the terrain snapshot was (re)built for this grid object at its current Version.</summary>
        internal bool TerrainSnapshotCurrentForTests(TileGrid grid) =>
            grid != null && ReferenceEquals(grid, _terrainGrid) && grid.Version == _terrainVersion;

        /// <summary>Test hook: the current generation stamp. Setting it clears every mark first (every cell then reads
        /// Unreachable) and rejects values below 1 (<see cref="ArgumentOutOfRangeException"/>). Because it clears the marks it
        /// only places the counter (e.g. near int.MaxValue so the next computations wrap around); it cannot leave old
        /// low-generation marks behind — the wrap-around's own clearing is exercised with
        /// <see cref="JumpGenerationKeepingMarksForTests"/> (review 027 W-02, SPIRITDEPTHS-031).</summary>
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
        /// computations stay behind as they would after ~2^31 real computations. Values below the current generation are
        /// rejected (<see cref="ArgumentOutOfRangeException"/>) — every existing mark is at most the current generation, so an
        /// accepted value never makes an old mark read as current.</summary>
        internal void JumpGenerationKeepingMarksForTests(int value)
        {
            if (value < _gen) throw new ArgumentOutOfRangeException(nameof(value), "must not go below the current generation " + _gen);
            _gen = value;
        }

        /// <summary>Test hook: the blocked-snapshot generation (set near int.MaxValue to exercise the wrap-around; clears the
        /// marks). Values below 1 are rejected.</summary>
        internal int BlockedSnapshotGenerationForTests
        {
            get => _markedGen;
            set
            {
                if (value < 1) throw new ArgumentOutOfRangeException(nameof(value));
                if (_marked == null) _marked = new int[_dist.Length];
                Array.Clear(_marked, 0, _marked.Length);
                _markedGen = value;
            }
        }

        private enum Mode
        {
            /// <summary>passable(p) of <see cref="Compute"/>.</summary>
            Predicate,
            /// <summary>Tiles.Passable(grid[p]).</summary>
            Walk,
            /// <summary>p == mover || (Tiles.Passable(grid[p]) && !blocked(p)).</summary>
            Step,
            /// <summary><see cref="Step"/> with blocked = the snapshot function: p == mover || (terrain snapshot passable &&
            /// not marked). Terrain snapshot current (EnsureTerrain) — the same answers as Step.</summary>
            StepSnapshot,
        }

        private void CheckSize(TileGrid grid)
        {
            if (grid.Width != Width || grid.Height != Height)
                throw new ArgumentException("grid " + grid.Width + "x" + grid.Height + " != field " + Width + "x" + Height, nameof(grid));
        }

        private bool InBounds(Pos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        /// <summary>
        /// Makes the terrain snapshot describe <paramref name="grid"/> as it is now: nothing to do when it was built for the
        /// same object at the same <see cref="TileGrid.Version"/>, otherwise a full rebuild (component labelling by BFS over
        /// Tiles.Passable cells with the same 8 neighbours as <see cref="ComputeWalk"/>, then a counting sort of the floor-like
        /// cells by component). Uses <c>_queue</c> as scratch, so it must not run inside <see cref="Run"/>.
        /// </summary>
        private void EnsureTerrain(TileGrid grid)
        {
            if (ReferenceEquals(grid, _terrainGrid) && grid.Version == _terrainVersion) return;
            int cells = _dist.Length;
            if (_comp == null)
            {
                _comp = new int[cells];
                _compFloorStart = new int[cells + 1];
                _compFloorCells = new int[cells];
            }
            int width = Width;
            int height = Height;
            const int Unlabelled = -2;
            for (int i = 0; i < cells; i++) _comp[i] = Tiles.Passable(grid[new Pos(i % width, i / width)]) ? Unlabelled : NotPassable;
            int components = 0;
            int[] queue = _queue;
            for (int s = 0; s < cells; s++)
            {
                if (_comp[s] != Unlabelled) continue;
                int id = components++;
                int head = 0;
                int tail = 0;
                _comp[s] = id;
                queue[tail++] = s;
                while (head < tail)
                {
                    int cur = queue[head++];
                    int cx = cur % width;
                    int cy = cur / width;
                    for (int k = 0; k < 8; k++)
                    {
                        int nx = cx + _dx[k];
                        int ny = cy + _dy[k];
                        if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                        int n = ny * width + nx;
                        if (_comp[n] != Unlabelled) continue;
                        _comp[n] = id;
                        queue[tail++] = n;
                    }
                }
            }
            // Counting sort of the floor-like cells by component; scanning in index order keeps each group in (y, x) order.
            Array.Clear(_compFloorStart, 0, components + 1);
            for (int i = 0; i < cells; i++)
            {
                if (_comp[i] != NotPassable && Tiles.IsFloorLike(grid[new Pos(i % width, i / width)])) _compFloorStart[_comp[i] + 1]++;
            }
            for (int c = 0; c < components; c++) _compFloorStart[c + 1] += _compFloorStart[c];
            for (int i = 0; i < cells; i++) queue[i] = 0; // per-component fill cursor (offset within the group)
            for (int i = 0; i < cells; i++)
            {
                int c = _comp[i];
                if (c == NotPassable || !Tiles.IsFloorLike(grid[new Pos(i % width, i / width)])) continue;
                _compFloorCells[_compFloorStart[c] + queue[c]++] = i;
            }
            _terrainGrid = grid;
            _terrainVersion = grid.Version;
        }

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
            int[] comp = _comp;
            int[] marked = _marked;
            int markedGen = _markedGen;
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
                        case Mode.StepSnapshot:
                            ok = n == moverIndex || (comp[n] != NotPassable && marked[n] != markedGen);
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
