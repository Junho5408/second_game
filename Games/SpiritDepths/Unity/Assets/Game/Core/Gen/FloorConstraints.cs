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
    /// R-020 constraint check of a generated floor (IC-12). The generator drops every attempt that has a violation (AD-03);
    /// the Sim tests call it on every generated floor. Meant for a floor right after generation (before play changes it).
    /// Checked on normal floors: 40×30 with wall border; room roles and counts (floors.json), interior sizes, wall rings
    /// (only doors in them; the secret room's ring has exactly one secret door and nothing else), no overlap; arrival and
    /// down stairs inside the entrance / exit rooms and nowhere else; every passable cell outside the secret room reachable
    /// from the arrival (walls and hidden secret doors block) and the secret room sealed; ≥ 1 loop in the room graph; no
    /// corridor joining the entrance and a special room; walking distance arrival → stairs ≥ minStairsWalk; no grass or water
    /// in corridors; trap count, traps on floor cells farther than trapClearance from both stairs and every door; one item
    /// (count 1) per cell, never on a trap or stairs; 1 floor fruit and randomItemsMin..Max random items; guarantees, floor
    /// fruit and the lamp outside the secret room; every generated wild on a floor cell at walking distance ≥ minWildWalk.
    /// Boss floors: the tiles, arrival and stairs cell equal bosses.json. Messages are English diagnostics.
    /// </summary>
    public static class FloorConstraints
    {
        /// <summary>Violations of <paramref name="f"/> (empty = passes). Generated wilds = the world's wilds that are not
        /// summons. A test room is not a generated floor (one violation). w or f null → <see cref="ArgumentNullException"/>.</summary>
        public static IReadOnlyList<string> Check(World w, FloorState f)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (f == null) throw new ArgumentNullException(nameof(f));
            var errors = new List<string>();
            if (f.IsTestRoom)
            {
                errors.Add("test room: not a generated floor");
                return errors;
            }
            if (f.Kind == FloorKind.Boss)
            {
                CheckBoss(w.Content, f, errors);
                return errors;
            }
            var wilds = new List<Pos>();
            for (int i = 0; i < w.Creatures.Count; i++)
            {
                Creature c = w.Creatures[i];
                if (c.Side == Side.Wild && !c.IsSummon) wilds.Add(c.Pos);
            }
            CheckNormal(w.Content, f, wilds, errors);
            return errors;
        }

        internal static void CheckBoss(ContentDb db, FloorState f, List<string> errors)
        {
            BossDef boss = db.BossForFloor(f.Number);
            if (boss == null)
            {
                errors.Add("boss floor " + f.Number + " has no bosses.json entry");
                return;
            }
            TileGrid want = BossFloors.ParseMap(boss);
            TileGrid g = f.Grid;
            if (g.Width != want.Width || g.Height != want.Height)
            {
                errors.Add("boss map size " + g.Width + "x" + g.Height + " != " + want.Width + "x" + want.Height);
                return;
            }
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (g[p] != want[p]) errors.Add("boss map tile " + p + " is " + g[p] + ", expected " + want[p]);
                }
            }
            if (f.Arrival != boss.ArrivalCell) errors.Add("boss floor arrival " + f.Arrival + " != " + boss.ArrivalCell);
            if (f.BossStairsCell != boss.StairsCell) errors.Add("boss stairs cell differs from bosses.json");
            if (f.StairsDown.HasValue) errors.Add("boss floor has down stairs before the boss falls");
        }

        /// <summary>Normal floor check with the planned wild cells (the generator calls this before the wilds exist).</summary>
        internal static void CheckNormal(ContentDb db, FloorState f, IReadOnlyList<Pos> wildCells, List<string> errors)
        {
            LayoutDef lay = db.Layout;
            FloorDef def = FindFloor(db, f.Number);
            if (def == null)
            {
                errors.Add("floor " + f.Number + " is not in floors.json");
                return;
            }
            TileGrid g = f.Grid;
            if (g.Width != lay.MapWidth || g.Height != lay.MapHeight)
            {
                errors.Add("map size " + g.Width + "x" + g.Height + " != " + lay.MapWidth + "x" + lay.MapHeight);
                return;
            }
            for (int x = 0; x < g.Width; x++)
            {
                if (g[new Pos(x, 0)] != Tile.Wall || g[new Pos(x, g.Height - 1)] != Tile.Wall) errors.Add("map border is not wall at column " + x);
            }
            for (int y = 0; y < g.Height; y++)
            {
                if (g[new Pos(0, y)] != Tile.Wall || g[new Pos(g.Width - 1, y)] != Tile.Wall) errors.Add("map border is not wall at row " + y);
            }

            IReadOnlyList<RoomInfo> rooms = f.Diagnostics.Rooms;
            RoomInfo entrance = null;
            RoomInfo exit = null;
            int normal = 0;
            int special = 0;
            int secrets = 0;
            int entrances = 0;
            int exits = 0;
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomInfo r = rooms[i];
                switch (r.Role)
                {
                    case RoomRole.Entrance: entrance = r; entrances++; break;
                    case RoomRole.Exit: exit = r; exits++; break;
                    case RoomRole.Normal: normal++; break;
                    case RoomRole.Special: special++; break;
                    case RoomRole.Secret: secrets++; break;
                }
                bool end = r.Role == RoomRole.Entrance || r.Role == RoomRole.Exit;
                int lo = end ? lay.EndRoomMin : lay.RoomMin;
                int hi = end ? lay.EndRoomMax : lay.RoomMax;
                if (r.W < lo || r.W > hi || r.H < lo || r.H > hi) errors.Add(r.Role + " room " + r.W + "x" + r.H + " is outside " + lo + ".." + hi);
                if (r.X - 1 < 0 || r.Y - 1 < 0 || r.X + r.W >= g.Width || r.Y + r.H >= g.Height) errors.Add(r.Role + " room at (" + r.X + "," + r.Y + ") leaves the map");
            }
            if (entrances != 1 || exits != 1) errors.Add("entrance rooms " + entrances + ", exit rooms " + exits + " (need 1 each)");
            if (normal != def.NormalRooms) errors.Add("normal rooms " + normal + " != " + def.NormalRooms);
            if (special != def.SpecialRooms) errors.Add("special rooms " + special + " != " + def.SpecialRooms);
            if (secrets > 1 || (def.SecretRoomPct == 0 && secrets > 0)) errors.Add("secret rooms " + secrets);
            if (errors.Count > 0) return; // the rest needs a sane room list

            var roomAt = new int[g.Width * g.Height];
            for (int i = 0; i < roomAt.Length; i++) roomAt[i] = -1;
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomInfo r = rooms[i];
                for (int y = r.Y; y < r.Y + r.H; y++)
                {
                    for (int x = r.X; x < r.X + r.W; x++)
                    {
                        int k = g.Index(new Pos(x, y));
                        if (roomAt[k] >= 0) errors.Add("rooms overlap at (" + x + "," + y + ")");
                        roomAt[k] = i;
                    }
                }
            }
            for (int i = 0; i < rooms.Count; i++) CheckRing(g, rooms[i], roomAt, i, errors);

            CheckStairs(g, f, entrance, exit, secrets, errors);
            if (errors.Count > 0) return;

            var walk = new DistanceField(g.Width, g.Height);
            walk.ComputeWalk(g, f.Arrival, null);
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    int k = g.Index(p);
                    bool inSecret = roomAt[k] >= 0 && rooms[roomAt[k]].Role == RoomRole.Secret;
                    bool reached = walk[p] != DistanceField.Unreachable;
                    if (inSecret && reached) errors.Add("secret room cell " + p + " is reachable without the secret door");
                    if (!inSecret && Tiles.Passable(g[p]) && !reached) errors.Add("cell " + p + " is not reachable from the entrance");
                    if (roomAt[k] < 0 && (g[p] == Tile.TallGrass || g[p] == Tile.ShortGrass || g[p] == Tile.Water)) errors.Add("corridor cell " + p + " has " + g[p]);
                }
            }
            int stairsWalk = walk[f.StairsDown.Value];
            if (stairsWalk == DistanceField.Unreachable || stairsWalk < lay.MinStairsWalk) errors.Add("entrance → stairs walk " + stairsWalk + " < " + lay.MinStairsWalk);

            CheckGraph(g, rooms, roomAt, errors);
            CheckEntranceSpecial(g, rooms, roomAt, errors);
            CheckTraps(g, f, def, lay, errors);
            CheckItems(g, f, def, db, roomAt, rooms, errors);
            var seen = new HashSet<Pos>();
            for (int i = 0; i < wildCells.Count; i++)
            {
                Pos p = wildCells[i];
                if (!g.InBounds(p) || !Tiles.IsFloorLike(g[p])) errors.Add("wild on a non-floor cell " + p);
                else if (walk[p] < lay.MinWildWalk) errors.Add("wild at " + p + " is " + walk[p] + " steps from the entrance (< " + lay.MinWildWalk + ")");
                if (!seen.Add(p)) errors.Add("two wilds on " + p);
            }
        }

        private static FloorDef FindFloor(ContentDb db, int number)
        {
            for (int i = 0; i < db.Floors.Count; i++)
            {
                if (db.Floors[i].Floor == number) return db.Floors[i];
            }
            return null;
        }

        /// <summary>Ring corners are walls; ring sides hold only walls and doors (a secret room: walls and exactly one secret
        /// door); the interior holds no door.</summary>
        private static void CheckRing(TileGrid g, RoomInfo r, int[] roomAt, int index, List<string> errors)
        {
            bool isSecret = r.Role == RoomRole.Secret;
            int secretDoors = 0;
            for (int y = r.Y - 1; y <= r.Y + r.H; y++)
            {
                for (int x = r.X - 1; x <= r.X + r.W; x++)
                {
                    var p = new Pos(x, y);
                    bool ring = x == r.X - 1 || x == r.X + r.W || y == r.Y - 1 || y == r.Y + r.H;
                    Tile t = g[p];
                    if (!ring)
                    {
                        if (t == Tile.Door || t == Tile.SecretDoor) errors.Add("door inside a room at " + p);
                        continue;
                    }
                    if (roomAt[g.Index(p)] >= 0) errors.Add("room " + index + " ring overlaps another room at " + p);
                    bool corner = (x == r.X - 1 || x == r.X + r.W) && (y == r.Y - 1 || y == r.Y + r.H);
                    if (corner)
                    {
                        if (t != Tile.Wall) errors.Add("ring corner " + p + " is " + t);
                        continue;
                    }
                    if (t == Tile.Wall) continue;
                    if (isSecret && t == Tile.SecretDoor)
                    {
                        secretDoors++;
                        continue;
                    }
                    if (!isSecret && t == Tile.Door) continue;
                    errors.Add(r.Role + " room ring cell " + p + " is " + t);
                }
            }
            if (isSecret && secretDoors != 1) errors.Add("secret room has " + secretDoors + " secret doors (need exactly 1)");
        }

        private static void CheckStairs(TileGrid g, FloorState f, RoomInfo entrance, RoomInfo exit, int secrets, List<string> errors)
        {
            int ups = 0;
            int downs = 0;
            int secretDoors = 0;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    Tile t = g[new Pos(x, y)];
                    if (t == Tile.StairsUp) ups++;
                    else if (t == Tile.StairsDown) downs++;
                    else if (t == Tile.SecretDoor) secretDoors++;
                }
            }
            if (ups != 1 || downs != 1) errors.Add("stairs tiles: up " + ups + ", down " + downs + " (need 1 each)");
            if (secretDoors != secrets) errors.Add("secret doors " + secretDoors + " != secret rooms " + secrets);
            if (!Inside(entrance, f.Arrival) || g[f.Arrival] != Tile.StairsUp) errors.Add("arrival " + f.Arrival + " is not the up stairs inside the entrance room");
            if (!f.StairsDown.HasValue || !Inside(exit, f.StairsDown.Value) || g[f.StairsDown.Value] != Tile.StairsDown)
                errors.Add("down stairs are not inside the exit room");
        }

        private static bool Inside(RoomInfo r, Pos p) => p.X >= r.X && p.X < r.X + r.W && p.Y >= r.Y && p.Y < r.Y + r.H;

        /// <summary>
        /// Room graph over non-secret rooms, corridor groups (8-connected passable cells outside rooms, doors excluded) and
        /// doors: a loop exists iff edges − nodes + components ≥ 1. A corridor group (or a door) touching both the entrance
        /// and a special room is a direct connection (R-020).
        /// </summary>
        private static void CheckGraph(TileGrid g, IReadOnlyList<RoomInfo> rooms, int[] roomAt, List<string> errors)
        {
            int n = g.Width * g.Height;
            var comp = new int[n];
            for (int i = 0; i < n; i++) comp[i] = -1;
            int comps = 0;
            var queue = new List<Pos>();
            for (int i = 0; i < n; i++)
            {
                if (comp[i] >= 0 || !IsCorridor(g, roomAt, g.PosOf(i))) continue;
                comp[i] = comps;
                queue.Clear();
                queue.Add(g.PosOf(i));
                for (int head = 0; head < queue.Count; head++)
                {
                    for (int d = 0; d < Dirs.All.Count; d++)
                    {
                        Pos q = queue[head].Step(Dirs.All[d]);
                        if (!g.InBounds(q)) continue;
                        int k = g.Index(q);
                        if (comp[k] >= 0 || !IsCorridor(g, roomAt, q)) continue;
                        comp[k] = comps;
                        queue.Add(q);
                    }
                }
                comps++;
            }
            var doorIndex = new Dictionary<int, int>();
            for (int i = 0; i < n; i++)
            {
                if (g[g.PosOf(i)] == Tile.Door) doorIndex[i] = doorIndex.Count;
            }
            int roomCount = rooms.Count;
            int nodes = roomCount + comps + doorIndex.Count;
            var parent = new int[nodes];
            for (int i = 0; i < nodes; i++) parent[i] = i;
            var edges = new HashSet<long>();
            for (int i = 0; i < n; i++)
            {
                Pos p = g.PosOf(i);
                bool isDoor = doorIndex.TryGetValue(i, out int door);
                bool isComp = comp[i] >= 0;
                if (!isDoor && !isComp) continue;
                int self = isDoor ? roomCount + comps + door : roomCount + comp[i];
                for (int d = 0; d < Dirs.All.Count; d++)
                {
                    Pos q = p.Step(Dirs.All[d]);
                    if (!g.InBounds(q)) continue;
                    int k = g.Index(q);
                    int other = -1;
                    if (roomAt[k] >= 0 && Tiles.Passable(g[q]) && rooms[roomAt[k]].Role != RoomRole.Secret) other = roomAt[k];
                    else if (isDoor && comp[k] >= 0) other = roomCount + comp[k];
                    // door–door contacts are not edges: neighbouring doors share a room cell (else a false triangle loop)
                    if (other < 0 || other == self) continue;
                    long a = Math.Min(self, other);
                    long b = Math.Max(self, other);
                    if (edges.Add((a << 32) | b)) Union(parent, (int)a, (int)b);
                }
            }
            int components = 0;
            for (int i = 0; i < nodes; i++)
            {
                if (Root(parent, i) == i) components++;
            }
            // secret rooms are isolated nodes here (vertex and component cancel out)
            long rank = (long)edges.Count - nodes + components;
            if (rank < 1) errors.Add("room graph has no loop");
        }

        /// <summary>
        /// R-020 "특수 방은 입구 방과 복도 하나로 직접 연결되지 않는다": walking regions outside the room interiors — corridor cells
        /// and doors, 8-connected (R-003 diagonals), so two doors touching at a room corner join their corridors — must not
        /// touch both the entrance and a special room (fix pass 1: corridors meeting at corner doors).
        /// </summary>
        private static void CheckEntranceSpecial(TileGrid g, IReadOnlyList<RoomInfo> rooms, int[] roomAt, List<string> errors)
        {
            int n = g.Width * g.Height;
            var seen = new bool[n];
            var queue = new List<Pos>();
            var touched = new List<int>();
            for (int i = 0; i < n; i++)
            {
                Pos start = g.PosOf(i);
                if (seen[i] || roomAt[i] >= 0 || !Tiles.Passable(g[start])) continue;
                seen[i] = true;
                queue.Clear();
                touched.Clear();
                queue.Add(start);
                for (int head = 0; head < queue.Count; head++)
                {
                    for (int d = 0; d < Dirs.All.Count; d++)
                    {
                        Pos q = queue[head].Step(Dirs.All[d]);
                        if (!g.InBounds(q) || !Tiles.Passable(g[q])) continue;
                        int k = g.Index(q);
                        if (roomAt[k] >= 0)
                        {
                            if (rooms[roomAt[k]].Role != RoomRole.Secret && !touched.Contains(roomAt[k])) touched.Add(roomAt[k]);
                            continue;
                        }
                        if (seen[k]) continue;
                        seen[k] = true;
                        queue.Add(q);
                    }
                }
                if (TouchesBoth(touched, rooms)) errors.Add("a corridor joins the entrance and a special room (at " + start + ")");
            }
        }

        private static bool TouchesBoth(List<int> touched, IReadOnlyList<RoomInfo> rooms)
        {
            bool e = false;
            bool s = false;
            for (int i = 0; i < touched.Count; i++)
            {
                e |= rooms[touched[i]].Role == RoomRole.Entrance;
                s |= rooms[touched[i]].Role == RoomRole.Special;
            }
            return e && s;
        }

        private static bool IsCorridor(TileGrid g, int[] roomAt, Pos p)
        {
            Tile t = g[p];
            return Tiles.Passable(t) && t != Tile.Door && roomAt[g.Index(p)] < 0;
        }

        private static int Root(int[] parent, int i)
        {
            while (parent[i] != i) i = parent[i] = parent[parent[i]];
            return i;
        }

        private static void Union(int[] parent, int a, int b)
        {
            int ra = Root(parent, a);
            int rb = Root(parent, b);
            if (ra != rb) parent[ra] = rb;
        }

        private static void CheckTraps(TileGrid g, FloorState f, FloorDef def, LayoutDef lay, List<string> errors)
        {
            if (f.Traps.Count != def.Traps) errors.Add("traps " + f.Traps.Count + " != " + def.Traps);
            for (int i = 0; i < f.Traps.Count; i++)
            {
                Pos p = f.Traps[i].Cell;
                if (!Tiles.IsFloorLike(g[p])) errors.Add("trap on " + g[p] + " at " + p);
                if (Pos.Chebyshev(p, f.Arrival) <= lay.TrapClearance || Pos.Chebyshev(p, f.StairsDown.Value) <= lay.TrapClearance)
                    errors.Add("trap at " + p + " is within " + lay.TrapClearance + " of the stairs");
                for (int y = p.Y - lay.TrapClearance; y <= p.Y + lay.TrapClearance; y++)
                {
                    for (int x = p.X - lay.TrapClearance; x <= p.X + lay.TrapClearance; x++)
                    {
                        var q = new Pos(x, y);
                        if (g.InBounds(q) && (g[q] == Tile.Door || g[q] == Tile.SecretDoor)) errors.Add("trap at " + p + " is within " + lay.TrapClearance + " of the door " + q);
                    }
                }
            }
        }

        private static void CheckItems(TileGrid g, FloorState f, FloorDef def, ContentDb db, int[] roomAt, IReadOnlyList<RoomInfo> rooms, List<string> errors)
        {
            for (int i = 0; i < f.Piles.Count; i++)
            {
                ItemPile pile = f.Piles[i];
                if (pile.Stacks.Count != 1 || pile.Stacks[0].Count != 1) errors.Add("more than one item at " + pile.Cell);
                if (!Tiles.IsFloorLike(g[pile.Cell])) errors.Add("item on " + g[pile.Cell] + " at " + pile.Cell);
                if (f.TrapAt(pile.Cell) != null) errors.Add("item on a trap at " + pile.Cell);
            }
            int random = 0;
            int fruit = 0;
            IReadOnlyList<ItemPlacement> placed = f.Diagnostics.Placements;
            for (int i = 0; i < placed.Count; i++)
            {
                ItemPlacement p = placed[i];
                if (p.Source == PlacementSource.Random) random++;
                if (p.Source == PlacementSource.Fruit) fruit++;
                bool guaranteed = p.Source == PlacementSource.Guarantee || p.Source == PlacementSource.Fruit || p.Source == PlacementSource.Lamp;
                int k = g.Index(p.Cell);
                if (guaranteed && roomAt[k] >= 0 && rooms[roomAt[k]].Role == RoomRole.Secret) errors.Add("guaranteed " + p.ItemId + " in the secret room");
            }
            if (random < def.RandomItemsMin || random > def.RandomItemsMax) errors.Add("random items " + random + " outside " + def.RandomItemsMin + ".." + def.RandomItemsMax);
            if (db.ItemDecks.FloorFruitItemId != null && fruit != 1) errors.Add("floor fruits " + fruit + " != 1");
            if (placed.Count != f.Piles.Count) errors.Add("placements " + placed.Count + " != piles " + f.Piles.Count);
        }
    }
}
