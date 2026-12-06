using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using static SpiritDepths.Core.Save.SaveJson;

namespace SpiritDepths.Core.Save
{
    /// <summary>
    /// DS-20 world JSON → <see cref="World"/> (IC-14b; the reverse of <see cref="WorldJson"/>). Rebuilds the state through the
    /// IC-07 internal API in the IC-14b order (blank world → scalars → bag/identify → decks → pending → floor → creatures in
    /// Id order with SetNextCreatureId before each AddCreature → RestoreParty → log → nextCreatureId) without running rules
    /// (no events, no memory update, no listeners). The per-cell creature index (AD-43) is built by SetFloor and AddCreature,
    /// vision caches start empty, the party lists are rebuilt by RestoreParty.
    /// <para>Every corrupt input is a <see cref="FormatException"/> (→ LoadError.Corrupt): a missing key, a null where DS-20
    /// allows none, a wrong JSON kind, an integer/hex outside its range, an enum spelling, and every content id the internal
    /// API would accept silently — items, moves, statuses, traps, regions, room types, elements, species, name ids — is checked
    /// here against the <see cref="ContentDb"/> (review 021 W-02). Exceptions of the internal API (ArgumentException and
    /// derived, KeyNotFoundException, InvalidOperationException, JsonException, OverflowException) are wrapped as well.</para>
    /// <para>World invariants (review 012 R-1/R-2) are FormatExceptions too: the floor is at most the largest content floor
    /// and every row is checked before the grid is allocated; 1 ≤ floor.number ≤ floors.json count and maxFloor ≥
    /// floor.number; creatures only with a floor, each on its own passable in-grid cell, next ≥ now, aiGoal/lastSeen on the
    /// grid; a run in progress on a floor has a hero; the pending item's creature candidates exist; a waiting learn choice
    /// belongs to an existing party member; queued learn members, lastHeroTarget and party.focus are ids that were handed
    /// out (review 012 R-6: a focus may name a creature that is gone until FocusPhase releases it at the next whole time).</para>
    /// <para>Not restored (DS-20 "저장하지 않는 것"): Travel/Rest, test hooks, vision caches, scratch buffers, the deferred-faint
    /// list and the run-end hand-over (always empty between steps). Cooldowns already over at save time were not written.</para>
    /// </summary>
    public static class WorldDecoder
    {
        /// <summary>db / rules null → <see cref="ArgumentNullException"/>; any problem with <paramref name="world"/> →
        /// <see cref="FormatException"/>.</summary>
        public static World Decode(JsonValue world, ContentDb db, RuleSet rules)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (world == null) throw new FormatException("world: missing");
            try
            {
                return new Reader(db).Read(world, rules);
            }
            catch (FormatException)
            {
                throw;
            }
            catch (ArgumentException e)
            {
                throw new FormatException(e.Message, e);
            }
            catch (KeyNotFoundException e)
            {
                throw new FormatException(e.Message, e);
            }
            catch (InvalidOperationException e)
            {
                throw new FormatException(e.Message, e);
            }
            catch (JsonException e)
            {
                throw new FormatException(e.Message, e);
            }
            catch (OverflowException e)
            {
                throw new FormatException(e.Message, e);
            }
        }

        /// <summary>DS-20 tile letter → tile; anything else → FormatException.</summary>
        internal static Tile TileOf(char c, JsonValue at, string key)
        {
            switch (c)
            {
                case '#': return Tile.Wall;
                case '.': return Tile.Floor;
                case '+': return Tile.Door;
                case '"': return Tile.TallGrass;
                case ',': return Tile.ShortGrass;
                case '~': return Tile.Water;
                case '<': return Tile.StairsUp;
                case '>': return Tile.StairsDown;
                case 'S': return Tile.SecretDoor;
                case '*': return Tile.Spring;
                case 'o': return Tile.SpringDry;
                case ':': return Tile.Ash;
                default: throw Bad(at, key, "unknown tile letter '" + c + "'");
            }
        }

