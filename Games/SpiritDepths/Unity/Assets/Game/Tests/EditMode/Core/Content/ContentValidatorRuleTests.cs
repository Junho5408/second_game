using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Json;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Content
{
    /// <summary>
    /// One inline-fixture case per DATA_STRUCTURE data rule (DS-1~DS-16): the valid fixture is changed at one path
    /// ("-" = remove) and ContentValidator.ValidateData (through ContentLoader.LoadUnchecked) must report the rule at
    /// the expected path. The first argument names the rule.
    /// </summary>
    public class ContentValidatorRuleTests
    {
        [TestCase("ringCount", "ring", "['water','fire','ice','earth']", "ring", "exactly 5")]
        [TestCase("ringPlain", "ring[4]", "'plain'", "ring[4]", "plain must not")]
        [TestCase("ringDistinct", "ring[4]", "'water'", "ring[4]", "distinct")]
        [TestCase("ringUnknown", "ring[4]", "'wind'", "ring[4]", "unknown element")]
        [TestCase("multipliers", "multipliers.normal", "90", "multipliers", "normal = 100")]
        [TestCase("multipliersOrder", "multipliers.weak", "150", "multipliers", "strong > normal > weak")]
        [TestCase("elementCount", "elements[5]", "-", "elements", "exactly 6")]
        [TestCase("elementOrder", "elements[0].id", "'fire'", "elements[0].id", "ring order")]
        [TestCase("idFormat", "elements[5].id", "'Plain'", "elements[5].id", "invalid id")]
        [TestCase("idUnique", "elements[1].id", "'water'", "elements[1].id", "duplicate id")]
        [TestCase("color", "elements[0].color", "'blue'", "elements[0].color", "#RRGGBB")]
        [TestCase("nameEmpty", "elements[0].name", "''", "elements[0].name", "must not be empty")]
        [TestCase("immuneUnknown", "elements[0].immuneStatus", "'wet'", "elements[0].immuneStatus", "unknown status")]
        [TestCase("plainNoImmunity", "elements[5].immuneStatus", "'scared'", "elements[5].immuneStatus", "plain has no status immunity")]
        [TestCase("immuneBothWays", "elements[0].immuneStatus", "'burn'", "elements[0].immuneStatus", "both directions")]
        public void DS1_Elements(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("elements", path, raw, "elements", errorPath, messagePart);
        }

        [TestCase("count", "species[13]", "-", "species", "exactly 16 species")]
        [TestCase("idUnique", "species[13].id", "'foxfire'", "species[13].id", "duplicate id")]
        [TestCase("idFormat", "species[13].id", "'Flick-finch'", "species[13].id", "invalid id")]
        [TestCase("nameEmpty", "species[0].name", "''", "species[0].name", "must not be empty")]
        [TestCase("elementRing", "species[0].element", "'plain'", "species[0].element", "ring element")]
        [TestCase("firstMustEvolve", "species[0].evolvesTo", "null", "species[0].evolvesTo", "stage first must evolve")]
        [TestCase("evolveUnknown", "species[0].evolvesTo", "'nothing'", "species[0].evolvesTo", "unknown species")]
        [TestCase("evolveIntoSecond", "species[0].evolvesTo", "'foxfire'", "species[0].evolvesTo", "stage second")]
        [TestCase("evolveSameElement", "species[0].evolvesTo", "'wellfawn'", "species[0].evolvesTo", "same element")]
        [TestCase("onlyFirstEvolves", "species[10].evolvesTo", "'hearthtail'", "species[10].evolvesTo", "only stage first")]
        [TestCase("secondFromExactlyOneFirst", "species[0].evolvesTo", "null", "species[1]", "exactly one first species (found 0)")]
        [TestCase("baseHp", "species[0].base.hp", "0", "species[0].base.hp", "must be >= 1")]
        [TestCase("baseAtk", "species[0].base.atk", "0", "species[0].base.atk", "must be >= 1")]
        [TestCase("baseDef", "species[0].base.def", "0", "species[0].base.def", "must be >= 1")]
        [TestCase("baseAgi", "species[0].base.agi", "-1", "species[0].base.agi", "must be >= 0")]
        [TestCase("growthNonNegative", "species[0].growth.atk", "-0.5", "species[0].growth.atk", "must be >= 0")]
        [TestCase("fleeThreshold", "species[8].fleeThreshold", "100", "species[8].fleeThreshold", "1..99")]
        [TestCase("bossNotRecruitable", "species[14].recruitable", "true", "species[14].recruitable", "not recruitable")]
        [TestCase("starterIsFirst", "species[10].starter", "true", "species[10].starter", "starters must be stage first")]
        [TestCase("starterCount", "species[2].starter", "false", "species", "3 starters")]
        [TestCase("bossCount", "species[13].stage", "'boss'", "species", "2 boss species")]
        [TestCase("learnLevelRange", "species[0].learnset[2].level", "21", "species[0].learnset[2].level", "level must be 1..20")]
        [TestCase("learnAscending", "species[0].learnset[2].level", "2", "species[0].learnset[2].level", "ascending")]
        [TestCase("learnMoveExists", "species[0].learnset[0].move", "'nope'", "species[0].learnset[0].move", "unknown move")]
        [TestCase("learnNotBossOnly", "species[0].learnset[2].move", "'mound_quake'", "species[0].learnset[2].move", "boss-only")]
        [TestCase("learnLevel1", "species[10].learnset[0].level", "2", "species[10].learnset", "level 1 move")]
        [TestCase("bossEmptyLearnset", "species[14].learnset", "[{'level':1,'move':'bump'}]", "species[14].learnset", "empty learnset")]
        [TestCase("bossDisplayLevel", "species[14].boss.displayLevel", "0", "species[14].boss.displayLevel", "must be >= 1")]
        [TestCase("bossScript", "species[14].boss.script", "'Bad Script'", "species[14].boss.script", "invalid boss script")]
        [TestCase("bossTwoPhases", "species[14].boss.phases[1]", "-", "species[14].boss.phases", "exactly 2 phases")]
        [TestCase("bossPhaseElement", "species[15].boss.phases[1].element", "'plain'", "species[15].boss.phases[1].element", "ring element")]
        [TestCase("bossPhaseAtkPct", "species[15].boss.phases[1].atkPct", "110", "species[15].boss.phases[1].atkPct", "100 or 120")]
        [TestCase("bossPhaseMoves", "species[14].boss.phases[1].moves[3]", "'nope'", "species[14].boss.phases[1].moves[3]", "unknown move")]
        [TestCase("bossPhaseMovesEmpty", "species[14].boss.phases[0].moves", "[]", "species[14].boss.phases[0].moves", "must not be empty")]
        [TestCase("bossElementIsPhase1", "species[15].element", "'fire'", "species[15].element", "phase 1 element")]
        [TestCase("starterIdentity", "species[0].id", "'emberseed'", "species", "starters in file order must be sparknut, puddlit, frostbun")]
        public void DS2_Species(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("species", path, raw, "species", errorPath, messagePart);
        }

        [TestCase("count", "moves[27]", "-", "moves", "exactly 31 moves")]
        [TestCase("idUnique", "moves[30].id", "'geyser'", "moves[30].id", "duplicate id")]
        [TestCase("nameEmpty", "moves[1].name", "''", "moves[1].name", "must not be empty")]
        [TestCase("rangeMelee", "moves[2].range", "2", "moves[2].range", "must be 1..1")]
        [TestCase("rangeBolt", "moves[1].range", "8", "moves[1].range", "must be 1..7")]
        [TestCase("rangeBeam", "moves[5].range", "0", "moves[5].range", "must be 1..7")]
        [TestCase("rangeBurst", "moves[4].range", "4", "moves[4].range", "must be 1..3")]
        [TestCase("rangeAlly", "moves[8].range", "6", "moves[8].range", "must be 1..5")]
        [TestCase("rangeSelf", "moves[3].range", "1", "moves[3].range", "must be 0..0")]
        [TestCase("rangeSummon", "moves[28].range", "1", "moves[28].range", "must be 0..0")]
        [TestCase("powerNonNegative", "moves[1].power", "-1", "moves[1].power", "must be >= 0")]
        [TestCase("supportPowerZero", "moves[3].power", "5", "moves[3].power", "power 0")]
        [TestCase("supportAccuracyNull", "moves[8].accuracy", "90", "moves[8].accuracy", "accuracy null")]
        [TestCase("attackAccuracyNotNull", "moves[1].accuracy", "null", "moves[1].accuracy", "only self/ally/summon")]
        [TestCase("accuracyRange", "moves[1].accuracy", "101", "moves[1].accuracy", "must be 1..100")]
        [TestCase("cooldown", "moves[1].cooldown", "-1", "moves[1].cooldown", "must be >= 0")]
        [TestCase("plainOnlyBump", "moves[1].element", "'plain'", "moves[1].element", "only bump may be plain")]
        [TestCase("elementRing", "moves[1].element", "'wind'", "moves[1].element", "ring element")]
        [TestCase("effectType", "moves[2].effects[0].type", "'poison'", "moves[2].effects[0].type", "unknown effect type")]
        [TestCase("effectStatus", "moves[2].effects[0].status", "'poison'", "moves[2].effects[0].status", "unknown status")]
        [TestCase("selfStatusStatus", "moves[3].effects[0].status", "'poison'", "moves[3].effects[0].status", "unknown status")]
        [TestCase("effectTurns", "moves[2].effects[0].turns", "0", "moves[2].effects[0].turns", "must be >= 1")]
        [TestCase("effectChance", "moves[2].effects[0].chance", "0", "moves[2].effects[0].chance", "must be 1..100")]
        [TestCase("healPct", "moves[8].effects[0].pct", "0", "moves[8].effects[0].pct", "must be 1..100")]
        [TestCase("drainPct", "moves[14].effects[0].pct", "101", "moves[14].effects[0].pct", "must be 1..100")]
        [TestCase("summonSpecies", "moves[28].effects[0].species", "'nope'", "moves[28].effects[0].species", "unknown species")]
        [TestCase("summonLevel", "moves[28].effects[0].level", "0", "moves[28].effects[0].level", "level must be")]
        [TestCase("summonMax", "moves[28].effects[0].max", "0", "moves[28].effects[0].max", "must be >= 1")]
        [TestCase("summonCap", "moves[28].effects[0].cap", "1", "moves[28].effects[0].cap", "must be >= max")]
        [TestCase("bumpShape", "moves[0].shape", "'bolt'", "moves[0].shape", "bump must be melee")]
        [TestCase("bumpPower", "moves[0].power", "5", "moves[0].power", "bump power must be 4")]
        [TestCase("bumpAccuracy", "moves[0].accuracy", "95", "moves[0].accuracy", "bump accuracy must be 90")]
        [TestCase("bumpCooldown", "moves[0].cooldown", "1", "moves[0].cooldown", "bump cooldown must be 0")]
        [TestCase("bumpBossOnly", "moves[0].bossOnly", "true", "moves[0].bossOnly", "bump is not boss-only")]
        [TestCase("bumpEffects", "moves[0].effects", "[{'type':'drain','pct':10}]", "moves[0].effects", "bump has no effects")]
        [TestCase("bumpElement", "moves[0].element", "'fire'", "moves[0].element", "bump must be plain")]
        [TestCase("bumpRequired", "moves[0].id", "'bonk'", "moves", "\"bump\" is required")]
        public void DS3_Moves(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("moves", path, raw, "moves", errorPath, messagePart);
        }

        [TestCase("count", "statuses[10]", "-", "statuses", "exactly 11 statuses")]
        [TestCase("idOrder", "statuses[1].id", "'frozen'", "statuses[1].id", "expected \"icebound\"")]
        [TestCase("nameEmpty", "statuses[0].name", "''", "statuses[0].name", "must not be empty")]
        [TestCase("timingTurns", "statuses[0].timing", "'actions'", "statuses[0].timing", "must be \"turns\"")]
        [TestCase("timingActions", "statuses[3].timing", "'turns'", "statuses[3].timing", "must be \"actions\"")]
        [TestCase("bossImmune", "statuses[10].bossImmune", "false", "statuses[10].bossImmune", "must be true")]
        [TestCase("bossImmuneOthers", "statuses[0].bossImmune", "true", "statuses[0].bossImmune", "must be false")]
        [TestCase("bossHalfDuration", "statuses[1].bossHalfDuration", "false", "statuses[1].bossHalfDuration", "must be true")]
        [TestCase("wildOnly", "statuses[0].wildOnly", "true", "statuses[0].wildOnly", "must be false")]
        [TestCase("paramsMissing", "statuses[0].params", "{'tickPct':5}", "statuses[0].params", "missing key \"bossTickPct\"")]
        [TestCase("paramsExtra", "statuses[1].params", "{'x':1}", "statuses[1].params.x", "not allowed")]
        [TestCase("iconColor", "statuses[0].iconColor", "'#12345'", "statuses[0].iconColor", "#RRGGBB")]
        [TestCase("immuneElementRing", "statuses[5].immuneElement", "'plain'", "statuses[5].immuneElement", "ring element")]
        [TestCase("immuneBothWays", "statuses[5].immuneElement", "'fire'", "statuses[5].immuneElement", "both directions")]
        public void DS4_Statuses(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("statuses", path, raw, "statuses", errorPath, messagePart);
        }

        [TestCase("count", "items[11]", "-", "items", "exactly 20 items")]
        [TestCase("unknownId", "items[11].id", "'dew_wish'", "items[11].id", "unknown item id")]
        [TestCase("missingItem", "items[11].id", "'dew_wish'", "items", "missing item \"dew_insight\"")]
        [TestCase("idUnique", "items[1].id", "'glow_fruit'", "items[1].id", "duplicate id")]
        [TestCase("nameEmpty", "items[0].name", "''", "items[0].name", "must not be empty")]
        [TestCase("descriptionEmpty", "items[0].description", "''", "items[0].description", "must not be empty")]
        [TestCase("category", "items[0].category", "'dew'", "items[0].category", "category fruit")]
        [TestCase("unidentified", "items[7].unidentified", "false", "items[7].unidentified", "must be true")]
        [TestCase("identified", "items[0].unidentified", "true", "items[0].unidentified", "must be false")]
        [TestCase("stackMax", "items[0].stackMax", "10", "items[0].stackMax", "must be 20")]
        [TestCase("paramsMissing", "items[3].params", "{}", "items[3].params", "missing key \"hpPct\"")]
        [TestCase("paramsExtra", "items[9].params", "{'healPct':10}", "items[9].params.healPct", "not allowed")]
        [TestCase("paramsPositive", "items[0].params.light", "0", "items[0].params.light", "must be >= 1")]
        public void DS5_Items(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("items", path, raw, "items", errorPath, messagePart);
        }

        [TestCase("count", "traps[3]", "-", "traps", "exactly 4 traps")]
        [TestCase("unknownId", "traps[3].id", "'trap_pit'", "traps[3].id", "unknown trap id")]
        [TestCase("missingTrap", "traps[3].id", "'trap_pit'", "traps", "missing trap \"trap_warp\"")]
        [TestCase("idUnique", "traps[3].id", "'trap_bog'", "traps[3].id", "duplicate id")]
        [TestCase("nameEmpty", "traps[0].name", "''", "traps[0].name", "must not be empty")]
        [TestCase("descriptionEmpty", "traps[0].description", "''", "traps[0].description", "must not be empty")]
        [TestCase("params", "traps[0].params", "{}", "traps[0].params", "missing key \"damagePct\"")]
        [TestCase("paramsExtra", "traps[2].params", "{'turns':1}", "traps[2].params.turns", "not allowed")]
        public void DS6_Traps(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("traps", path, raw, "traps", errorPath, messagePart);
        }

        [TestCase("dewCount", "dewColors[7]", "-", "dewColors", "exactly 8 dewColors")]
        [TestCase("dewOrder", "dewColors[0].id", "'pink'", "dewColors[0].id", "expected \"red\"")]
        [TestCase("dewColor", "dewColors[0].color", "'red'", "dewColors[0].color", "#RRGGBB")]
        [TestCase("dewName", "dewColors[0].name", "''", "dewColors[0].name", "must not be empty")]
        [TestCase("glyphCount", "charmGlyphs[8]", "{'id':'sun','name':'해'}", "charmGlyphs", "exactly 8 charmGlyphs")]
        [TestCase("glyphOrder", "charmGlyphs[1].id", "'sun'", "charmGlyphs[1].id", "expected \"moon\"")]
        [TestCase("glyphName", "charmGlyphs[0].name", "''", "charmGlyphs[0].name", "must not be empty")]
        public void DS7_Names(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("names", path, raw, "names", errorPath, messagePart);
        }

        [TestCase("count", "floors[9]", "-", "floors", "exactly 10 floors")]
        [TestCase("order", "floors[1].floor", "3", "floors[1].floor", "in order")]
        [TestCase("bossFloors", "floors[2].kind", "'boss'", "floors[2].kind", "floors 5 and 10 are boss floors")]
        [TestCase("regionUnknown", "floors[0].region", "'cave'", "floors[0].region", "unknown region")]
        [TestCase("regionListsFloor", "floors[0].region", "'kiln'", "floors[0].region", "does not list floor 1")]
        [TestCase("bossUnknown", "floors[4].boss", "'nope'", "floors[4].boss", "unknown species")]
        [TestCase("bossIsBoss", "floors[4].boss", "'clodpup'", "floors[4].boss", "is not a boss")]
        [TestCase("bossHasEntry", "floors[4].boss", "'bellcrab'", "floors[4].boss", "no entry")]
        [TestCase("spawnUnknown", "floors[0].spawnDeck[0].id", "'nope'", "floors[0].spawnDeck[0].id", "unknown species")]
        [TestCase("spawnNoBoss", "floors[0].spawnDeck[0].id", "'moundmother'", "floors[0].spawnDeck[0].id", "bosses cannot")]
        [TestCase("spawnDuplicate", "floors[0].spawnDeck[1].id", "'frostcap'", "floors[0].spawnDeck[1].id", "duplicate")]
        [TestCase("spawnColumnOrder", "floors[0].spawnDeck[0].id", "'foxfire'", "floors[0].spawnDeck[1].id", "column order")]
        [TestCase("spawnWeight", "floors[0].spawnDeck[0].weight", "0", "floors[0].spawnDeck[0].weight", "weight must be >= 1")]
        [TestCase("spawnSum", "floors[0].initialWilds", "6", "floors[0].spawnDeck", "must be > initialWilds + 4")]
        [TestCase("spawnEmpty", "floors[0].spawnDeck", "[]", "floors[0].spawnDeck", "sum must be > 0")]
        [TestCase("normalRooms", "floors[0].normalRooms", "0", "floors[0].normalRooms", "must be >= 1")]
        [TestCase("initialWilds", "floors[0].initialWilds", "-1", "floors[0].initialWilds", "must be >= 0")]
        [TestCase("levelMin", "floors[0].levelMin", "0", "floors[0].levelMin", "must be 1..20")]
        [TestCase("levelMax", "floors[1].levelMax", "1", "floors[1].levelMax", "levelMin..20")]
        [TestCase("traps", "floors[0].traps", "-1", "floors[0].traps", "must be >= 0")]
        [TestCase("randomItemsMin", "floors[0].randomItemsMin", "-1", "floors[0].randomItemsMin", "must be >= 0")]
        [TestCase("randomItemsMax", "floors[0].randomItemsMax", "2", "floors[0].randomItemsMax", ">= randomItemsMin")]
        [TestCase("specialRooms", "floors[0].specialRooms", "-1", "floors[0].specialRooms", "must be >= 0")]
        [TestCase("secretRoomPct", "floors[1].secretRoomPct", "101", "floors[1].secretRoomPct", "0..100")]
        [TestCase("sleepPct", "floors[0].sleepPct", "-1", "floors[0].sleepPct", "0..100")]
        [TestCase("spawnNotAColumnStarter", "floors[0].spawnDeck[0].id", "'sparknut'", "floors[0].spawnDeck[0].id", "not a CONTENT §7.1 spawn column")]
        [TestCase("spawnNotAColumnSecond", "floors[0].spawnDeck[0].id", "'hearthtail'", "floors[0].spawnDeck[0].id", "not a CONTENT §7.1 spawn column")]
        public void DS8_Floors(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("floors", path, raw, "floors", errorPath, messagePart);
        }

        [TestCase("count", "regions[2]", "{'id':'deep','name':'깊은 곳','floors':[],'palette':'deep','music':'bgm_deep','roomDeck':[{'id':'room_empty','weight':1}],'trapDeck':[{'id':'trap_spike','weight':1}]}", "regions", "exactly 2 regions")]
        [TestCase("idUnique", "regions[1].id", "'moss'", "regions[1].id", "duplicate id")]
        [TestCase("nameEmpty", "regions[0].name", "''", "regions[0].name", "must not be empty")]
        [TestCase("floorOnce", "regions[1].floors[0]", "5", "regions[1].floors[0]", "already in region")]
        [TestCase("floorCovered", "regions[1].floors[4]", "-", "regions", "floor 10 is in no region")]
        [TestCase("floorRange", "regions[0].floors[0]", "11", "regions[0].floors[0]", "1..10")]
        [TestCase("roomDeckUnknown", "regions[0].roomDeck[0].id", "'room_x'", "regions[0].roomDeck[0].id", "unknown room type")]
        [TestCase("roomDeckNormal", "regions[0].roomDeck[0].id", "'room_shrine'", "regions[0].roomDeck[0].id", "kind normal")]
        [TestCase("roomDeckWeight", "regions[0].roomDeck[0].weight", "0", "regions[0].roomDeck[0].weight", "weight must be >= 1")]
        [TestCase("trapDeckUnknown", "regions[0].trapDeck[0].id", "'trap_x'", "regions[0].trapDeck[0].id", "unknown trap")]
        [TestCase("trapDeckWeight", "regions[0].trapDeck[0].weight", "0", "regions[0].trapDeck[0].weight", "weight must be >= 1")]
        [TestCase("trapDeckSum", "regions[0].trapDeck", "[]", "regions[0].trapDeck", "sum must be > 0")]
        [TestCase("palette", "regions[0].palette", "'Moss'", "regions[0].palette", "invalid palette")]
        [TestCase("music", "regions[0].music", "''", "regions[0].music", "invalid music")]
        [TestCase("bossMusic", "bossMusic", "'BGM'", "bossMusic", "invalid music")]
        public void DS9_Regions(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("regions", path, raw, "regions", errorPath, messagePart);
        }

        [TestCase("count", "roomTypes[4]", "-", "roomTypes", "exactly 9 room types")]
        [TestCase("unknownId", "roomTypes[4].id", "'room_lava'", "roomTypes[4].id", "unknown room type id")]
        [TestCase("missingRoom", "roomTypes[4].id", "'room_lava'", "roomTypes", "missing room type \"room_ash\"")]
        [TestCase("idUnique", "roomTypes[4].id", "'room_empty'", "roomTypes[4].id", "duplicate id")]
        [TestCase("nameEmpty", "roomTypes[0].name", "''", "roomTypes[0].name", "must not be empty")]
        [TestCase("kindEnum", "roomTypes[0].kind", "'huge'", "roomTypes[0].kind", "kind must be normal")]
        [TestCase("kindPerId", "roomTypes[5].kind", "'normal'", "roomTypes[5].kind", "must be kind special")]
        [TestCase("paramsKeys", "roomTypes[1].params", "{'minInner':6}", "roomTypes[1].params", "missing key \"pillarsMin\"")]
        [TestCase("paramsExtra", "roomTypes[0].params", "{'size':2}", "roomTypes[0].params.size", "not allowed")]
        [TestCase("paramsNonNegative", "roomTypes[6].params.levelBonus", "-1", "roomTypes[6].params.levelBonus", "must be >= 0")]
        [TestCase("pillarsMinMax", "roomTypes[1].params.pillarsMin", "5", "roomTypes[1].params.pillarsMax", "must be >= pillarsMin")]
        [TestCase("pctMinMax", "roomTypes[2].params.minPct", "70", "roomTypes[2].params.maxPct", "must be >= minPct")]
        [TestCase("specialDeckUnknown", "specialDeck[0].id", "'room_x'", "specialDeck[0].id", "unknown room type")]
        [TestCase("specialDeckKind", "specialDeck[0].id", "'room_empty'", "specialDeck[0].id", "kind special")]
        [TestCase("specialDeckWeight", "specialDeck[0].weight", "0", "specialDeck[0].weight", "weight must be >= 1")]
        [TestCase("mapWidth", "layout.mapWidth", "0", "layout.mapWidth", "must be >= 1")]
        [TestCase("mapHeight", "layout.mapHeight", "0", "layout.mapHeight", "must be >= 1")]
        [TestCase("roomMin", "layout.roomMin", "0", "layout.roomMin", "must be >= 1")]
        [TestCase("roomMax", "layout.roomMax", "3", "layout.roomMax", ">= roomMin")]
        [TestCase("endRoomMin", "layout.endRoomMin", "0", "layout.endRoomMin", "must be >= 1")]
        [TestCase("endRoomMax", "layout.endRoomMax", "3", "layout.endRoomMax", ">= endRoomMin")]
        [TestCase("minStairsWalk", "layout.minStairsWalk", "0", "layout.minStairsWalk", "must be >= 1")]
        [TestCase("minWildWalk", "layout.minWildWalk", "0", "layout.minWildWalk", "must be >= 1")]
        [TestCase("trapClearance", "layout.trapClearance", "-1", "layout.trapClearance", "must be >= 0")]
        [TestCase("maxAttempts", "layout.maxAttempts", "0", "layout.maxAttempts", "must be >= 1")]
        public void DS10_Rooms(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("rooms", path, raw, "rooms", errorPath, messagePart);
        }

        [TestCase("categoryUnknown", "categoryDeck[0].id", "'gem'", "categoryDeck[0].id", "unknown deck category")]
        [TestCase("categorySpecial", "categoryDeck[4].id", "'special'", "categoryDeck[4].id", "unknown deck category")]
        [TestCase("categoryDuplicate", "categoryDeck[1].id", "'dew'", "categoryDeck[1].id", "duplicate category")]
        [TestCase("categoryWeight", "categoryDeck[0].weight", "0", "categoryDeck[0].weight", "weight must be >= 1")]
        [TestCase("kindDeckMissing", "kindDecks[4]", "-", "categoryDeck[4].id", "exactly one kind deck (found 0)")]
        [TestCase("kindDeckTwice", "kindDecks[3].category", "'knot'", "categoryDeck[4].id", "exactly one kind deck (found 2)")]
        [TestCase("kindDeckCategory", "kindDecks[3].category", "'special'", "kindDecks[3].category", "not in categoryDeck")]
        [TestCase("kindItemUnknown", "kindDecks[0].kinds[0].id", "'dew_x'", "kindDecks[0].kinds[0].id", "unknown item")]
        [TestCase("kindItemCategory", "kindDecks[0].kinds[0].id", "'charm_map'", "kindDecks[0].kinds[0].id", "not in category dew")]
        [TestCase("kindNonDeckItem", "kindDecks[0].kinds[0].id", "'dew_sturdy'", "kindDecks[0].kinds[0].id", "must not be in a deck")]
        [TestCase("kindNonDeckLamp", "kindDecks[2].kinds[0].id", "'revival_lamp'", "kindDecks[2].kinds[0].id", "not in category fruit")]
        [TestCase("kindWeight", "kindDecks[0].kinds[0].weight", "0", "kindDecks[0].kinds[0].weight", "weight must be >= 1")]
        [TestCase("guaranteeFloorNormal", "guarantees[0].floors[0]", "5", "guarantees[0].floors[0]", "normal floors")]
        [TestCase("guaranteeFloorsEmpty", "guarantees[0].floors", "[]", "guarantees[0].floors", "must not be empty")]
        [TestCase("guaranteeItem", "guarantees[0].items[0].item", "'nope'", "guarantees[0].items[0].item", "unknown item")]
        [TestCase("guaranteeCount", "guarantees[0].items[0].count", "0", "guarantees[0].items[0].count", "1..stackMax")]
        [TestCase("floorFruitUnknown", "floorFruit", "'nope'", "floorFruit", "unknown item")]
        [TestCase("floorFruitIsFruit", "floorFruit", "'bond_ribbon'", "floorFruit", "must be a fruit")]
        [TestCase("lampUnknown", "lamp.item", "'nope'", "lamp.item", "unknown item")]
        [TestCase("lampSpecial", "lamp.item", "'glow_fruit'", "lamp.item", "category special")]
        [TestCase("lampFloorsEmpty", "lamp.floors", "[]", "lamp.floors", "must not be empty")]
        [TestCase("lampFloorNormal", "lamp.floors[0]", "10", "lamp.floors[0]", "normal floors")]
        [TestCase("startBagItem", "startBag[0].item", "'nope'", "startBag[0].item", "unknown item")]
        [TestCase("startBagCount", "startBag[0].count", "21", "startBag[0].count", "1..stackMax")]
        [TestCase("dropChance", "dropChancePct", "101", "dropChancePct", "0..100")]
        public void DS11_ItemDecks(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("item_decks", path, raw, "item_decks", errorPath, messagePart);
        }

        [TestCase("count", "bosses[1]", "-", "bosses", "exactly 2 bosses")]
        [TestCase("speciesUnknown", "bosses[0].species", "'nope'", "bosses[0].species", "unknown species")]
        [TestCase("speciesIsBoss", "bosses[0].species", "'clodpup'", "bosses[0].species", "is not a boss")]
        [TestCase("speciesUnique", "bosses[1].species", "'moundmother'", "bosses[1].species", "duplicate boss")]
        [TestCase("floorMatches", "bosses[0].floor", "4", "bosses[0].floor", "not the boss floor")]
        [TestCase("mapRows", "bosses[0].map[20]", "-", "bosses[0].map", "21 rows")]
        [TestCase("mapColumns", "bosses[0].map[3]", "'###..............###'", "bosses[0].map[3]", "21 columns")]
        [TestCase("mapSymbols", "bosses[0].map[3]", "'###.......?.......###'", "bosses[0].map[3]", "unknown map symbol")]
        [TestCase("mapBorder", "bosses[0].map[3]", "'.##...............###'", "bosses[0].map[3]", "border must be wall")]
        [TestCase("mapOneBoss", "bosses[0].map[7]", "'###...............###'", "bosses[0].map", "exactly one 'B'")]
        [TestCase("mapOneArrival", "bosses[0].map[19]", "'#####################'", "bosses[0].map", "exactly one '<'")]
        [TestCase("mapStairsAtMostOne", "bosses[0].map[5]", "'###.......x.......###'", "bosses[0].map", "at most one 'x'")]
        [TestCase("phase2HpPct", "bosses[0].phase2HpPct", "100", "bosses[0].phase2HpPct", "1..99")]
        [TestCase("selfStatus", "bosses[0].phase2.selfStatus", "'nope'", "bosses[0].phase2.selfStatus", "unknown status")]
        [TestCase("selfStatusTurns", "bosses[0].phase2.selfStatusTurns", "0", "bosses[0].phase2.selfStatusTurns", ">= 1 when selfStatus is set")]
        [TestCase("selfStatusTurnsNull", "bosses[1].phase2.selfStatusTurns", "3", "bosses[1].phase2.selfStatusTurns", "must be 0")]
        [TestCase("forcedMove", "bosses[0].phase2.forcedMove", "'nope'", "bosses[0].phase2.forcedMove", "unknown move")]
        [TestCase("rewardItem", "bosses[0].reward[0].item", "'nope'", "bosses[0].reward[0].item", "unknown item")]
        [TestCase("rewardCount", "bosses[0].reward[0].count", "0", "bosses[0].reward[0].count", "1..stackMax")]
        [TestCase("killExp", "bosses[0].killExp", "-1", "bosses[0].killExp", "must be >= 0")]
        [TestCase("allyCellWalkable", "bosses[0].expectedAllyCells[0]", "[0,0]", "bosses[0].expectedAllyCells[0]", "walkable")]
        [TestCase("allyCellInside", "bosses[1].expectedAllyCells[1]", "[30,5]", "bosses[1].expectedAllyCells[1]", "walkable")]
        public void DS12_Bosses(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("bosses", path, raw, "bosses", errorPath, messagePart);
        }

        [TestCase("maxLevel", "maxLevel", "1", "maxLevel", "must be >= 2")]
        [TestCase("evolveLevel", "evolveLevel", "21", "evolveLevel", "2..maxLevel")]
        [TestCase("needMul", "need.mul", "0", "need.mul", "must be >= 1")]
        [TestCase("needAdd", "need.add", "-1", "need.add", "must be >= 0")]
        [TestCase("killExpBase", "killExpBase", "-1", "killExpBase", "must be >= 0")]
        [TestCase("decayEmpty", "decay", "[]", "decay", "must not be empty")]
        [TestCase("decayLastNull", "decay[2].maxDiff", "9", "decay[2].maxDiff", "last row")]
        [TestCase("decayOnlyLastNull", "decay[0].maxDiff", "null", "decay[0].maxDiff", "only the last row")]
        [TestCase("decayAscending", "decay[1].maxDiff", "2", "decay[1].maxDiff", "ascending")]
        [TestCase("decayPct", "decay[0].pct", "101", "decay[0].pct", "0..100")]
        public void DS13_Progression(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("progression", path, raw, "progression", errorPath, messagePart);
        }

        [TestCase("missingKey", "values.wildHpPct", "-", "values", "missing key \"wildHpPct\"")]
        [TestCase("extraKey", "values.reviveHpPct", "50", "values.reviveHpPct", "not allowed")]
        [TestCase("recruitMinAboveMax", "values.recruitMin", "96", "values.recruitMin", "recruitMin must be <= recruitMax")]
        [TestCase("recruitMaxBelowMin", "values.recruitMax", "4", "values.recruitMin", "recruitMin must be <= recruitMax")]
        public void DS14_Balance(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("balance", path, raw, "balance", errorPath, messagePart);
        }

        /// <summary>Review 041 W-7 (SPIRITDEPTHS-047): recruitMin = recruitMax is a legal (fixed) chance; a missing key reports only
        /// the missing key.</summary>
        [Test]
        public void DS14_RecruitMinEqualToMaxIsValidAndAMissingKeyIsOnlyMissing()
        {
            new FixtureSource().Set("balance", "values.recruitMin", "95").Load(out IReadOnlyList<ContentError> equal);
            CollectionAssert.IsEmpty(equal, ContentAssert.Describe(equal));

            new FixtureSource().Remove("balance", "values.recruitMax").Load(out IReadOnlyList<ContentError> missing);
            ContentAssert.Has(missing, "balance", "values", "missing key \"recruitMax\"");
            foreach (ContentError e in missing) Assert.IsFalse(e.Message.Contains("recruitMin must be"), e.ToString());
        }

        [TestCase("count", "guides[11]", "-", "guides", "exactly 12 guides")]
        [TestCase("idOrder", "guides[0].id", "'G02'", "guides[0].id", "expected \"G01\"")]
        [TestCase("idFormat", "guides[1].id", "'g02'", "guides[1].id", "expected \"G02\"")]
        [TestCase("textEmpty", "guides[0].text", "''", "guides[0].text", "must not be empty")]
        public void DS15_Guides(string rule, string path, string raw, string errorPath, string messagePart)
        {
            ContentAssert.Reports("guides", path, raw, "guides", errorPath, messagePart);
        }

        [Test]
        public void DS2_StartersMustBeTheThreeFixedSpecies()
        {
            // C-01: another first-stage species marked as starter instead of sparknut (count stays 3).
            var src = new FixtureSource().Set("species", "species[0].starter", "false").Set("species", "species[6].starter", "true");
            src.Load(out IReadOnlyList<ContentError> errors);
            ContentAssert.Has(errors, "species", "species", "starters in file order must be sparknut, puddlit, frostbun (found puddlit, frostbun, clodpup)");
        }

        [Test]
        public void DS2_StarterFileOrderIsTheStarterOrder()
        {
            // C-01: puddlit and sparknut swapped in the file → @unchosen order would change.
            JsonValue species = JsonReader.Parse(ContentFixture.Json("species"))["species"];
            string sparknut = JsonWriter.Write(species.Items[0]);
            string puddlit = JsonWriter.Write(species.Items[2]);
            var src = new FixtureSource().Set("species", "species[0]", puddlit).Set("species", "species[2]", sparknut);
            src.Load(out IReadOnlyList<ContentError> errors);
            ContentAssert.Has(errors, "species", "species", "(found puddlit, sparknut, frostbun)");
        }
    }
}
