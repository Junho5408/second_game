using System;
using System.Collections.Generic;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Content
{
    /// <summary>
    /// Reads the 15 content files (DS-1~DS-15): JSON parsing (strict RFC 8259), shape checks (DS-0: version first,
    /// required/unknown keys, value kinds, enum strings, growth tenths) and then <see cref="ContentValidator.ValidateData"/>.
    /// </summary>
    public static class ContentLoader
    {
        /// <summary>Parse + shape + ValidateData. One or more errors → <see cref="ContentException"/> (with every error).</summary>
        public static ContentDb Load(IContentSource source)
        {
            ContentDb db = LoadUnchecked(source, out IReadOnlyList<ContentError> errors);
            if (errors.Count > 0) throw new ContentException(errors);
            return db;
        }

        /// <summary>
        /// Tests and tools: always returns a database (possibly partial — invalid values become defaults) and the list of
        /// loader and validator errors (empty when the content is valid).
        /// </summary>
        public static ContentDb LoadUnchecked(IContentSource source, out IReadOnlyList<ContentError> errors)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var list = new List<ContentError>();
            var roots = new Dictionary<string, JsonValue>(StringComparer.Ordinal);
            foreach (string name in ContentFiles.All)
            {
                roots[name] = ReadRoot(source, name, list);
            }

            // elements
            var er = new ContentReader("elements", list);
            JsonValue el = roots["elements"];
            er.Obj(el, "", new[] { "version", "ring", "multipliers", "elements" });
            List<string> ring = er.StrList(el, "", "ring");
            JsonValue mult = ContentReader.Member(el, "multipliers");
            er.Obj(mult, "multipliers", new[] { "strong", "normal", "weak" });
            var chart = new ElementChart(ring, er.Int(mult, "multipliers", "strong"), er.Int(mult, "multipliers", "normal"), er.Int(mult, "multipliers", "weak"));
            var elements = new List<ElementDef>();
            foreach (JsonValue e in er.Arr(el, "", "elements"))
            {
                string p = e.Path;
                er.Obj(e, p, new[] { "id", "name", "color", "immuneStatus" });
                elements.Add(new ElementDef(er.Str(e, p, "id"), er.Str(e, p, "name"), er.Str(e, p, "color"), er.NullableStr(e, p, "immuneStatus")));
            }

            List<SpeciesDef> species = ReadSpecies(roots["species"], list);
            List<MoveDef> moves = ReadMoves(roots["moves"], list);
            List<StatusDef> statuses = ReadStatuses(roots["statuses"], list);
            List<ItemDef> items = ReadItems(roots["items"], list);

            // traps
            var tr = new ContentReader("traps", list);
            JsonValue tRoot = roots["traps"];
            tr.Obj(tRoot, "", new[] { "version", "traps" });
            var traps = new List<TrapDef>();
            foreach (JsonValue t in tr.Arr(tRoot, "", "traps"))
            {
                string p = t.Path;
                tr.Obj(t, p, new[] { "id", "name", "description", "params" });
                traps.Add(new TrapDef(tr.Str(t, p, "id"), tr.Str(t, p, "name"), tr.Str(t, p, "description"), tr.IntMap(t, p, "params")));
            }

            // names
            var nr = new ContentReader("names", list);
            JsonValue nRoot = roots["names"];
            nr.Obj(nRoot, "", new[] { "version", "dewColors", "charmGlyphs" });
            var dew = new List<NamePoolEntry>();
            foreach (JsonValue d in nr.Arr(nRoot, "", "dewColors"))
            {
                nr.Obj(d, d.Path, new[] { "id", "name", "color" });
                dew.Add(new NamePoolEntry(nr.Str(d, d.Path, "id"), nr.Str(d, d.Path, "name"), nr.Str(d, d.Path, "color")));
            }
            var glyphs = new List<NamePoolEntry>();
            foreach (JsonValue g in nr.Arr(nRoot, "", "charmGlyphs"))
            {
                nr.Obj(g, g.Path, new[] { "id", "name" });
                glyphs.Add(new NamePoolEntry(nr.Str(g, g.Path, "id"), nr.Str(g, g.Path, "name"), null));
            }
            var names = new NamePools(dew, glyphs);

            List<FloorDef> floors = ReadFloors(roots["floors"], list);

            // regions
            var rr = new ContentReader("regions", list);
            JsonValue rRoot = roots["regions"];
            rr.Obj(rRoot, "", new[] { "version", "bossMusic", "regions" });
            string bossMusic = rr.Str(rRoot, "", "bossMusic");
            var regions = new List<RegionDef>();
            foreach (JsonValue r in rr.Arr(rRoot, "", "regions"))
            {
                string p = r.Path;
                rr.Obj(r, p, new[] { "id", "name", "floors", "palette", "music", "roomDeck", "trapDeck" });
                regions.Add(new RegionDef(rr.Str(r, p, "id"), rr.Str(r, p, "name"), rr.IntList(r, p, "floors"),
                    ReadWeighted(rr, r, p, "roomDeck"), ReadWeighted(rr, r, p, "trapDeck"), rr.Str(r, p, "palette"), rr.Str(r, p, "music")));
            }

            // rooms
            var ro = new ContentReader("rooms", list);
            JsonValue roRoot = roots["rooms"];
            ro.Obj(roRoot, "", new[] { "version", "roomTypes", "specialDeck", "layout" });
            var roomTypes = new List<RoomTypeDef>();
            foreach (JsonValue t in ro.Arr(roRoot, "", "roomTypes"))
            {
                string p = t.Path;
                ro.Obj(t, p, new[] { "id", "name", "kind", "params" });
                roomTypes.Add(new RoomTypeDef(ro.Str(t, p, "id"), ro.Str(t, p, "name"), ro.Str(t, p, "kind"), ro.IntMap(t, p, "params")));
            }
            List<WeightedId> specialDeck = ReadWeighted(ro, roRoot, "", "specialDeck");
            JsonValue lay = ContentReader.Member(roRoot, "layout");
            string[] layoutKeys = { "mapWidth", "mapHeight", "roomMin", "roomMax", "endRoomMin", "endRoomMax", "minStairsWalk", "minWildWalk", "trapClearance", "maxAttempts" };
            ro.Obj(lay, "layout", layoutKeys);
            var layout = new LayoutDef(ro.Int(lay, "layout", "mapWidth"), ro.Int(lay, "layout", "mapHeight"), ro.Int(lay, "layout", "roomMin"),
                ro.Int(lay, "layout", "roomMax"), ro.Int(lay, "layout", "endRoomMin"), ro.Int(lay, "layout", "endRoomMax"),
                ro.Int(lay, "layout", "minStairsWalk"), ro.Int(lay, "layout", "minWildWalk"), ro.Int(lay, "layout", "trapClearance"),
                ro.Int(lay, "layout", "maxAttempts"));

            ItemDecksDef itemDecks = ReadItemDecks(roots["item_decks"], list);
            List<BossDef> bosses = ReadBosses(roots["bosses"], list);

            // progression
            var pr = new ContentReader("progression", list);
            JsonValue pRoot = roots["progression"];
            pr.Obj(pRoot, "", new[] { "version", "maxLevel", "evolveLevel", "need", "killExpBase", "decay" });
            JsonValue need = ContentReader.Member(pRoot, "need");
            pr.Obj(need, "need", new[] { "mul", "add" });
            var decay = new List<(int? maxDiff, int pct)>();
            foreach (JsonValue d in pr.Arr(pRoot, "", "decay"))
            {
                pr.Obj(d, d.Path, new[] { "maxDiff", "pct" });
                decay.Add((pr.NullableInt(d, d.Path, "maxDiff"), pr.Int(d, d.Path, "pct")));
            }
            var progression = new ProgressionDef(pr.Int(pRoot, "", "maxLevel"), pr.Int(pRoot, "", "evolveLevel"), pr.Int(need, "need", "mul"),
                pr.Int(need, "need", "add"), pr.Int(pRoot, "", "killExpBase"), decay);

            // balance
            var br = new ContentReader("balance", list);
            JsonValue bRoot = roots["balance"];
            br.Obj(bRoot, "", new[] { "version", "values" });
            var balance = new BalanceDef(br.IntMap(bRoot, "", "values"));

            // guides
            var gr = new ContentReader("guides", list);
            JsonValue gRoot = roots["guides"];
            gr.Obj(gRoot, "", new[] { "version", "guides" });
            var guides = new List<GuideDef>();
            foreach (JsonValue g in gr.Arr(gRoot, "", "guides"))
            {
                gr.Obj(g, g.Path, new[] { "id", "text" });
                guides.Add(new GuideDef(gr.Str(g, g.Path, "id"), gr.Str(g, g.Path, "text")));
            }

            var db = new ContentDb(chart, elements, species, moves, statuses, items, traps, names, floors, regions, bossMusic,
                roomTypes, specialDeck, layout, itemDecks, bosses, progression, balance, guides);
            list.AddRange(ContentValidator.ValidateData(db));
            errors = list.AsReadOnly();
            return db;
        }

        /// <summary>Reads and parses one file and checks DS-0 "first key version = 1". Null when the file is unusable.</summary>
        private static JsonValue ReadRoot(IContentSource source, string name, List<ContentError> errors)
        {
            var r = new ContentReader(name, errors);
            string text = source.Read(name);
            if (text == null)
            {
                r.Error("", "file is missing");
                return null;
            }
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                r.Error("", "UTF-8 byte order mark is not allowed");
                return null;
            }
            JsonValue root;
            try
            {
                root = JsonReader.Parse(text);
            }
            catch (JsonException e)
            {
                r.Error("", e.Message);
                return null;
            }
            if (root.Kind != JsonKind.Object)
            {
                r.Error("", "top level must be an object");
                return null;
            }
            IReadOnlyList<KeyValuePair<string, JsonValue>> members = root.Members;
            if (members.Count == 0 || members[0].Key != "version")
            {
                r.Error("version", "the first key must be \"version\"");
            }
            JsonValue v = root["version"];
            if (v != null && (v.Kind != JsonKind.Number || v.NumberText != "1"))
            {
                r.Error("version", "unsupported version (expected 1)");
            }
            return root;
        }

        private static List<WeightedId> ReadWeighted(ContentReader r, JsonValue obj, string path, string key)
        {
            var list = new List<WeightedId>();
            foreach (JsonValue w in r.Arr(obj, path, key))
            {
                r.Obj(w, w.Path, new[] { "id", "weight" });
                list.Add(new WeightedId(r.Str(w, w.Path, "id"), r.Int(w, w.Path, "weight")));
            }
            return list;
        }

        private static List<ItemCount> ReadItemCounts(ContentReader r, JsonValue obj, string path, string key)
        {
            var list = new List<ItemCount>();
            foreach (JsonValue w in r.Arr(obj, path, key))
            {
                r.Obj(w, w.Path, new[] { "item", "count" });
                list.Add(new ItemCount(r.Str(w, w.Path, "item"), r.Int(w, w.Path, "count")));
            }
            return list;
        }

        private static readonly IReadOnlyList<string> StageNames = Array.AsReadOnly(new string[] { "first", "second", "single", "boss" });
        private static readonly IReadOnlyList<SpeciesStage> StageValues = Array.AsReadOnly(new SpeciesStage[] { SpeciesStage.First, SpeciesStage.Second, SpeciesStage.Single, SpeciesStage.Boss });
        private static readonly IReadOnlyList<string> SpeedNames = Array.AsReadOnly(new string[] { "normal", "fast" });
        private static readonly IReadOnlyList<bool> SpeedValues = Array.AsReadOnly(new bool[] { false, true });

        private static List<SpeciesDef> ReadSpecies(JsonValue root, List<ContentError> errors)
        {
            var r = new ContentReader("species", errors);
            r.Obj(root, "", new[] { "version", "species" });
            IReadOnlyList<JsonValue> rows = r.Arr(root, "", "species");

            // evolvesFrom: first "first" species whose evolvesTo names this one.
            var evolvesFrom = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (JsonValue s in rows)
            {
                JsonValue to = ContentReader.Member(s, "evolvesTo");
                JsonValue id = ContentReader.Member(s, "id");
                if (to != null && to.Kind == JsonKind.String && id != null && id.Kind == JsonKind.String && !evolvesFrom.ContainsKey(to.AsString))
                    evolvesFrom.Add(to.AsString, id.AsString);
            }

            var list = new List<SpeciesDef>();
            int starterOrder = 0;
            foreach (JsonValue s in rows)
            {
                string p = s.Path;
                string[] required = { "id", "name", "element", "stage", "evolvesTo", "base", "speed", "fleeThreshold", "recruitable", "starter", "learnset" };
                if (!r.Obj(s, p, required, new[] { "growth", "boss" }))
                {
                    list.Add(new SpeciesDef(null, null, null, SpeciesStage.First, null, null, new StatBlock(0, 0, 0, 0), GrowthBlock.Zero,
                        false, null, false, null, false, -1, null, 0, null));
                    continue;
                }
                SpeciesStage stage = r.EnumValue(s, p, "stage", StageNames, StageValues);
                bool isBoss = stage == SpeciesStage.Boss;
                if (isBoss && s.Has("growth")) r.Error(ContentReader.Join(p, "growth"), "bosses have no growth (fixed stats)");
                if (!isBoss && !s.Has("growth")) r.Error(ContentReader.Join(p, "growth"), "missing key \"growth\"");
                if (isBoss && !s.Has("boss")) r.Error(ContentReader.Join(p, "boss"), "missing key \"boss\" (stage boss)");
                if (!isBoss && s.Has("boss")) r.Error(ContentReader.Join(p, "boss"), "only stage boss may have \"boss\"");

                string id = r.Str(s, p, "id");
                JsonValue b = ContentReader.Member(s, "base");
                string bp = ContentReader.Join(p, "base");
                r.Obj(b, bp, new[] { "hp", "atk", "def", "agi" });
                var baseStats = new StatBlock(r.Int(b, bp, "hp"), r.Int(b, bp, "atk"), r.Int(b, bp, "def"), r.Int(b, bp, "agi"));

                GrowthBlock growth = GrowthBlock.Zero;
                JsonValue g = ContentReader.Member(s, "growth");
                if (g != null && !isBoss)
                {
                    string gp = ContentReader.Join(p, "growth");
                    r.Obj(g, gp, new[] { "hp", "atk", "def", "agi" });
                    growth = new GrowthBlock(r.Tenths(g, gp, "hp"), r.Tenths(g, gp, "atk"), r.Tenths(g, gp, "def"), r.Tenths(g, gp, "agi"));
                }

                var learnset = new List<LearnEntry>();
                foreach (JsonValue le in r.Arr(s, p, "learnset"))
                {
                    r.Obj(le, le.Path, new[] { "level", "move" });
                    learnset.Add(new LearnEntry(r.Int(le, le.Path, "level"), r.Str(le, le.Path, "move")));
                }

                var phases = new List<BossPhaseDef>();
                int displayLevel = 0;
                string script = null;
                JsonValue boss = ContentReader.Member(s, "boss");
                if (boss != null && isBoss)
                {
                    string bsp = ContentReader.Join(p, "boss");
                    r.Obj(boss, bsp, new[] { "displayLevel", "script", "phases" });
                    displayLevel = r.Int(boss, bsp, "displayLevel");
                    script = r.Str(boss, bsp, "script");
                    foreach (JsonValue ph in r.Arr(boss, bsp, "phases"))
                    {
                        r.Obj(ph, ph.Path, new[] { "element", "atkPct", "moves" });
                        phases.Add(new BossPhaseDef(r.Str(ph, ph.Path, "element"), r.StrList(ph, ph.Path, "moves"), r.Int(ph, ph.Path, "atkPct")));
                    }
                }

                bool starter = r.Bool(s, p, "starter");
                string from = id != null && evolvesFrom.TryGetValue(id, out string f) ? f : null;
                list.Add(new SpeciesDef(id, r.Str(s, p, "name"), r.Str(s, p, "element"), stage, r.NullableStr(s, p, "evolvesTo"), from,
                    baseStats, growth, r.EnumValue(s, p, "speed", SpeedNames, SpeedValues), r.NullableInt(s, p, "fleeThreshold"),
                    r.Bool(s, p, "recruitable"), learnset, starter, starter ? starterOrder++ : -1, phases, displayLevel, script));
            }
            return list;
        }

        private static readonly IReadOnlyList<string> ShapeNames = Array.AsReadOnly(new string[] { "melee", "bolt", "beam", "burst", "self", "ally", "summon" });
        private static readonly IReadOnlyList<MoveShape> ShapeValues = Array.AsReadOnly(new MoveShape[] { MoveShape.Melee, MoveShape.Bolt, MoveShape.Beam, MoveShape.Burst, MoveShape.Self, MoveShape.Ally, MoveShape.Summon });

        /// <summary>Effect fields by type (moves.json effects[], DS-3). Unknown types are reported by the validator.</summary>
        internal static string[] EffectFields(string type)
        {
            switch (type)
            {
                case "status": return new[] { "type", "status", "turns", "chance" };
                case "selfStatus": return new[] { "type", "status", "turns" };
                case "healPct": return new[] { "type", "pct" };
                case "drain": return new[] { "type", "pct" };
                case "summon": return new[] { "type", "species", "level", "max", "cap" };
                default: return null;
            }
        }

        private static List<MoveDef> ReadMoves(JsonValue root, List<ContentError> errors)
        {
            var r = new ContentReader("moves", errors);
            r.Obj(root, "", new[] { "version", "moves" });
            var list = new List<MoveDef>();
            foreach (JsonValue m in r.Arr(root, "", "moves"))
            {
                string p = m.Path;
                r.Obj(m, p, new[] { "id", "name", "element", "shape", "range", "power", "accuracy", "cooldown", "bossOnly", "effects" });
                var effects = new List<MoveEffectDef>();
                foreach (JsonValue e in r.Arr(m, p, "effects"))
                {
                    string ep = e.Path;
                    string type = e.Kind == JsonKind.Object ? r.Str(e, ep, "type") : null;
                    string[] fields = EffectFields(type);
                    if (fields != null) r.Obj(e, ep, fields);
                    else if (e.Kind != JsonKind.Object) r.Error(ep, "expected an object");
                    else if (!e.Has("type")) r.Error(ContentReader.Join(ep, "type"), "missing key \"type\"");
                    effects.Add(new MoveEffectDef(type, r.Str(e, ep, "status"), r.Int(e, ep, "turns"),
                        r.NullableInt(e, ep, "chance"), r.Int(e, ep, "pct"), r.Str(e, ep, "species"), r.Int(e, ep, "level"),
                        r.Int(e, ep, "max"), r.Int(e, ep, "cap")));
                }
                list.Add(new MoveDef(r.Str(m, p, "id"), r.Str(m, p, "name"), r.Str(m, p, "element"), r.EnumValue(m, p, "shape", ShapeNames, ShapeValues),
                    r.Int(m, p, "range"), r.Int(m, p, "power"), r.NullableInt(m, p, "accuracy"), r.Int(m, p, "cooldown"),
                    r.Bool(m, p, "bossOnly"), effects));
            }
            return list;
        }

        private static readonly IReadOnlyList<string> PolarityNames = Array.AsReadOnly(new string[] { "bad", "good" });
        private static readonly IReadOnlyList<bool> PolarityValues = Array.AsReadOnly(new bool[] { true, false });
        private static readonly IReadOnlyList<string> TimingNames = Array.AsReadOnly(new string[] { "turns", "actions" });
        private static readonly IReadOnlyList<StatusTiming> TimingValues = Array.AsReadOnly(new StatusTiming[] { StatusTiming.Turns, StatusTiming.Actions });

        private static List<StatusDef> ReadStatuses(JsonValue root, List<ContentError> errors)
        {
            var r = new ContentReader("statuses", errors);
            r.Obj(root, "", new[] { "version", "statuses" });
            var list = new List<StatusDef>();
            foreach (JsonValue s in r.Arr(root, "", "statuses"))
            {
                string p = s.Path;
                r.Obj(s, p, new[] { "id", "name", "polarity", "timing", "immuneElement", "bossImmune", "bossHalfDuration", "wildOnly", "iconColor", "params" });
                list.Add(new StatusDef(r.Str(s, p, "id"), r.Str(s, p, "name"), r.EnumValue(s, p, "polarity", PolarityNames, PolarityValues),
                    r.EnumValue(s, p, "timing", TimingNames, TimingValues), r.NullableStr(s, p, "immuneElement"), r.Bool(s, p, "bossImmune"),
                    r.Bool(s, p, "bossHalfDuration"), r.Bool(s, p, "wildOnly"), r.Str(s, p, "iconColor"), r.IntMap(s, p, "params")));
            }
            return list;
        }

        internal static readonly IReadOnlyList<string> CategoryNames = Array.AsReadOnly(new string[] { "dew", "charm", "fruit", "ribbon", "knot", "special" });
        internal static readonly IReadOnlyList<ItemCategory> CategoryValues = Array.AsReadOnly(new ItemCategory[] { ItemCategory.Dew, ItemCategory.Charm, ItemCategory.Fruit, ItemCategory.Ribbon, ItemCategory.Knot, ItemCategory.Special });

        private static List<ItemDef> ReadItems(JsonValue root, List<ContentError> errors)
        {
            var r = new ContentReader("items", errors);
            r.Obj(root, "", new[] { "version", "items" });
            var list = new List<ItemDef>();
            foreach (JsonValue it in r.Arr(root, "", "items"))
            {
                string p = it.Path;
                r.Obj(it, p, new[] { "id", "name", "category", "unidentified", "stackMax", "description", "params" });
                list.Add(new ItemDef(r.Str(it, p, "id"), r.Str(it, p, "name"), r.EnumValue(it, p, "category", CategoryNames, CategoryValues),
                    r.Bool(it, p, "unidentified"), r.Int(it, p, "stackMax"), r.Str(it, p, "description"), r.IntMap(it, p, "params")));
            }
            return list;
        }

        private static readonly IReadOnlyList<string> FloorKindNames = Array.AsReadOnly(new string[] { "normal", "boss" });
        private static readonly IReadOnlyList<FloorKind> FloorKindValues = Array.AsReadOnly(new FloorKind[] { FloorKind.Normal, FloorKind.Boss });

        private static List<FloorDef> ReadFloors(JsonValue root, List<ContentError> errors)
        {
            var r = new ContentReader("floors", errors);
            r.Obj(root, "", new[] { "version", "floors" });
            var list = new List<FloorDef>();
            foreach (JsonValue f in r.Arr(root, "", "floors"))
            {
                string p = f.Path;
                FloorKind kind = r.EnumValue(f, p, "kind", FloorKindNames, FloorKindValues);
                if (kind == FloorKind.Boss)
                {
                    // Boss rows: floor, region, kind, boss only (DS-8).
                    r.Obj(f, p, new[] { "floor", "region", "kind", "boss" });
                    list.Add(new FloorDef(r.Int(f, p, "floor"), r.Str(f, p, "region"), kind, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                        null, r.Str(f, p, "boss")));
                    continue;
                }
                r.Obj(f, p, new[]
                {
                    "floor", "region", "kind", "normalRooms", "initialWilds", "levelMin", "levelMax", "traps", "randomItemsMin",
                    "randomItemsMax", "specialRooms", "secretRoomPct", "sleepPct", "spawnDeck",
                });
                list.Add(new FloorDef(r.Int(f, p, "floor"), r.Str(f, p, "region"), kind, r.Int(f, p, "normalRooms"), r.Int(f, p, "initialWilds"),
                    r.Int(f, p, "levelMin"), r.Int(f, p, "levelMax"), r.Int(f, p, "traps"), r.Int(f, p, "randomItemsMin"),
                    r.Int(f, p, "randomItemsMax"), r.Int(f, p, "specialRooms"), r.Int(f, p, "secretRoomPct"), r.Int(f, p, "sleepPct"),
                    ReadWeighted(r, f, p, "spawnDeck"), null));
            }
            return list;
        }

        private static ItemDecksDef ReadItemDecks(JsonValue root, List<ContentError> errors)
        {
            var r = new ContentReader("item_decks", errors);
            r.Obj(root, "", new[] { "version", "categoryDeck", "kindDecks", "guarantees", "floorFruit", "lamp", "startBag", "dropChancePct" });
            List<WeightedId> categoryDeck = ReadWeighted(r, root, "", "categoryDeck");
            var kindDecks = new List<KindDeckDef>();
            foreach (JsonValue k in r.Arr(root, "", "kindDecks"))
            {
                r.Obj(k, k.Path, new[] { "category", "kinds" });
                kindDecks.Add(new KindDeckDef(r.EnumValue(k, k.Path, "category", CategoryNames, CategoryValues), ReadWeighted(r, k, k.Path, "kinds")));
            }
            var bundles = new List<GuaranteeBundleDef>();
            foreach (JsonValue g in r.Arr(root, "", "guarantees"))
            {
                r.Obj(g, g.Path, new[] { "floors", "items" });
                bundles.Add(new GuaranteeBundleDef(r.IntList(g, g.Path, "floors"), ReadItemCounts(r, g, g.Path, "items")));
            }
            JsonValue lamp = ContentReader.Member(root, "lamp");
            r.Obj(lamp, "lamp", new[] { "item", "floors" });
            return new ItemDecksDef(categoryDeck, kindDecks, bundles, r.Str(root, "", "floorFruit"), r.Str(lamp, "lamp", "item"),
                r.IntList(lamp, "lamp", "floors"), ReadItemCounts(r, root, "", "startBag"), r.Int(root, "", "dropChancePct"));
        }

        private static List<BossDef> ReadBosses(JsonValue root, List<ContentError> errors)
        {
            var r = new ContentReader("bosses", errors);
            r.Obj(root, "", new[] { "version", "bosses" });
            var list = new List<BossDef>();
            foreach (JsonValue b in r.Arr(root, "", "bosses"))
            {
                string p = b.Path;
                r.Obj(b, p, new[] { "species", "floor", "map", "phase2HpPct", "phase2", "reward", "killExp", "victory", "expectedAllyCells" });
                List<string> map = r.StrList(b, p, "map");
                Pos bossCell = default, arrival = default;
                Pos? stairs = null;
                bool foundBoss = false, foundArrival = false;
                for (int y = 0; y < map.Count; y++)
                {
                    string row = map[y] ?? "";
                    for (int x = 0; x < row.Length; x++)
                    {
                        char c = row[x];
                        if (c == 'B' && !foundBoss)
                        {
                            bossCell = new Pos(x, y);
                            foundBoss = true;
                        }
                        else if (c == '<' && !foundArrival)
                        {
                            arrival = new Pos(x, y);
                            foundArrival = true;
                        }
                        else if (c == 'x' && !stairs.HasValue)
                        {
                            stairs = new Pos(x, y);
                        }
                    }
                }
                JsonValue ph2 = ContentReader.Member(b, "phase2");
                string pp = ContentReader.Join(p, "phase2");
                r.Obj(ph2, pp, new[] { "selfStatus", "selfStatusTurns", "forcedMove", "clearStatuses" });
                var allyCells = new List<Pos>();
                foreach (JsonValue c in r.Arr(b, p, "expectedAllyCells"))
                {
                    if (c.Kind != JsonKind.Array || c.Items.Count != 2)
                    {
                        r.Error(c.Path, "expected [x, y]");
                        allyCells.Add(new Pos(-1, -1));
                        continue;
                    }
                    allyCells.Add(new Pos(r.IntValue(c.Items[0], c.Items[0].Path), r.IntValue(c.Items[1], c.Items[1].Path)));
                }
                list.Add(new BossDef(r.Str(b, p, "species"), r.Int(b, p, "floor"), map, bossCell, arrival, stairs, r.Int(b, p, "phase2HpPct"),
                    ReadItemCounts(r, b, p, "reward"), r.Int(b, p, "killExp"), r.Bool(b, p, "victory"), r.NullableStr(ph2, pp, "selfStatus"),
                    r.Int(ph2, pp, "selfStatusTurns"), r.NullableStr(ph2, pp, "forcedMove"), r.Bool(ph2, pp, "clearStatuses"), allyCells));
            }
            return list;
        }
    }
}