        /// <summary>One decode: the content db plus the id checks.</summary>
        private sealed class Reader
        {
            private readonly ContentDb _db;
            private readonly int _maxWidth;
            private readonly int _maxHeight;

            internal Reader(ContentDb db)
            {
                _db = db;
                // The largest floor the game makes: the generator's layout size or a boss map (review 012 R-1).
                _maxWidth = db.Layout.MapWidth;
                _maxHeight = db.Layout.MapHeight;
                foreach (BossDef boss in db.Bosses)
                {
                    _maxHeight = Math.Max(_maxHeight, boss.MapRows.Count);
                    foreach (string row in boss.MapRows) _maxWidth = Math.Max(_maxWidth, row.Length);
                }
            }

            internal World Read(JsonValue root, RuleSet rules)
            {
                ExpectObject(root, null, null);

                // 1. run
                JsonValue run = Obj(root, "run");
                long seed = AsLong(Member(run, "seed"), run, "seed");
                if (seed < 0 || seed > uint.MaxValue) throw Bad(run, "seed", "outside 0..4294967295");
                string starter = Species(run, "starter");
                World w = World.CreateBlank(_db, rules, (uint)seed, starter);
                RunResult result = EnumOf<RunResult>(run, "result");
                if (result == RunResult.Abandon) throw Bad(run, "result", "abandon is never written to a world");
                w.Run.Result = result;
                w.Run.DeathCause = StrOrNull(run, "cause");
                w.Run.MaxFloorReached = IntAtLeast(run, "maxFloor", 0);
                var finalAllies = new List<string>();
                foreach (JsonValue v in Arr(run, "finalAllies")) finalAllies.Add(SpeciesId(AsStr(v, run, "finalAllies"), run, "finalAllies"));
                w.Run.SetFinalAllies(finalAllies);

                // 2. scalars
                w.SetNow(new GameTime(Int(root, "now")));
                w.SetTimeEventsDoneAt(new GameTime(Int(root, "timeEventsDoneAt")));
                JsonValue progress = Obj(root, "progress");
                ulong state = Hex16(progress, "state");
                ulong inc = Hex16(progress, "inc");
                if ((inc & 1UL) == 0) throw Bad(progress, "inc", "must be odd");
                w.Progress = new RngStream(StreamKind.Progress, new Pcg32(state, inc));
                w.SetLight(Int(root, "light"));
                w.LastHeroTargetId = IntOrNull(root, "lastHeroTarget");

                // 3. bag, identify
                ReadBag(w, root);
                ReadIdentify(w, Obj(root, "identify"));

                // 4. decks
                ReadGen(w, Obj(root, "gen"));
                w.DropDecks = ItemDecks(Obj(root, "dropDecks"));

                // 5. pending
                ReadPending(w, Obj(root, "pending"));

                // 6. floor
                JsonValue floor = ObjOrNull(root, "floor");
                if (floor != null)
                {
                    w.SetFloor(ReadFloor(floor));
                    if (w.Run.MaxFloorReached < w.Floor.Number)
                        throw Bad(run, "maxFloor", w.Run.MaxFloorReached + " is below the current floor " + w.Floor.Number);
                }

                // 7. creatures (Id ascending)
                IReadOnlyList<JsonValue> creatures = Arr(root, "creatures");
                int lastId = 0;
                foreach (JsonValue c in creatures)
                {
                    ExpectObject(c, root, "creatures");
                    int id = Int(c, "id");
                    if (id <= lastId) throw Bad(c, "id", "creature ids must be ascending and >= 1");
                    lastId = id;
                    ReadCreature(w, c, id);
                }

                // 8. party
                JsonValue party = Obj(root, "party");
                int? hero = IntOrNull(party, "hero");
                var allies = new List<int>();
                foreach (JsonValue v in Arr(party, "allies")) allies.Add(AsInt(v, party, "allies"));
                w.RestoreParty(hero ?? 0, allies);
                w.Party.Mode = EnumOf<PartyMode>(party, "mode");
                w.Party.FocusId = IntOrNull(party, "focus");
                w.Party.FocusUnseenTurns = IntAtLeast(party, "focusUnseen", 0);
                CheckReferences(w, root, party, Int(root, "nextCreatureId"));

                // 9. log
                foreach (JsonValue l in Arr(root, "log"))
                {
                    ExpectObject(l, root, "log");
                    w.Log.Add(new LogLine(new GameTime(Int(l, "t")), Str(l, "text"), EnumOf<LogCategory>(l, "c")));
                }

                // 10. next creature id last (step 7 moved it to the last Id + 1)
                w.SetNextCreatureId(Int(root, "nextCreatureId"));
                return w;
            }

