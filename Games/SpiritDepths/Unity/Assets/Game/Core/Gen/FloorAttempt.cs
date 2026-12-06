using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// One generation attempt of a normal floor (R-020). Every roll comes from the attempt's Gen stream (R-001); the run's
    /// generation state is a clone that the caller keeps only when the attempt passes <see cref="FloorConstraints"/> (AD-03).
    /// <para><b>① Room list</b> (rooms order = diagnostics order): entrance, exit (endRoomMin..endRoomMax per side), normal rooms
    /// (roomMin..roomMax, type = region room deck draw), special rooms (type = special deck draw), secret room (d100 ≤
    /// secretRoomPct, only rolled when the percentage is above 0).</para>
    /// <para><b>② Layout</b>: the rooms sit in 2 or 3 horizontal rows (≤ 4 per row) separated by ≥ 1-cell streets. Entrance and
    /// exit are at opposite ends (entrance at the left end of a row and exit at the right end of a row, or mirrored) with no
    /// margin on that side, so the stairs are ≥ 27 columns apart. A secret room takes another row end; special rooms are never
    /// beside the entrance in its row. Sizes shrink (largest first) until the rows fit 40×30. Corridors join row neighbours
    /// (through the street between them) and rooms of neighbouring rows whose interiors overlap in x (straight down the
    /// street); this keeps every corridor apart from every other corridor and door. A random spanning tree over these
    /// connections (entrance–special excluded) + 1..2 extra connections (≥ 1 loop), and one corridor from the secret room
    /// to a neighbour with the secret door on the secret room's wall. Arrival = uniform entrance cell, down stairs = uniform
    /// exit cell at walking distance ≥ minStairsWalk.</para>
    /// <para><b>③ Paint</b>: room painters in room order, then traps (cell, trap deck draw, hidden d100 ≤ hiddenTrapPct; floor
    /// cells farther than trapClearance from stairs and doors, not in the secret room), items (guarantees → floor fruit →
    /// lamp → random 3..4 → special/secret extras; one item per cell, never on traps; guarantees/fruit/lamp/random outside the
    /// secret room), wilds (initial: species = spawn deck draw, level = floor range, cell, sleeping on d100 ≤ sleepPct, else
    /// wandering; then nest wilds and vault guardians, sleeping, level = levelMax + levelBonus) on room cells at walking
    /// distance ≥ minWildWalk from the arrival.</para>
    /// </summary>
    internal sealed class FloorAttempt
    {
        private const int MaxPerRow = 4;
        private const int MinRows = 2;
        private const int MinLoops = 1;
        private const int MaxLoops = 2;

        private readonly World _w;
        private readonly ContentDb _db;
        private readonly FloorDef _def;
        private readonly LayoutDef _lay;
        private readonly GenState _gen;
        private readonly GenState _start;
        private readonly RngStream _rng;
        private readonly Deck _spawn;
        private readonly RoomPainterCatalog _painters;
        private readonly List<PlanRoom> _rooms = new List<PlanRoom>();
        private readonly List<TrapPlan> _traps = new List<TrapPlan>();
        private readonly List<ItemPlacement> _items = new List<ItemPlacement>();
        private readonly List<WildPlan> _wilds = new List<WildPlan>();
        private TileGrid _grid;
        private bool[] _itemAt;
        private bool[] _wildAt;
        private Pos _arrival;
        private Pos _stairs;
        private int _secretExtraKnots;
        private int _rowCount;
        private int[] _rowSizes;

        internal FloorAttempt(World w, FloorDef def, GenState gen, GenState start, RngStream rng, Deck spawn, RoomPainterCatalog painters)
        {
            _w = w;
            _db = w.Content;
            _def = def;
            _lay = _db.Layout;
            _gen = gen;
            _start = start;
            _rng = rng;
            _spawn = spawn;
            _painters = painters;
        }

        /// <summary>The floor when <see cref="Run"/> returned true.</summary>
        internal FloorState Floor { get; private set; }

        /// <summary>The wilds to create when the attempt is kept (initial → nest → vault).</summary>
        internal IReadOnlyList<WildPlan> Wilds => _wilds;

        /// <summary>Why the attempt was dropped (first constraint violation or layout dead end); null on success.</summary>
        internal string Failure { get; private set; }

        internal bool Run()
        {
            MakeRooms();
            if (!AssignSlots() || !FitSizes()) return false;
            PlaceRows();
            List<Link> links = ChooseLinks();
            if (links == null) return false;
            if (!Carve(links) || !PlaceStairs()) return false;
            Paint();
            DistanceField walk = WalkFromArrival();
            if (!PlaceTraps() || !PlaceItems() || !PlaceWilds(walk)) return false;
            Floor = BuildFloorState();
            var cells = new List<Pos>(_wilds.Count);
            for (int i = 0; i < _wilds.Count; i++) cells.Add(_wilds[i].Cell);
            var errors = new List<string>();
            FloorConstraints.CheckNormal(_db, Floor, cells, errors);
            if (errors.Count > 0) return Fail(errors[0]);
            return true;
        }

        // ---------------------------------------------------------------- ① room list

        private void MakeRooms()
        {
            Deck roomDeck = RegionDeck(_gen.RoomDecks, "room");
            AddRoom(RoomRole.Entrance, RoomPainterCatalog.Empty, _lay.EndRoomMin, _lay.EndRoomMax);
            AddRoom(RoomRole.Exit, RoomPainterCatalog.Empty, _lay.EndRoomMin, _lay.EndRoomMax);
            for (int i = 0; i < _def.NormalRooms; i++) AddRoom(RoomRole.Normal, roomDeck.Draw(_rng), _lay.RoomMin, _lay.RoomMax);
            for (int i = 0; i < _def.SpecialRooms; i++) AddRoom(RoomRole.Special, _gen.SpecialRoomDeck.Draw(_rng), _lay.RoomMin, _lay.RoomMax);
            if (_def.SecretRoomPct > 0 && _rng.Chance(_def.SecretRoomPct)) AddRoom(RoomRole.Secret, RoomPainterCatalog.Secret, _lay.RoomMin, _lay.RoomMax);
        }

        private void AddRoom(RoomRole role, string typeId, int min, int max)
        {
            int w = min + _rng.Below(max - min + 1);
            int h = min + _rng.Below(max - min + 1);
            _rooms.Add(new PlanRoom(role, typeId, w, h, min));
        }

        private Deck RegionDeck(IReadOnlyDictionary<string, Deck> decks, string what)
        {
            if (decks.TryGetValue(_def.RegionId, out Deck d)) return d;
            throw new InvalidOperationException("no " + what + " deck for region " + _def.RegionId + " (SetupRun not called?)");
        }

        // ---------------------------------------------------------------- ② layout

        /// <summary>Rows and slots: entrance/exit at opposite row ends, secret at another row end, special not beside the
        /// entrance, normal rooms on the remaining slots (uniform picks).</summary>
        private bool AssignSlots()
        {
            int n = _rooms.Count;
            _rowCount = Math.Max(MinRows, (n + MaxPerRow - 1) / MaxPerRow);
            _rowSizes = new int[_rowCount];
            int baseSize = n / _rowCount;
            int extra = n % _rowCount;
            var order = new List<int>(_rowCount);
            for (int r = 0; r < _rowCount; r++) order.Add(r);
            Shuffle(order);
            for (int i = 0; i < _rowCount; i++) _rowSizes[order[i]] = baseSize + (i < extra ? 1 : 0);
            for (int r = 0; r < _rowCount; r++)
            {
                if (_rowSizes[r] < 1) return Fail("layout: an empty row");
            }

            var free = new List<long>();
            for (int r = 0; r < _rowCount; r++)
            {
                for (int s = 0; s < _rowSizes[r]; s++) free.Add(SlotKey(r, s));
            }
            bool entranceLeft = _rng.Below(2) == 0;
            int eRow = _rng.Below(_rowCount);
            int eSlot = entranceLeft ? 0 : _rowSizes[eRow] - 1;
            int xRow = _rng.Below(_rowCount);
            int xSlot = entranceLeft ? _rowSizes[xRow] - 1 : 0;
            if (eRow == xRow && eSlot == xSlot) return Fail("layout: entrance and exit share the only slot of a row");
            Put(Find(RoomRole.Entrance), eRow, eSlot, free);
            Put(Find(RoomRole.Exit), xRow, xSlot, free);

            for (int i = 0; i < _rooms.Count; i++)
            {
                if (_rooms[i].Role != RoomRole.Secret) continue;
                var ends = new List<long>();
                for (int r = 0; r < _rowCount; r++)
                {
                    AddIfFree(ends, free, SlotKey(r, 0));
                    AddIfFree(ends, free, SlotKey(r, _rowSizes[r] - 1));
                }
                if (ends.Count == 0) return Fail("layout: no row end left for the secret room");
                long k = ends[_rng.Below(ends.Count)];
                Put(_rooms[i], (int)(k >> 32), (int)k, free);
            }
            for (int i = 0; i < _rooms.Count; i++)
            {
                if (_rooms[i].Role != RoomRole.Special) continue;
                var ok = new List<long>();
                for (int j = 0; j < free.Count; j++)
                {
                    int r = (int)(free[j] >> 32);
                    int s = (int)free[j];
                    if (r == eRow && Math.Abs(s - eSlot) == 1) continue; // R-020: no corridor between entrance and special
                    ok.Add(free[j]);
                }
                if (ok.Count == 0) ok.AddRange(free);
                if (ok.Count == 0) return Fail("layout: no slot for the special room");
                long k = ok[_rng.Below(ok.Count)];
                Put(_rooms[i], (int)(k >> 32), (int)k, free);
            }
            for (int i = 0; i < _rooms.Count; i++)
            {
                if (_rooms[i].Role != RoomRole.Normal) continue;
                if (free.Count == 0) return Fail("layout: no slot for a normal room");
                long k = free[_rng.Below(free.Count)];
                Put(_rooms[i], (int)(k >> 32), (int)k, free);
            }
            return true;
        }

        private static long SlotKey(int row, int slot) => ((long)row << 32) | (uint)slot;

        private static void AddIfFree(List<long> list, List<long> free, long key)
        {
            if (free.Contains(key) && !list.Contains(key)) list.Add(key);
        }

        private static void Put(PlanRoom room, int row, int slot, List<long> free)
        {
            room.Row = row;
            room.Slot = slot;
            free.Remove(SlotKey(row, slot));
        }

        private PlanRoom Find(RoomRole role)
        {
            for (int i = 0; i < _rooms.Count; i++)
            {
                if (_rooms[i].Role == role) return _rooms[i];
            }
            throw new InvalidOperationException("no " + role + " room");
        }

        /// <summary>Shrinks rooms until each row fits the map width (rings + 1-cell streets) and the rows fit its height.</summary>
        private bool FitSizes()
        {
            for (int r = 0; r < _rowCount; r++)
            {
                List<PlanRoom> row = Row(r);
                while (RowWidth(row) > _lay.MapWidth)
                {
                    PlanRoom widest = null;
                    for (int i = 0; i < row.Count; i++)
                    {
                        if (row[i].W > row[i].MinSize && (widest == null || row[i].W > widest.W)) widest = row[i];
                    }
                    if (widest == null) return Fail("layout: row " + r + " does not fit the map width");
                    widest.W--;
                }
            }
            while (true)
            {
                int total = _rowCount - 1;
                int tallest = 0;
                int tallestH = -1;
                for (int r = 0; r < _rowCount; r++)
                {
                    int h = RowHeight(r);
                    total += h;
                    if (h > tallestH)
                    {
                        tallestH = h;
                        tallest = r;
                    }
                }
                if (total <= _lay.MapHeight) return true;
                List<PlanRoom> row = Row(tallest);
                for (int i = 0; i < row.Count; i++)
                {
                    if (row[i].RingH != tallestH) continue;
                    if (row[i].H <= row[i].MinSize) return Fail("layout: rows do not fit the map height");
                    row[i].H--;
                }
            }
        }

        private List<PlanRoom> Row(int r)
        {
            var row = new List<PlanRoom>();
            for (int s = 0; s < _rowSizes[r]; s++)
            {
                for (int i = 0; i < _rooms.Count; i++)
                {
                    if (_rooms[i].Row == r && _rooms[i].Slot == s) row.Add(_rooms[i]);
                }
            }
            return row;
        }

        private static int RowWidth(List<PlanRoom> row)
        {
            int w = row.Count - 1;
            for (int i = 0; i < row.Count; i++) w += row[i].RingW;
            return w;
        }

        private int RowHeight(int r)
        {
            int h = 0;
            for (int i = 0; i < _rooms.Count; i++)
            {
                if (_rooms[i].Row == r && _rooms[i].RingH > h) h = _rooms[i].RingH;
            }
            return h;
        }

        /// <summary>Slack spread over margins and streets (one Below roll per spare cell); rooms at a random offset in their row
        /// band. The entrance/exit side of a row gets no margin.</summary>
        private void PlaceRows()
        {
            var heights = new int[_rowCount];
            int used = _rowCount - 1;
            for (int r = 0; r < _rowCount; r++)
            {
                heights[r] = RowHeight(r);
                used += heights[r];
            }
            int[] vGaps = Spread(_lay.MapHeight - used, _rowCount + 1, null);
            int top = vGaps[0];
            for (int r = 0; r < _rowCount; r++)
            {
                List<PlanRoom> row = Row(r);
                var allowed = new bool[row.Count + 1];
                for (int g = 0; g <= row.Count; g++) allowed[g] = true;
                if (IsEnd(row[0])) allowed[0] = false;
                if (IsEnd(row[row.Count - 1])) allowed[row.Count] = false;
                int[] hGaps = Spread(_lay.MapWidth - RowWidth(row), row.Count + 1, allowed);
                int x = hGaps[0];
                for (int s = 0; s < row.Count; s++)
                {
                    PlanRoom room = row[s];
                    room.X = x + 1;
                    room.Y = top + _rng.Below(heights[r] - room.RingH + 1) + 1;
                    x += room.RingW + 1 + hGaps[s + 1];
                }
                top += heights[r] + 1 + vGaps[r + 1];
            }
        }

        private static bool IsEnd(PlanRoom room) => room.Role == RoomRole.Entrance || room.Role == RoomRole.Exit;

        private int[] Spread(int slack, int gaps, bool[] allowed)
        {
            var result = new int[gaps];
            var pool = new List<int>(gaps);
            for (int g = 0; g < gaps; g++)
            {
                if (allowed == null || allowed[g]) pool.Add(g);
            }
            if (pool.Count == 0)
            {
                for (int g = 0; g < gaps; g++) pool.Add(g);
            }
            for (int i = 0; i < slack; i++) result[pool[_rng.Below(pool.Count)]]++;
            return result;
        }

        // ---------------------------------------------------------------- connections

        private sealed class Link
        {
            internal Link(PlanRoom a, PlanRoom b, bool vertical)
            {
                A = a;
                B = b;
                Vertical = vertical;
            }

            /// <summary>Left room (horizontal) or upper room (vertical).</summary>
            internal PlanRoom A { get; }

            internal PlanRoom B { get; }

            internal bool Vertical { get; }
        }

        /// <summary>Spanning tree + loops among the non-secret rooms, then the secret room's single corridor (last).
        /// null = no connected layout or no loop possible (attempt dropped).</summary>
        private List<Link> ChooseLinks()
        {
            var candidates = new List<Link>();
            for (int r = 0; r < _rowCount; r++)
            {
                List<PlanRoom> row = Row(r);
                for (int s = 0; s + 1 < row.Count; s++) candidates.Add(new Link(row[s], row[s + 1], false));
            }
            for (int r = 0; r + 1 < _rowCount; r++)
            {
                List<PlanRoom> upper = Row(r);
                List<PlanRoom> lower = Row(r + 1);
                for (int i = 0; i < upper.Count; i++)
                {
                    for (int j = 0; j < lower.Count; j++)
                    {
                        if (OverlapLo(upper[i], lower[j], true) <= OverlapHi(upper[i], lower[j], true)) candidates.Add(new Link(upper[i], lower[j], true));
                    }
                }
            }
            var main = new List<Link>();
            var secret = new List<Link>();
            for (int i = 0; i < candidates.Count; i++)
            {
                Link l = candidates[i];
                if (l.A.Role == RoomRole.Secret || l.B.Role == RoomRole.Secret)
                {
                    if (l.A.Role != l.B.Role) secret.Add(l);
                    continue;
                }
                if (IsPair(l, RoomRole.Entrance, RoomRole.Special)) continue; // R-020
                main.Add(l);
            }
            Shuffle(main);
            var parent = new int[_rooms.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            var chosen = new List<Link>();
            var leftovers = new List<Link>();
            for (int i = 0; i < main.Count; i++)
            {
                int a = Root(parent, _rooms.IndexOf(main[i].A));
                int b = Root(parent, _rooms.IndexOf(main[i].B));
                if (a == b)
                {
                    leftovers.Add(main[i]);
                    continue;
                }
                parent[a] = b;
                chosen.Add(main[i]);
            }
            int rootOfEntrance = Root(parent, _rooms.IndexOf(Find(RoomRole.Entrance)));
            for (int i = 0; i < _rooms.Count; i++)
            {
                if (_rooms[i].Role == RoomRole.Secret) continue;
                if (Root(parent, i) != rootOfEntrance)
                {
                    Fail("layout: rooms are not connected");
                    return null;
                }
            }
            if (leftovers.Count == 0)
            {
                Fail("layout: no extra connection for a loop");
                return null;
            }
            int loops = MinLoops + _rng.Below(MaxLoops - MinLoops + 1);
            for (int i = 0; i < loops && i < leftovers.Count; i++) chosen.Add(leftovers[i]);
            bool hasSecret = false;
            for (int i = 0; i < _rooms.Count; i++) hasSecret |= _rooms[i].Role == RoomRole.Secret;
            if (hasSecret)
            {
                if (secret.Count == 0)
                {
                    Fail("layout: the secret room has no neighbour");
                    return null;
                }
                chosen.Add(secret[_rng.Below(secret.Count)]);
            }
            return chosen;
        }

        private static bool IsPair(Link l, RoomRole x, RoomRole y) =>
            (l.A.Role == x && l.B.Role == y) || (l.A.Role == y && l.B.Role == x);

        private static int Root(int[] parent, int i)
        {
            while (parent[i] != i) i = parent[i] = parent[parent[i]];
            return i;
        }

        /// <summary>Overlap of the interiors along x (vertical link) or y (horizontal link).</summary>
        private static int OverlapLo(PlanRoom a, PlanRoom b, bool alongX) => alongX ? Math.Max(a.X, b.X) : Math.Max(a.Y, b.Y);

        private static int OverlapHi(PlanRoom a, PlanRoom b, bool alongX) =>
            alongX ? Math.Min(a.X + a.W - 1, b.X + b.W - 1) : Math.Min(a.Y + a.H - 1, b.Y + b.H - 1);

        // ---------------------------------------------------------------- carving

        /// <summary>Rooms, then the links in order. A door never touches another door, not even diagonally at a room corner
        /// (review fix pass 1: two corner doors would let a walker step from one corridor into another without entering the
        /// room, merging corridors). No allowed door position → the attempt is dropped.</summary>
        private bool Carve(List<Link> links)
        {
            _grid = new TileGrid(_lay.MapWidth, _lay.MapHeight, Tile.Wall);
            for (int i = 0; i < _rooms.Count; i++)
            {
                PlanRoom r = _rooms[i];
                for (int y = r.Y; y < r.Y + r.H; y++)
                {
                    for (int x = r.X; x < r.X + r.W; x++) _grid.SetTile(new Pos(x, y), Tile.Floor);
                }
            }
            // vertical links first: their door column is limited to the x overlap, horizontal links can move along a whole wall
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < links.Count; i++)
                {
                    if (links[i].Vertical != (pass == 0)) continue;
                    if (!CarveLink(links[i])) return Fail("layout: no door position away from the other doors");
                }
            }
            return true;
        }

        private bool CarveLink(Link l)
        {
            PlanRoom a = l.A;
            PlanRoom b = l.B;
            var options = new List<int>();
            if (l.Vertical)
            {
                for (int x = OverlapLo(a, b, true); x <= OverlapHi(a, b, true); x++)
                {
                    if (DoorFree(new Pos(x, a.RingBottom)) && DoorFree(new Pos(x, b.RingTop))) options.Add(x);
                }
                if (options.Count == 0) return false;
                int x0 = options[_rng.Below(options.Count)];
                for (int y = a.RingBottom + 1; y < b.RingTop; y++) _grid.SetTile(new Pos(x0, y), Tile.Floor);
                SetDoor(a, new Pos(x0, a.RingBottom));
                SetDoor(b, new Pos(x0, b.RingTop));
                return true;
            }
            int ya;
            int yb;
            for (int y = OverlapLo(a, b, false); y <= OverlapHi(a, b, false); y++)
            {
                if (DoorFree(new Pos(a.RingRight, y)) && DoorFree(new Pos(b.RingLeft, y))) options.Add(y);
            }
            if (options.Count > 0)
            {
                ya = yb = options[_rng.Below(options.Count)];
            }
            else
            {
                if (!PickSide(a.RingRight, a, out ya) || !PickSide(b.RingLeft, b, out yb)) return false;
            }
            int xs = a.RingRight + 1;
            int xe = b.RingLeft - 1;
            int xm = xs + _rng.Below(xe - xs + 1);
            for (int x = xs; x <= xm; x++) _grid.SetTile(new Pos(x, ya), Tile.Floor);
            for (int y = Math.Min(ya, yb); y <= Math.Max(ya, yb); y++) _grid.SetTile(new Pos(xm, y), Tile.Floor);
            for (int x = xm; x <= xe; x++) _grid.SetTile(new Pos(x, yb), Tile.Floor);
            SetDoor(a, new Pos(a.RingRight, ya));
            SetDoor(b, new Pos(b.RingLeft, yb));
            return true;
        }

        /// <summary>A uniform y of the room's interior rows whose door cell on wall column <paramref name="wallX"/> is free.</summary>
        private bool PickSide(int wallX, PlanRoom room, out int y)
        {
            var options = new List<int>();
            for (int yy = room.Y; yy < room.Y + room.H; yy++)
            {
                if (DoorFree(new Pos(wallX, yy))) options.Add(yy);
            }
            y = 0;
            if (options.Count == 0) return false;
            y = options[_rng.Below(options.Count)];
            return true;
        }

        /// <summary>No door or secret door on <paramref name="p"/> or any of its 8 neighbours.</summary>
        private bool DoorFree(Pos p)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var n = new Pos(p.X + dx, p.Y + dy);
                    if (!_grid.InBounds(n)) continue;
                    Tile t = _grid[n];
                    if (t == Tile.Door || t == Tile.SecretDoor) return false;
                }
            }
            return true;
        }

        /// <summary>A secret room's only door is a (hidden) secret door; every other door is a plain door.</summary>
        private void SetDoor(PlanRoom room, Pos p) => _grid.SetTile(p, room.Role == RoomRole.Secret ? Tile.SecretDoor : Tile.Door);

        private bool PlaceStairs()
        {
            PlanRoom entrance = Find(RoomRole.Entrance);
            PlanRoom exit = Find(RoomRole.Exit);
            _arrival = new Pos(entrance.X + _rng.Below(entrance.W), entrance.Y + _rng.Below(entrance.H));
            _grid.SetTile(_arrival, Tile.StairsUp);
            DistanceField walk = WalkFromArrival();
            var cells = new List<Pos>();
            for (int y = exit.Y; y < exit.Y + exit.H; y++)
            {
                for (int x = exit.X; x < exit.X + exit.W; x++)
                {
                    var p = new Pos(x, y);
                    int d = walk[p];
                    if (d != DistanceField.Unreachable && d >= _lay.MinStairsWalk) cells.Add(p);
                }
            }
            if (cells.Count == 0) return Fail("stairs: no exit cell at walking distance >= " + _lay.MinStairsWalk);
            _stairs = cells[_rng.Below(cells.Count)];
            _grid.SetTile(_stairs, Tile.StairsDown);
            return true;
        }

        private DistanceField WalkFromArrival()
        {
            var walk = new DistanceField(_grid.Width, _grid.Height);
            walk.ComputeWalk(_grid, _arrival, null);
            return walk;
        }

        // ---------------------------------------------------------------- ③ paint, traps, items, wilds

        private void Paint()
        {
            var ctx = new PaintContext(_grid, _rng, _db, _def);
            for (int i = 0; i < _rooms.Count; i++)
            {
                PlanRoom r = _rooms[i];
                r.Info = new RoomInfo(r.X, r.Y, r.W, r.H, r.TypeId, r.Role);
                _painters.Get(r.TypeId).Paint(ctx, r.Info);
            }
        }

        private bool PlaceTraps()
        {
            int clearance = _lay.TrapClearance;
            var keepAway = new List<Pos> { _arrival, _stairs };
            for (int y = 0; y < _grid.Height; y++)
            {
                for (int x = 0; x < _grid.Width; x++)
                {
                    Tile t = _grid[new Pos(x, y)];
                    if (t == Tile.Door || t == Tile.SecretDoor) keepAway.Add(new Pos(x, y));
                }
            }
            PlanRoom secret = FindOrNull(RoomRole.Secret);
            var cells = new List<Pos>();
            for (int y = 0; y < _grid.Height; y++)
            {
                for (int x = 0; x < _grid.Width; x++)
                {
                    var p = new Pos(x, y);
                    Tile t = _grid[p];
                    if (!Tiles.IsFloorLike(t) || t == Tile.Spring) continue;
                    if (secret != null && secret.Contains(p)) continue;
                    if (Near(keepAway, p, clearance)) continue;
                    cells.Add(p);
                }
            }
            Deck trapDeck = RegionDeck(_gen.TrapDecks, "trap");
            int hiddenPct = _db.Balance.Get("hiddenTrapPct");
            for (int i = 0; i < _def.Traps; i++)
            {
                if (cells.Count == 0) return Fail("traps: no cell left");
                Pos p = PaintContext.TakeRandom(_rng, cells);
                string trapId = trapDeck.Draw(_rng);
                _traps.Add(new TrapPlan(p, trapId, _rng.Chance(hiddenPct)));
            }
            return true;
        }

        private static bool Near(List<Pos> list, Pos p, int clearance)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (Pos.Chebyshev(list[i], p) <= clearance) return true;
            }
            return false;
        }

        private bool PlaceItems()
        {
            _itemAt = new bool[_grid.Width * _grid.Height];
            List<Pos> open = RoomCells(r => r.Role != RoomRole.Secret, null);
            ItemDecksDef decks = _db.ItemDecks;

            // guarantees (R-024): each remaining unit with probability 1 / (bundle floors left, this one included)
            for (int b = 0; b < decks.Bundles.Count; b++)
            {
                GuaranteeBundleDef bundle = decks.Bundles[b];
                if (!Contains(bundle.Floors, _def.Floor)) continue;
                int floorsLeft = 0;
                for (int i = 0; i < bundle.Floors.Count; i++)
                {
                    if (bundle.Floors[i] >= _def.Floor) floorsLeft++;
                }
                for (int i = 0; i < bundle.Items.Count; i++)
                {
                    string item = bundle.Items[i].ItemId;
                    _gen.GuaranteeRemaining.TryGetValue(GenState.GuaranteeKey(b, item), out int remaining);
                    int now = 0;
                    if (floorsLeft <= 1) now = remaining;
                    else
                    {
                        for (int u = 0; u < remaining; u++)
                        {
                            if (_rng.Below(floorsLeft) == 0) now++;
                        }
                    }
                    for (int u = 0; u < now; u++)
                    {
                        if (!PutItem(open, item, PlacementSource.Guarantee)) return false;
                    }
                    _gen.SetGuarantee(b, item, remaining - now);
                }
            }
            if (decks.FloorFruitItemId != null && !PutItem(open, decks.FloorFruitItemId, PlacementSource.Fruit)) return false;
            if (_gen.LampFloor == _def.Floor && !_gen.LampPlaced)
            {
                if (!PutItem(open, decks.LampItemId, PlacementSource.Lamp)) return false;
                _gen.LampPlaced = true;
            }
            int random = _def.RandomItemsMin + _rng.Below(_def.RandomItemsMax - _def.RandomItemsMin + 1);
            for (int i = 0; i < random; i++)
            {
                if (!PutItem(open, DrawGenItem(), PlacementSource.Random)) return false;
            }
            for (int i = 0; i < _rooms.Count; i++)
            {
                PlanRoom r = _rooms[i];
                if (r.Role != RoomRole.Special) continue;
                int extra = ParamOrZero(r.TypeId, "items");
                if (extra == 0) continue;
                List<Pos> inRoom = RoomCells(x => x == r, null);
                for (int k = 0; k < extra; k++)
                {
                    if (!PutItem(inRoom, DrawGenItem(), PlacementSource.Special)) return false;
                }
            }
            PlanRoom secret = FindOrNull(RoomRole.Secret);
            if (secret != null)
            {
                List<Pos> inRoom = RoomCells(x => x == secret, null);
                int extra = ParamOrZero(secret.TypeId, "items");
                for (int k = 0; k < extra; k++)
                {
                    if (!PutItem(inRoom, DrawGenItem(), PlacementSource.Secret)) return false;
                }
                if (_rng.Chance(ParamOrZero(secret.TypeId, "extraKnotPct")))
                {
                    string knot = _gen.GenDecks.Kinds[ItemCategory.Knot].Draw(_rng);
                    if (!PutItem(inRoom, knot, PlacementSource.Secret)) return false;
                    _secretExtraKnots++;
                }
            }
            return true;
        }

        private static bool Contains(IReadOnlyList<int> list, int v)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == v) return true;
            }
            return false;
        }

        private int ParamOrZero(string roomTypeId, string key) =>
            _db.RoomType(roomTypeId).Params.TryGetValue(key, out int v) ? v : 0;

        /// <summary>Generation decks (R-024): category draw, then a draw from that category's kind deck.</summary>
        private string DrawGenItem()
        {
            ItemDeckState decks = _gen.GenDecks;
            string category = decks.Category.Draw(_rng);
            return decks.Kinds[CategoryOf(category)].Draw(_rng);
        }

        internal static ItemCategory CategoryOf(string name)
        {
            for (int i = 0; i < ContentLoader.CategoryNames.Count; i++)
            {
                if (string.Equals(ContentLoader.CategoryNames[i], name, StringComparison.Ordinal)) return ContentLoader.CategoryValues[i];
            }
            throw new InvalidOperationException("unknown item category '" + name + "'");
        }

        /// <summary>One item on a free cell of <paramref name="cells"/> (cells already holding an item are dropped first).</summary>
        private bool PutItem(List<Pos> cells, string itemId, PlacementSource source)
        {
            cells.RemoveAll(p => _itemAt[_grid.Index(p)]);
            if (cells.Count == 0) return Fail("items: no free cell for " + itemId);
            Pos cell = PaintContext.TakeRandom(_rng, cells);
            _itemAt[_grid.Index(cell)] = true;
            _items.Add(new ItemPlacement(cell, itemId, source));
            return true;
        }

        /// <summary>Floor-like, non-spring, trap-free interior cells of the selected rooms in (y, x) order; with a walk field,
        /// only cells at walking distance ≥ minWildWalk.</summary>
        private List<Pos> RoomCells(Predicate<PlanRoom> which, DistanceField walk)
        {
            var cells = new List<Pos>();
            for (int y = 0; y < _grid.Height; y++)
            {
                for (int x = 0; x < _grid.Width; x++)
                {
                    var p = new Pos(x, y);
                    Tile t = _grid[p];
                    if (!Tiles.IsFloorLike(t) || t == Tile.Spring || HasTrap(p)) continue;
                    PlanRoom room = RoomAt(p);
                    if (room == null || !which(room)) continue;
                    if (walk != null)
                    {
                        int d = walk[p];
                        if (d == DistanceField.Unreachable || d < _lay.MinWildWalk) continue;
                    }
                    cells.Add(p);
                }
            }
            return cells;
        }

        private PlanRoom RoomAt(Pos p)
        {
            for (int i = 0; i < _rooms.Count; i++)
            {
                if (_rooms[i].Contains(p)) return _rooms[i];
            }
            return null;
        }

        private bool HasTrap(Pos p)
        {
            for (int i = 0; i < _traps.Count; i++)
            {
                if (_traps[i].Cell == p) return true;
            }
            return false;
        }

        private PlanRoom FindOrNull(RoomRole role)
        {
            for (int i = 0; i < _rooms.Count; i++)
            {
                if (_rooms[i].Role == role) return _rooms[i];
            }
            return null;
        }

        private bool PlaceWilds(DistanceField walk)
        {
            _wildAt = new bool[_grid.Width * _grid.Height];
            List<Pos> open = RoomCells(r => r.Role != RoomRole.Secret, walk);
            for (int i = 0; i < _def.InitialWilds; i++)
            {
                string species = SpawnRules.ResolveDeckId(_w, _spawn.Draw(_rng));
                int level = SpawnRules.WildLevel(_rng, _def, 0);
                if (!TakeWildCell(open, out Pos cell)) return false;
                WildAiState ai = _rng.Chance(_def.SleepPct) ? WildAiState.Sleeping : WildAiState.Wandering;
                _wilds.Add(new WildPlan(species, level, cell, ai));
            }
            if (!PlaceRoomWilds("wilds", walk)) return false;
            return PlaceRoomWilds("guardians", walk); // R-020 order: initial → nest → vault
        }

        /// <summary>Nest wilds ("wilds") or vault guardians ("guardians"): spawn deck draw, level = levelMax + levelBonus, asleep.</summary>
        private bool PlaceRoomWilds(string countKey, DistanceField walk)
        {
            for (int i = 0; i < _rooms.Count; i++)
            {
                PlanRoom r = _rooms[i];
                if (r.Role != RoomRole.Special) continue;
                int count = ParamOrZero(r.TypeId, countKey);
                if (count == 0) continue;
                int level = _def.LevelMax + ParamOrZero(r.TypeId, "levelBonus");
                List<Pos> inRoom = RoomCells(x => x == r, walk);
                for (int k = 0; k < count; k++)
                {
                    string species = SpawnRules.ResolveDeckId(_w, _spawn.Draw(_rng));
                    if (!TakeWildCell(inRoom, out Pos cell)) return false;
                    _wilds.Add(new WildPlan(species, level, cell, WildAiState.Sleeping));
                }
            }
            return true;
        }

        private bool TakeWildCell(List<Pos> cells, out Pos cell)
        {
            cells.RemoveAll(p => _wildAt[_grid.Index(p)]);
            if (cells.Count == 0)
            {
                cell = default(Pos);
                return Fail("wilds: no cell at walking distance >= " + _lay.MinWildWalk);
            }
            cell = PaintContext.TakeRandom(_rng, cells);
            _wildAt[_grid.Index(cell)] = true;
            return true;
        }

        private FloorState BuildFloorState()
        {
            var f = new FloorState(_def.Floor, _def.RegionId, FloorKind.Normal, _grid)
            {
                Arrival = _arrival,
                StairsDown = _stairs,
                BossStairsCell = null,
                SpawnDeck = _spawn,
                InitialWildCount = _def.InitialWilds,
                ArrivalTime = _w.Now,
                RespawnEnabled = true,
                RespawnsDone = 0,
            };
            for (int i = 0; i < _traps.Count; i++) f.AddTrap(_traps[i].Cell, _traps[i].TrapId, _traps[i].Hidden);
            for (int i = 0; i < _items.Count; i++) f.PutItem(_items[i].Cell, _items[i].ItemId, 1);
            FloorDiagnostics d = f.Diagnostics;
            for (int i = 0; i < _rooms.Count; i++) d.AddRoom(_rooms[i].Info);
            for (int i = 0; i < _items.Count; i++) d.AddPlacement(_items[i]);
            d.SecretExtraKnots = _secretExtraKnots;
            d.SetDeckDraws(DeckKeys.Room, Draws(_gen.RoomDecks, _start.RoomDecks));
            d.SetDeckDraws(DeckKeys.Special, _gen.SpecialRoomDeck.DrawCount - _start.SpecialRoomDeck.DrawCount);
            d.SetDeckDraws(DeckKeys.Trap, Draws(_gen.TrapDecks, _start.TrapDecks));
            d.SetDeckDraws(DeckKeys.Category, _gen.GenDecks.Category.DrawCount - _start.GenDecks.Category.DrawCount);
            IReadOnlyList<WeightedId> cats = _db.ItemDecks.CategoryDeck;
            for (int i = 0; i < cats.Count; i++)
            {
                ItemCategory c = CategoryOf(cats[i].Id);
                d.SetDeckDraws(DeckKeys.Kind(cats[i].Id), _gen.GenDecks.Kinds[c].DrawCount - _start.GenDecks.Kinds[c].DrawCount);
            }
            return f;
        }

        private int Draws(IReadOnlyDictionary<string, Deck> now, IReadOnlyDictionary<string, Deck> before) =>
            now[_def.RegionId].DrawCount - before[_def.RegionId].DrawCount;

        private void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Below(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        private bool Fail(string why)
        {
            if (Failure == null) Failure = why;
            return false;
        }
    }

    /// <summary>A trap chosen by an attempt.</summary>
    internal sealed class TrapPlan
    {
        internal TrapPlan(Pos cell, string trapId, bool hidden)
        {
            Cell = cell;
            TrapId = trapId;
            Hidden = hidden;
        }

        internal Pos Cell { get; }

        internal string TrapId { get; }

        internal bool Hidden { get; }
    }

    /// <summary>A wild chosen by an attempt (created only when the attempt is kept).</summary>
    internal sealed class WildPlan
    {
        internal WildPlan(string speciesId, int level, Pos cell, WildAiState ai)
        {
            SpeciesId = speciesId;
            Level = level;
            Cell = cell;
            Ai = ai;
        }

        internal string SpeciesId { get; }

        internal int Level { get; }

        internal Pos Cell { get; }

        internal WildAiState Ai { get; }
    }
}
