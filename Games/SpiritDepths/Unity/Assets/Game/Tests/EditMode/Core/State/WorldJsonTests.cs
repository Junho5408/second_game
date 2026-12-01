using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.State
{
    public class WorldJsonTests
    {
        private static Deck MakeDeck(params string[] ids)
        {
            var cards = new List<DeckCard>();
            for (int i = 0; i < ids.Length; i++) cards.Add(new DeckCard(ids[i], i + 1));
            return new Deck(cards);
        }

        /// <summary>A world where every DS-20 field holds a non-default value (built with the internal API, AD-21).</summary>
        private static World Rich()
        {
            World w = StateFixtures.Blank(seed: 7);
            w.Run.MaxFloorReached = 2;
            w.SetNow(GameTime.FromTurns(3));
            w.SetTimeEventsDoneAt(GameTime.FromTurns(3));
            w.SetLight(400);
            w.LastHeroTargetId = 3;

            FloorState f = StateFixtures.Room(5, 4);
            f.Grid.SetTile(new Pos(3, 1), Tile.Door);
            f.Grid.SetTile(new Pos(5, 4), Tile.TallGrass);
            f.Grid.SetTile(new Pos(1, 4), Tile.Water);
            f.Arrival = new Pos(1, 1);
            f.StairsDown = new Pos(5, 1);
            f.SpawnDeck = MakeDeck("clodpup", "frostcap");
            f.InitialWildCount = 3;
            f.ArrivalTime = GameTime.FromDouble(1.5);
            f.RespawnEnabled = true;
            f.RespawnsDone = 1;
            f.AddTrap(new Pos(4, 4), "trap_spike", true);
            f.PutItem(new Pos(2, 3), "glow_fruit", 2);
            f.SetRemembered(new Pos(2, 3), true);
            f.SetRememberedTopItem(new Pos(2, 3), "glow_fruit");
            f.Diagnostics.Attempts = 2;
            f.Diagnostics.AddRoom(new RoomInfo(1, 1, 5, 4, "room_empty", RoomRole.Entrance));
            f.Diagnostics.SetDeckDraws("roomDeck", 1);
            f.Diagnostics.SecretExtraKnots = 1;
            f.Diagnostics.AddPlacement(new ItemPlacement(new Pos(2, 3), "glow_fruit", PlacementSource.Fruit));
            w.SetFloor(f);

            Creature hero = StateFixtures.Put(w, "sparknut", 3, Side.Hero, 1, 1);
            hero.Exp = 12;
            StateFixtures.Put(w, "clodpup", 2, Side.Ally, 2, 1);
            Creature wild = StateFixtures.Put(w, "frostcap", 2, Side.Wild, 4, 3);
            wild.SetCooldown("snow_lull", GameTime.FromTurns(6));
            wild.AddStatus(new StatusInstance("slowed", GameTime.FromTurns(2), 4, 0));
            wild.AiGoal = new Pos(2, 2);

            w.Party.Mode = PartyMode.Fight;
            w.Party.FocusId = wild.Id;
            w.Party.FocusUnseenTurns = 1;

            w.Bag.Add("dew_heal", 3, 20);
            w.Bag.SetSlot(2, "glow_fruit", 1);
            w.Identify.Assign("dew_heal", "red");
            w.Identify.Identify("charm_map");

            w.Gen.SetRoomDeck("moss", MakeDeck("room_empty", "room_grass"));
            w.Gen.SetRoomDeck("kiln", MakeDeck("room_empty"));
            w.Gen.SpecialRoomDeck = MakeDeck("room_nest");
            w.Gen.SetTrapDeck("moss", MakeDeck("trap_spike"));
            w.Gen.GenDecks.Category = MakeDeck("dew", "charm");
            w.Gen.GenDecks.SetKind(ItemCategory.Dew, MakeDeck("dew_heal"));
            w.Gen.SetGuarantee(0, "dew_sturdy", 2);
            w.Gen.LampFloor = 3;
            w.DropDecks.Category = MakeDeck("dew");
            w.DropDecks.SetKind(ItemCategory.Charm, MakeDeck("charm_map"));

            w.Pending.EnqueueLearn(new LearnRequest(hero.Id, "cinder_nip"));
            w.Pending.Item = new ItemChoice("charm_temper", new[] { ChoiceRef.Creature(1), ChoiceRef.ItemKind("dew_heal") }, GameTime.FromTurns(3));
            w.Log.Add(new LogLine(GameTime.FromTurns(1), "첫 줄", LogCategory.System));
            return w;
        }

        private static List<string> Keys(JsonValue obj)
        {
            var keys = new List<string>();
            foreach (KeyValuePair<string, JsonValue> m in obj.Members) keys.Add(m.Key);
            return keys;
        }

        private static JsonValue Parsed(World w) => JsonReader.Parse(WorldJson.Encode(w));

        [Test]
        public void DS20_KeyOrderOfEveryObject()
        {
            JsonValue j = Parsed(Rich());
            CollectionAssert.AreEqual(new[] { "run", "now", "timeEventsDoneAt", "nextCreatureId", "progress", "light", "lastHeroTarget", "party", "bag",
                "identify", "gen", "dropDecks", "pending", "floor", "creatures", "log" }, Keys(j));
            CollectionAssert.AreEqual(new[] { "seed", "starter", "result", "cause", "maxFloor", "finalAllies" }, Keys(j["run"]));
            CollectionAssert.AreEqual(new[] { "state", "inc" }, Keys(j["progress"]));
            CollectionAssert.AreEqual(new[] { "hero", "allies", "mode", "focus", "focusUnseen" }, Keys(j["party"]));
            CollectionAssert.AreEqual(new[] { "item", "count" }, Keys(j["bag"].Items[0]));
            CollectionAssert.AreEqual(new[] { "assigned", "identified" }, Keys(j["identify"]));
            CollectionAssert.AreEqual(new[] { "roomDecks", "specialDeck", "trapDecks", "genDecks", "guarantees", "lampFloor", "lampPlaced" }, Keys(j["gen"]));
            CollectionAssert.AreEqual(new[] { "region", "deck" }, Keys(j["gen"]["roomDecks"].Items[0]));
            CollectionAssert.AreEqual(new[] { "cards", "draws", "refills" }, Keys(j["gen"]["specialDeck"]));
            CollectionAssert.AreEqual(new[] { "category", "kinds" }, Keys(j["gen"]["genDecks"]));
            CollectionAssert.AreEqual(new[] { "category", "deck" }, Keys(j["gen"]["genDecks"]["kinds"].Items[0]));
            CollectionAssert.AreEqual(new[] { "bundle", "item", "remaining" }, Keys(j["gen"]["guarantees"].Items[0]));
            CollectionAssert.AreEqual(new[] { "category", "kinds" }, Keys(j["dropDecks"]));
            CollectionAssert.AreEqual(new[] { "learnQueue", "learnWaiting", "item" }, Keys(j["pending"]));
            CollectionAssert.AreEqual(new[] { "member", "move" }, Keys(j["pending"]["learnQueue"].Items[0]));
            CollectionAssert.AreEqual(new[] { "item", "candidates", "readAt" }, Keys(j["pending"]["item"]));
            CollectionAssert.AreEqual(new[] { "number", "region", "kind", "testRoom", "width", "height", "tiles", "remembered", "rememberedItems",
                "traps", "piles", "arrival", "stairsDown", "bossStairs", "spawnDeck", "initialWilds", "arrivalTime", "respawn", "respawnsDone",
                "diagnostics" }, Keys(j["floor"]));
            CollectionAssert.AreEqual(new[] { "x", "y", "trap", "hidden" }, Keys(j["floor"]["traps"].Items[0]));
            CollectionAssert.AreEqual(new[] { "x", "y", "stacks" }, Keys(j["floor"]["piles"].Items[0]));
            CollectionAssert.AreEqual(new[] { "item", "count" }, Keys(j["floor"]["piles"].Items[0]["stacks"].Items[0]));
            CollectionAssert.AreEqual(new[] { "attempts", "rooms", "deckDraws", "secretExtraKnots", "placements" }, Keys(j["floor"]["diagnostics"]));
            CollectionAssert.AreEqual(new[] { "x", "y", "w", "h", "type", "role" }, Keys(j["floor"]["diagnostics"]["rooms"].Items[0]));
            CollectionAssert.AreEqual(new[] { "x", "y", "item", "source" }, Keys(j["floor"]["diagnostics"]["placements"].Items[0]));
            CollectionAssert.AreEqual(new[] { "id", "species", "side", "boss", "summon", "element", "level", "exp", "hp", "x", "y", "next", "perm",
                "knot", "moves", "cooldowns", "statuses", "dazeImmuneFrom", "override", "bossPhase", "forcedMove", "ai", "aiGoal", "lastSeen",
                "investigateWaits", "fleeUntil", "traitFleeUsed" }, Keys(j["creatures"].Items[0]));
            CollectionAssert.AreEqual(new[] { "id", "at", "dur", "actions" }, Keys(j["creatures"].Items[2]["statuses"].Items[0]));
            CollectionAssert.AreEqual(new[] { "t", "c", "text" }, Keys(j["log"].Items[0]));
        }

        [Test]
        public void DS20_ValuesUseQuartersLowerCaseNamesAndFixedShapes()
        {
            JsonValue j = Parsed(Rich());
            Assert.AreEqual(12, j["now"].AsInt, "3.0 turns = 12 quarters");
            Assert.AreEqual("none", j["run"]["result"].AsString);
            Assert.AreEqual(JsonKind.Null, j["run"]["cause"].Kind);
            Assert.AreEqual("fight", j["party"]["mode"].AsString);
            Assert.AreEqual(Bag.Slots, j["bag"].Items.Count);
            Assert.AreEqual(JsonKind.Null, j["bag"].Items[1].Kind, "empty slot = null");
            Assert.AreEqual(6, j["floor"]["arrivalTime"].AsInt, "1.5 turns = 6 quarters");
            Assert.AreEqual("normal", j["floor"]["kind"].AsString);
            Assert.AreEqual("#######", j["floor"]["tiles"].Items[0].AsString);
            Assert.AreEqual("#..+..#", j["floor"]["tiles"].Items[1].AsString);
            Assert.AreEqual("#~...\"#", j["floor"]["tiles"].Items[4].AsString);
            Assert.AreEqual("0010000", j["floor"]["remembered"].Items[3].AsString);
            Assert.AreEqual("entrance", j["floor"]["diagnostics"]["rooms"].Items[0]["role"].AsString);
            Assert.AreEqual("fruit", j["floor"]["diagnostics"]["placements"].Items[0]["source"].AsString);
            JsonValue hero = j["creatures"].Items[0];
            Assert.AreEqual("hero", hero["side"].AsString);
            Assert.AreEqual(3, hero["moves"].Items.Count);
            Assert.AreEqual(JsonKind.Null, hero["override"].Kind);
            JsonValue wild = j["creatures"].Items[2];
            Assert.AreEqual("wandering", wild["ai"].AsString);
            Assert.AreEqual(24, wild["cooldowns"].Items[0].Items[1].AsInt);
            Assert.AreEqual(8, wild["statuses"].Items[0]["at"].AsInt);
            Assert.AreEqual(2, wild["aiGoal"].Items[0].AsInt);
            string state = j["progress"]["state"].AsString;
            Assert.AreEqual(16, state.Length);
            Assert.AreEqual(state.ToLowerInvariant(), state);
            Assert.AreEqual("system", j["log"].Items[0]["c"].AsString);
            Assert.AreEqual("dew", j["gen"]["genDecks"]["kinds"].Items[0]["category"].AsString);
            JsonValue candidates = j["pending"]["item"]["candidates"];
            Assert.AreEqual(1, candidates.Items[0]["creature"].AsInt);
            Assert.AreEqual("dew_heal", candidates.Items[1]["item"].AsString);
        }

        [Test]
        public void DS20_AllTileLetters()
        {
            World w = StateFixtures.Blank();
            var g = new TileGrid(12, 1, Tile.Floor);
            Tile[] all = { Tile.Wall, Tile.Floor, Tile.Door, Tile.TallGrass, Tile.ShortGrass, Tile.Water, Tile.StairsUp, Tile.StairsDown,
                Tile.SecretDoor, Tile.Spring, Tile.SpringDry, Tile.Ash };
            for (int i = 0; i < all.Length; i++) g.SetTile(new Pos(i, 0), all[i]);
            w.SetFloor(new FloorState(1, "moss", FloorKind.Boss, g));
            JsonValue floor = Parsed(w)["floor"];
            Assert.AreEqual("#.+\",~<>S*o:", floor["tiles"].Items[0].AsString);
            Assert.AreEqual("boss", floor["kind"].AsString);
        }

        [Test]
        public void DS20_BlankWorldEncodesNullFloorAndEmptyCollections()
        {
            JsonValue j = Parsed(StateFixtures.Blank());
            Assert.AreEqual(JsonKind.Null, j["floor"].Kind);
            Assert.AreEqual(0, j["creatures"].Items.Count);
            Assert.AreEqual(JsonKind.Null, j["party"]["hero"].Kind);
            Assert.AreEqual(JsonKind.Null, j["gen"]["specialDeck"].Kind);
            Assert.AreEqual(JsonKind.Null, j["dropDecks"]["category"].Kind);
            Assert.AreEqual(JsonKind.Null, j["pending"]["item"].Kind);
            Assert.AreEqual(1, j["nextCreatureId"].AsInt);
            Assert.AreEqual(500, j["light"].AsInt);
        }

        [Test]
        public void DS20_SameStateSameString()
        {
            Assert.AreEqual(WorldJson.Encode(Rich()), WorldJson.Encode(Rich()));
            // Fingerprint does not change by reading (vision queries, encoding twice).
            World w = Rich();
            string before = WorldJson.Encode(w);
            w.IsPartyVisible(new Pos(3, 3));
            Assert.AreEqual(before, WorldJson.Encode(w));
        }

        [Test]
        public void W07_DictionaryCollectionsUseDefinitionOrNameOrder()
        {
            World w = StateFixtures.Blank();
            // Inserted in reverse; written in regions.json order (moss, kiln).
            w.Gen.SetRoomDeck("kiln", MakeDeck("room_empty"));
            w.Gen.SetRoomDeck("moss", MakeDeck("room_empty"));
            w.Gen.SetTrapDeck("kiln", MakeDeck("trap_spike"));
            w.Gen.SetTrapDeck("moss", MakeDeck("trap_bog"));
            // Guarantees: bundle 1 before bundle 0 inserted; items out of bundle order.
            w.Gen.SetGuarantee(1, "dew_sturdy", 1);
            w.Gen.SetGuarantee(0, "bond_ribbon", 2);
            w.Gen.SetGuarantee(0, "dew_sturdy", 2);
            w.Gen.SetGuarantee(0, "charm_temper", 3);
            // Kinds: categoryDeck order is dew, charm, fruit, ribbon, knot.
            w.DropDecks.SetKind(ItemCategory.Knot, MakeDeck("sturdy_knot"));
            w.DropDecks.SetKind(ItemCategory.Fruit, MakeDeck("glow_fruit"));
            w.DropDecks.SetKind(ItemCategory.Dew, MakeDeck("dew_heal"));
            // Identify: item definition order (dew_heal before charm_map, both after the fruits).
            w.Identify.Assign("charm_map", "glyph_a");
            w.Identify.Assign("dew_heal", "red");

            JsonValue j = Parsed(w);
            Assert.AreEqual("moss", j["gen"]["roomDecks"].Items[0]["region"].AsString);
            Assert.AreEqual("kiln", j["gen"]["roomDecks"].Items[1]["region"].AsString);
            Assert.AreEqual("moss", j["gen"]["trapDecks"].Items[0]["region"].AsString);
            JsonValue g = j["gen"]["guarantees"];
            Assert.AreEqual("0:dew_sturdy 0:charm_temper 0:bond_ribbon 1:dew_sturdy",
                g.Items[0]["bundle"].AsInt + ":" + g.Items[0]["item"].AsString + " " +
                g.Items[1]["bundle"].AsInt + ":" + g.Items[1]["item"].AsString + " " +
                g.Items[2]["bundle"].AsInt + ":" + g.Items[2]["item"].AsString + " " +
                g.Items[3]["bundle"].AsInt + ":" + g.Items[3]["item"].AsString);
            JsonValue kinds = j["dropDecks"]["kinds"];
            Assert.AreEqual("dew", kinds.Items[0]["category"].AsString);
            Assert.AreEqual("fruit", kinds.Items[1]["category"].AsString);
            Assert.AreEqual("knot", kinds.Items[2]["category"].AsString);
            JsonValue assigned = j["identify"]["assigned"];
            Assert.AreEqual("dew_heal", assigned.Items[0].Items[0].AsString);
            Assert.AreEqual("red", assigned.Items[0].Items[1].AsString);
            Assert.AreEqual("charm_map", assigned.Items[1].Items[0].AsString);
        }

        [Test]
        public void W07_DeckDrawsCooldownsCreaturesAndCellsAreSorted()
        {
            World w = StateFixtures.WithRoom(5, 5);
            w.SetNow(GameTime.FromTurns(5));
            w.Floor.Diagnostics.SetDeckDraws("trapDeck", 2);
            w.Floor.Diagnostics.SetDeckDraws("genKind:dew", 1);
            w.Floor.Diagnostics.SetDeckDraws("roomDeck", 3);
            w.Floor.SetRememberedTopItem(new Pos(3, 2), "b_item");
            w.Floor.SetRememberedTopItem(new Pos(1, 3), "c_item");
            w.Floor.SetRememberedTopItem(new Pos(4, 1), "a_item");
            Creature c = StateFixtures.Put(w, "clodpup", 1, Side.Wild, 2, 2);
            StateFixtures.Put(w, "frostcap", 1, Side.Wild, 3, 3);
            c.SetCooldown("sludge_snare", GameTime.FromTurns(9));
            c.SetCooldown("mud_toss", GameTime.FromTurns(7));
            c.SetCooldown("clay_shell", GameTime.FromTurns(5)); // ready now → not written (readyAt > now only)

            JsonValue j = Parsed(w);
            JsonValue draws = j["floor"]["diagnostics"]["deckDraws"];
            Assert.AreEqual("genKind:dew", draws.Items[0].Items[0].AsString);
            Assert.AreEqual("roomDeck", draws.Items[1].Items[0].AsString);
            Assert.AreEqual("trapDeck", draws.Items[2].Items[0].AsString);
            Assert.AreEqual(3, draws.Items[1].Items[1].AsInt);
            JsonValue items = j["floor"]["rememberedItems"];
            Assert.AreEqual("a_item", items.Items[0].Items[2].AsString, "(4,1) first: (y, x) order");
            Assert.AreEqual("b_item", items.Items[1].Items[2].AsString);
            Assert.AreEqual("c_item", items.Items[2].Items[2].AsString);
            Assert.AreEqual(4, items.Items[0].Items[0].AsInt);
            Assert.AreEqual(1, items.Items[0].Items[1].AsInt);
            JsonValue cds = j["creatures"].Items[0]["cooldowns"];
            Assert.AreEqual(2, cds.Items.Count);
            Assert.AreEqual("mud_toss", cds.Items[0].Items[0].AsString);
            Assert.AreEqual("sludge_snare", cds.Items[1].Items[0].AsString);
            Assert.AreEqual(1, j["creatures"].Items[0]["id"].AsInt);
            Assert.AreEqual(2, j["creatures"].Items[1]["id"].AsInt);
        }

        // ---- every field changes the encoding ----

        private static readonly IReadOnlyDictionary<string, Action<World>> Mutations = new Dictionary<string, Action<World>>
        {
            { "run.seed", w => w.Run.Seed = 8 },
            { "run.starter", w => w.Run.StarterId = "puddlit" },
            { "run.result", w => w.Run.Result = RunResult.Defeat },
            { "run.cause", w => w.Run.DeathCause = "그을음" },
            { "run.maxFloor", w => w.Run.MaxFloorReached = 3 },
            { "run.finalAllies", w => w.Run.SetFinalAllies(new[] { "clodpup" }) },
            { "now", w => w.SetNow(GameTime.FromDouble(3.25)) },
            { "timeEventsDoneAt", w => w.SetTimeEventsDoneAt(GameTime.FromTurns(2)) },
            { "nextCreatureId", w => w.SetNextCreatureId(10) },
            { "progress", w => w.Progress.Below(10) },
            { "light", w => w.SetLight(399) },
            { "lastHeroTarget", w => w.LastHeroTargetId = null },
            { "party.hero", w => w.Party.HeroId = 0 },
            { "party.allies", w => w.Party.RemoveAlly(2) },
            { "party.mode", w => w.Party.Mode = PartyMode.Hold },
            { "party.focus", w => w.Party.FocusId = null },
            { "party.focusUnseen", w => w.Party.FocusUnseenTurns = 2 },
            { "bag", w => w.Bag.Add("small_glow_fruit", 1, 20) },
            { "bag.count", w => w.Bag.RemoveAt(0, 1) },
            { "identify.assigned", w => w.Identify.Assign("dew_heal", "blue") },
            { "identify.identified", w => w.Identify.Identify("dew_heal") },
            { "gen.roomDecks", w => w.Gen.RoomDecks["moss"].Draw(w.Progress) },
            { "gen.specialDeck", w => w.Gen.SpecialRoomDeck = null },
            { "gen.trapDecks", w => w.Gen.SetTrapDeck("kiln", MakeDeck("trap_bog")) },
            { "gen.genDecks.category", w => w.Gen.GenDecks.Category.Draw(w.Progress) },
            { "gen.genDecks.kinds", w => w.Gen.GenDecks.SetKind(ItemCategory.Charm, MakeDeck("charm_map")) },
            { "gen.guarantees", w => w.Gen.SetGuarantee(0, "dew_sturdy", 1) },
            { "gen.lampFloor", w => w.Gen.LampFloor = 4 },
            { "gen.lampPlaced", w => w.Gen.LampPlaced = true },
            { "dropDecks.category", w => w.DropDecks.Category.Draw(w.Progress) },
            { "dropDecks.kinds", w => w.DropDecks.SetKind(ItemCategory.Charm, null) },
            { "pending.learnQueue", w => w.Pending.EnqueueLearn(new LearnRequest(2, "mud_toss")) },
            { "pending.learnWaiting", w => w.Pending.LearnWaiting = true },
            { "pending.item", w => w.Pending.Item = null },
            { "floor.number", w => w.Floor.Number = 2 },
            { "floor.region", w => w.Floor.RegionId = "kiln" },
            { "floor.kind", w => w.Floor.Kind = FloorKind.Boss },
            { "floor.testRoom", w => w.Floor.IsTestRoom = true },
            { "floor.size", w => w.SetFloor(new FloorState(1, "moss", FloorKind.Normal, new TileGrid(8, 6, Tile.Wall))) },
            { "floor.tiles", w => w.Floor.Grid.SetTile(new Pos(2, 2), Tile.Ash) },
            { "floor.remembered", w => w.Floor.SetRemembered(new Pos(1, 1), true) },
            { "floor.rememberedItems", w => w.Floor.SetRememberedTopItem(new Pos(2, 3), null) },
            { "floor.traps", w => w.Floor.AddTrap(new Pos(1, 2), "trap_bog", false) },
            { "floor.traps.hidden", w => w.Floor.TrapAt(new Pos(4, 4)).Hidden = false },
            { "floor.piles", w => w.Floor.PutItem(new Pos(2, 3), "dew_heal", 1) },
            { "floor.piles.count", w => w.Floor.PutItem(new Pos(2, 3), "glow_fruit", 1) },
            { "floor.arrival", w => w.Floor.Arrival = new Pos(2, 2) },
            { "floor.stairsDown", w => w.Floor.StairsDown = null },
            { "floor.bossStairs", w => w.Floor.BossStairsCell = new Pos(3, 3) },
            { "floor.spawnDeck", w => w.Floor.SpawnDeck.Draw(w.Progress) },
            { "floor.initialWilds", w => w.Floor.InitialWildCount = 4 },
            { "floor.arrivalTime", w => w.Floor.ArrivalTime = GameTime.FromTurns(2) },
            { "floor.respawn", w => w.Floor.RespawnEnabled = false },
            { "floor.respawnsDone", w => w.Floor.RespawnsDone = 2 },
            { "floor.diagnostics.attempts", w => w.Floor.Diagnostics.Attempts = 3 },
            { "floor.diagnostics.rooms", w => w.Floor.Diagnostics.AddRoom(new RoomInfo(2, 2, 1, 1, null, RoomRole.Secret)) },
            { "floor.diagnostics.deckDraws", w => w.Floor.Diagnostics.SetDeckDraws("roomDeck", 2) },
            { "floor.diagnostics.secretExtraKnots", w => w.Floor.Diagnostics.SecretExtraKnots = 0 },
            { "floor.diagnostics.placements", w => w.Floor.Diagnostics.AddPlacement(new ItemPlacement(new Pos(1, 1), "dew_heal", PlacementSource.Random)) },
            { "creature.add", w => StateFixtures.Put(w, "diverbug", 1, Side.Wild, 5, 4) },
            { "creature.species", w => w.Get(3).SpeciesId = "diverbug" },
            { "creature.side", w => w.SetSide(w.Get(3), Side.Ally) },
            { "creature.boss", w => w.Get(3).IsBoss = true },
            { "creature.summon", w => w.Get(3).IsSummon = true },
            { "creature.element", w => w.Get(3).ElementId = "fire" },
            { "creature.level", w => w.Get(3).Level = 3 },
            { "creature.exp", w => w.Get(1).Exp = 13 },
            { "creature.hp", w => w.Get(3).Hp = 1 },
            { "creature.x", w => w.Get(3).Pos = new Pos(5, 3) },
            { "creature.y", w => w.Get(3).Pos = new Pos(4, 2) },
            { "creature.next", w => w.Get(3).NextTime = GameTime.FromTurns(4) },
            { "creature.perm.hp", w => w.Get(1).PermHp = 1 },
            { "creature.perm.atk", w => w.Get(1).PermAtk = 1 },
            { "creature.perm.def", w => w.Get(1).PermDef = 1 },
            { "creature.knot", w => w.Get(1).KnotId = "nimble_knot" },
            { "creature.moves", w => w.Get(1).SetMoveSlot(2, "mud_toss") },
            { "creature.cooldowns", w => w.Get(1).SetCooldown("spark_flick", GameTime.FromTurns(4)) },
            { "creature.statuses", w => w.Get(1).AddStatus(new StatusInstance("burn", GameTime.FromTurns(3), 2, 0)) },
            { "creature.statuses.dur", w => w.Get(3).Statuses[0].Duration = 5 },
            { "creature.statuses.at", w => w.Get(3).Statuses[0].AppliedAt = GameTime.FromTurns(1) },
            { "creature.statuses.actions", w => w.Get(3).Statuses[0].ActionsLeft = 1 },
            { "creature.dazeImmuneFrom", w => w.Get(1).DazeImmuneFrom = GameTime.FromTurns(2) },
            { "creature.override", w => w.Get(3).Override = new StatOverride(null, 20, null, null) },
            { "creature.bossPhase", w => w.Get(3).BossPhase = 2 },
            { "creature.forcedMove", w => w.Get(3).ForcedMoveId = "mound_quake" },
            { "creature.ai", w => w.Get(3).Ai = WildAiState.Hunting },
            { "creature.aiGoal", w => w.Get(3).AiGoal = null },
            { "creature.lastSeen", w => w.Get(3).LastSeen = new Pos(1, 1) },
            { "creature.investigateWaits", w => w.Get(3).InvestigateWaits = 1 },
            { "creature.fleeUntil", w => w.Get(3).FleeUntil = GameTime.FromTurns(11) },
            { "creature.traitFleeUsed", w => w.Get(3).TraitFleeUsed = true },
            { "creature.remove", w => w.RemoveCreature(w.Get(3), RemovalReason.Fainted) },
            { "log", w => w.Log.Add(new LogLine(GameTime.FromTurns(2), "둘째 줄", LogCategory.Combat)) },
        };

        private static IEnumerable<string> MutationNames() => Mutations.Keys;

        [TestCaseSource(nameof(MutationNames))]
        public void DS20_EveryFieldChangesTheEncoding(string field)
        {
            World w = Rich();
            string before = WorldJson.Encode(w);
            Mutations[field](w);
            Assert.AreNotEqual(before, WorldJson.Encode(w), field);
        }
    }
}