            /// <summary>
            /// Review 012 R-2/R-6: creature references the rules follow without a null check. A run in progress on a floor
            /// has a hero; the pending item's creature candidates exist (the choice stops the step at once and only
            /// ChooseItemTarget is accepted, so nothing can remove them); a waiting learn choice belongs to an existing party
            /// member (ProcessLearnQueue only waits for one, and only LearnChoice is accepted meanwhile). Ids that may
            /// legitimately outlive their creature only have to be ids that were handed out (1 ≤ id &lt; nextCreatureId):
            /// lastHeroTarget (never cleared, MoveUse), queued learn requests behind the waiting one (GrowthRules skips gone
            /// members) and party.focus (FocusPhase releases a gone or recruited focus only at the next whole time; Release
            /// and an ally fainting do not clear it).
            /// </summary>
            private static void CheckReferences(World w, JsonValue root, JsonValue party, int nextId)
            {
                if (w.Floor != null && w.Run.Result == RunResult.None && w.Party.HeroId == 0)
                    throw Bad(party, "hero", "a run in progress on a floor needs a hero");
                if (w.Party.FocusId.HasValue && (w.Party.FocusId.Value < 1 || w.Party.FocusId.Value >= nextId))
                    throw Bad(party, "focus", "#" + w.Party.FocusId.Value + " was never a creature id");
                if (w.LastHeroTargetId.HasValue && (w.LastHeroTargetId.Value < 1 || w.LastHeroTargetId.Value >= nextId))
                    throw Bad(root, "lastHeroTarget", "#" + w.LastHeroTargetId.Value + " was never a creature id");
                JsonValue pending = root["pending"];
                ItemChoice item = w.Pending.Item;
                if (item != null)
                {
                    foreach (ChoiceRef r in item.Candidates)
                    {
                        if (r.Kind == ChoiceKind.Creature && w.Get(r.CreatureId) == null)
                            throw Bad(pending, "item", "candidate creature #" + r.CreatureId + " does not exist");
                    }
                }
                IReadOnlyList<LearnRequest> queue = w.Pending.LearnQueue;
                foreach (LearnRequest r in queue)
                {
                    if (r.MemberId < 1 || r.MemberId >= nextId) throw Bad(pending, "learnQueue", "#" + r.MemberId + " was never a creature id");
                }
                if (w.Pending.LearnWaiting)
                {
                    if (queue.Count == 0) throw Bad(pending, "learnWaiting", "waiting without a learn request");
                    Creature m = w.Get(queue[0].MemberId);
                    if (m == null || m.Side == Side.Wild)
                        throw Bad(pending, "learnQueue", "the waiting choice of #" + queue[0].MemberId + " has no party member");
                }
            }

            // ---- parts ----

            private void ReadBag(World w, JsonValue root)
            {
                IReadOnlyList<JsonValue> slots = Arr(root, "bag");
                if (slots.Count != Bag.Slots) throw Bad(root, "bag", "expected " + Bag.Slots + " slots, found " + slots.Count);
                for (int i = 0; i < slots.Count; i++)
                {
                    JsonValue s = slots[i];
                    if (IsNull(s)) continue;
                    ExpectObject(s, root, "bag");
                    w.Bag.SetSlot(i, Item(s, "item"), IntAtLeast(s, "count", 1));
                }
            }

