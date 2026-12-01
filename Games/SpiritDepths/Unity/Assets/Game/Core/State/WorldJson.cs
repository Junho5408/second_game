using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// Canonical JSON of the whole world (DS-20 "world" body) — the save body and the state fingerprint. Same state ⇔ same string.
    /// Keys follow the DS-20 tables in order; times are integer quarters; enum values are lower-case names; collections are in
    /// fixed order (creatures by Id, cells (y, x), definition order). Dictionary-backed collections are written in the W-07 order,
    /// never in dictionary enumeration order. The reverse direction is Save/WorldDecoder (P10).
    /// </summary>
    public static class WorldJson
    {
        public static JsonValue ToJson(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            return new JsonObjectBuilder()
                .Add("run", RunJson(w.Run))
                .Add("now", w.Now.Quarters)
                .Add("timeEventsDoneAt", w.TimeEventsDoneAt.Quarters)
                .Add("nextCreatureId", w.NextCreatureIdPeek)
                .Add("progress", new JsonObjectBuilder()
                    .Add("state", Hex(w.Progress.Core.State))
                    .Add("inc", Hex(w.Progress.Core.Inc))
                    .Build())
                .Add("light", w.Light)
                .Add("lastHeroTarget", IntOrNull(w.LastHeroTargetId))
                .Add("party", PartyJson(w.Party))
                .Add("bag", BagJson(w.Bag))
                .Add("identify", IdentifyJson(w.Content, w.Identify))
                .Add("gen", GenJson(w.Content, w.Gen))
                .Add("dropDecks", ItemDecksJson(w.Content, w.DropDecks))
                .Add("pending", PendingJson(w.Pending))
                .Add("floor", w.Floor == null ? JsonValue.MakeNull() : FloorJson(w.Floor))
                .Add("creatures", Arr(w.Creatures, c => CreatureJson(w, c)))
                .Add("log", Arr(w.Log.Lines, l => new JsonObjectBuilder()
                    .Add("t", l.Time.Quarters)
                    .Add("c", Lower(l.Category))
                    .Add("text", l.Text)
                    .Build()))
                .Build();
        }

        /// <summary>JsonWriter.Write(ToJson(w)) — compact canonical text.</summary>
        public static string Encode(World w) => JsonWriter.Write(ToJson(w));

        // ---- parts ----

        private static JsonValue RunJson(RunInfo r) => new JsonObjectBuilder()
            .Add("seed", (long)r.Seed)
            .Add("starter", r.StarterId)
            .Add("result", Lower(r.Result))
            .Add("cause", r.DeathCause)
            .Add("maxFloor", r.MaxFloorReached)
            .Add("finalAllies", Arr(r.FinalAllySpeciesIds, JsonValue.MakeString))
            .Build();

        private static JsonValue PartyJson(Party p) => new JsonObjectBuilder()
            .Add("hero", p.HeroId == 0 ? JsonValue.MakeNull() : JsonValue.MakeNumber(p.HeroId))
            .Add("allies", Arr(p.AllyIds, id => JsonValue.MakeNumber(id)))
            .Add("mode", Lower(p.Mode))
            .Add("focus", IntOrNull(p.FocusId))
            .Add("focusUnseen", p.FocusUnseenTurns)
            .Build();

        private static JsonValue BagJson(Bag bag)
        {
            var items = new List<JsonValue>(Bag.Slots);
            for (int i = 0; i < Bag.Slots; i++) items.Add(StackOrNull(bag[i]));
            return JsonValue.MakeArray(items);
        }

        private static JsonValue IdentifyJson(ContentDb db, IdentifyState s)
        {
            var assigned = new List<JsonValue>();
            foreach (ItemDef d in db.ItemList)
            {
                if (s.AssignedName.TryGetValue(d.Id, out string name))
                    assigned.Add(JsonValue.MakeArray(new[] { JsonValue.MakeString(d.Id), JsonValue.MakeString(name) }));
            }
            // Assigned IDs that are not item definitions (should not happen) follow in ordinal order so nothing is lost.
            foreach (string id in SortedKeys(s.AssignedName.Keys))
            {
                if (!db.TryGetItem(id, out _))
                    assigned.Add(JsonValue.MakeArray(new[] { JsonValue.MakeString(id), JsonValue.MakeString(s.AssignedName[id]) }));
            }
            return new JsonObjectBuilder()
                .Add("assigned", JsonValue.MakeArray(assigned))
                .Add("identified", Arr(s.IdentifiedIds, JsonValue.MakeString))
                .Build();
        }

        private static JsonValue GenJson(ContentDb db, GenState g) => new JsonObjectBuilder()
            .Add("roomDecks", RegionDecksJson(db, g.RoomDecks))
            .Add("specialDeck", DeckJson(g.SpecialRoomDeck))
            .Add("trapDecks", RegionDecksJson(db, g.TrapDecks))
            .Add("genDecks", ItemDecksJson(db, g.GenDecks))
            .Add("guarantees", GuaranteesJson(db, g.GuaranteeRemaining))
            .Add("lampFloor", g.LampFloor)
            .Add("lampPlaced", g.LampPlaced)
            .Build();

        /// <summary>regions.json definition order (W-07); unknown region IDs follow in ordinal order.</summary>
        private static JsonValue RegionDecksJson(ContentDb db, IReadOnlyDictionary<string, Deck> decks)
        {
            var order = new List<string>();
            foreach (RegionDef r in db.Regions)
            {
                if (decks.ContainsKey(r.Id)) order.Add(r.Id);
            }
            foreach (string id in SortedKeys(decks.Keys))
            {
                if (!db.TryGetRegion(id, out _)) order.Add(id);
            }
            var items = new List<JsonValue>();
            foreach (string id in order)
            {
                items.Add(new JsonObjectBuilder().Add("region", id).Add("deck", DeckJson(decks[id])).Build());
            }
            return JsonValue.MakeArray(items);
        }

        /// <summary>Bundle number ascending, then the item's position inside that bundle (W-07); unknown items last, ordinal.</summary>
        private static JsonValue GuaranteesJson(ContentDb db, IReadOnlyDictionary<string, int> remaining)
        {
            var entries = new List<GuaranteeEntry>();
            foreach (KeyValuePair<string, int> kv in remaining)
            {
                int colon = kv.Key.IndexOf(':');
                if (colon <= 0 || !int.TryParse(kv.Key.Substring(0, colon), NumberStyles.None, CultureInfo.InvariantCulture, out int bundle))
                    throw new InvalidOperationException("bad guarantee key: " + kv.Key);
                string item = kv.Key.Substring(colon + 1);
                int itemIndex = int.MaxValue;
                IReadOnlyList<GuaranteeBundleDef> bundles = db.ItemDecks.Bundles;
                if (bundle < bundles.Count)
                {
                    for (int i = 0; i < bundles[bundle].Items.Count; i++)
                    {
                        if (string.Equals(bundles[bundle].Items[i].ItemId, item, StringComparison.Ordinal))
                        {
                            itemIndex = i;
                            break;
                        }
                    }
                }
                entries.Add(new GuaranteeEntry(bundle, itemIndex, item, kv.Value));
            }
            entries.Sort((a, b) =>
            {
                int c = a.Bundle.CompareTo(b.Bundle);
                if (c != 0) return c;
                c = a.ItemIndex.CompareTo(b.ItemIndex);
                return c != 0 ? c : string.CompareOrdinal(a.Item, b.Item);
            });
            var items = new List<JsonValue>();
            foreach (GuaranteeEntry e in entries)
            {
                items.Add(new JsonObjectBuilder().Add("bundle", e.Bundle).Add("item", e.Item).Add("remaining", e.Remaining).Build());
            }
            return JsonValue.MakeArray(items);
        }

        /// <summary>ITEMDECKS: kinds in categoryDeck order (W-07); categories missing from it follow in enum order.</summary>
        private static JsonValue ItemDecksJson(ContentDb db, ItemDeckState s)
        {
            var order = new List<ItemCategory>();
            foreach (WeightedId wid in db.ItemDecks.CategoryDeck)
            {
                if (TryCategory(wid.Id, out ItemCategory cat) && s.Kinds.ContainsKey(cat) && !order.Contains(cat)) order.Add(cat);
            }
            foreach (ItemCategory cat in AllCategories)
            {
                if (s.Kinds.ContainsKey(cat) && !order.Contains(cat)) order.Add(cat);
            }
            var kinds = new List<JsonValue>();
            foreach (ItemCategory cat in order)
            {
                kinds.Add(new JsonObjectBuilder().Add("category", Lower(cat)).Add("deck", DeckJson(s.Kinds[cat])).Build());
            }
            return new JsonObjectBuilder()
                .Add("category", DeckJson(s.Category))
                .Add("kinds", JsonValue.MakeArray(kinds))
                .Build();
        }

        private static JsonValue PendingJson(PendingState p)
        {
            JsonValue item = JsonValue.MakeNull();
            if (p.Item != null)
            {
                item = new JsonObjectBuilder()
                    .Add("item", p.Item.ItemId)
                    .Add("candidates", Arr(p.Item.Candidates, ChoiceJson))
                    .Add("readAt", p.Item.ReadAt.Quarters)
                    .Build();
            }
            return new JsonObjectBuilder()
                .Add("learnQueue", Arr(p.LearnQueue, r => new JsonObjectBuilder().Add("member", r.MemberId).Add("move", r.MoveId).Build()))
                .Add("learnWaiting", p.LearnWaiting)
                .Add("item", item)
                .Build();
        }

        private static JsonValue ChoiceJson(ChoiceRef c) => c.Kind == ChoiceKind.Creature
            ? new JsonObjectBuilder().Add("creature", c.CreatureId).Build()
            : new JsonObjectBuilder().Add("item", c.ItemId).Build();

        private static JsonValue FloorJson(FloorState f)
        {
            TileGrid g = f.Grid;
            var tiles = new List<JsonValue>(g.Height);
            var remembered = new List<JsonValue>(g.Height);
            var rememberedItems = new List<JsonValue>();
            var sb = new StringBuilder(g.Width);
            for (int y = 0; y < g.Height; y++)
            {
                sb.Length = 0;
                for (int x = 0; x < g.Width; x++) sb.Append(TileChar(g[new Pos(x, y)]));
                tiles.Add(JsonValue.MakeString(sb.ToString()));
                sb.Length = 0;
                for (int x = 0; x < g.Width; x++) sb.Append(f.Remembered[y * g.Width + x] ? '1' : '0');
                remembered.Add(JsonValue.MakeString(sb.ToString()));
                for (int x = 0; x < g.Width; x++)
                {
                    string top = f.RememberedTopItem[y * g.Width + x];
                    if (top != null)
                        rememberedItems.Add(JsonValue.MakeArray(new[] { JsonValue.MakeNumber(x), JsonValue.MakeNumber(y), JsonValue.MakeString(top) }));
                }
            }
            FloorDiagnostics d = f.Diagnostics ?? new FloorDiagnostics();
            var draws = new List<string>(d.DeckDraws.Keys);
            draws.Sort(StringComparer.Ordinal);
            return new JsonObjectBuilder()
                .Add("number", f.Number)
                .Add("region", f.RegionId)
                .Add("kind", Lower(f.Kind))
                .Add("testRoom", f.IsTestRoom)
                .Add("width", g.Width)
                .Add("height", g.Height)
                .Add("tiles", JsonValue.MakeArray(tiles))
                .Add("remembered", JsonValue.MakeArray(remembered))
                .Add("rememberedItems", JsonValue.MakeArray(rememberedItems))
                .Add("traps", Arr(f.Traps, t => new JsonObjectBuilder()
                    .Add("x", t.Cell.X).Add("y", t.Cell.Y).Add("trap", t.TrapId).Add("hidden", t.Hidden).Build()))
                .Add("piles", Arr(f.Piles, p => new JsonObjectBuilder()
                    .Add("x", p.Cell.X).Add("y", p.Cell.Y).Add("stacks", Arr(p.Stacks, StackJson)).Build()))
                .Add("arrival", PosJson(f.Arrival))
                .Add("stairsDown", PosOrNull(f.StairsDown))
                .Add("bossStairs", PosOrNull(f.BossStairsCell))
                .Add("spawnDeck", DeckJson(f.SpawnDeck))
                .Add("initialWilds", f.InitialWildCount)
                .Add("arrivalTime", f.ArrivalTime.Quarters)
                .Add("respawn", f.RespawnEnabled)
                .Add("respawnsDone", f.RespawnsDone)
                .Add("diagnostics", new JsonObjectBuilder()
                    .Add("attempts", d.Attempts)
                    .Add("rooms", Arr(d.Rooms, r => new JsonObjectBuilder()
                        .Add("x", r.X).Add("y", r.Y).Add("w", r.W).Add("h", r.H).Add("type", r.RoomTypeId).Add("role", Lower(r.Role)).Build()))
                    .Add("deckDraws", Arr(draws, k => JsonValue.MakeArray(new[] { JsonValue.MakeString(k), JsonValue.MakeNumber(d.DeckDraws[k]) })))
                    .Add("secretExtraKnots", d.SecretExtraKnots)
                    .Add("placements", Arr(d.Placements, p => new JsonObjectBuilder()
                        .Add("x", p.Cell.X).Add("y", p.Cell.Y).Add("item", p.ItemId).Add("source", Lower(p.Source)).Build()))
                    .Build())
                .Build();
        }

        private static JsonValue CreatureJson(World w, Creature c)
        {
            var cooldowns = new List<JsonValue>();
            foreach (KeyValuePair<string, GameTime> kv in c.CooldownsSorted())
            {
                if (kv.Value > w.Now) // only cooldowns still running (DS-20)
                    cooldowns.Add(JsonValue.MakeArray(new[] { JsonValue.MakeString(kv.Key), JsonValue.MakeNumber(kv.Value.Quarters) }));
            }
            JsonValue overrideJson = JsonValue.MakeNull();
            if (c.Override != null)
            {
                overrideJson = JsonValue.MakeArray(new[]
                {
                    IntOrNull(c.Override.Hp), IntOrNull(c.Override.Atk), IntOrNull(c.Override.Def), IntOrNull(c.Override.Agi),
                });
            }
            return new JsonObjectBuilder()
                .Add("id", c.Id)
                .Add("species", c.SpeciesId)
                .Add("side", Lower(c.Side))
                .Add("boss", c.IsBoss)
                .Add("summon", c.IsSummon)
                .Add("element", c.ElementId)
                .Add("level", c.Level)
                .Add("exp", c.Exp)
                .Add("hp", c.Hp)
                .Add("x", c.Pos.X)
                .Add("y", c.Pos.Y)
                .Add("next", c.NextTime.Quarters)
                .Add("perm", JsonValue.MakeArray(new[] { JsonValue.MakeNumber(c.PermHp), JsonValue.MakeNumber(c.PermAtk), JsonValue.MakeNumber(c.PermDef) }))
                .Add("knot", c.KnotId)
                .Add("moves", Arr(c.MoveSlots, m => m == null ? JsonValue.MakeNull() : JsonValue.MakeString(m)))
                .Add("cooldowns", JsonValue.MakeArray(cooldowns))
                .Add("statuses", Arr(c.Statuses, s => new JsonObjectBuilder()
                    .Add("id", s.StatusId).Add("at", s.AppliedAt.Quarters).Add("dur", s.Duration).Add("actions", s.ActionsLeft).Build()))
                .Add("dazeImmuneFrom", TimeOrNull(c.DazeImmuneFrom))
                .Add("override", overrideJson)
                .Add("bossPhase", c.BossPhase)
                .Add("forcedMove", c.ForcedMoveId)
                .Add("ai", Lower(c.Ai))
                .Add("aiGoal", PosOrNull(c.AiGoal))
                .Add("lastSeen", PosOrNull(c.LastSeen))
                .Add("investigateWaits", c.InvestigateWaits)
                .Add("fleeUntil", TimeOrNull(c.FleeUntil))
                .Add("traitFleeUsed", c.TraitFleeUsed)
                .Build();
        }

        // ---- helpers ----

        /// <summary>DECK = {"cards": [[id, weight, remaining], …], "draws", "refills"}; null deck → null.</summary>
        private static JsonValue DeckJson(Deck d)
        {
            if (d == null) return JsonValue.MakeNull();
            return new JsonObjectBuilder()
                .Add("cards", Arr(d.Cards, card => JsonValue.MakeArray(new[]
                {
                    JsonValue.MakeString(card.Id), JsonValue.MakeNumber(card.Weight), JsonValue.MakeNumber(card.Remaining),
                })))
                .Add("draws", d.DrawCount)
                .Add("refills", d.RefillCount)
                .Build();
        }

        private static JsonValue StackJson(ItemStack s) => new JsonObjectBuilder().Add("item", s.ItemId).Add("count", s.Count).Build();

        private static JsonValue StackOrNull(ItemStack s) => s == null ? JsonValue.MakeNull() : StackJson(s);

        private static JsonValue PosJson(Pos p) => JsonValue.MakeArray(new[] { JsonValue.MakeNumber(p.X), JsonValue.MakeNumber(p.Y) });

        private static JsonValue PosOrNull(Pos? p) => p.HasValue ? PosJson(p.Value) : JsonValue.MakeNull();

        private static JsonValue IntOrNull(int? v) => v.HasValue ? JsonValue.MakeNumber(v.Value) : JsonValue.MakeNull();

        private static JsonValue TimeOrNull(GameTime? t) => t.HasValue ? JsonValue.MakeNumber(t.Value.Quarters) : JsonValue.MakeNull();

        private static JsonValue Arr<T>(IEnumerable<T> items, Func<T, JsonValue> f)
        {
            var list = new List<JsonValue>();
            foreach (T item in items) list.Add(f(item));
            return JsonValue.MakeArray(list);
        }

        private static string Hex(ulong v) => v.ToString("x16", CultureInfo.InvariantCulture);

        private static string Lower<TEnum>(TEnum e) where TEnum : struct => e.ToString().ToLowerInvariant();

        private static List<string> SortedKeys(IEnumerable<string> keys)
        {
            var list = new List<string>(keys);
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        private static readonly IReadOnlyList<ItemCategory> AllCategories = Array.AsReadOnly(new[]
        {
            ItemCategory.Dew, ItemCategory.Charm, ItemCategory.Fruit, ItemCategory.Ribbon, ItemCategory.Knot, ItemCategory.Special,
        });

        private static bool TryCategory(string id, out ItemCategory cat)
        {
            foreach (ItemCategory c in AllCategories)
            {
                if (string.Equals(Lower(c), id, StringComparison.Ordinal))
                {
                    cat = c;
                    return true;
                }
            }
            cat = ItemCategory.Dew;
            return false;
        }

        /// <summary>DS-20 tile letters.</summary>
        internal static char TileChar(Tile t)
        {
            switch (t)
            {
                case Tile.Wall: return '#';
                case Tile.Floor: return '.';
                case Tile.Door: return '+';
                case Tile.TallGrass: return '"';
                case Tile.ShortGrass: return ',';
                case Tile.Water: return '~';
                case Tile.StairsUp: return '<';
                case Tile.StairsDown: return '>';
                case Tile.SecretDoor: return 'S';
                case Tile.Spring: return '*';
                case Tile.SpringDry: return 'o';
                case Tile.Ash: return ':';
                default: throw new ArgumentOutOfRangeException(nameof(t));
            }
        }

        private sealed class GuaranteeEntry
        {
            internal GuaranteeEntry(int bundle, int itemIndex, string item, int remaining)
            {
                Bundle = bundle;
                ItemIndex = itemIndex;
                Item = item;
                Remaining = remaining;
            }

            internal int Bundle { get; }
            internal int ItemIndex { get; }
            internal string Item { get; }
            internal int Remaining { get; }
        }
    }
}
