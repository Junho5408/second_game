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
            int nest = special == "room_nest" ? 3 : 0;
            int vault = special == "room_vault" ? 1 : 0;
            if (t.Wilds.Count != def.InitialWilds + nest + vault) p.Add("wilds " + t.Wilds.Count + " for special " + special);
            var deckSpecies = new HashSet<string>();
            foreach (WeightedId c in def.SpawnDeck)
            {
                if (c.Weight <= 0) continue;
                string id = Resolve(c.Id, starter);
                deckSpecies.Add(id);
                SpeciesDef s = GenFixtures.Db.Species(id);
                if (s.EvolvesToId != null) deckSpecies.Add(s.EvolvesToId); // Lv ≥ 7 appears evolved (R-021)
            }
            for (int i = 0; i < t.Wilds.Count; i++)
            {
                Creature c = t.Wilds[i];
                bool initial = i < def.InitialWilds;
                int lo = initial ? def.LevelMin : def.LevelMax + (nest > 0 ? 0 : 1);
                int hi = initial ? def.LevelMax : lo;
                if (c.Level < lo || c.Level > hi) p.Add("wild level " + c.Level + " not in " + lo + ".." + hi);
                if (!deckSpecies.Contains(c.SpeciesId)) p.Add("wild species " + c.SpeciesId + " not in the floor deck");
                if (!initial && c.Ai != WildAiState.Sleeping) p.Add("nest/vault wild not asleep");
                if (initial && c.Ai != WildAiState.Sleeping && c.Ai != WildAiState.Wandering) p.Add("initial wild ai " + c.Ai);
                if (c.NextTime != f.ArrivalTime + GameTime.FromTurns(1)) p.Add("wild next time " + c.NextTime);
            }
            return p;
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