            private void ReadIdentify(World w, JsonValue identify)
            {
                foreach (JsonValue pair in Arr(identify, "assigned"))
                {
                    IReadOnlyList<JsonValue> t = Tuple(pair, identify, "assigned", 2);
                    string item = ItemId(AsStr(t[0], identify, "assigned"), identify, "assigned");
                    string name = AsStr(t[1], identify, "assigned");
                    if (!IsNameId(name)) throw Bad(identify, "assigned", "unknown name id '" + name + "'");
                    w.Identify.Assign(item, name);
                }
                foreach (JsonValue v in Arr(identify, "identified"))
                    w.Identify.Identify(ItemId(AsStr(v, identify, "identified"), identify, "identified"));
            }

            private void ReadGen(World w, JsonValue gen)
            {
                var g = new GenState();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (JsonValue e in Arr(gen, "roomDecks"))
                {
                    ExpectObject(e, gen, "roomDecks");
                    string region = Region(e, "region");
                    if (!seen.Add(region)) throw Bad(e, "region", "listed twice");
                    g.SetRoomDeck(region, ReadDeck(Obj(e, "deck"), IsRoomType));
                }
                JsonValue special = ObjOrNull(gen, "specialDeck");
                g.SpecialRoomDeck = special == null ? null : ReadDeck(special, IsRoomType);
                seen.Clear();
                foreach (JsonValue e in Arr(gen, "trapDecks"))
                {
                    ExpectObject(e, gen, "trapDecks");
                    string region = Region(e, "region");
                    if (!seen.Add(region)) throw Bad(e, "region", "listed twice");
                    g.SetTrapDeck(region, ReadDeck(Obj(e, "deck"), IsTrap));
                }
                g.GenDecks = ItemDecks(Obj(gen, "genDecks"));
                int bundles = _db.ItemDecks.Bundles.Count;
                seen.Clear();
                foreach (JsonValue e in Arr(gen, "guarantees"))
                {
                    ExpectObject(e, gen, "guarantees");
                    int bundle = Int(e, "bundle");
                    if (bundle < 0 || bundle >= bundles) throw Bad(e, "bundle", "no bundle " + bundle);
                    string item = Item(e, "item");
                    if (!seen.Add(GenState.GuaranteeKey(bundle, item))) throw Bad(e, "item", "listed twice");
                    g.SetGuarantee(bundle, item, IntAtLeast(e, "remaining", 0));
                }
                g.LampFloor = IntAtLeast(gen, "lampFloor", 0);
                g.LampPlaced = Bool(gen, "lampPlaced");
                w.Gen = g;
            }

            /// <summary>ITEMDECKS: category deck (card ids = categories) and kind decks (card ids = items).</summary>
            private ItemDeckState ItemDecks(JsonValue o)
            {
                var s = new ItemDeckState();
                JsonValue category = ObjOrNull(o, "category");
                s.Category = category == null ? null : ReadDeck(category, IsCategory);
                var seen = new HashSet<ItemCategory>();
                foreach (JsonValue k in Arr(o, "kinds"))
                {
                    ExpectObject(k, o, "kinds");
                    ItemCategory cat = EnumOf<ItemCategory>(k, "category");
                    if (!seen.Add(cat)) throw Bad(k, "category", "listed twice");
                    s.SetKind(cat, ReadDeck(Obj(k, "deck"), IsItem));
                }
                return s;
            }

            /// <summary>DECK = {"cards": [[id, weight, remaining], …], "draws", "refills"} → Deck + Restore.</summary>
            private static Deck ReadDeck(JsonValue o, Func<string, bool> validId)
            {
                IReadOnlyList<JsonValue> cards = Arr(o, "cards");
                if (cards.Count == 0) throw Bad(o, "cards", "a deck needs cards");
                var defs = new List<DeckCard>(cards.Count);
                var remaining = new List<int>(cards.Count);
                foreach (JsonValue c in cards)
                {
                    IReadOnlyList<JsonValue> t = Tuple(c, o, "cards", 3);
                    string id = AsStr(t[0], o, "cards");
                    if (!validId(id)) throw Bad(o, "cards", "unknown card id '" + id + "'");
                    int weight = AsInt(t[1], o, "cards");
                    if (weight < 1) throw Bad(o, "cards", "card weight must be >= 1");
                    defs.Add(new DeckCard(id, weight));
                    remaining.Add(AsInt(t[2], o, "cards"));
                }
                var d = new Deck(defs);
                d.Restore(remaining, Int(o, "draws"), Int(o, "refills"));
                return d;
            }

