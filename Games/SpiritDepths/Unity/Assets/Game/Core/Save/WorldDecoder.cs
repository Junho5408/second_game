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
    /// out (review 012 R-6: a focus may name a creature that is gone until FocusPhase releases it at the next whole time).
    /// A pending item choice has a registered effect, at least two candidates, and every candidate goes through the effect's
    /// ApplyChoice on a scratch decode (review 012 W-7, SPIRITDEPTHS-040: ChooseItemTarget never throws after a load).</para>
    /// <para>Value ranges (DS-20 "값 범위", QA 012 BUG-1..3): every numeric field is checked against the range the rules can
    /// produce — never narrower (a legal state must load). Fields without a provable bound are not checked (DS-20 lists them
    /// with the reason).</para>
    /// <para>Not restored (DS-20 "저장하지 않는 것"): Travel/Rest, test hooks, vision caches, scratch buffers, the deferred-faint
    /// list and the run-end hand-over (always empty between steps). Cooldowns already over at save time were not written.</para>
    /// </summary>
    public static class WorldDecoder
    {
        /// <summary>
        /// Largest saved <c>nextCreatureId</c> (DS-20 값 범위, QA 012 BUG-2): 2^30. Creature creation is rate-limited by game
        /// time (respawns, summon cooldowns, ten generated floors) and game time ends at int.MaxValue quarters, so a run hands
        /// out far fewer ids than this. The engine stops at the same value: World.AddCreature adds nothing at
        /// <see cref="World.MaxNextCreatureId"/> (SPIRITDEPTHS-041), so a save at the limit is saved again after play.
        /// </summary>
        internal const int MaxNextCreatureId = World.MaxNextCreatureId;

        /// <summary>
        /// Largest saved <c>perm[]</c> and <c>override[]</c> value (engine limit <see cref="World.MaxStatBoost"/>, review 012
        /// R-8c, SPIRITDEPTHS-040; the sturdy dew and the tempering charm stop there, SPIRITDEPTHS-041): 2^20.
        /// Legal permanent boosts are tiny — only sturdy dew (+6 max HP) and the tempering charm (+1 ATK/DEF) raise them, and
        /// neither is in a random deck (item_decks guarantees 2+2 dews and 3+3 charms, the moundmother reward 1 dew), so a run
        /// has at most 30 HP / 6 ATK / 6 DEF of them; overrides are test hooks (DS-20 principle 3: engine limit only; the
        /// largest in the tests is 100000). With stage 1 ≤ ~10^3, the stage 4–6 adds small and the stage-7 product ≤ 156 %
        /// (empowered 130 × boss phase 120), a stat stays below 1.7·10^6 — the stage-7 <c>checked((int)…)</c>, HitRules'
        /// <c>checked(power + atk)</c> and its long numerator (≤ 10^14) and GrowthRules.SetLevel's <c>newMax × pct</c> stay
        /// inside int / long with ≥ 10× headroom. The current <c>hp</c> has its own limit, <see cref="MaxSavedHp"/>.
        /// </summary>
        internal const int MaxStatBoost = World.MaxStatBoost;

        /// <summary>
        /// Largest saved <c>hp</c> (engine limit <see cref="World.HpLimit"/> = 2^30, SPIRITDEPTHS-041, review 040 W-3): HP may
        /// exceed max HP (R-005 stages 4–6 drop max HP without cutting HP), so the bound is the engine's, not max HP. Every rule
        /// that raises HP saturates there, so a save at the limit is saved again after play.
        /// </summary>
        internal const int MaxSavedHp = World.HpLimit;

        /// <summary>db / rules null → <see cref="ArgumentNullException"/>; any problem with <paramref name="world"/> →
        /// <see cref="FormatException"/>.</summary>
        public static World Decode(JsonValue world, ContentDb db, RuleSet rules)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (world == null) throw new FormatException("world: missing");
            try
            {
                return new Reader(db).Read(world, rules, trial: true);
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
            private readonly int _maxLevel;
            private readonly int _maxLight;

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
                _maxLevel = MaxCreatureLevel(db);
                _maxLight = Math.Max(db.Balance.Get("lightMax"), db.Balance.Get("lightStart"));
            }

            /// <summary>
            /// DS-20 값 범위 <c>level</c>: progression.maxLevel (party members never pass it — GrowthRules, recruit takes
            /// min(level, hero level)) or the highest level content gives a wild, whichever is larger: floors.json levelMax +
            /// the largest room levelBonus (nests, vaults), a boss display level, a summon effect level (SpawnRules.CreateWild
            /// callers). The current content gives 20.
            /// </summary>
            private static int MaxCreatureLevel(ContentDb db)
            {
                int bonus = 0;
                foreach (RoomTypeDef r in db.RoomTypes)
                {
                    if (r.Params.TryGetValue("levelBonus", out int b)) bonus = Math.Max(bonus, b);
                }
                long max = db.Progression.MaxLevel;
                foreach (FloorDef f in db.Floors) max = Math.Max(max, (long)f.LevelMax + bonus);
                foreach (SpeciesDef s in db.SpeciesList) max = Math.Max(max, s.BossDisplayLevel);
                foreach (MoveDef m in db.MoveList)
                {
                    foreach (MoveEffectDef e in m.Effects) max = Math.Max(max, e.Level);
                }
                return (int)Math.Min(max, int.MaxValue);
            }

            /// <param name="trial">Run the pending item choice trial (<see cref="CheckItemChoice"/>); false for its own
            /// scratch decodes.</param>
            internal World Read(JsonValue root, RuleSet rules, bool trial)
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
                w.Run.MaxFloorReached = IntIn(run, "maxFloor", 0, _db.Floors.Count);
                var finalAllies = new List<string>();
                foreach (JsonValue v in Arr(run, "finalAllies")) finalAllies.Add(SpeciesId(AsStr(v, run, "finalAllies"), run, "finalAllies"));
                w.Run.SetFinalAllies(finalAllies);

                // 2. scalars (time starts at 0 and never goes back, R-002; light stays in 0..lightMax, R-011)
                int now = IntAtLeast(root, "now", 0);
                w.SetNow(new GameTime(now));
                w.SetTimeEventsDoneAt(new GameTime(IntIn(root, "timeEventsDoneAt", 0, now)));
                int nextId = IntIn(root, "nextCreatureId", 1, MaxNextCreatureId);
                JsonValue progress = Obj(root, "progress");
                ulong state = Hex16(progress, "state");
                ulong inc = Hex16(progress, "inc");
                if ((inc & 1UL) == 0) throw Bad(progress, "inc", "must be odd");
                w.Progress = new RngStream(StreamKind.Progress, new Pcg32(state, inc));
                w.SetLight(IntIn(root, "light", 0, _maxLight));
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
                    w.SetFloor(ReadFloor(floor, now, w.TimeEventsDoneAt));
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
                    // Review 041 R-1: below nextCreatureId (≤ MaxNextCreatureId) before the creature is built, so AddCreature
                    // always has an Id to give.
                    if (id >= nextId) throw Bad(c, "id", id + " is not below nextCreatureId " + nextId);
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
                // FocusPhase counts unseen whole times and releases the focus when the count reaches focusUnseenTurns.
                w.Party.FocusUnseenTurns = IntIn(party, "focusUnseen", 0, Math.Max(0, _db.Balance.Get("focusUnseenTurns") - 1));
                CheckReferences(w, root, party, nextId);

                // 9. log (every line carries the time of the event it describes — never after now)
                foreach (JsonValue l in Arr(root, "log"))
                {
                    ExpectObject(l, root, "log");
                    w.Log.Add(new LogLine(new GameTime(IntIn(l, "t", 0, now)), Str(l, "text"), EnumOf<LogCategory>(l, "c")));
                }

                // 10. next creature id last (step 7 moved it to the last Id + 1)
                w.SetNextCreatureId(nextId);
                CheckClock(w, root, rules);
                if (trial) CheckItemChoice(w, root, rules);
                return w;
            }

            /// <summary>
            /// Review 012 W-7 (SPIRITDEPTHS-040): the pending item choice is one ChooseItemTarget can resolve. Only
            /// CharmEffect.Choose makes one, always with at least 2 candidates (0 → nothing, 1 → applied at once), and only
            /// for an item whose effect overrides ApplyChoice (temper over creatures, identify over item kinds); the others
            /// throw. So the item must have a registered effect, the choice at least 2 candidates, and every candidate must
            /// go through the effect's ApplyChoice — tried on a scratch decode of the same JSON per candidate (the effects
            /// are rules code the save layer does not reimplement; the choice stops the step, so the world it sees is this
            /// one). Any exception of the trial → FormatException. A legal choice never fails here: ResolveItemChoice runs
            /// exactly this ApplyChoice on this world.
            /// </summary>
            private void CheckItemChoice(World w, JsonValue root, RuleSet rules)
            {
                ItemChoice choice = w.Pending.Item;
                if (choice == null) return;
                JsonValue pending = root["pending"];
                if (!rules.ItemEffects.TryGetValue(choice.ItemId, out IItemEffect effect) || effect == null)
                    throw Bad(pending, "item", "'" + choice.ItemId + "' has no item effect");
                if (choice.Candidates.Count < 2)
                    throw Bad(pending, "item", "a choice has at least two candidates (one is applied at once, none does nothing)");
                CheckCandidateSet(w, choice, pending);
                ItemDef def = _db.Item(choice.ItemId);
                foreach (ChoiceRef candidate in choice.Candidates)
                {
                    World scratch = new Reader(_db).Read(root, rules, trial: false);
                    scratch.Pending.Item = null; // as ResolveItemChoice
                    try
                    {
                        effect.ApplyChoice(scratch, def, candidate);
                    }
                    catch (Exception e) when (!(e is OutOfMemoryException))
                    {
                        throw new FormatException("pending.item: '" + choice.ItemId + "' cannot take the candidate " + candidate + " (" + e.Message + ")", e);
                    }
                }
            }

            /// <summary>
            /// Review 040 R-1: the candidate set is one the engine can make, checked in linear time before the trial, which
            /// costs one decode per candidate — so the trial is bounded by the party size or the bag (≤ <see cref="Bag.Slots"/>
            /// decodes) and an edited file with thousands of candidates is refused at once instead of taking O(N²).
            /// The charms list each candidate once (temper: party order; identify: each bag kind once), a creature candidate is
            /// the hero or an ally (temper offers <see cref="World.PartyOrder"/> members only) and an item-kind candidate is a
            /// kind in the bag (identify offers bag kinds only, the charm was taken out before). Nothing changes them before
            /// the save: the choice stops the step at once (TurnEngine) and only ChooseItemTarget is accepted meanwhile.
            /// </summary>
            private static void CheckCandidateSet(World w, ItemChoice choice, JsonValue pending)
            {
                var party = new HashSet<int>();
                if (w.Party.HeroId != 0) party.Add(w.Party.HeroId);
                foreach (int id in w.Party.AllyIds) party.Add(id);
                var bagKinds = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < Bag.Slots; i++)
                {
                    ItemStack s = w.Bag[i];
                    if (s != null) bagKinds.Add(s.ItemId);
                }
                int kinds = 0;
                foreach (ChoiceRef r in choice.Candidates)
                {
                    if (r.Kind == ChoiceKind.ItemKind) kinds++;
                }
                if (kinds > Bag.Slots) throw Bad(pending, "item", "more item-kind candidates (" + kinds + ") than bag slots (" + Bag.Slots + ")");
                var seen = new HashSet<ChoiceRef>();
                foreach (ChoiceRef r in choice.Candidates)
                {
                    if (!seen.Add(r)) throw Bad(pending, "item", "the candidate " + r + " is listed twice");
                    if (r.Kind == ChoiceKind.Creature)
                    {
                        if (!party.Contains(r.CreatureId))
                            throw Bad(pending, "item", "the candidate creature #" + r.CreatureId + " is not the hero or an ally");
                    }
                    else if (!bagKinds.Contains(r.ItemId))
                    {
                        throw Bad(pending, "item", "the candidate kind '" + r.ItemId + "' is not in the bag");
                    }
                }
            }

            /// <summary>
            /// DS-20 값 범위 <c>timeEventsDoneAt</c>: TurnEngine runs every time event before an action at the same or a later
            /// time, so between steps the next event time after timeEventsDoneAt (the next whole turn or an earlier
            /// <see cref="ITimePhase.NextTime"/>, e.g. a status tick) is never before now — otherwise the first Advance after
            /// loading throws ("time event before now"). Checked for a run in progress with a hero (the only worlds TurnEngine
            /// advances).
            /// </summary>
            private static void CheckClock(World w, JsonValue root, RuleSet rules)
            {
                if (w.Floor == null || w.Run.Result != RunResult.None || w.Hero == null) return;
                GameTime done = w.TimeEventsDoneAt;
                GameTime next = GameTime.FromTurns(done.FloorTurns + 1);
                foreach (ITimePhase phase in rules.TimePhases)
                {
                    GameTime? n = phase.NextTime(w, done);
                    if (!n.HasValue) continue;
                    if (n.Value <= done) throw Bad(root, "timeEventsDoneAt", phase.GetType().Name + " has an event at " + n.Value + ", not after " + done);
                    if (n.Value < next) next = n.Value;
                }
                if (next < w.Now)
                    throw Bad(root, "timeEventsDoneAt", "the time event at " + next + " (after " + done + ") lies before now " + w.Now);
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
                    string item = Item(s, "item");
                    w.Bag.SetSlot(i, item, IntIn(s, "count", 1, _db.Item(item).StackMax)); // Bag.Add never passes stackMax (R-023)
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
                    // RunSetup starts at the bundle's count of the item, FloorAttempt only lowers it.
                    g.SetGuarantee(bundle, item, IntIn(e, "remaining", 0, BundleCount(bundle, item)));
                }
                int lamp = IntAtLeast(gen, "lampFloor", 0); // 0 = not chosen yet, otherwise one of item_decks lamp.floors (RunSetup)
                if (lamp != 0 && !Contains(_db.ItemDecks.LampFloors, lamp)) throw Bad(gen, "lampFloor", lamp + " is not a lamp floor");
                g.LampFloor = lamp;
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
                int draws = Int(o, "draws");
                int refills = Int(o, "refills");
                d.Restore(remaining, draws, refills);
                // Deck.Draw: every draw takes one card, emptying the deck refills it — so draws = refills × size + taken cards;
                // counters stopped at Deck.MaxDrawCount keep refills = MaxDrawCount / size (SPIRITDEPTHS-041).
                if (!d.CountersMatch(draws, refills))
                    throw Bad(o, "draws", draws + " does not match " + refills + " refills of " + d.Size + " cards with " + d.Remaining + " left");
                return d;
            }

            private int BundleCount(int bundle, string item)
            {
                int n = 0;
                foreach (ItemCount ic in _db.ItemDecks.Bundles[bundle].Items)
                {
                    if (string.Equals(ic.ItemId, item, StringComparison.Ordinal)) n += ic.Count;
                }
                return n;
            }

            private static bool Contains(IReadOnlyList<int> list, int value)
            {
                foreach (int v in list)
                {
                    if (v == value) return true;
                }
                return false;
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
                // Read at the time the charm was used (CharmEffects: w.Now); no time passes while the choice waits.
                w.Pending.Item = new ItemChoice(Item(item, "item"), candidates, new GameTime(IntIn(item, "readAt", 0, w.Now.Quarters)));
            }

            private FloorState ReadFloor(JsonValue f, int now, GameTime done)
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
                floor.ArrivalTime = new GameTime(IntIn(f, "arrivalTime", 0, now)); // the time the floor was entered (w.Now)
                floor.RespawnEnabled = Bool(f, "respawn");
                floor.RespawnsDone = IntIn(f, "respawnsDone", 0, RespawnChecksBy(floor.ArrivalTime, done));
                floor.Diagnostics = ReadDiagnostics(Obj(f, "diagnostics"));
                return floor;
            }

            /// <summary>
            /// DS-20 값 범위 <c>floor.respawnsDone</c> (review 012 W-8, SPIRITDEPTHS-040): RespawnPhase adds 1 at most once per
            /// check time — the whole times a + k·respawnInterval (k ≥ 1, a = arrival rounded up) — and a check time counts only
            /// once its time events ran (≤ timeEventsDoneAt). So the count is at most the check times in (a, done]; the limit
            /// grows by one with every check the play passes, so a save at the limit stays loadable after play, and it stays
            /// far below int (no wrap on the ++).
            /// </summary>
            private int RespawnChecksBy(GameTime arrival, GameTime done)
            {
                int interval = Math.Max(1, _db.Balance.Get("respawnInterval"));
                int since = done.FloorTurns - arrival.CeilWhole().FloorTurns;
                return since > 0 ? since / interval : 0;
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
                // Not max HP: max HP can drop without cutting HP (R-005 stages 4–6, e.g. Unequip — DS-20); the engine limit instead.
                int hp = IntIn(c, "hp", 0, MaxSavedHp);
                // DS-20 값 범위 (QA 012 BUG-1/BUG-3): level 1..the highest level the content creates, experience below the
                // next level's need (GrowthRules levels up or caps at need − 1; recruits and wilds have 0), a boss in one of
                // its phases (1 at creation, BossPhaseListener sets 2), 0 for everyone else.
                int level = IntIn(c, "level", 1, _maxLevel);
                int exp = IntIn(c, "exp", 0, _db.NeedExp(level) - 1);
                bool boss = Bool(c, "boss");
                int bossPhase = boss
                    ? IntIn(c, "bossPhase", 1, Math.Max(1, _db.Species(species).BossPhases.Count))
                    : IntIn(c, "bossPhase", 0, 0);
                var next = new GameTime(Int(c, "next"));
                // Review 012 R-2: world invariants the engine relies on (TurnEngine: nobody acts in the past; one creature per
                // passable cell of the current floor; no creatures without a floor).
                if (next < w.Now) throw Bad(c, "next", "acts at " + next + " before now " + w.Now);
                TileGrid grid = w.Floor?.Grid;
                if (grid == null) throw Bad(c, "x", "a creature without a floor");
                InGrid(grid, pos, c, "x");
                if (!Tiles.Passable(grid[pos])) throw Bad(c, "x", pos + " is not passable (" + grid[pos] + ")");
                if (w.CreatureAt(pos) != null) throw Bad(c, "x", "#" + w.CreatureAt(pos).Id + " already stands on " + pos);
                var init = new CreatureInit(species, level, side, pos, next)
                {
                    Hp = hp,
                    MoveSlots = moves,
                    Ai = EnumOf<WildAiState>(c, "ai"),
                    IsBoss = boss,
                    IsSummon = Bool(c, "summon"),
                    ElementId = element,
                    Exp = exp,
                    BossPhase = bossPhase,
                    KnotId = ItemOrNull(c, "knot"),
                    // Permanent boosts are only added (sturdy dew, tempering charm — R-014): never negative; at most the engine
                    // limit MaxStatBoost (R-8c: the stat arithmetic stays inside int).
                    PermHp = InRange(AsInt(perm[0], c, "perm"), 0, MaxStatBoost, c, "perm"),
                    PermAtk = InRange(AsInt(perm[1], c, "perm"), 0, MaxStatBoost, c, "perm"),
                    PermDef = InRange(AsInt(perm[2], c, "perm"), 0, MaxStatBoost, c, "perm"),
                    Override = ReadOverride(c),
                };
                w.SetNextCreatureId(id);
                Creature cr = w.AddCreature(init) ?? throw Bad(c, "id", id + " is at the creature Id limit " + MaxNextCreatureId);
                cr.BossPhase = bossPhase; // exact value (CreatureInit treats 0 as "default")
                cr.DazeImmuneFrom = TimeOrNull(c, "dazeImmuneFrom", 0, w.Now.Quarters); // set to w.Now when daze ends (StatusRules)
                string forced = StrOrNull(c, "forcedMove");
                if (forced != null) MoveId(forced, c, "forcedMove");
                cr.ForcedMoveId = forced;
                cr.AiGoal = PosOrNull(grid, c, "aiGoal");
                cr.LastSeen = PosOrNull(grid, c, "lastSeen");
                // Not capped by balance.investigateWaits (review 012 R-7): a sourceless hit (burn tick, trap) makes a wild at its
                // 살핌 goal hunt with goal and count kept (Perception.BecomeHunting, F-010 AC-16); its next turn investigates the
                // same goal and counts one more wait without the cap check (WildBrain), so the count passes the cap.
                // Upper bound = the creature's own next action in quarters (review 012 W-10, SPIRITDEPTHS-040): the count starts
                // at 0 (creation, recruit, every reset) and grows by 1 only in WildBrain.InvestigateTurn, right after the wild's
                // own Wait moved its next action on by ≥ 1 quarter — so count ≤ next always holds in play, and stays true after
                // any further step (a save at this limit can be played and saved again), and the ++ never wraps.
                cr.InvestigateWaits = IntIn(c, "investigateWaits", 0, next.Quarters);
                // AiOnDamageListener: w.Now + traitFleeTurns, kept after it passed until the brain clears it.
                long fleeMax = (long)w.Now.Quarters + (long)_db.Balance.Get("traitFleeTurns") * GameTime.QuartersPerTurn;
                cr.FleeUntil = TimeOrNull(c, "fleeUntil", 0, (int)Math.Min(int.MaxValue, Math.Max(0L, fleeMax)));
                cr.TraitFleeUsed = Bool(c, "traitFleeUsed");
                foreach (JsonValue cd in Arr(c, "cooldowns"))
                {
                    IReadOnlyList<JsonValue> t = Tuple(cd, c, "cooldowns", 2);
                    string move = MoveId(AsStr(t[0], c, "cooldowns"), c, "cooldowns");
                    int readyAt = AsInt(t[1], c, "cooldowns");
                    if (readyAt <= w.Now.Quarters) throw Bad(c, "cooldowns", move + " is ready at " + new GameTime(readyAt) + ", not after now " + w.Now + " (only running cooldowns are written)");
                    cr.SetCooldown(move, new GameTime(readyAt));
                }
                foreach (JsonValue s in Arr(c, "statuses"))
                {
                    ExpectObject(s, c, "statuses");
                    string status = Str(s, "id");
                    if (!_db.TryGetStatus(status, out _)) throw Bad(s, "id", "unknown status '" + status + "'");
                    // Applied at w.Now (StatusRules.Apply); the engine computes at + dur turns (EndsAt) on every time step.
                    int at = IntIn(s, "at", 0, w.Now.Quarters);
                    int dur = IntIn(s, "dur", 0, (int.MaxValue - at) / GameTime.QuartersPerTurn);
                    cr.AddStatus(new StatusInstance(status, new GameTime(at), dur, IntAtLeast(s, "actions", 0)));
                }
            }

            /// <summary>Test-hook stat values (DS-20 principle 3): only the engine limit — at most <see cref="MaxStatBoost"/>
            /// (review 012 R-8c); no lower limit (stage 6 clamps a negative value to 0).</summary>
            private static StatOverride ReadOverride(JsonValue c)
            {
                JsonValue o = Member(c, "override");
                if (IsNull(o)) return null;
                IReadOnlyList<JsonValue> t = Tuple(o, c, "override", 4);
                return new StatOverride(OverrideValue(t[0], c), OverrideValue(t[1], c), OverrideValue(t[2], c), OverrideValue(t[3], c));
            }

            private static int? OverrideValue(JsonValue v, JsonValue c)
            {
                int? value = AsIntOrNull(v, c, "override");
                if (value.HasValue && value.Value > MaxStatBoost)
                    throw Bad(c, "override", value.Value + " is above the engine limit " + MaxStatBoost);
                return value;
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

            /// <summary>A time in quarters within <paramref name="min"/>..<paramref name="max"/>, or null.</summary>
            private static GameTime? TimeOrNull(JsonValue obj, string key, int min, int max)
            {
                int? q = IntOrNull(obj, key);
                return q.HasValue ? new GameTime(InRange(q.Value, min, max, obj, key)) : (GameTime?)null;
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
