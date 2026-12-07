using System;
using System.Collections.Generic;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Content
{
    /// <summary>
    /// Content checks (DATA_STRUCTURE DS-0~DS-16). <see cref="ValidateData"/> reports every data rule (ids, counts, ranges,
    /// references, decks, boss maps, balance keys); the loader reports the shape rules (DS-0 version, unknown/missing keys,
    /// value kinds). <see cref="ValidateBehaviours"/> checks that every behaviour id used by the content is registered.
    /// Error paths follow the file layout ("species[3].growth.hp"); messages are English (CODING_CONVENTION §1.7).
    /// </summary>
    public static class ContentValidator
    {
        // ---- fixed tables from DATA_STRUCTURE (content-independent rules) ----

        private static readonly IReadOnlyList<string> StatusIds = Array.AsReadOnly(new string[] { "burn", "icebound", "soaked", "dazed", "slowed", "asleep", "empowered", "guarded", "hasted", "regrowth", "scared" });

        /// <summary>DS-2: starters in file order (= @unchosen1/2 resolution order).</summary>
        private static readonly IReadOnlyList<string> StarterIds = Array.AsReadOnly(new string[] { "sparknut", "puddlit", "frostbun" });

        private static readonly IReadOnlyList<string> DewColorIds = Array.AsReadOnly(new string[] { "red", "orange", "yellow", "green", "blue", "purple", "white", "gray" });
        private static readonly IReadOnlyList<string> CharmGlyphIds = Array.AsReadOnly(new string[] { "star", "moon", "fish", "leaf", "snowflake", "key", "ring", "bird" });

        /// <summary>floors.json spawnDeck column order (DS-8, CONTENT §7.1).</summary>
        private static readonly IReadOnlyList<string> SpawnColumnOrder = Array.AsReadOnly(new string[] { "frostcap", "diverbug", "clodpup", "staticfluff", "foxfire", "flickfinch", "cairnhound", "stormjelly", FloorDef.Unchosen1, FloorDef.Unchosen2 });

        private static readonly IReadOnlyList<string> BalanceKeys = Array.AsReadOnly(new string[] {
            "wildHpPct", "wildAtkPct", "respawnInterval", "regenInterval", "regenPct", "restMaxTurns",
            "lightMax", "lightStart", "lightDim", "lightOutHpInterval",
            "sightRadiusSq", "bagSlots", "throwRange", "searchRadius", "manualDiscoverPct", "hiddenTrapPct",
            "waterAgiBonus", "hitMin", "hitMax", "hitAgiFactor", "varianceMin", "varianceMax",
            "stabPct", "wakePct", "investigateWaits", "traitFleeTurns", "focusUnseenTurns",
            "allyHealHpPct", "allyFollowDistance", "followTargetRange", "buffRange",
            "recruitBase", "recruitHpFactorTenths", "recruitStatusBonus", "recruitLevelPenalty", "recruitMin", "recruitMax",
            "respawnMinWalk",
        });

        private static string[] StatusParamKeys(string id)
        {
            switch (id)
            {
                case "burn": return new[] { "tickPct", "bossTickPct" };
                case "soaked": return new[] { "agiDelta" };
                case "dazed": return new[] { "immuneTurns" };
                case "slowed": return new[] { "costPct" };
                case "empowered": return new[] { "atkPct" };
                case "guarded": return new[] { "defPct" };
                case "hasted": return new[] { "costPct" };
                case "regrowth": return new[] { "tickPct" };
                default: return new string[0];
            }
        }

        /// <summary>DS-5: item id → (category, params keys). Exactly these 20 items.</summary>
        private static readonly IReadOnlyList<string> ItemIds = Array.AsReadOnly(new string[] {
            "glow_fruit", "small_glow_fruit", "bond_ribbon", "revival_lamp", "sturdy_knot", "nimble_knot", "resonance_knot",
            "dew_heal", "dew_sturdy", "dew_cleanse", "dew_haste", "dew_insight", "dew_cinder", "dew_slumber",
            "charm_temper", "charm_map", "charm_identify", "charm_blink", "charm_dread", "charm_lure",
        });

        private static ItemCategory ItemCategoryOf(string id)
        {
            if (id.StartsWith("dew_", StringComparison.Ordinal)) return ItemCategory.Dew;
            if (id.StartsWith("charm_", StringComparison.Ordinal)) return ItemCategory.Charm;
            if (id.EndsWith("_knot", StringComparison.Ordinal)) return ItemCategory.Knot;
            if (id == "bond_ribbon") return ItemCategory.Ribbon;
            if (id == "revival_lamp") return ItemCategory.Special;
            return ItemCategory.Fruit;
        }

        private static string[] ItemParamKeys(string id)
        {
            switch (id)
            {
                case "glow_fruit":
                case "small_glow_fruit": return new[] { "light" };
                case "revival_lamp": return new[] { "hpPct" };
                case "sturdy_knot": return new[] { "def" };
                case "nimble_knot": return new[] { "agi" };
                case "resonance_knot": return new[] { "stab" };
                case "dew_heal": return new[] { "healPct" };
                case "dew_sturdy": return new[] { "maxHp" };
                case "dew_haste": return new[] { "turns" };
                case "dew_cinder":
                case "dew_slumber": return new[] { "drinkTurns", "shatterTurns" };
                case "charm_temper": return new[] { "atk", "def" };
                case "charm_blink": return new[] { "minWalk" };
                case "charm_dread": return new[] { "turns" };
                default: return new string[0];
            }
        }

        /// <summary>Items that never appear in a deck (DS-11).</summary>
        private static readonly IReadOnlyList<string> NonDeckItems = Array.AsReadOnly(new string[] { "dew_sturdy", "charm_temper", "revival_lamp" });

        private static readonly IReadOnlyList<string> TrapIds = Array.AsReadOnly(new string[] { "trap_spike", "trap_bog", "trap_alarm", "trap_warp" });

        private static string[] TrapParamKeys(string id)
        {
            switch (id)
            {
                case "trap_spike": return new[] { "damagePct" };
                case "trap_bog": return new[] { "turns" };
                default: return new string[0];
            }
        }

        /// <summary>DS-10: room type id → kind and params keys (room painter ids, P07).</summary>
        private static readonly IReadOnlyList<string> RoomIds = Array.AsReadOnly(new string[] { "room_empty", "room_pillars", "room_grass", "room_pond", "room_ash", "room_shrine", "room_nest", "room_vault", "room_secret" });

        private static string RoomKindOf(string id)
        {
            switch (id)
            {
                case "room_shrine":
                case "room_nest":
                case "room_vault": return "special";
                case "room_secret": return "secret";
                default: return "normal";
            }
        }

        private static string[] RoomParamKeys(string id)
        {
            switch (id)
            {
                case "room_pillars": return new[] { "minInner", "pillarsMin", "pillarsMax" };
                case "room_grass":
                case "room_pond": return new[] { "minPct", "maxPct" };
                case "room_nest": return new[] { "wilds", "items", "levelBonus" };
                case "room_vault": return new[] { "items", "guardians", "levelBonus" };
                case "room_secret": return new[] { "items", "extraKnotPct" };
                default: return new string[0];
            }
        }

        private static readonly IReadOnlyList<string> RoomKinds = Array.AsReadOnly(new string[] { "normal", "special", "secret", "end" });
        private static readonly IReadOnlyList<string> EffectTypes = Array.AsReadOnly(new string[] { "status", "selfStatus", "healPct", "drain", "summon" });
        private static readonly IReadOnlyList<char> BossMapSymbols = Array.AsReadOnly(new char[] { '#', '.', 'P', 'B', '<', 'x', 'w' });

        private const int SpeciesCount = 16, BossSpeciesCount = 2, StarterCount = 3, MoveCount = 31, ItemTotal = 20, TrapCount = 4;
        private const int FloorCount = 10, RegionCount = 2, RoomTypeCount = 9, BossCount = 2, GuideCount = 12, ElementCount = 6, RingSize = 5;
        private const int NestAndVaultWilds = 4; // DS-8: spawn deck sum > initial wilds + nest 3 + vault 1
        private const int BossMapSize = 21;
        private const int StackMax = 20;

        /// <summary>Every DS data rule. Empty list = valid. Robust to partially loaded databases (null fields).</summary>
        public static IReadOnlyList<ContentError> ValidateData(ContentDb db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            var v = new Checker(db);
            v.Elements();
            v.Species();
            v.Moves();
            v.Statuses();
            v.Items();
            v.Traps();
            v.Names();
            v.Floors();
            v.Regions();
            v.Rooms();
            v.ItemDecks();
            v.Bosses();
            v.Progression();
            v.Balance();
            v.Guides();
            return v.Errors.AsReadOnly();
        }

        /// <summary>
        /// Behaviour ids used by the content must be registered (kinds empty = all kinds): move effect types, item effects
        /// (dew, charm, fruit and ribbon items — knots are equipped and the lamp is a reviver), status ids, trap ids,
        /// room type ids and boss scripts.
        /// </summary>
        public static IReadOnlyList<ContentError> ValidateBehaviours(ContentDb db, IBehaviourCatalog catalog, params BehaviourKind[] kinds)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            var errors = new List<ContentError>();
            bool all = kinds == null || kinds.Length == 0;
            bool Want(BehaviourKind k) => all || ContentLists.IndexOf(kinds, k) >= 0;

            if (Want(BehaviourKind.MoveEffect))
            {
                for (int i = 0; i < db.MoveList.Count; i++)
                {
                    IReadOnlyList<MoveEffectDef> fx = db.MoveList[i].Effects;
                    for (int j = 0; j < fx.Count; j++)
                    {
                        if (fx[j].Type != null && !catalog.Has(BehaviourKind.MoveEffect, fx[j].Type))
                            errors.Add(new ContentError("moves.json", "moves[" + i + "].effects[" + j + "].type", "move effect \"" + fx[j].Type + "\" is not registered"));
                    }
                }
            }
            if (Want(BehaviourKind.ItemEffect))
            {
                for (int i = 0; i < db.ItemList.Count; i++)
                {
                    ItemDef it = db.ItemList[i];
                    bool usable = it.Category == ItemCategory.Dew || it.Category == ItemCategory.Charm
                                  || it.Category == ItemCategory.Fruit || it.Category == ItemCategory.Ribbon;
                    if (usable && it.Id != null && !catalog.Has(BehaviourKind.ItemEffect, it.Id))
                        errors.Add(new ContentError("items.json", "items[" + i + "].id", "item effect \"" + it.Id + "\" is not registered"));
                }
            }
            if (Want(BehaviourKind.StatusBehaviour))
            {
                for (int i = 0; i < db.StatusList.Count; i++)
                {
                    string id = db.StatusList[i].Id;
                    if (id != null && !catalog.Has(BehaviourKind.StatusBehaviour, id))
                        errors.Add(new ContentError("statuses.json", "statuses[" + i + "].id", "status behaviour \"" + id + "\" is not registered"));
                }
            }
            if (Want(BehaviourKind.TrapEffect))
            {
                for (int i = 0; i < db.TrapList.Count; i++)
                {
                    string id = db.TrapList[i].Id;
                    if (id != null && !catalog.Has(BehaviourKind.TrapEffect, id))
                        errors.Add(new ContentError("traps.json", "traps[" + i + "].id", "trap effect \"" + id + "\" is not registered"));
                }
            }
            if (Want(BehaviourKind.RoomPainter))
            {
                for (int i = 0; i < db.RoomTypes.Count; i++)
                {
                    string id = db.RoomTypes[i].Id;
                    if (id != null && !catalog.Has(BehaviourKind.RoomPainter, id))
                        errors.Add(new ContentError("rooms.json", "roomTypes[" + i + "].id", "room painter \"" + id + "\" is not registered"));
                }
            }
            if (Want(BehaviourKind.BossScript))
            {
                for (int i = 0; i < db.SpeciesList.Count; i++)
                {
                    string script = db.SpeciesList[i].BossScriptId;
                    if (db.SpeciesList[i].Stage == SpeciesStage.Boss && script != null && !catalog.Has(BehaviourKind.BossScript, script))
                        errors.Add(new ContentError("species.json", "species[" + i + "].boss.script", "boss script \"" + script + "\" is not registered"));
                }
            }
            return errors.AsReadOnly();
        }

        internal static bool IsId(string s)
        {
            if (string.IsNullOrEmpty(s) || s[0] < 'a' || s[0] > 'z') return false;
            for (int i = 1; i < s.Length; i++)
            {
                char c = s[i];
                if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')) return false;
            }
            return true;
        }

        internal static bool IsColor(string s)
        {
            if (s == null || s.Length != 7 || s[0] != '#') return false;
            for (int i = 1; i < 7; i++)
            {
                char c = s[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))) return false;
            }
            return true;
        }

        private sealed class Checker
        {
            private readonly ContentDb _db;
            internal readonly List<ContentError> Errors = new List<ContentError>();

            internal Checker(ContentDb db)
            {
                _db = db;
            }

            private void Err(string file, string path, string message) => Errors.Add(new ContentError(file, path, message));

            private static string At(string list, int i) => list + "[" + i + "]";

            private int MaxLevel => _db.Progression != null && _db.Progression.MaxLevel > 0 ? _db.Progression.MaxLevel : 20;

            private bool InRing(string element) => element != null && _db.Elements != null && Contains(_db.Elements.Ring, element);

            private static bool Contains(IReadOnlyList<string> list, string s)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] == s) return true;
                }
                return false;
            }

            /// <summary>DS-0: id pattern and uniqueness inside one list.</summary>
            private void Ids(string file, string list, IReadOnlyList<string> ids)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < ids.Count; i++)
                {
                    string id = ids[i];
                    string path = At(list, i) + ".id";
                    if (!IsId(id)) Err(file, path, "invalid id \"" + id + "\" (expected ^[a-z][a-z0-9_]*$)");
                    else if (!seen.Add(id)) Err(file, path, "duplicate id \"" + id + "\"");
                }
            }

            private void Text(string file, string path, string s)
            {
                if (string.IsNullOrEmpty(s)) Err(file, path, "must not be empty");
            }

            private void Count(string file, string path, int actual, int expected, string what)
            {
                if (actual != expected) Err(file, path, "expected exactly " + expected + " " + what + ", found " + actual);
            }

            private void CheckDeck(string file, string path, IReadOnlyList<WeightedId> deck)
            {
                int sum = 0;
                for (int j = 0; j < deck.Count; j++)
                {
                    if (deck[j].Weight < 1) Err(file, At(path, j) + ".weight", "deck weight must be >= 1");
                    else sum += deck[j].Weight;
                }
                if (sum <= 0) Err(file, path, "deck weight sum must be > 0");
            }

            private void ExactKeys(string file, string path, IReadOnlyDictionary<string, int> map, IReadOnlyList<string> keys)
            {
                var actual = new List<string>(map.Keys);
                actual.Sort(StringComparer.Ordinal);
                foreach (string k in actual)
                {
                    if (ContentLists.IndexOf(keys, k) < 0) Err(file, path + "." + k, "key \"" + k + "\" is not allowed here");
                }
                foreach (string k in keys)
                {
                    if (!map.ContainsKey(k)) Err(file, path, "missing key \"" + k + "\"");
                }
            }

            private static List<string> IdsOf<T>(IReadOnlyList<T> list, Func<T, string> id)
            {
                var r = new List<string>(list.Count);
                for (int i = 0; i < list.Count; i++) r.Add(id(list[i]));
                return r;
            }

            // ---------------- DS-1 elements ----------------
            internal void Elements()
            {
                const string f = "elements.json";
                IReadOnlyList<string> ring = _db.Elements.Ring;
                Count(f, "ring", ring.Count, RingSize, "ring elements");
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < ring.Count; i++)
                {
                    string e = ring[i];
                    if (e == ElementDef.PlainId) Err(f, At("ring", i), "plain must not be in the ring");
                    else if (e == null || !seen.Add(e)) Err(f, At("ring", i), "ring elements must be distinct");
                    else if (!_db.TryGetElement(e, out _)) Err(f, At("ring", i), "unknown element \"" + e + "\"");
                }
                ElementChart c = _db.Elements;
                if (c.Normal != 100 || !(c.Strong > c.Normal) || !(c.Weak < c.Normal) || c.Weak < 1)
                    Err(f, "multipliers", "expected normal = 100 and strong > normal > weak >= 1");

                IReadOnlyList<ElementDef> els = _db.ElementList;
                Count(f, "elements", els.Count, ElementCount, "elements (ring + plain)");
                Ids(f, "elements", IdsOf(els, e => e.Id));
                for (int i = 0; i < els.Count; i++)
                {
                    ElementDef e = els[i];
                    string p = At("elements", i);
                    string expected = i < ring.Count ? ring[i] : (i == ring.Count ? ElementDef.PlainId : null);
                    if (expected != null && e.Id != expected) Err(f, p + ".id", "element order must be the ring order followed by plain (expected \"" + expected + "\")");
                    Text(f, p + ".name", e.Name);
                    if (!IsColor(e.ColorHex)) Err(f, p + ".color", "expected \"#RRGGBB\"");
                    if (e.IsPlain && e.ImmuneStatusId != null) Err(f, p + ".immuneStatus", "plain has no status immunity");
                    if (e.ImmuneStatusId != null)
                    {
                        if (!_db.TryGetStatus(e.ImmuneStatusId, out StatusDef s)) Err(f, p + ".immuneStatus", "unknown status \"" + e.ImmuneStatusId + "\"");
                        else if (s.ImmuneElementId != e.Id) Err(f, p + ".immuneStatus", "status \"" + s.Id + "\" must have immuneElement \"" + e.Id + "\" (both directions)");
                    }
                }
            }

            // ---------------- DS-2 species ----------------
            internal void Species()
            {
                const string f = "species.json";
                IReadOnlyList<SpeciesDef> list = _db.SpeciesList;
                Count(f, "species", list.Count, SpeciesCount, "species");
                Ids(f, "species", IdsOf(list, s => s.Id));
                int bosses = 0, starters = 0;
                var evolvedFrom = new Dictionary<string, int>(StringComparer.Ordinal);
                for (int i = 0; i < list.Count; i++)
                {
                    SpeciesDef s = list[i];
                    string p = At("species", i);
                    bool boss = s.Stage == SpeciesStage.Boss;
                    if (boss) bosses++;
                    Text(f, p + ".name", s.Name);
                    if (!InRing(s.ElementId)) Err(f, p + ".element", "element must be a ring element");

                    // evolution
                    if (s.Stage == SpeciesStage.First)
                    {
                        if (s.EvolvesToId == null) Err(f, p + ".evolvesTo", "stage first must evolve");
                        else if (!_db.TryGetSpecies(s.EvolvesToId, out SpeciesDef to)) Err(f, p + ".evolvesTo", "unknown species \"" + s.EvolvesToId + "\"");
                        else if (to.Stage != SpeciesStage.Second) Err(f, p + ".evolvesTo", "must evolve into a stage second species");
                        else if (to.ElementId != s.ElementId) Err(f, p + ".evolvesTo", "must evolve into a species of the same element");
                        else evolvedFrom[s.EvolvesToId] = evolvedFrom.TryGetValue(s.EvolvesToId, out int n) ? n + 1 : 1;
                    }
                    else if (s.EvolvesToId != null)
                    {
                        Err(f, p + ".evolvesTo", "only stage first may evolve (expected null)");
                    }

                    // stats
                    if (s.Base.Hp < 1) Err(f, p + ".base.hp", "must be >= 1");
                    if (s.Base.Atk < 1) Err(f, p + ".base.atk", "must be >= 1");
                    if (s.Base.Def < 1) Err(f, p + ".base.def", "must be >= 1");
                    if (s.Base.Agi < 0) Err(f, p + ".base.agi", "must be >= 0");
                    if (s.Growth.HpTenths < 0) Err(f, p + ".growth.hp", "must be >= 0");
                    if (s.Growth.AtkTenths < 0) Err(f, p + ".growth.atk", "must be >= 0");
                    if (s.Growth.DefTenths < 0) Err(f, p + ".growth.def", "must be >= 0");
                    if (s.Growth.AgiTenths < 0) Err(f, p + ".growth.agi", "must be >= 0");
                    if (s.FleeThresholdPct.HasValue && (s.FleeThresholdPct.Value < 1 || s.FleeThresholdPct.Value > 99))
                        Err(f, p + ".fleeThreshold", "must be 1..99 or null");
                    if (boss && s.Recruitable) Err(f, p + ".recruitable", "bosses are not recruitable");

                    if (s.IsStarter)
                    {
                        starters++;
                        if (s.Stage != SpeciesStage.First) Err(f, p + ".starter", "starters must be stage first");
                    }

                    // learnset
                    int prev = 0;
                    bool hasLevel1 = false;
                    for (int j = 0; j < s.Learnset.Count; j++)
                    {
                        LearnEntry le = s.Learnset[j];
                        string lp = At(p + ".learnset", j);
                        if (le.Level < 1 || le.Level > MaxLevel) Err(f, lp + ".level", "level must be 1.." + MaxLevel);
                        else if (le.Level < prev) Err(f, lp + ".level", "levels must be in ascending order");
                        prev = Math.Max(prev, le.Level);
                        if (le.Level == 1) hasLevel1 = true;
                        if (!_db.TryGetMove(le.MoveId, out MoveDef m)) Err(f, lp + ".move", "unknown move \"" + le.MoveId + "\"");
                        else if (m.BossOnly) Err(f, lp + ".move", "boss-only move in a learnset");
                    }
                    if ((s.Stage == SpeciesStage.First || s.Stage == SpeciesStage.Single) && !hasLevel1)
                        Err(f, p + ".learnset", "stage first/single needs at least one level 1 move");
                    if (boss && s.Learnset.Count > 0) Err(f, p + ".learnset", "bosses have an empty learnset");

                    // boss
                    if (boss)
                    {
                        if (s.BossDisplayLevel < 1) Err(f, p + ".boss.displayLevel", "must be >= 1");
                        if (!IsId(s.BossScriptId)) Err(f, p + ".boss.script", "invalid boss script id");
                        Count(f, p + ".boss.phases", s.BossPhases.Count, 2, "phases");
                        for (int k = 0; k < s.BossPhases.Count; k++)
                        {
                            BossPhaseDef ph = s.BossPhases[k];
                            string pp = At(p + ".boss.phases", k);
                            if (!InRing(ph.ElementId)) Err(f, pp + ".element", "element must be a ring element");
                            if (ph.AtkPct != 100 && ph.AtkPct != 120) Err(f, pp + ".atkPct", "must be 100 or 120");
                            if (ph.Moves.Count == 0) Err(f, pp + ".moves", "must not be empty");
                            for (int m = 0; m < ph.Moves.Count; m++)
                            {
                                if (!_db.TryGetMove(ph.Moves[m], out _)) Err(f, At(pp + ".moves", m), "unknown move \"" + ph.Moves[m] + "\"");
                            }
                        }
                        if (s.BossPhases.Count > 0 && s.BossPhases[0].ElementId != s.ElementId)
                            Err(f, p + ".element", "a boss's element must be its phase 1 element");
                    }
                }
                if (bosses != BossSpeciesCount) Err(f, "species", "expected exactly " + BossSpeciesCount + " boss species, found " + bosses);
                if (starters != StarterCount) Err(f, "species", "expected exactly " + StarterCount + " starters, found " + starters);
                var starterIds = new List<string>();
                foreach (SpeciesDef s in list)
                {
                    if (s.IsStarter) starterIds.Add(s.Id ?? "null");
                }
                bool sameStarters = starterIds.Count == StarterIds.Count;
                for (int i = 0; sameStarters && i < starterIds.Count; i++) sameStarters = starterIds[i] == StarterIds[i];
                if (!sameStarters)
                    Err(f, "species", "starters in file order must be " + string.Join(", ", StarterIds) + " (found " + string.Join(", ", starterIds) + ")");
                for (int i = 0; i < list.Count; i++)
                {
                    SpeciesDef s = list[i];
                    if (s.Stage != SpeciesStage.Second) continue;
                    int n = s.Id != null && evolvedFrom.TryGetValue(s.Id, out int c) ? c : 0;
                    if (n != 1) Err(f, At("species", i), "a stage second species must evolve from exactly one first species (found " + n + ")");
                }
            }

            // ---------------- DS-3 moves ----------------
            internal void Moves()
            {
                const string f = "moves.json";
                IReadOnlyList<MoveDef> list = _db.MoveList;
                Count(f, "moves", list.Count, MoveCount, "moves");
                Ids(f, "moves", IdsOf(list, m => m.Id));
                bool bumpFound = false;
                for (int i = 0; i < list.Count; i++)
                {
                    MoveDef m = list[i];
                    string p = At("moves", i);
                    Text(f, p + ".name", m.Name);
                    bool support = m.Shape == MoveShape.Self || m.Shape == MoveShape.Ally || m.Shape == MoveShape.Summon;

                    int lo, hi;
                    switch (m.Shape)
                    {
                        case MoveShape.Melee: lo = 1; hi = 1; break;
                        case MoveShape.Bolt:
                        case MoveShape.Beam: lo = 1; hi = 7; break;
                        case MoveShape.Burst: lo = 1; hi = 3; break;
                        case MoveShape.Ally: lo = 1; hi = 5; break;
                        default: lo = 0; hi = 0; break;
                    }
                    if (m.Range < lo || m.Range > hi) Err(f, p + ".range", "range for shape " + m.Shape + " must be " + lo + ".." + hi);
                    if (m.Power < 0) Err(f, p + ".power", "must be >= 0");
                    else if (support && m.Power != 0) Err(f, p + ".power", "self/ally/summon moves have power 0");
                    if (support && m.Accuracy.HasValue) Err(f, p + ".accuracy", "self/ally/summon moves have accuracy null (always succeed)");
                    if (!support && !m.Accuracy.HasValue) Err(f, p + ".accuracy", "only self/ally/summon moves may have accuracy null");
                    if (m.Accuracy.HasValue && (m.Accuracy.Value < 1 || m.Accuracy.Value > 100)) Err(f, p + ".accuracy", "must be 1..100");
                    if (m.Cooldown < 0) Err(f, p + ".cooldown", "must be >= 0");
                    if (m.ElementId == ElementDef.PlainId)
                    {
                        if (!m.IsBump) Err(f, p + ".element", "only bump may be plain");
                    }
                    else if (!InRing(m.ElementId))
                    {
                        Err(f, p + ".element", "element must be a ring element");
                    }

                    for (int j = 0; j < m.Effects.Count; j++)
                    {
                        MoveEffectDef e = m.Effects[j];
                        string ep = At(p + ".effects", j);
                        if (ContentLists.IndexOf(EffectTypes, e.Type) < 0)
                        {
                            Err(f, ep + ".type", "unknown effect type \"" + e.Type + "\"");
                            continue;
                        }
                        switch (e.Type)
                        {
                            case "status":
                            case "selfStatus":
                                if (!_db.TryGetStatus(e.StatusId, out _)) Err(f, ep + ".status", "unknown status \"" + e.StatusId + "\"");
                                if (e.Turns < 1) Err(f, ep + ".turns", "must be >= 1");
                                if (e.Type == "status" && (!e.ChancePct.HasValue || e.ChancePct.Value < 1 || e.ChancePct.Value > 100))
                                    Err(f, ep + ".chance", "must be 1..100");
                                break;
                            case "healPct":
                            case "drain":
                                if (e.Pct < 1 || e.Pct > 100) Err(f, ep + ".pct", "must be 1..100");
                                break;
                            default: // summon
                                if (!_db.TryGetSpecies(e.SpeciesId, out _)) Err(f, ep + ".species", "unknown species \"" + e.SpeciesId + "\"");
                                if (e.Level < 1 || e.Level > MaxLevel) Err(f, ep + ".level", "level must be 1.." + MaxLevel);
                                if (e.Max < 1) Err(f, ep + ".max", "must be >= 1");
                                if (e.Cap < e.Max) Err(f, ep + ".cap", "must be >= max");
                                break;
                        }
                    }

                    // DS-3: bump has exactly the rule values of the example (its display name is checked by P02's transcription tests —
                    // Korean text stays out of Core code, CODING_CONVENTION §1.7).
                    if (m.IsBump && !bumpFound)
                    {
                        bumpFound = true;
                        if (m.ElementId != ElementDef.PlainId) Err(f, p + ".element", "bump must be plain");
                        if (m.Shape != MoveShape.Melee) Err(f, p + ".shape", "bump must be melee");
                        if (m.Range != 1) Err(f, p + ".range", "bump range must be 1");
                        if (m.Power != 4) Err(f, p + ".power", "bump power must be 4");
                        if (m.Accuracy != 90) Err(f, p + ".accuracy", "bump accuracy must be 90");
                        if (m.Cooldown != 0) Err(f, p + ".cooldown", "bump cooldown must be 0");
                        if (m.BossOnly) Err(f, p + ".bossOnly", "bump is not boss-only");
                        if (m.Effects.Count != 0) Err(f, p + ".effects", "bump has no effects");
                    }
                }
                if (!bumpFound) Err(f, "moves", "move \"bump\" is required");
            }

            // ---------------- DS-4 statuses ----------------
            internal void Statuses()
            {
                const string f = "statuses.json";
                IReadOnlyList<StatusDef> list = _db.StatusList;
                Count(f, "statuses", list.Count, StatusIds.Count, "statuses");
                Ids(f, "statuses", IdsOf(list, s => s.Id));
                for (int i = 0; i < list.Count; i++)
                {
                    StatusDef s = list[i];
                    string p = At("statuses", i);
                    if (i < StatusIds.Count && s.Id != StatusIds[i])
                        Err(f, p + ".id", "expected \"" + StatusIds[i] + "\" (R-009 ids in table order)");
                    Text(f, p + ".name", s.Name);
                    string id = s.Id ?? "";
                    bool actions = id == "dazed" || id == "asleep";
                    if ((s.Timing == StatusTiming.Actions) != actions) Err(f, p + ".timing", actions ? "must be \"actions\"" : "must be \"turns\"");
                    bool bossImmune = id == "dazed" || id == "asleep" || id == "scared";
                    if (s.BossImmune != bossImmune) Err(f, p + ".bossImmune", "must be " + (bossImmune ? "true" : "false"));
                    bool half = id == "icebound" || id == "slowed";
                    if (s.BossHalvedDuration != half) Err(f, p + ".bossHalfDuration", "must be " + (half ? "true" : "false"));
                    bool wildOnly = id == "scared";
                    if (s.WildOnly != wildOnly) Err(f, p + ".wildOnly", "must be " + (wildOnly ? "true" : "false"));
                    ExactKeys(f, p + ".params", s.Params, StatusParamKeys(id));
                    if (!IsColor(s.IconColorHex)) Err(f, p + ".iconColor", "expected \"#RRGGBB\"");
                    if (s.ImmuneElementId != null)
                    {
                        if (!InRing(s.ImmuneElementId)) Err(f, p + ".immuneElement", "immuneElement must be a ring element");
                        else if (_db.TryGetElement(s.ImmuneElementId, out ElementDef e) && e.ImmuneStatusId != s.Id)
                            Err(f, p + ".immuneElement", "element \"" + e.Id + "\" must have immuneStatus \"" + s.Id + "\" (both directions)");
                    }
                }
            }

            // ---------------- DS-5 items ----------------
            internal void Items()
            {
                const string f = "items.json";
                IReadOnlyList<ItemDef> list = _db.ItemList;
                Count(f, "items", list.Count, ItemTotal, "items");
                Ids(f, "items", IdsOf(list, it => it.Id));
                for (int i = 0; i < list.Count; i++)
                {
                    ItemDef it = list[i];
                    string p = At("items", i);
                    Text(f, p + ".name", it.Name);
                    Text(f, p + ".description", it.Description);
                    if (it.Id == null || ContentLists.IndexOf(ItemIds, it.Id) < 0)
                    {
                        Err(f, p + ".id", "unknown item id \"" + it.Id + "\" (DS-5 lists exactly 20 items)");
                        continue;
                    }
                    ItemCategory cat = ItemCategoryOf(it.Id);
                    if (it.Category != cat) Err(f, p + ".category", "\"" + it.Id + "\" must have category " + ContentLoader.CategoryNames[(int)cat]);
                    bool unidentified = it.Category == ItemCategory.Dew || it.Category == ItemCategory.Charm;
                    if (it.Unidentified != unidentified) Err(f, p + ".unidentified", "must be " + (unidentified ? "true" : "false") + " (dew and charm only)");
                    if (it.StackMax != StackMax) Err(f, p + ".stackMax", "must be " + StackMax);
                    ExactKeys(f, p + ".params", it.Params, ItemParamKeys(it.Id));
                    var keys = new List<string>(it.Params.Keys);
                    keys.Sort(StringComparer.Ordinal);
                    foreach (string k in keys)
                    {
                        if (it.Params[k] < 1) Err(f, p + ".params." + k, "must be >= 1");
                    }
                }
                foreach (string id in ItemIds)
                {
                    if (!_db.TryGetItem(id, out _)) Err(f, "items", "missing item \"" + id + "\"");
                }
            }

            // ---------------- DS-6 traps ----------------
            internal void Traps()
            {
                const string f = "traps.json";
                IReadOnlyList<TrapDef> list = _db.TrapList;
                Count(f, "traps", list.Count, TrapCount, "traps");
                Ids(f, "traps", IdsOf(list, t => t.Id));
                for (int i = 0; i < list.Count; i++)
                {
                    TrapDef t = list[i];
                    string p = At("traps", i);
                    Text(f, p + ".name", t.Name);
                    Text(f, p + ".description", t.Description);
                    if (t.Id == null || ContentLists.IndexOf(TrapIds, t.Id) < 0)
                    {
                        Err(f, p + ".id", "unknown trap id \"" + t.Id + "\"");
                        continue;
                    }
                    ExactKeys(f, p + ".params", t.Params, TrapParamKeys(t.Id));
                }
                foreach (string id in TrapIds)
                {
                    if (!_db.TryGetTrap(id, out _)) Err(f, "traps", "missing trap \"" + id + "\"");
                }
            }

            // ---------------- DS-7 names ----------------
            internal void Names()
            {
                const string f = "names.json";
                NamePool(f, "dewColors", _db.Names.DewColors, DewColorIds, true);
                NamePool(f, "charmGlyphs", _db.Names.CharmGlyphs, CharmGlyphIds, false);
            }

            private void NamePool(string f, string list, IReadOnlyList<NamePoolEntry> entries, IReadOnlyList<string> ids, bool colored)
            {
                Count(f, list, entries.Count, ids.Count, list);
                for (int i = 0; i < entries.Count; i++)
                {
                    string p = At(list, i);
                    if (i < ids.Count && entries[i].Id != ids[i]) Err(f, p + ".id", "expected \"" + ids[i] + "\" (DS-7 order)");
                    Text(f, p + ".name", entries[i].Name);
                    if (colored && !IsColor(entries[i].ColorHex)) Err(f, p + ".color", "expected \"#RRGGBB\"");
                }
            }

            // ---------------- DS-8 floors ----------------
            internal void Floors()
            {
                const string f = "floors.json";
                IReadOnlyList<FloorDef> list = _db.Floors;
                Count(f, "floors", list.Count, FloorCount, "floors");
                for (int i = 0; i < list.Count; i++)
                {
                    FloorDef fl = list[i];
                    string p = At("floors", i);
                    if (fl.Floor != i + 1) Err(f, p + ".floor", "floors must be 1..10 in order (expected " + (i + 1) + ")");
                    bool bossFloor = fl.Floor == 5 || fl.Floor == 10;
                    if ((fl.Kind == FloorKind.Boss) != bossFloor) Err(f, p + ".kind", "floors 5 and 10 are boss floors, the others normal");
                    if (!_db.TryGetRegion(fl.RegionId, out RegionDef region)) Err(f, p + ".region", "unknown region \"" + fl.RegionId + "\"");
                    else if (!ContainsInt(region.Floors, fl.Floor)) Err(f, p + ".region", "region \"" + region.Id + "\" does not list floor " + fl.Floor);

                    if (fl.Kind == FloorKind.Boss)
                    {
                        if (!_db.TryGetSpecies(fl.BossSpeciesId, out SpeciesDef boss)) Err(f, p + ".boss", "unknown species \"" + fl.BossSpeciesId + "\"");
                        else if (boss.Stage != SpeciesStage.Boss) Err(f, p + ".boss", "\"" + boss.Id + "\" is not a boss");
                        else if (!HasBossEntry(fl.Floor, fl.BossSpeciesId)) Err(f, p + ".boss", "bosses.json has no entry for this floor and species");
                        continue;
                    }

                    if (fl.NormalRooms < 1) Err(f, p + ".normalRooms", "must be >= 1");
                    if (fl.InitialWilds < 0) Err(f, p + ".initialWilds", "must be >= 0");
                    if (fl.LevelMin < 1 || fl.LevelMin > MaxLevel) Err(f, p + ".levelMin", "must be 1.." + MaxLevel);
                    if (fl.LevelMax < fl.LevelMin || fl.LevelMax > MaxLevel) Err(f, p + ".levelMax", "must be levelMin.." + MaxLevel);
                    if (fl.Traps < 0) Err(f, p + ".traps", "must be >= 0");
                    if (fl.RandomItemsMin < 0) Err(f, p + ".randomItemsMin", "must be >= 0");
                    if (fl.RandomItemsMax < fl.RandomItemsMin) Err(f, p + ".randomItemsMax", "must be >= randomItemsMin");
                    if (fl.SpecialRooms < 0) Err(f, p + ".specialRooms", "must be >= 0");
                    if (fl.SecretRoomPct < 0 || fl.SecretRoomPct > 100) Err(f, p + ".secretRoomPct", "must be 0..100");
                    if (fl.SleepPct < 0 || fl.SleepPct > 100) Err(f, p + ".sleepPct", "must be 0..100");

                    string dp = p + ".spawnDeck";
                    CheckDeck(f, dp, fl.SpawnDeck);
                    int sum = 0, lastColumn = -1;
                    var seen = new HashSet<string>(StringComparer.Ordinal);
                    for (int j = 0; j < fl.SpawnDeck.Count; j++)
                    {
                        WeightedId w = fl.SpawnDeck[j];
                        string ip = At(dp, j) + ".id";
                        if (w.Weight > 0) sum += w.Weight;
                        if (w.Id == null || !seen.Add(w.Id))
                        {
                            Err(f, ip, "duplicate or missing spawn id");
                            continue;
                        }
                        if (w.Id != FloorDef.Unchosen1 && w.Id != FloorDef.Unchosen2)
                        {
                            if (!_db.TryGetSpecies(w.Id, out SpeciesDef sp)) Err(f, ip, "unknown species \"" + w.Id + "\"");
                            else if (sp.Stage == SpeciesStage.Boss) Err(f, ip, "bosses cannot be in a spawn deck");
                        }
                        int column = ContentLists.IndexOf(SpawnColumnOrder, w.Id);
                        if (column >= 0)
                        {
                            if (column < lastColumn) Err(f, ip, "spawn deck must follow the CONTENT §7.1 column order");
                            lastColumn = Math.Max(lastColumn, column);
                        }
                        else
                        {
                            Err(f, ip, "\"" + w.Id + "\" is not a CONTENT §7.1 spawn column");
                        }
                    }
                    if (sum <= fl.InitialWilds + NestAndVaultWilds)
                        Err(f, dp, "spawn deck sum " + sum + " must be > initialWilds + " + NestAndVaultWilds + " (" + (fl.InitialWilds + NestAndVaultWilds) + ")");
                }
            }

            private bool HasBossEntry(int floor, string species)
            {
                foreach (BossDef b in _db.Bosses)
                {
                    if (b.Floor == floor && b.SpeciesId == species) return true;
                }
                return false;
            }

            private static bool ContainsInt(IReadOnlyList<int> list, int v)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] == v) return true;
                }
                return false;
            }

            private bool IsNormalFloor(int floor)
            {
                foreach (FloorDef fl in _db.Floors)
                {
                    if (fl.Floor == floor) return fl.Kind == FloorKind.Normal;
                }
                return false;
            }

            // ---------------- DS-9 regions ----------------
            internal void Regions()
            {
                const string f = "regions.json";
                IReadOnlyList<RegionDef> list = _db.Regions;
                Count(f, "regions", list.Count, RegionCount, "regions");
                Ids(f, "regions", IdsOf(list, r => r.Id));
                if (!IsId(_db.BossMusicId)) Err(f, "bossMusic", "invalid music id");
                var owner = new Dictionary<int, string>();
                for (int i = 0; i < list.Count; i++)
                {
                    RegionDef r = list[i];
                    string p = At("regions", i);
                    Text(f, p + ".name", r.Name);
                    if (!IsId(r.PaletteId)) Err(f, p + ".palette", "invalid palette id");
                    if (!IsId(r.MusicId)) Err(f, p + ".music", "invalid music id");
                    for (int j = 0; j < r.Floors.Count; j++)
                    {
                        int fl = r.Floors[j];
                        if (fl < 1 || fl > FloorCount) Err(f, At(p + ".floors", j), "floor must be 1.." + FloorCount);
                        else if (owner.ContainsKey(fl)) Err(f, At(p + ".floors", j), "floor " + fl + " is already in region \"" + owner[fl] + "\"");
                        else owner.Add(fl, r.Id);
                    }
                    CheckDeck(f, p + ".roomDeck", r.RoomDeck);
                    for (int j = 0; j < r.RoomDeck.Count; j++)
                    {
                        string id = r.RoomDeck[j].Id;
                        if (!_db.TryGetRoomType(id, out RoomTypeDef rt)) Err(f, At(p + ".roomDeck", j) + ".id", "unknown room type \"" + id + "\"");
                        else if (rt.Kind != "normal") Err(f, At(p + ".roomDeck", j) + ".id", "room deck ids must be kind normal");
                    }
                    CheckDeck(f, p + ".trapDeck", r.TrapDeck);
                    for (int j = 0; j < r.TrapDeck.Count; j++)
                    {
                        string id = r.TrapDeck[j].Id;
                        if (!_db.TryGetTrap(id, out _)) Err(f, At(p + ".trapDeck", j) + ".id", "unknown trap \"" + id + "\"");
                    }
                }
                for (int fl = 1; fl <= FloorCount; fl++)
                {
                    if (!owner.ContainsKey(fl)) Err(f, "regions", "floor " + fl + " is in no region");
                }
            }

            // ---------------- DS-10 rooms ----------------
            internal void Rooms()
            {
                const string f = "rooms.json";
                IReadOnlyList<RoomTypeDef> list = _db.RoomTypes;
                Count(f, "roomTypes", list.Count, RoomTypeCount, "room types");
                Ids(f, "roomTypes", IdsOf(list, r => r.Id));
                for (int i = 0; i < list.Count; i++)
                {
                    RoomTypeDef r = list[i];
                    string p = At("roomTypes", i);
                    Text(f, p + ".name", r.Name);
                    if (ContentLists.IndexOf(RoomKinds, r.Kind) < 0) Err(f, p + ".kind", "kind must be normal | special | secret | end");
                    if (r.Id == null || ContentLists.IndexOf(RoomIds, r.Id) < 0)
                    {
                        Err(f, p + ".id", "unknown room type id \"" + r.Id + "\" (DS-10 lists the 9 room painters)");
                        continue;
                    }
                    if (r.Kind != RoomKindOf(r.Id)) Err(f, p + ".kind", "\"" + r.Id + "\" must be kind " + RoomKindOf(r.Id));
                    ExactKeys(f, p + ".params", r.Params, RoomParamKeys(r.Id));
                    var keys = new List<string>(r.Params.Keys);
                    keys.Sort(StringComparer.Ordinal);
                    foreach (string k in keys)
                    {
                        if (r.Params[k] < 0) Err(f, p + ".params." + k, "must be >= 0");
                    }
                    MinMax(f, p + ".params", r.Params, "pillarsMin", "pillarsMax");
                    MinMax(f, p + ".params", r.Params, "minPct", "maxPct");
                }
                foreach (string id in RoomIds)
                {
                    if (!_db.TryGetRoomType(id, out _)) Err(f, "roomTypes", "missing room type \"" + id + "\"");
                }
                CheckDeck(f, "specialDeck", _db.SpecialRoomDeck);
                for (int j = 0; j < _db.SpecialRoomDeck.Count; j++)
                {
                    string id = _db.SpecialRoomDeck[j].Id;
                    if (!_db.TryGetRoomType(id, out RoomTypeDef rt)) Err(f, At("specialDeck", j) + ".id", "unknown room type \"" + id + "\"");
                    else if (rt.Kind != "special") Err(f, At("specialDeck", j) + ".id", "special deck ids must be kind special");
                }
                LayoutDef l = _db.Layout;
                if (l.MapWidth < 1) Err(f, "layout.mapWidth", "must be >= 1");
                if (l.MapHeight < 1) Err(f, "layout.mapHeight", "must be >= 1");
                if (l.RoomMin < 1) Err(f, "layout.roomMin", "must be >= 1");
                if (l.RoomMax < l.RoomMin) Err(f, "layout.roomMax", "must be >= roomMin");
                if (l.EndRoomMin < 1) Err(f, "layout.endRoomMin", "must be >= 1");
                if (l.EndRoomMax < l.EndRoomMin) Err(f, "layout.endRoomMax", "must be >= endRoomMin");
                if (l.MinStairsWalk < 1) Err(f, "layout.minStairsWalk", "must be >= 1");
                if (l.MinWildWalk < 1) Err(f, "layout.minWildWalk", "must be >= 1");
                if (l.TrapClearance < 0) Err(f, "layout.trapClearance", "must be >= 0");
                if (l.MaxAttempts < 1) Err(f, "layout.maxAttempts", "must be >= 1");
            }

            private void MinMax(string f, string path, IReadOnlyDictionary<string, int> map, string min, string max)
            {
                if (map.TryGetValue(min, out int a) && map.TryGetValue(max, out int b) && a > b)
                    Err(f, path + "." + max, max + " must be >= " + min);
            }

            // ---------------- DS-11 item decks ----------------
            internal void ItemDecks()
            {
                const string f = "item_decks.json";
                ItemDecksDef d = _db.ItemDecks;
                CheckDeck(f, "categoryDeck", d.CategoryDeck);
                var cats = new List<ItemCategory>();
                for (int j = 0; j < d.CategoryDeck.Count; j++)
                {
                    string id = d.CategoryDeck[j].Id;
                    int c = ContentLists.IndexOf(ContentLoader.CategoryNames, id);
                    string p = At("categoryDeck", j) + ".id";
                    if (c < 0 || ContentLoader.CategoryValues[c] == ItemCategory.Special) Err(f, p, "unknown deck category \"" + id + "\"");
                    else if (cats.Contains(ContentLoader.CategoryValues[c])) Err(f, p, "duplicate category \"" + id + "\"");
                    else
                    {
                        cats.Add(ContentLoader.CategoryValues[c]);
                        int n = 0;
                        foreach (KindDeckDef k in d.KindDecks)
                        {
                            if (k.Category == ContentLoader.CategoryValues[c]) n++;
                        }
                        if (n != 1) Err(f, p, "category \"" + id + "\" needs exactly one kind deck (found " + n + ")");
                    }
                }
                for (int k = 0; k < d.KindDecks.Count; k++)
                {
                    KindDeckDef kd = d.KindDecks[k];
                    string p = At("kindDecks", k);
                    if (!cats.Contains(kd.Category)) Err(f, p + ".category", "category is not in categoryDeck");
                    CheckDeck(f, p + ".kinds", kd.Kinds);
                    for (int m = 0; m < kd.Kinds.Count; m++)
                    {
                        string id = kd.Kinds[m].Id;
                        string ip = At(p + ".kinds", m) + ".id";
                        if (!_db.TryGetItem(id, out ItemDef it)) Err(f, ip, "unknown item \"" + id + "\"");
                        else if (it.Category != kd.Category) Err(f, ip, "item \"" + id + "\" is not in category " + ContentLoader.CategoryNames[(int)kd.Category]);
                        else if (ContentLists.IndexOf(NonDeckItems, id) >= 0) Err(f, ip, "item \"" + id + "\" must not be in a deck");
                    }
                }
                for (int b = 0; b < d.Bundles.Count; b++)
                {
                    GuaranteeBundleDef g = d.Bundles[b];
                    string p = At("guarantees", b);
                    if (g.Floors.Count == 0) Err(f, p + ".floors", "must not be empty");
                    for (int j = 0; j < g.Floors.Count; j++)
                    {
                        if (!IsNormalFloor(g.Floors[j])) Err(f, At(p + ".floors", j), "guarantee floors must be normal floors");
                    }
                    ItemCounts(f, p + ".items", g.Items);
                }
                if (!_db.TryGetItem(d.FloorFruitItemId, out ItemDef fruit)) Err(f, "floorFruit", "unknown item \"" + d.FloorFruitItemId + "\"");
                else if (fruit.Category != ItemCategory.Fruit) Err(f, "floorFruit", "floorFruit must be a fruit");
                if (!_db.TryGetItem(d.LampItemId, out ItemDef lamp)) Err(f, "lamp.item", "unknown item \"" + d.LampItemId + "\"");
                else if (lamp.Category != ItemCategory.Special) Err(f, "lamp.item", "lamp item must be category special");
                if (d.LampFloors.Count == 0) Err(f, "lamp.floors", "must not be empty");
                for (int j = 0; j < d.LampFloors.Count; j++)
                {
                    if (!IsNormalFloor(d.LampFloors[j])) Err(f, At("lamp.floors", j), "lamp floors must be normal floors");
                }
                ItemCounts(f, "startBag", d.StartBag);
                if (d.DropChancePct < 0 || d.DropChancePct > 100) Err(f, "dropChancePct", "must be 0..100");
            }

            private void ItemCounts(string f, string path, IReadOnlyList<ItemCount> list)
            {
                for (int m = 0; m < list.Count; m++)
                {
                    string p = At(path, m);
                    if (!_db.TryGetItem(list[m].ItemId, out ItemDef it)) Err(f, p + ".item", "unknown item \"" + list[m].ItemId + "\"");
                    if (list[m].Count < 1 || (it != null && list[m].Count > it.StackMax)) Err(f, p + ".count", "count must be 1..stackMax");
                }
            }

            // ---------------- DS-12 bosses ----------------
            internal void Bosses()
            {
                const string f = "bosses.json";
                IReadOnlyList<BossDef> list = _db.Bosses;
                Count(f, "bosses", list.Count, BossCount, "bosses");
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < list.Count; i++)
                {
                    BossDef b = list[i];
                    string p = At("bosses", i);
                    if (!_db.TryGetSpecies(b.SpeciesId, out SpeciesDef sp)) Err(f, p + ".species", "unknown species \"" + b.SpeciesId + "\"");
                    else if (sp.Stage != SpeciesStage.Boss) Err(f, p + ".species", "\"" + b.SpeciesId + "\" is not a boss");
                    else if (!seen.Add(b.SpeciesId)) Err(f, p + ".species", "duplicate boss \"" + b.SpeciesId + "\"");
                    FloorDef fl = null;
                    foreach (FloorDef x in _db.Floors)
                    {
                        if (x.Floor == b.Floor) fl = x;
                    }
                    if (fl == null || fl.Kind != FloorKind.Boss || fl.BossSpeciesId != b.SpeciesId)
                        Err(f, p + ".floor", "floor " + b.Floor + " is not the boss floor of \"" + b.SpeciesId + "\" in floors.json");

                    BossMap(f, p, b);

                    if (b.Phase2HpPct < 1 || b.Phase2HpPct > 99) Err(f, p + ".phase2HpPct", "must be 1..99");
                    if (b.Phase2SelfStatusId != null)
                    {
                        if (!_db.TryGetStatus(b.Phase2SelfStatusId, out _)) Err(f, p + ".phase2.selfStatus", "unknown status \"" + b.Phase2SelfStatusId + "\"");
                        if (b.Phase2SelfStatusTurns < 1) Err(f, p + ".phase2.selfStatusTurns", "must be >= 1 when selfStatus is set");
                    }
                    else if (b.Phase2SelfStatusTurns != 0)
                    {
                        Err(f, p + ".phase2.selfStatusTurns", "must be 0 when selfStatus is null");
                    }
                    if (b.Phase2ForcedMoveId != null && !_db.TryGetMove(b.Phase2ForcedMoveId, out _))
                        Err(f, p + ".phase2.forcedMove", "unknown move \"" + b.Phase2ForcedMoveId + "\"");
                    ItemCounts(f, p + ".reward", b.Reward);
                    if (b.KillExp < 0) Err(f, p + ".killExp", "must be >= 0");
                }
            }

            private void BossMap(string f, string p, BossDef b)
            {
                IReadOnlyList<string> rows = b.MapRows;
                if (rows.Count != BossMapSize)
                {
                    Err(f, p + ".map", "expected " + BossMapSize + " rows, found " + rows.Count);
                    return;
                }
                int bossCount = 0, arrivalCount = 0, stairsCount = 0;
                bool shapeOk = true;
                for (int y = 0; y < rows.Count; y++)
                {
                    string row = rows[y] ?? "";
                    string rp = At(p + ".map", y);
                    if (row.Length != BossMapSize)
                    {
                        Err(f, rp, "expected " + BossMapSize + " columns, found " + row.Length);
                        shapeOk = false;
                        continue;
                    }
                    for (int x = 0; x < row.Length; x++)
                    {
                        char c = row[x];
                        if (ContentLists.IndexOf(BossMapSymbols, c) < 0)
                        {
                            Err(f, rp, "unknown map symbol '" + c + "' at x = " + x);
                            continue;
                        }
                        bool border = x == 0 || y == 0 || x == BossMapSize - 1 || y == BossMapSize - 1;
                        if (border && c != '#' && c != 'P') Err(f, rp, "the border must be wall (x = " + x + ")");
                        if (c == 'B') bossCount++;
                        else if (c == '<') arrivalCount++;
                        else if (c == 'x') stairsCount++;
                    }
                }
                if (bossCount != 1) Err(f, p + ".map", "expected exactly one 'B', found " + bossCount);
                if (arrivalCount != 1) Err(f, p + ".map", "expected exactly one '<', found " + arrivalCount);
                if (stairsCount > 1) Err(f, p + ".map", "expected at most one 'x', found " + stairsCount);
                if (!shapeOk) return;
                for (int k = 0; k < b.ExpectedAllyCells.Count; k++)
                {
                    Pos c = b.ExpectedAllyCells[k];
                    bool inside = c.X >= 0 && c.Y >= 0 && c.X < BossMapSize && c.Y < BossMapSize;
                    char t = inside ? rows[c.Y][c.X] : '#';
                    if (t == '#' || t == 'P') Err(f, At(p + ".expectedAllyCells", k), "expected ally cell must be a walkable cell inside the map");
                }
            }

            // ---------------- DS-13 progression ----------------
            internal void Progression()
            {
                const string f = "progression.json";
                ProgressionDef pr = _db.Progression;
                if (pr.MaxLevel < 2) Err(f, "maxLevel", "must be >= 2");
                if (pr.EvolveLevel < 2 || pr.EvolveLevel > pr.MaxLevel) Err(f, "evolveLevel", "must be 2..maxLevel");
                if (pr.NeedMul < 1) Err(f, "need.mul", "must be >= 1");
                if (pr.NeedAdd < 0) Err(f, "need.add", "must be >= 0");
                if (pr.KillExpBase < 0) Err(f, "killExpBase", "must be >= 0");
                if (pr.Decay.Count == 0) Err(f, "decay", "must not be empty");
                int? prev = null;
                for (int k = 0; k < pr.Decay.Count; k++)
                {
                    (int? maxDiff, int pct) row = pr.Decay[k];
                    string p = At("decay", k);
                    bool last = k == pr.Decay.Count - 1;
                    if (last && row.maxDiff.HasValue) Err(f, p + ".maxDiff", "the last row must have maxDiff null");
                    if (!last && !row.maxDiff.HasValue) Err(f, p + ".maxDiff", "only the last row may have maxDiff null");
                    if (row.maxDiff.HasValue)
                    {
                        if (prev.HasValue && row.maxDiff.Value <= prev.Value) Err(f, p + ".maxDiff", "maxDiff must be ascending");
                        prev = row.maxDiff;
                    }
                    if (row.pct < 0 || row.pct > 100) Err(f, p + ".pct", "must be 0..100");
                }
            }

            // ---------------- DS-14 balance ----------------
            internal void Balance()
            {
                const string f = "balance.json";
                IReadOnlyDictionary<string, int> values = _db.Balance.All;
                ExactKeys(f, "values", values, BalanceKeys);
                // Review 041 W-7 (SPIRITDEPTHS-047): the R-015 clamp max(recruitMin, min(recruitMax, raw)) needs min <= max. Checked
                // only when both keys exist (a missing key is already reported above).
                if (values.TryGetValue("recruitMin", out int recruitMin) && values.TryGetValue("recruitMax", out int recruitMax) &&
                    recruitMin > recruitMax)
                    Err(f, "values.recruitMin", "recruitMin must be <= recruitMax (" + recruitMin.ToString(System.Globalization.CultureInfo.InvariantCulture) + " > " +
                        recruitMax.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")");
            }

            // ---------------- DS-15 guides ----------------
            internal void Guides()
            {
                const string f = "guides.json";
                IReadOnlyList<GuideDef> list = _db.Guides;
                Count(f, "guides", list.Count, GuideCount, "guides");
                for (int i = 0; i < list.Count; i++)
                {
                    string p = At("guides", i);
                    string expected = "G" + (i + 1).ToString("00", System.Globalization.CultureInfo.InvariantCulture);
                    if (list[i].Id != expected) Err(f, p + ".id", "expected \"" + expected + "\" (G01..G12 in order)");
                    Text(f, p + ".text", list[i].Text);
                }
            }
        }
    }
}