            private void ReadPending(World w, JsonValue p)
            {
                foreach (JsonValue r in Arr(p, "learnQueue"))
                {
                    ExpectObject(r, p, "learnQueue");
                    w.Pending.EnqueueLearn(new LearnRequest(Int(r, "member"), Move(r, "move")));
                }
                w.Pending.LearnWaiting = Bool(p, "learnWaiting");
                JsonValue item = ObjOrNull(p, "item");
                if (item == null) return;
                var candidates = new List<ChoiceRef>();
                foreach (JsonValue c in Arr(item, "candidates"))
                {
                    ExpectObject(c, item, "candidates");
                    if (c.Members.Count != 1) throw Bad(item, "candidates", "a candidate has exactly one key");
                    if (c.Has("creature")) candidates.Add(ChoiceRef.Creature(Int(c, "creature")));
                    else if (c.Has("item")) candidates.Add(ChoiceRef.ItemKind(Item(c, "item")));
                    else throw Bad(item, "candidates", "expected \"creature\" or \"item\"");
                }
                w.Pending.Item = new ItemChoice(Item(item, "item"), candidates, new GameTime(Int(item, "readAt")));
            }

            private FloorState ReadFloor(JsonValue f)
            {
                // Review 012 R-1: the size and every row are checked before anything width × height is allocated.
                int width = IntAtLeast(f, "width", 1);
                int height = IntAtLeast(f, "height", 1);
                if (width > _maxWidth) throw Bad(f, "width", width + " is wider than any floor (" + _maxWidth + ")");
                if (height > _maxHeight) throw Bad(f, "height", height + " is higher than any floor (" + _maxHeight + ")");
                IReadOnlyList<JsonValue> tiles = Arr(f, "tiles");
                IReadOnlyList<JsonValue> remembered = Arr(f, "remembered");
                if (tiles.Count != height) throw Bad(f, "tiles", "expected " + height + " rows");
                if (remembered.Count != height) throw Bad(f, "remembered", "expected " + height + " rows");
                for (int y = 0; y < height; y++)
                {
                    string row = AsStr(tiles[y], f, "tiles");
                    if (row.Length != width) throw Bad(f, "tiles", "row " + y + " has " + row.Length + " letters, expected " + width);
                    string mem = AsStr(remembered[y], f, "remembered");
                    if (mem.Length != width) throw Bad(f, "remembered", "row " + y + " has " + mem.Length + " letters, expected " + width);
                }
                var grid = new TileGrid(width, height, Tile.Wall);
                for (int y = 0; y < height; y++)
                {
                    string row = tiles[y].AsString;
                    for (int x = 0; x < width; x++) grid.SetTile(new Pos(x, y), TileOf(row[x], f, "tiles"));
                }
                int number = IntAtLeast(f, "number", 1);
                if (number > _db.Floors.Count) throw Bad(f, "number", "floor " + number + " does not exist (" + _db.Floors.Count + " floors)");
                var floor = new FloorState(number, Region(f, "region"), EnumOf<FloorKind>(f, "kind"), grid)
                {
                    IsTestRoom = Bool(f, "testRoom"),
                };
                for (int y = 0; y < height; y++)
                {
                    string row = remembered[y].AsString;
                    for (int x = 0; x < width; x++)
                    {
                        if (row[x] == '1') floor.SetRemembered(new Pos(x, y), true);
                        else if (row[x] != '0') throw Bad(f, "remembered", "expected 0/1, found '" + row[x] + "'");
                    }
                }
                foreach (JsonValue r in Arr(f, "rememberedItems"))
                {
                    IReadOnlyList<JsonValue> t = Tuple(r, f, "rememberedItems", 3);
                    Pos p = InGrid(grid, AsInt(t[0], f, "rememberedItems"), AsInt(t[1], f, "rememberedItems"), f, "rememberedItems");
                    floor.SetRememberedTopItem(p, ItemId(AsStr(t[2], f, "rememberedItems"), f, "rememberedItems"));
                }
                foreach (JsonValue t in Arr(f, "traps"))
                {
                    ExpectObject(t, f, "traps");
                    Pos p = InGrid(grid, Int(t, "x"), Int(t, "y"), t, "x");
                    string trap = Str(t, "trap");
                    if (!IsTrap(trap)) throw Bad(t, "trap", "unknown trap id '" + trap + "'");
                    floor.AddTrap(p, trap, Bool(t, "hidden"));
                }
                foreach (JsonValue pile in Arr(f, "piles"))
                {
                    ExpectObject(pile, f, "piles");
                    Pos p = InGrid(grid, Int(pile, "x"), Int(pile, "y"), pile, "x");
                    if (floor.PileAt(p) != null) throw Bad(pile, "x", "two piles on " + p);
                    IReadOnlyList<JsonValue> stacks = Arr(pile, "stacks");
                    if (stacks.Count == 0) throw Bad(pile, "stacks", "a pile has at least one stack");
                    foreach (JsonValue s in stacks)
                    {
                        ExpectObject(s, pile, "stacks");
                        floor.PutItem(p, Item(s, "item"), IntAtLeast(s, "count", 1)); // bottom → top
                    }
                }
                floor.Arrival = InGrid(grid, PosOf(Member(f, "arrival"), f, "arrival"), f, "arrival");
                floor.StairsDown = PosOrNull(grid, f, "stairsDown");
                floor.BossStairsCell = PosOrNull(grid, f, "bossStairs");
                JsonValue spawn = ObjOrNull(f, "spawnDeck");
                floor.SpawnDeck = spawn == null ? null : ReadDeck(spawn, IsSpecies);
                floor.InitialWildCount = IntAtLeast(f, "initialWilds", 0);
                floor.ArrivalTime = new GameTime(Int(f, "arrivalTime"));
                floor.RespawnEnabled = Bool(f, "respawn");
                floor.RespawnsDone = IntAtLeast(f, "respawnsDone", 0);
                floor.Diagnostics = ReadDiagnostics(Obj(f, "diagnostics"));
                return floor;
            }

