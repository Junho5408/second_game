using System;
using System.Collections.Generic;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA's own R-020 / CONTENT §7 checker for a generated normal floor. It does not call FloorConstraints, GenChecks or any
    /// generator helper: it reads only the tiles, traps, piles, the room rectangles of the diagnostics and the wilds.
    /// Returns problem strings (empty = ok).
    /// </summary>
    internal static class QaR020
    {
        private static readonly string[] GuaranteeOnly = { "dew_sturdy", "charm_temper", "revival_lamp" };

        internal static List<string> Check(FloorState f, IReadOnlyList<Creature> wilds)
        {
            var p = new List<string>();
            TileGrid g = f.Grid;
            int[] row = QaGen.Table[f.Number];

            // map size and border
            if (g.Width != 40 || g.Height != 30) p.Add("map " + g.Width + "x" + g.Height);
            for (int x = 0; x < g.Width; x++)
            {
                if (g[new Pos(x, 0)] != Tile.Wall || g[new Pos(x, g.Height - 1)] != Tile.Wall) p.Add("border not wall at x=" + x);
            }
            for (int y = 0; y < g.Height; y++)
            {
                if (g[new Pos(0, y)] != Tile.Wall || g[new Pos(g.Width - 1, y)] != Tile.Wall) p.Add("border not wall at y=" + y);
            }

            // room list (CONTENT §7: normal rooms, one special, secret 0..1; R-020 sizes)
            var byRole = new Dictionary<RoomRole, List<RoomInfo>>();
            foreach (RoomRole r in Enum.GetValues(typeof(RoomRole))) byRole[r] = new List<RoomInfo>();
            foreach (RoomInfo r in f.Diagnostics.Rooms)
            {
                byRole[r.Role].Add(r);
                bool end = r.Role == RoomRole.Entrance || r.Role == RoomRole.Exit;
                int max = end ? 6 : 8;
                if (r.W < 4 || r.H < 4 || r.W > max || r.H > max) p.Add(r.Role + " room interior " + r.W + "x" + r.H);
                if (r.X < 1 || r.Y < 1 || r.X + r.W > g.Width - 1 || r.Y + r.H > g.Height - 1) p.Add(r.Role + " room ring leaves the map");
                for (int y = r.Y; y < r.Y + r.H; y++)
                {
                    for (int x = r.X; x < r.X + r.W; x++)
                    {
                        if (!Tiles.Passable(g[new Pos(x, y)]) && g[new Pos(x, y)] != Tile.Wall) p.Add("room cell " + x + "," + y + " is " + g[new Pos(x, y)]);
                    }
                }
            }
            if (byRole[RoomRole.Entrance].Count != 1) p.Add("entrance rooms " + byRole[RoomRole.Entrance].Count);
            if (byRole[RoomRole.Exit].Count != 1) p.Add("exit rooms " + byRole[RoomRole.Exit].Count);
            if (byRole[RoomRole.Normal].Count != row[0]) p.Add("normal rooms " + byRole[RoomRole.Normal].Count + " != " + row[0]);
            if (byRole[RoomRole.Special].Count != 1) p.Add("special rooms " + byRole[RoomRole.Special].Count);
            if (byRole[RoomRole.Secret].Count > 1 || (row[5] == 0 && byRole[RoomRole.Secret].Count != 0)) p.Add("secret rooms " + byRole[RoomRole.Secret].Count);
            if (p.Count > 0) return p; // the rest needs a sane room list
            RoomInfo entrance = byRole[RoomRole.Entrance][0];
            RoomInfo exit = byRole[RoomRole.Exit][0];
            RoomInfo special = byRole[RoomRole.Special][0];
            RoomInfo secret = byRole[RoomRole.Secret].Count == 1 ? byRole[RoomRole.Secret][0] : null;
            var rooms = new List<RoomInfo>(f.Diagnostics.Rooms);
            for (int i = 0; i < rooms.Count; i++)
            {
                for (int k = i + 1; k < rooms.Count; k++)
                {
                    RoomInfo a = rooms[i], b = rooms[k];
                    // interiors must neither overlap nor touch (a wall line must separate them)
                    if (Adjacent(a, b)) p.Add("room interiors touch " + a.Role + "/" + b.Role);
                }
            }

            // stairs
            if (!QaGen.In(entrance, f.Arrival)) p.Add("arrival " + f.Arrival + " outside the entrance room");
            if (g[f.Arrival] != Tile.StairsUp) p.Add("arrival tile " + g[f.Arrival]);
            if (!f.StairsDown.HasValue) return Add(p, "no down stairs");
            Pos down = f.StairsDown.Value;
            if (!QaGen.In(exit, down)) p.Add("down stairs " + down + " outside the exit room");
            if (g[down] != Tile.StairsDown) p.Add("down stairs tile " + g[down]);
            int ups = 0, downs = 0, secretDoors = 0;
            var doors = new List<Pos>();
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    Tile t = g[new Pos(x, y)];
                    if (t == Tile.StairsUp) ups++;
                    if (t == Tile.StairsDown) downs++;
                    if (t == Tile.SecretDoor) secretDoors++;
                    if (t == Tile.Door || t == Tile.SecretDoor) doors.Add(new Pos(x, y));
                }
            }
            if (ups != 1 || downs != 1) p.Add("stairs tiles up " + ups + " down " + downs);

            // connectivity: every passable cell outside the secret room is reachable from the arrival
            int[,] walk = QaGen.Walk(g, f.Arrival);
            int[,] walkOpen = QaGen.Walk(g, f.Arrival, true);
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var c = new Pos(x, y);
                    Tile t = g[c];
                    if (t == Tile.Wall) continue;
                    bool inSecret = secret != null && QaGen.In(secret, c);
                    if (t != Tile.SecretDoor && !inSecret && walk[x, y] < 0) p.Add("unreachable " + c + " " + t);
                    if (inSecret && walk[x, y] >= 0) p.Add("secret room cell " + c + " reachable without the secret door");
                    if (walkOpen[x, y] < 0) p.Add("unreachable even with the secret door open " + c);
                    // corridors (outside every room interior): only floor or doors (CONTENT §7.2: no grass/water)
                    if (QaGen.RoomOf(f, c) == null && t != Tile.Floor && t != Tile.Door && t != Tile.SecretDoor) p.Add("corridor tile " + t + " at " + c);
                }
            }
            int stairsWalk = walk[down.X, down.Y];
            if (stairsWalk < 20) p.Add("entrance→stairs walk " + stairsWalk);

            // secret room: one secret door, the only opening of its ring
            if (secret == null)
            {
                if (secretDoors != 0) p.Add("secret doors without a secret room: " + secretDoors);
            }
            else
            {
                if (secretDoors != 1) p.Add("secret doors " + secretDoors);
                int openings = 0, secretOpenings = 0;
                foreach (Pos c in Ring(secret))
                {
                    Tile t = g[c];
                    if (t == Tile.Wall) continue;
                    openings++;
                    if (t == Tile.SecretDoor) secretOpenings++;
                }
                if (openings != 1 || secretOpenings != 1) p.Add("secret room ring openings " + openings + " (secret " + secretOpenings + ")");
            }
            // every other room is entered through doors only (its ring holds walls and doors)
            foreach (RoomInfo r in rooms)
            {
                if (r == secret) continue;
                foreach (Pos c in Ring(r))
                {
                    Tile t = g[c];
                    if (t != Tile.Wall && t != Tile.Door) p.Add(r.Role + " room ring tile " + t + " at " + c);
                }
            }

            // corridor components (8-connected passable cells outside every room interior; hidden secret doors count as
            // corridor for the special check, not for the loop check)
            List<HashSet<int>> withSecret = Components(f, rooms, true);
            foreach (HashSet<int> touched in withSecret)
            {
                if (touched.Contains(rooms.IndexOf(entrance)) && touched.Contains(rooms.IndexOf(special)))
                    p.Add("a corridor joins the entrance room and the special room");
            }
            if (Adjacent(entrance, special)) p.Add("entrance and special rooms touch");

            // loop ≥ 1 in the room graph without the secret room (bipartite rooms–corridors graph has a cycle)
            int loops = Loops(f, out bool connected);
            if (loops < 1) p.Add("no loop in the room graph (cyclomatic " + loops + ")");
            if (!connected) p.Add("room graph not connected");

            // traps: count, floor-like, distance > 2 from both stairs and every door
            if (f.Traps.Count != row[4]) p.Add("traps " + f.Traps.Count + " != " + row[4]);
            var trapCells = new HashSet<Pos>();
            foreach (TrapState t in f.Traps)
            {
                if (!trapCells.Add(t.Cell)) p.Add("two traps on " + t.Cell);
                if (!Tiles.IsFloorLike(g[t.Cell])) p.Add("trap on " + g[t.Cell]);
                if (QaGen.Chebyshev(t.Cell, f.Arrival) <= 2 || QaGen.Chebyshev(t.Cell, down) <= 2) p.Add("trap " + t.Cell + " near the stairs");
                foreach (Pos d in doors)
                {
                    if (QaGen.Chebyshev(t.Cell, d) <= 2) p.Add("trap " + t.Cell + " near the door " + d);
                }
            }

            // items: one item per cell, not on stairs or traps; guarantee-only items never in the secret room
            var pileCells = new HashSet<Pos>();
            foreach (ItemPile pile in f.Piles)
            {
                if (!pileCells.Add(pile.Cell)) p.Add("two piles on " + pile.Cell);
                int n = 0;
                foreach (ItemStack s in pile.Stacks) n += s.Count;
                if (n != 1) p.Add("pile " + pile.Cell + " holds " + n + " items");
                Tile t = g[pile.Cell];
                if (!Tiles.IsFloorLike(t)) p.Add("item on " + t + " at " + pile.Cell);
                if (trapCells.Contains(pile.Cell)) p.Add("item on a trap at " + pile.Cell);
                if (secret != null && QaGen.In(secret, pile.Cell))
                {
                    foreach (ItemStack s in pile.Stacks)
                    {
                        if (Array.IndexOf(GuaranteeOnly, s.ItemId) >= 0) p.Add(s.ItemId + " in the secret room");
                    }
                }
            }
            int random = 0;
            foreach (ItemPlacement ip in f.Diagnostics.Placements)
            {
                if (ip.Source == PlacementSource.Random) random++;
                bool guaranteed = ip.Source == PlacementSource.Guarantee || ip.Source == PlacementSource.Fruit || ip.Source == PlacementSource.Lamp;
                if (guaranteed && secret != null && QaGen.In(secret, ip.Cell)) p.Add(ip.ItemId + " (" + ip.Source + ") in the secret room");
            }
            if (random < 3 || random > 4) p.Add("random items " + random);
            if (f.Diagnostics.Placements.Count != f.Piles.Count) p.Add("placements " + f.Diagnostics.Placements.Count + " != piles " + f.Piles.Count);

            // wilds: walking distance ≥ 8 from the arrival, on free floor-like cells, initial count as CONTENT §7
            var wildCells = new HashSet<Pos>();
            foreach (Creature c in wilds)
            {
                if (!wildCells.Add(c.Pos)) p.Add("two wilds on " + c.Pos);
                if (!Tiles.IsFloorLike(g[c.Pos])) p.Add("wild on " + g[c.Pos]);
                int d = walk[c.Pos.X, c.Pos.Y];
                if (d >= 0 && d < 8) p.Add("wild " + c.SpeciesId + " at walk " + d);
            }
            string specialType = special.RoomTypeId;
            int extra = specialType == "room_nest" ? 1 : specialType == "room_vault" ? 1 : 0; // CONTENT §8: nest 1 (SPIRITDEPTHS-043), vault 1
            if (wilds.Count != row[1] + extra) p.Add("wilds " + wilds.Count + " != " + row[1] + " + " + extra + " (" + specialType + ")");
            for (int i = 0; i < wilds.Count; i++)
            {
                int lo = i < row[1] ? row[2] : row[3] + (specialType == "room_vault" ? 1 : 0);
                int hi = i < row[1] ? row[3] : lo;
                if (wilds[i].Level < lo || wilds[i].Level > hi) p.Add("wild #" + i + " Lv" + wilds[i].Level + " not in " + lo + ".." + hi);
                if (i >= row[1] && !QaGen.In(special, wilds[i].Pos)) p.Add("nest/vault wild outside the special room");
            }
            return p;
        }

        /// <summary>Cyclomatic number of the graph rooms (without the secret room) ↔ corridor components touching ≥ 2 of
        /// them; <paramref name="connected"/> = every non-secret room is in one component of that graph.</summary>
        internal static int Loops(FloorState f, out bool connected)
        {
            var rooms = new List<RoomInfo>(f.Diagnostics.Rooms);
            RoomInfo secret = null;
            foreach (RoomInfo r in rooms)
            {
                if (r.Role == RoomRole.Secret) secret = r;
            }
            List<HashSet<int>> plain = Components(f, rooms, false);
            int secretIndex = secret == null ? -1 : rooms.IndexOf(secret);
            int nodes = 0, edges = 0;
            var parent = new Dictionary<int, int>();
            var usedRooms = new HashSet<int>();
            int compBase = 1000;
            for (int i = 0; i < plain.Count; i++)
            {
                var t = new List<int>();
                foreach (int r in plain[i])
                {
                    if (r != secretIndex) t.Add(r);
                }
                if (t.Count < 2) continue; // a dead end adds no cycle and no connection
                nodes++;
                foreach (int r in t)
                {
                    edges++;
                    usedRooms.Add(r);
                    Union(parent, compBase + i, r);
                }
            }
            nodes += usedRooms.Count;
            var roots = new HashSet<int>();
            foreach (int r in usedRooms) roots.Add(Find(parent, r));
            connected = roots.Count == 1 && usedRooms.Count == rooms.Count - (secret == null ? 0 : 1);
            return edges - nodes + roots.Count;
        }

        private static List<string> Add(List<string> p, string s)
        {
            p.Add(s);
            return p;
        }

        /// <summary>Interiors overlap or are 8-adjacent (a's interior meets b's interior grown by one cell).</summary>
        private static bool Adjacent(RoomInfo a, RoomInfo b) =>
            a.X <= b.X + b.W && b.X <= a.X + a.W && a.Y <= b.Y + b.H && b.Y <= a.Y + a.H;

        internal static IEnumerable<Pos> Ring(RoomInfo r)
        {
            for (int x = r.X - 1; x <= r.X + r.W; x++)
            {
                yield return new Pos(x, r.Y - 1);
                yield return new Pos(x, r.Y + r.H);
            }
            for (int y = r.Y; y < r.Y + r.H; y++)
            {
                yield return new Pos(r.X - 1, y);
                yield return new Pos(r.X + r.W, y);
            }
        }

        /// <summary>For each 8-connected component of passable cells outside every room interior: the indices of the rooms
        /// one of its cells is 8-adjacent to.</summary>
        private static List<HashSet<int>> Components(FloorState f, List<RoomInfo> rooms, bool secretDoorIsCorridor)
        {
            TileGrid g = f.Grid;
            var roomIndex = new int[g.Width, g.Height];
            for (int x = 0; x < g.Width; x++)
                for (int y = 0; y < g.Height; y++) roomIndex[x, y] = -1;
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomInfo r = rooms[i];
                for (int x = r.X; x < r.X + r.W; x++)
                    for (int y = r.Y; y < r.Y + r.H; y++) roomIndex[x, y] = i;
            }
            bool Corridor(int x, int y)
            {
                if (roomIndex[x, y] >= 0) return false;
                Tile t = g[new Pos(x, y)];
                return Tiles.Passable(t) || (secretDoorIsCorridor && t == Tile.SecretDoor);
            }
            var seen = new bool[g.Width, g.Height];
            var result = new List<HashSet<int>>();
            for (int sx = 0; sx < g.Width; sx++)
            {
                for (int sy = 0; sy < g.Height; sy++)
                {
                    if (seen[sx, sy] || !Corridor(sx, sy)) continue;
                    var touched = new HashSet<int>();
                    var q = new Queue<(int, int)>();
                    q.Enqueue((sx, sy));
                    seen[sx, sy] = true;
                    while (q.Count > 0)
                    {
                        (int x, int y) = q.Dequeue();
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            for (int dy = -1; dy <= 1; dy++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= g.Width || ny >= g.Height) continue;
                                if (roomIndex[nx, ny] >= 0) touched.Add(roomIndex[nx, ny]);
                                if (seen[nx, ny] || !Corridor(nx, ny)) continue;
                                seen[nx, ny] = true;
                                q.Enqueue((nx, ny));
                            }
                        }
                    }
                    result.Add(touched);
                }
            }
            return result;
        }

        private static int Find(Dictionary<int, int> parent, int a)
        {
            if (!parent.TryGetValue(a, out int p)) return a;
            if (p == a) return a;
            int r = Find(parent, p);
            parent[a] = r;
            return r;
        }

        private static void Union(Dictionary<int, int> parent, int a, int b)
        {
            int ra = Find(parent, a), rb = Find(parent, b);
            if (ra != rb) parent[ra] = rb;
        }
    }
}
