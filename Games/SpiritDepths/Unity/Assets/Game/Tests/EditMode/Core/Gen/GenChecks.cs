using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>
    /// Per-floor AC checks shared by the light (1–3 seed) tests and the [Sim] runs. Each returns problem strings (empty = ok)
    /// so the Sim can aggregate over seeds and print the first failures.
    /// </summary>
    internal static class GenChecks
    {
        /// <summary>F-011 AC-03: normal rooms, initial wilds, traps, random items as floors.json; wild levels in range
        /// (nest = levelMax + 0, vault = levelMax + 1, CONTENT §8); species = cards of weight &gt; 0 of the floor deck.</summary>
        internal static List<string> Ac03(FloorTrace t, string starter)
        {
            var p = new List<string>();
            FloorState f = t.Floor;
            FloorDef def = GenFixtures.Db.Floor(f.Number);
            if (GenFixtures.CountRole(f, RoomRole.Normal) != def.NormalRooms) p.Add("normal rooms");
            int random = 0;
            foreach (ItemPlacement ip in f.Diagnostics.Placements)
            {
                if (ip.Source == PlacementSource.Random) random++;
            }
            if (random < 3 || random > 4) p.Add("random items " + random);
            if (f.Traps.Count != def.Traps) p.Add("traps " + f.Traps.Count);
            string special = SpecialType(f);
            int nest = special == "room_nest" ? 1 : 0; // CONTENT §8 둥지 1마리 (SPIRITDEPTHS-043, before 3)
            int vault = special == "room_vault" ? 1 : 0;
            if (t.Wilds.Count != def.InitialWilds + nest + vault) p.Add("wilds " + t.Wilds.Count + " for special " + special);
            var deckSpecies = new List<string>();
            foreach (WeightedId c in def.SpawnDeck)
            {
                if (c.Weight > 0) deckSpecies.Add(Resolve(c.Id, starter));
            }
            for (int i = 0; i < t.Wilds.Count; i++)
            {
                Creature c = t.Wilds[i];
                bool initial = i < def.InitialWilds;
                int lo = initial ? def.LevelMin : def.LevelMax + (nest > 0 ? 0 : 1);
                int hi = initial ? def.LevelMax : lo;
                if (c.Level < lo || c.Level > hi) p.Add("wild level " + c.Level + " not in " + lo + ".." + hi);
                if (!FromDeck(deckSpecies, c.SpeciesId, c.Level)) p.Add("wild species " + c.SpeciesId + " Lv" + c.Level + " is not a floor deck card at that level");
                if (!initial && c.Ai != WildAiState.Sleeping) p.Add("nest/vault wild not asleep");
                if (initial && c.Ai != WildAiState.Sleeping && c.Ai != WildAiState.Wandering) p.Add("initial wild ai " + c.Ai);
                if (c.NextTime != f.ArrivalTime + GameTime.FromTurns(1)) p.Add("wild next time " + c.NextTime);
            }
            return p;
        }

        /// <summary>Review W3: a first-stage card appears as itself below progression.evolveLevel and as its evolved form at or
        /// above it (R-021); other cards (single, second stage such as cairnhound) appear as themselves.</summary>
        internal static bool FromDeck(List<string> cards, string species, int level)
        {
            int evolve = GenFixtures.Db.Progression.EvolveLevel;
            foreach (string id in cards)
            {
                SpeciesDef s = GenFixtures.Db.Species(id);
                bool evolves = s.Stage == SpeciesStage.First && s.EvolvesToId != null;
                if (!evolves && id == species) return true;
                if (evolves && level < evolve && id == species) return true;
                if (evolves && level >= evolve && s.EvolvesToId == species) return true;
            }
            return false;
        }

        internal static string SpecialType(FloorState f)
        {
            foreach (RoomInfo r in f.Diagnostics.Rooms)
            {
                if (r.Role == RoomRole.Special) return r.RoomTypeId;
            }
            return null;
        }

        internal static string Resolve(string id, string starter)
        {
            int k;
            if (id == FloorDef.Unchosen1) k = 0;
            else if (id == FloorDef.Unchosen2) k = 1;
            else return id;
            foreach (SpeciesDef s in GenFixtures.Db.Starters)
            {
                if (s.Id == starter) continue;
                if (k == 0) return s.Id;
                k--;
            }
            throw new InvalidOperationException(id);
        }

        /// <summary>F-011 AC-06 per floor: each grass room 40–60 % tall grass, each pond room 30–50 % water in one 4-connected
        /// blob, no grass/water outside rooms.</summary>
        internal static List<string> Ac06(FloorTrace t, out int grassRooms, out int pondRooms)
        {
            var p = new List<string>();
            grassRooms = 0;
            pondRooms = 0;
            FloorState f = t.Floor;
            TileGrid g = f.Grid;
            foreach (RoomInfo r in f.Diagnostics.Rooms)
            {
                int cells = 0;
                int grass = 0;
                var water = new List<Pos>();
                for (int y = r.Y; y < r.Y + r.H; y++)
                {
                    for (int x = r.X; x < r.X + r.W; x++)
                    {
                        Tile tile = g[new Pos(x, y)];
                        if (!Tiles.IsFloorLike(tile)) continue;
                        cells++;
                        if (tile == Tile.TallGrass) grass++;
                        if (tile == Tile.Water) water.Add(new Pos(x, y));
                    }
                }
                if (r.RoomTypeId == "room_grass")
                {
                    grassRooms++;
                    if (grass * 100 < cells * 40 || grass * 100 > cells * 60) p.Add("grass " + grass + "/" + cells);
                }
                else if (grass > 0) p.Add("grass in " + r.RoomTypeId);
                if (r.RoomTypeId == "room_pond")
                {
                    pondRooms++;
                    if (water.Count * 100 < cells * 30 || water.Count * 100 > cells * 50) p.Add("water " + water.Count + "/" + cells);
                    if (!Connected4(water)) p.Add("pond water is not one blob");
                }
                else if (water.Count > 0) p.Add("water in " + r.RoomTypeId);
            }
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var c = new Pos(x, y);
                    Tile tile = g[c];
                    if ((tile == Tile.TallGrass || tile == Tile.ShortGrass || tile == Tile.Water) && GenFixtures.RoomAt(f, c) == null) p.Add("corridor " + tile + " at " + c);
                }
            }
            return p;
        }

        private static bool Connected4(List<Pos> cells)
        {
            if (cells.Count == 0) return false;
            var seen = new HashSet<Pos> { cells[0] };
            var queue = new List<Pos> { cells[0] };
            var set = new HashSet<Pos>(cells);
            Dir[] dirs = { Dir.N, Dir.E, Dir.S, Dir.W };
            for (int i = 0; i < queue.Count; i++)
            {
                foreach (Dir d in dirs)
                {
                    Pos n = queue[i].Step(d);
                    if (set.Contains(n) && seen.Add(n)) queue.Add(n);
                }
            }
            return seen.Count == cells.Count;
        }

        /// <summary>
        /// F-011 AC-09 (C-02): draws of this floor = what it shows — room deck = normal rooms, special deck = special rooms,
        /// trap deck = traps; Σ kind-deck draws = deck items (Random + Special + Secret placements); category draws = deck items −
        /// secret extra knots; knot kind draws = knots from the category + extra knots (= knot items among deck items);
        /// guarantee decrease = guarantees placed (per bundle/item).
        /// </summary>
        internal static List<string> Ac09(FloorTrace t)
        {
            var p = new List<string>();
            FloorState f = t.Floor;
            if (GenFixtures.DeckDraws(f, "roomDeck") != GenFixtures.CountRole(f, RoomRole.Normal)) p.Add("roomDeck draws");
            if (GenFixtures.DeckDraws(f, "specialDeck") != GenFixtures.CountRole(f, RoomRole.Special)) p.Add("specialDeck draws");
            if (GenFixtures.DeckDraws(f, "trapDeck") != f.Traps.Count) p.Add("trapDeck draws");
            int deckItems = 0;
            int knots = 0;
            foreach (ItemPlacement ip in f.Diagnostics.Placements)
            {
                if (ip.Source != PlacementSource.Random && ip.Source != PlacementSource.Special && ip.Source != PlacementSource.Secret) continue;
                deckItems++;
                if (GenFixtures.Db.Item(ip.ItemId).Category == ItemCategory.Knot) knots++;
            }
            int kinds = 0;
            foreach (WeightedId c in GenFixtures.Db.ItemDecks.CategoryDeck) kinds += GenFixtures.DeckDraws(f, "genKind:" + c.Id);
            if (kinds != deckItems) p.Add("kind draws " + kinds + " != deck items " + deckItems);
            if (GenFixtures.DeckDraws(f, "genCategory") != deckItems - f.Diagnostics.SecretExtraKnots) p.Add("category draws");
            if (GenFixtures.DeckDraws(f, "genKind:knot") != knots) p.Add("knot kind draws");
            IReadOnlyList<GuaranteeBundleDef> bundles = GenFixtures.Db.ItemDecks.Bundles;
            for (int b = 0; b < bundles.Count; b++)
            {
                foreach (ItemCount ic in bundles[b].Items)
                {
                    string key = b + ":" + ic.ItemId;
                    int dec = t.GuaranteeBefore[key] - t.GuaranteeAfter[key];
                    bool inBundle = false;
                    foreach (int fl in bundles[b].Floors) inBundle |= fl == f.Number;
                    int placed = inBundle ? t.CountPlaced(ic.ItemId, PlacementSource.Guarantee) : 0;
                    if (dec != placed) p.Add("guarantee " + key + " decreased " + dec + " but placed " + placed);
                }
            }
            return p;
        }

        /// <summary>
        /// Review R2: an R-020 check written independently of FloorConstraints (own BFS, own room graph), asserted next to it
        /// in the light and Sim F-011 AC-01 tests. Covers: every passable cell outside the secret room reachable from the
        /// arrival (walls and hidden secret doors block), the secret room sealed with exactly one secret door, a loop among
        /// the non-secret rooms, no corridor shared by the entrance and a special room, arrival → stairs ≥ minStairsWalk, wilds
        /// ≥ minWildWalk, traps on floor cells farther than trapClearance from the stairs and every door, one item per cell and
        /// none on traps or stairs, guaranteed items (guarantee/fruit/lamp) outside the secret room.
        /// </summary>
        internal static List<string> R020(FloorTrace t)
        {
            var wilds = new List<Pos>();
            foreach (Creature c in t.Wilds) wilds.Add(c.Pos);
            return R020(t.Floor, wilds, GenFixtures.Db.Layout);
        }

        internal static List<string> R020(FloorState f, IReadOnlyList<Pos> wilds, LayoutDef lay)
        {
            var p = new List<string>();
            TileGrid g = f.Grid;
            IReadOnlyList<RoomInfo> rooms = f.Diagnostics.Rooms;
            int[,] dist = Bfs(g, f.Arrival);
            RoomInfo secret = null;
            foreach (RoomInfo r in rooms)
            {
                if (r.Role == RoomRole.Secret) secret = r;
            }
            int secretDoors = 0;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var c = new Pos(x, y);
                    Tile tile = g[c];
                    if (tile == Tile.SecretDoor)
                    {
                        secretDoors++;
                        if (secret == null || !OnRing(secret, c)) p.Add("secret door " + c + " is not on the secret room's wall");
                    }
                    bool inSecret = secret != null && Inside(secret, c);
                    if (inSecret && dist[x, y] >= 0) p.Add("secret room cell " + c + " reachable");
                    if (!inSecret && tile != Tile.Wall && tile != Tile.SecretDoor && dist[x, y] < 0) p.Add("unreachable " + c);
                    if (secret != null && OnRing(secret, c) && tile != Tile.Wall && tile != Tile.SecretDoor) p.Add("secret room opening " + c + " " + tile);
                }
            }
            if (secretDoors != (secret == null ? 0 : 1)) p.Add("secret doors " + secretDoors);
            int stairs = f.StairsDown.HasValue ? dist[f.StairsDown.Value.X, f.StairsDown.Value.Y] : -1;
            if (stairs < lay.MinStairsWalk) p.Add("stairs walk " + stairs);
            foreach (Pos w in wilds)
            {
                int d = dist[w.X, w.Y];
                if (d >= 0 && d < lay.MinWildWalk) p.Add("wild " + w + " walk " + d);
            }
            foreach (TrapState tr in f.Traps)
            {
                if (!Tiles.IsFloorLike(g[tr.Cell])) p.Add("trap on " + g[tr.Cell]);
                for (int y = 0; y < g.Height; y++)
                {
                    for (int x = 0; x < g.Width; x++)
                    {
                        var c = new Pos(x, y);
                        Tile tile = g[c];
                        bool keepAway = tile == Tile.Door || tile == Tile.SecretDoor || tile == Tile.StairsUp || tile == Tile.StairsDown;
                        if (keepAway && Pos.Chebyshev(c, tr.Cell) <= lay.TrapClearance) p.Add("trap " + tr.Cell + " near " + tile + " " + c);
                    }
                }
            }
            foreach (ItemPile pile in f.Piles)
            {
                if (pile.Stacks.Count != 1 || pile.Stacks[0].Count != 1) p.Add("several items at " + pile.Cell);
                if (f.TrapAt(pile.Cell) != null) p.Add("item on trap " + pile.Cell);
                if (!Tiles.IsFloorLike(g[pile.Cell])) p.Add("item on " + g[pile.Cell]);
            }
            foreach (ItemPlacement ip in f.Diagnostics.Placements)
            {
                bool guaranteed = ip.Source == PlacementSource.Guarantee || ip.Source == PlacementSource.Fruit || ip.Source == PlacementSource.Lamp;
                if (guaranteed && secret != null && Inside(secret, ip.Cell)) p.Add("guaranteed " + ip.ItemId + " in the secret room");
            }
            RoomGraph(g, rooms, p);
            return p;
        }

        /// <summary>Corridor groups = 8-connected passable cells outside every room interior (doors included); a group touches
        /// the rooms whose passable interior cells are next to it. Loop ⇔ Σ touches − (rooms + groups) + components ≥ 1.</summary>
        private static void RoomGraph(TileGrid g, IReadOnlyList<RoomInfo> rooms, List<string> p)
        {
            var main = new List<RoomInfo>();
            foreach (RoomInfo r in rooms)
            {
                if (r.Role != RoomRole.Secret) main.Add(r);
            }
            var group = new int[g.Width, g.Height];
            for (int x = 0; x < g.Width; x++)
            {
                for (int y = 0; y < g.Height; y++) group[x, y] = -1;
            }
            var touches = new List<HashSet<int>>();
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    if (group[x, y] >= 0 || !IsCorridorCell(g, rooms, new Pos(x, y))) continue;
                    int id = touches.Count;
                    var set = new HashSet<int>();
                    touches.Add(set);
                    var queue = new List<Pos> { new Pos(x, y) };
                    group[x, y] = id;
                    for (int i = 0; i < queue.Count; i++)
                    {
                        foreach (Dir d in Dirs.All)
                        {
                            Pos n = queue[i].Step(d);
                            if (!g.InBounds(n)) continue;
                            for (int r = 0; r < main.Count; r++)
                            {
                                if (Inside(main[r], n) && g[n] != Tile.Wall) set.Add(r);
                            }
                            if (group[n.X, n.Y] >= 0 || !IsCorridorCell(g, rooms, n)) continue;
                            group[n.X, n.Y] = id;
                            queue.Add(n);
                        }
                    }
                }
            }
            int nodes = main.Count + touches.Count;
            var parent = new int[nodes];
            for (int i = 0; i < nodes; i++) parent[i] = i;
            int edges = 0;
            for (int c = 0; c < touches.Count; c++)
            {
                bool e = false;
                bool s = false;
                foreach (int r in touches[c])
                {
                    edges++;
                    int a = Find(parent, main.Count + c);
                    int b = Find(parent, r);
                    if (a != b) parent[a] = b;
                    e |= main[r].Role == RoomRole.Entrance;
                    s |= main[r].Role == RoomRole.Special;
                }
                if (e && s) p.Add("a corridor joins the entrance and a special room");
            }
            int components = 0;
            for (int i = 0; i < nodes; i++)
            {
                if (Find(parent, i) == i) components++;
            }
            if (edges - nodes + components < 1) p.Add("no loop among the rooms");
        }

        private static int Find(int[] parent, int i)
        {
            while (parent[i] != i) i = parent[i];
            return i;
        }

        private static bool IsCorridorCell(TileGrid g, IReadOnlyList<RoomInfo> rooms, Pos c)
        {
            Tile t = g[c];
            if (t == Tile.Wall || t == Tile.SecretDoor) return false;
            foreach (RoomInfo r in rooms)
            {
                if (Inside(r, c)) return false;
            }
            return true;
        }

        /// <summary>Own 8-direction BFS (diagonals free, R-003): −1 = unreachable; walls and hidden secret doors block.</summary>
        private static int[,] Bfs(TileGrid g, Pos start)
        {
            var dist = new int[g.Width, g.Height];
            for (int x = 0; x < g.Width; x++)
            {
                for (int y = 0; y < g.Height; y++) dist[x, y] = -1;
            }
            dist[start.X, start.Y] = 0;
            var queue = new Queue<Pos>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Pos c = queue.Dequeue();
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        var n = new Pos(c.X + dx, c.Y + dy);
                        if (!g.InBounds(n) || dist[n.X, n.Y] >= 0) continue;
                        if (g[n] == Tile.Wall || g[n] == Tile.SecretDoor) continue;
                        dist[n.X, n.Y] = dist[c.X, c.Y] + 1;
                        queue.Enqueue(n);
                    }
                }
            }
            return dist;
        }

        private static bool Inside(RoomInfo r, Pos c) => c.X >= r.X && c.X < r.X + r.W && c.Y >= r.Y && c.Y < r.Y + r.H;

        private static bool OnRing(RoomInfo r, Pos c) =>
            c.X >= r.X - 1 && c.X <= r.X + r.W && c.Y >= r.Y - 1 && c.Y <= r.Y + r.H && !Inside(r, c);

        /// <summary>Differences between two generation states (every deck card count and counter, guarantees, lamp).</summary>
        internal static List<string> GenStateDiff(GenState a, GenState b)
        {
            var p = new List<string>();
            foreach (RegionDef r in GenFixtures.Db.Regions)
            {
                DeckDiff(p, "room:" + r.Id, a.RoomDecks[r.Id], b.RoomDecks[r.Id]);
                DeckDiff(p, "trap:" + r.Id, a.TrapDecks[r.Id], b.TrapDecks[r.Id]);
            }
            DeckDiff(p, "special", a.SpecialRoomDeck, b.SpecialRoomDeck);
            DeckDiff(p, "category", a.GenDecks.Category, b.GenDecks.Category);
            foreach (KeyValuePair<ItemCategory, Deck> kv in a.GenDecks.Kinds) DeckDiff(p, "kind:" + kv.Key, kv.Value, b.GenDecks.Kinds[kv.Key]);
            foreach (KeyValuePair<string, int> kv in a.GuaranteeRemaining)
            {
                if (b.GuaranteeRemaining[kv.Key] != kv.Value) p.Add("guarantee " + kv.Key);
            }
            if (a.LampFloor != b.LampFloor || a.LampPlaced != b.LampPlaced) p.Add("lamp");
            return p;
        }

        internal static void DeckDiff(List<string> p, string name, Deck a, Deck b)
        {
            if (a.DrawCount != b.DrawCount || a.RefillCount != b.RefillCount || a.Remaining != b.Remaining) p.Add(name + " counters");
            for (int i = 0; i < a.Cards.Count; i++)
            {
                if (a.Cards[i].Remaining != b.Cards[i].Remaining) p.Add(name + " card " + a.Cards[i].Id);
            }
        }

        /// <summary>F-012 AC-07: after generation the floor's spawn deck lost exactly one card per generated wild.</summary>
        internal static List<string> SpawnDeckAfterGeneration(FloorTrace t)
        {
            var p = new List<string>();
            Deck d = t.Floor.SpawnDeck;
            if (d.Remaining != d.Size - t.Wilds.Count) p.Add("spawn deck remaining " + d.Remaining + " != " + d.Size + " - " + t.Wilds.Count);
            if (d.DrawCount != t.Wilds.Count) p.Add("spawn deck draws " + d.DrawCount);
            return p;
        }
    }
}