            private FloorDiagnostics ReadDiagnostics(JsonValue d)
            {
                var diag = new FloorDiagnostics { Attempts = IntAtLeast(d, "attempts", 0) };
                foreach (JsonValue r in Arr(d, "rooms"))
                {
                    ExpectObject(r, d, "rooms");
                    string type = StrOrNull(r, "type");
                    if (type != null && !IsRoomType(type)) throw Bad(r, "type", "unknown room type '" + type + "'");
                    diag.AddRoom(new RoomInfo(Int(r, "x"), Int(r, "y"), Int(r, "w"), Int(r, "h"), type, EnumOf<RoomRole>(r, "role")));
                }
                var keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (JsonValue e in Arr(d, "deckDraws"))
                {
                    IReadOnlyList<JsonValue> t = Tuple(e, d, "deckDraws", 2);
                    string key = AsStr(t[0], d, "deckDraws");
                    if (!keys.Add(key)) throw Bad(d, "deckDraws", "key '" + key + "' listed twice");
                    diag.SetDeckDraws(key, AsInt(t[1], d, "deckDraws"));
                }
                diag.SecretExtraKnots = IntAtLeast(d, "secretExtraKnots", 0);
                foreach (JsonValue p in Arr(d, "placements"))
                {
                    ExpectObject(p, d, "placements");
                    diag.AddPlacement(new ItemPlacement(new Pos(Int(p, "x"), Int(p, "y")), Item(p, "item"), EnumOf<PlacementSource>(p, "source")));
                }
                return diag;
            }

            private void ReadCreature(World w, JsonValue c, int id)
            {
                string species = Species(c, "species");
                Side side = EnumOf<Side>(c, "side");
                var pos = new Pos(Int(c, "x"), Int(c, "y"));
                IReadOnlyList<JsonValue> perm = Tuple(Member(c, "perm"), c, "perm", 3);
                var moves = new List<string>();
                foreach (JsonValue m in Arr(c, "moves"))
                {
                    string move = AsStrOrNull(m, c, "moves");
                    if (move != null) MoveId(move, c, "moves");
                    moves.Add(move);
                }
                string element = Str(c, "element");
                if (!_db.TryGetElement(element, out _)) throw Bad(c, "element", "unknown element '" + element + "'");
                int hp = IntAtLeast(c, "hp", 0);
                int bossPhase = IntAtLeast(c, "bossPhase", 0);
                var next = new GameTime(Int(c, "next"));
                // Review 012 R-2: world invariants the engine relies on (TurnEngine: nobody acts in the past; one creature per
                // passable cell of the current floor; no creatures without a floor).
                if (next < w.Now) throw Bad(c, "next", "acts at " + next + " before now " + w.Now);
                TileGrid grid = w.Floor?.Grid;
                if (grid == null) throw Bad(c, "x", "a creature without a floor");
                InGrid(grid, pos, c, "x");
                if (!Tiles.Passable(grid[pos])) throw Bad(c, "x", pos + " is not passable (" + grid[pos] + ")");
                if (w.CreatureAt(pos) != null) throw Bad(c, "x", "#" + w.CreatureAt(pos).Id + " already stands on " + pos);
                var init = new CreatureInit(species, Int(c, "level"), side, pos, next)
                {
                    Hp = hp,
                    MoveSlots = moves,
                    Ai = EnumOf<WildAiState>(c, "ai"),
                    IsBoss = Bool(c, "boss"),
                    IsSummon = Bool(c, "summon"),
                    ElementId = element,
                    Exp = IntAtLeast(c, "exp", 0),
                    BossPhase = bossPhase,
                    KnotId = ItemOrNull(c, "knot"),
                    PermHp = AsInt(perm[0], c, "perm"),
                    PermAtk = AsInt(perm[1], c, "perm"),
                    PermDef = AsInt(perm[2], c, "perm"),
                    Override = ReadOverride(c),
                };
                w.SetNextCreatureId(id);
                Creature cr = w.AddCreature(init);
                cr.BossPhase = bossPhase; // exact value (CreatureInit treats 0 as "default")
                cr.DazeImmuneFrom = TimeOrNull(c, "dazeImmuneFrom");
                string forced = StrOrNull(c, "forcedMove");
                if (forced != null) MoveId(forced, c, "forcedMove");
                cr.ForcedMoveId = forced;
                cr.AiGoal = PosOrNull(grid, c, "aiGoal");
                cr.LastSeen = PosOrNull(grid, c, "lastSeen");
                cr.InvestigateWaits = IntAtLeast(c, "investigateWaits", 0);
                cr.FleeUntil = TimeOrNull(c, "fleeUntil");
                cr.TraitFleeUsed = Bool(c, "traitFleeUsed");
                foreach (JsonValue cd in Arr(c, "cooldowns"))
                {
                    IReadOnlyList<JsonValue> t = Tuple(cd, c, "cooldowns", 2);
                    cr.SetCooldown(MoveId(AsStr(t[0], c, "cooldowns"), c, "cooldowns"), new GameTime(AsInt(t[1], c, "cooldowns")));
                }
                foreach (JsonValue s in Arr(c, "statuses"))
                {
                    ExpectObject(s, c, "statuses");
                    string status = Str(s, "id");
                    if (!_db.TryGetStatus(status, out _)) throw Bad(s, "id", "unknown status '" + status + "'");
                    cr.AddStatus(new StatusInstance(status, new GameTime(Int(s, "at")), IntAtLeast(s, "dur", 0), IntAtLeast(s, "actions", 0)));
                }
            }

            private static StatOverride ReadOverride(JsonValue c)
            {
                JsonValue o = Member(c, "override");
                if (IsNull(o)) return null;
                IReadOnlyList<JsonValue> t = Tuple(o, c, "override", 4);
                return new StatOverride(AsIntOrNull(t[0], c, "override"), AsIntOrNull(t[1], c, "override"),
                    AsIntOrNull(t[2], c, "override"), AsIntOrNull(t[3], c, "override"));
            }

            // ---- positions / times ----

            private static Pos PosOf(JsonValue v, JsonValue parent, string key)
            {
                IReadOnlyList<JsonValue> t = Tuple(v, parent, key, 2);
                return new Pos(AsInt(t[0], parent, key), AsInt(t[1], parent, key));
            }

            /// <summary>[x, y] or null; with a grid the cell must lie on it.</summary>
            private static Pos? PosOrNull(TileGrid grid, JsonValue obj, string key)
            {
                JsonValue v = Member(obj, key);
                if (IsNull(v)) return null;
                Pos p = PosOf(v, obj, key);
                return grid == null ? p : InGrid(grid, p, obj, key);
            }

            private static Pos InGrid(TileGrid grid, int x, int y, JsonValue at, string key) => InGrid(grid, new Pos(x, y), at, key);

            private static Pos InGrid(TileGrid grid, Pos p, JsonValue at, string key)
            {
                if (!grid.InBounds(p)) throw Bad(at, key, p + " is outside the " + grid.Width + "×" + grid.Height + " floor");
                return p;
            }

            private static GameTime? TimeOrNull(JsonValue obj, string key)
            {
                int? q = IntOrNull(obj, key);
                return q.HasValue ? new GameTime(q.Value) : (GameTime?)null;
            }

            // ---- content id checks ----

            private string Species(JsonValue obj, string key) => SpeciesId(Str(obj, key), obj, key);

            private string SpeciesId(string id, JsonValue obj, string key)
            {
                if (!_db.TryGetSpecies(id, out _)) throw Bad(obj, key, "unknown species '" + id + "'");
                return id;
            }

            private string Item(JsonValue obj, string key) => ItemId(Str(obj, key), obj, key);

            private string ItemOrNull(JsonValue obj, string key)
            {
                string id = StrOrNull(obj, key);
                return id == null ? null : ItemId(id, obj, key);
            }

            private string ItemId(string id, JsonValue obj, string key)
            {
                if (!_db.TryGetItem(id, out _)) throw Bad(obj, key, "unknown item '" + id + "'");
                return id;
            }

            private string Move(JsonValue obj, string key) => MoveId(Str(obj, key), obj, key);

            private string MoveId(string id, JsonValue obj, string key)
            {
                if (!_db.TryGetMove(id, out _)) throw Bad(obj, key, "unknown move '" + id + "'");
                return id;
            }

            private string Region(JsonValue obj, string key)
            {
                string id = Str(obj, key);
                if (!_db.TryGetRegion(id, out _)) throw Bad(obj, key, "unknown region '" + id + "'");
                return id;
            }

            private bool IsItem(string id) => _db.TryGetItem(id, out _);

            private bool IsTrap(string id) => _db.TryGetTrap(id, out _);

            private bool IsSpecies(string id) => _db.TryGetSpecies(id, out _);

            private bool IsRoomType(string id) => _db.TryGetRoomType(id, out _);

            private static bool IsCategory(string id)
            {
                foreach (ItemCategory c in (ItemCategory[])Enum.GetValues(typeof(ItemCategory)))
                {
                    if (string.Equals(c.ToString().ToLowerInvariant(), id, StringComparison.Ordinal)) return true;
                }
                return false;
            }

            private bool IsNameId(string id)
            {
                foreach (NamePoolEntry e in _db.Names.DewColors)
                {
                    if (string.Equals(e.Id, id, StringComparison.Ordinal)) return true;
                }
                foreach (NamePoolEntry e in _db.Names.CharmGlyphs)
                {
                    if (string.Equals(e.Id, id, StringComparison.Ordinal)) return true;
                }
                return false;
            }
        }
    }
}
