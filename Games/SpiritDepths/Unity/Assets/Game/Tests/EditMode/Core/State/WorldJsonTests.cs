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
            w.Run.SetFinalAllies(new[] { "clodpup" }); // W7: one id so a same-length replacement is a leaf change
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
            f.Diagnostics = Diagnostics(new RoomInfo(1, 1, 5, 4, "room_empty", RoomRole.Entrance),
                new ItemPlacement(new Pos(2, 3), "glow_fruit", PlacementSource.Fruit));
            w.SetFloor(f);

            Creature hero = StateFixtures.Put(w, "sparknut", 3, Side.Hero, 1, 1);
            hero.Exp = 12;
            Creature ally = StateFixtures.Put(w, "clodpup", 2, Side.Ally, 2, 1);
            ally.Override = new StatOverride(11, 22, 33, 44); // W7: four distinct values pin the slot order
            Creature wild = StateFixtures.Put(w, "frostcap", 2, Side.Wild, 4, 3);
            wild.SetCooldown("snow_lull", GameTime.FromTurns(6));
            wild.AddStatus(new StatusInstance("slowed", GameTime.FromTurns(2), 4, 0));
            wild.AiGoal = new Pos(2, 2);
            wild.LastSeen = new Pos(3, 2);
            StateFixtures.Put(w, "puddlit", 1, Side.Ally, 5, 2); // second ally (#4): recruit order can be permuted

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

        /// <summary>The Rich() diagnostics with one room and one placement (rebuilt by mutations that change a single leaf).</summary>
        private static FloorDiagnostics Diagnostics(RoomInfo room, ItemPlacement placement)
        {
            var d = new FloorDiagnostics { Attempts = 2, SecretExtraKnots = 1 };
            d.AddRoom(room);
            d.SetDeckDraws("roomDeck", 1);
            d.AddPlacement(placement);
            return d;
        }

        private static readonly ItemPlacement RichPlacement = new ItemPlacement(new Pos(2, 3), "glow_fruit", PlacementSource.Fruit);

        /// <summary>Replaces the only log line with one differing in a single leaf.</summary>
        private static void RelogFirst(World w, GameTime t, string text, LogCategory c)
        {
            w.Log.Clear();
            w.Log.Add(new LogLine(t, text, c));
        }

        /// <summary>Review R2: deck draws in the mutation table use their own stream, so "progress" does not change with them
        /// and cannot mask the DECK encoding.</summary>
        private static RngStream OwnStream() => new RngStream(StreamKind.Gen, Seeds.Create(99, StreamKind.Gen));

        /// <summary>Changes one DECK counter in place (Deck.Restore) and nothing else.</summary>
        private static void Tweak(Deck d, int remainingDelta, int drawsDelta, int refillsDelta)
        {
            var remaining = new List<int>();
            foreach (DeckCard c in d.Cards) remaining.Add(c.Remaining);
            int last = remaining.Count - 1;
            remaining[last] += remainingDelta;
            d.Restore(remaining, d.DrawCount + drawsDelta, d.RefillCount + refillsDelta);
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

            // Review R2: one full DECK, card by card (weights 1, 2 from MakeDeck; nothing drawn yet).
            Assert.AreEqual("{\"cards\":[[\"clodpup\",1,1],[\"frostcap\",2,2]],\"draws\":0,\"refills\":0}",
                JsonWriter.Write(j["floor"]["spawnDeck"]));

            // Review R3: leaf values that the mutation table alone could not isolate.
            Assert.AreEqual("ally", j["creatures"].Items[1]["side"].AsString);
            Assert.AreEqual("wild", j["creatures"].Items[2]["side"].AsString);
            Assert.AreEqual(7, j["floor"]["width"].AsInt, "Room(5,4) → 7×6 grid");
            Assert.AreEqual(6, j["floor"]["height"].AsInt);
            Assert.AreEqual(12, j["pending"]["item"]["readAt"].AsInt, "3.0 turns");
            Assert.AreEqual(4, j["log"].Items[0]["t"].AsInt, "1.0 turn");
            Assert.AreEqual("첫 줄", j["log"].Items[0]["text"].AsString);
            Assert.AreEqual("trap_spike", j["floor"]["traps"].Items[0]["trap"].AsString);
            Assert.IsTrue(j["floor"]["traps"].Items[0]["hidden"].AsBool);
            Assert.AreEqual("room_empty", j["floor"]["diagnostics"]["rooms"].Items[0]["type"].AsString);
            Assert.AreEqual(5, j["floor"]["diagnostics"]["rooms"].Items[0]["w"].AsInt);
            Assert.AreEqual(4, j["floor"]["diagnostics"]["rooms"].Items[0]["h"].AsInt);
            CollectionAssert.AreEqual(new[] { 2, 4 }, new[] { j["party"]["allies"].Items[0].AsInt, j["party"]["allies"].Items[1].AsInt });
            Assert.AreEqual(1, j["party"]["hero"].AsInt);
            Assert.AreEqual(3, j["party"]["focus"].AsInt);
            Assert.AreEqual(2, j["floor"]["piles"].Items[0]["stacks"].Items[0]["count"].AsInt, "glow_fruit ×2");
            Assert.AreEqual(3, j["bag"].Items[0]["count"].AsInt);
            Assert.AreEqual("dew_heal", j["bag"].Items[0]["item"].AsString);
            Assert.AreEqual(1, j["floor"]["arrival"].Items[0].AsInt);
            Assert.AreEqual(5, j["floor"]["stairsDown"].Items[0].AsInt);
            Assert.AreEqual(JsonKind.Null, j["floor"]["bossStairs"].Kind);
            Assert.AreEqual(3, j["floor"]["initialWilds"].AsInt);
            Assert.AreEqual(1, j["floor"]["respawnsDone"].AsInt);
            Assert.AreEqual(2, j["floor"]["diagnostics"]["attempts"].AsInt);
            Assert.AreEqual("cinder_nip", j["pending"]["learnQueue"].Items[0]["move"].AsString);
            Assert.AreEqual(1, j["pending"]["learnQueue"].Items[0]["member"].AsInt);
            Assert.AreEqual(0, j["gen"]["guarantees"].Items[0]["bundle"].AsInt);
            Assert.AreEqual(2, j["gen"]["guarantees"].Items[0]["remaining"].AsInt);
            Assert.AreEqual(3, j["gen"]["lampFloor"].AsInt);
            Assert.AreEqual(7, j["run"]["seed"].AsInt);
            Assert.AreEqual("sparknut", j["run"]["starter"].AsString);
            Assert.AreEqual(2, j["run"]["maxFloor"].AsInt);
            Assert.AreEqual(400, j["light"].AsInt);
            Assert.AreEqual(3, j["lastHeroTarget"].AsInt);
            Assert.AreEqual(5, j["nextCreatureId"].AsInt);
            Assert.AreEqual(12, hero["exp"].AsInt);
            Assert.AreEqual(3, hero["level"].AsInt);
            Assert.AreEqual("fire", hero["element"].AsString);
            Assert.AreEqual(4, wild["statuses"].Items[0]["dur"].AsInt);
            Assert.AreEqual("slowed", wild["statuses"].Items[0]["id"].AsString);
            Assert.AreEqual("snow_lull", wild["cooldowns"].Items[0].Items[0].AsString);

            // Review W7: second coordinates, id lists, slot order and the stream increment, as whole values.
            Assert.AreEqual("[1,1]", JsonWriter.Write(j["floor"]["arrival"]));
            Assert.AreEqual("[5,1]", JsonWriter.Write(j["floor"]["stairsDown"]));
            Assert.AreEqual("[2,2]", JsonWriter.Write(wild["aiGoal"]));
            Assert.AreEqual("[3,2]", JsonWriter.Write(wild["lastSeen"]));
            Assert.AreEqual("{\"x\":4,\"y\":4,\"trap\":\"trap_spike\",\"hidden\":true}", JsonWriter.Write(j["floor"]["traps"].Items[0]));
            Assert.AreEqual("{\"x\":2,\"y\":3,\"stacks\":[{\"item\":\"glow_fruit\",\"count\":2}]}",
                JsonWriter.Write(j["floor"]["piles"].Items[0]));
            Assert.AreEqual("{\"x\":2,\"y\":3,\"item\":\"glow_fruit\",\"source\":\"fruit\"}",
                JsonWriter.Write(j["floor"]["diagnostics"]["placements"].Items[0]));
            Assert.AreEqual(Seeds.Create(7, StreamKind.Progress).Inc.ToString("x16", System.Globalization.CultureInfo.InvariantCulture),
                j["progress"]["inc"].AsString, "progress.inc = the run-seed-7 Progress stream increment");
            Assert.AreEqual("[11,22,33,44]", JsonWriter.Write(j["creatures"].Items[1]["override"]), "override = [hp, atk, def, agi]");
            Assert.AreEqual("[\"charm_map\"]", JsonWriter.Write(j["identify"]["identified"]));
            Assert.AreEqual("[\"clodpup\"]", JsonWriter.Write(j["run"]["finalAllies"]));
            Assert.AreEqual("[{\"creature\":1},{\"item\":\"dew_heal\"}]", JsonWriter.Write(candidates));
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
            // Identified ids: identified in reverse, written in item definition order (review W7: two distinct ids, not a constant).
            w.Identify.Identify("charm_map");
            w.Identify.Identify("dew_heal");

            JsonValue j = Parsed(w);
            Assert.AreEqual("[\"dew_heal\",\"charm_map\"]", JsonWriter.Write(j["identify"]["identified"]));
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
        //
        // Each mutation names the JSON path it must change. The test diffs the two parsed trees, so a field cannot be "covered"
        // by some other field that changes along with it (review R2/R3), and "progress" must stay unchanged unless it is the target.

        private sealed class Mutation
        {
            internal Mutation(string path, Action<World> apply)
            {
                Path = path;
                Apply = apply;
            }

            internal string Path { get; }
            internal Action<World> Apply { get; }
        }

        private static readonly IReadOnlyDictionary<string, Mutation> Mutations = new Dictionary<string, Mutation>
        {
            { "run.seed", new Mutation("run.seed", w => w.Run.Seed = 8) },
            { "run.starter", new Mutation("run.starter", w => w.Run.StarterId = "puddlit") },
            { "run.result", new Mutation("run.result", w => w.Run.Result = RunResult.Defeat) },
            { "run.cause", new Mutation("run.cause", w => w.Run.DeathCause = "그을음") },
            { "run.maxFloor", new Mutation("run.maxFloor", w => w.Run.MaxFloorReached = 3) },
            { "run.finalAllies", new Mutation("run.finalAllies", w => w.Run.SetFinalAllies(new[] { "clodpup", "puddlit" })) },
            { "now", new Mutation("now", w => w.SetNow(GameTime.FromDouble(3.25))) },
            { "timeEventsDoneAt", new Mutation("timeEventsDoneAt", w => w.SetTimeEventsDoneAt(GameTime.FromTurns(2))) },
            { "nextCreatureId", new Mutation("nextCreatureId", w => w.SetNextCreatureId(10)) },
            { "progress", new Mutation("progress.state", w => w.Progress.Below(10)) },
            { "light", new Mutation("light", w => w.SetLight(399)) },
            { "lastHeroTarget", new Mutation("lastHeroTarget", w => w.LastHeroTargetId = null) },
            { "party.hero", new Mutation("party.hero", w => w.Party.HeroId = 0) },
            { "party.allies", new Mutation("party.allies[0]", w => w.RestoreParty(1, new[] { 4, 2 })) },
            { "party.mode", new Mutation("party.mode", w => w.Party.Mode = PartyMode.Hold) },
            { "party.focus", new Mutation("party.focus", w => w.Party.FocusId = null) },
            { "party.focusUnseen", new Mutation("party.focusUnseen", w => w.Party.FocusUnseenTurns = 2) },
            { "bag.item", new Mutation("bag[1]", w => w.Bag.Add("small_glow_fruit", 1, 20)) },
            { "bag.count", new Mutation("bag[0].count", w => w.Bag.RemoveAt(0, 1)) },
            { "identify.assigned", new Mutation("identify.assigned[0][1]", w => w.Identify.Assign("dew_heal", "blue")) },
            { "identify.identified", new Mutation("identify.identified", w => w.Identify.Identify("dew_heal")) },
            { "gen.roomDecks", new Mutation("gen.roomDecks[0].deck", w => w.Gen.RoomDecks["moss"].Draw(OwnStream())) },
            { "gen.roomDecks.remaining", new Mutation("gen.roomDecks[0].deck.cards[1][2]", w => Tweak(w.Gen.RoomDecks["moss"], -1, 0, 0)) },
            { "gen.specialDeck", new Mutation("gen.specialDeck", w => w.Gen.SpecialRoomDeck = null) },
            { "gen.specialDeck.refills", new Mutation("gen.specialDeck.refills", w => w.Gen.SpecialRoomDeck.Draw(OwnStream())) },
            { "gen.trapDecks", new Mutation("gen.trapDecks", w => w.Gen.SetTrapDeck("kiln", MakeDeck("trap_bog"))) },
            { "gen.genDecks.category", new Mutation("gen.genDecks.category", w => w.Gen.GenDecks.Category.Draw(OwnStream())) },
            { "gen.genDecks.kinds", new Mutation("gen.genDecks.kinds", w => w.Gen.GenDecks.SetKind(ItemCategory.Charm, MakeDeck("charm_map"))) },
            { "gen.genDecks.kinds.draws", new Mutation("gen.genDecks.kinds[0].deck.draws", w => Tweak(w.Gen.GenDecks.Kinds[ItemCategory.Dew], 0, 1, 0)) },
            { "gen.guarantees", new Mutation("gen.guarantees[0].remaining", w => w.Gen.SetGuarantee(0, "dew_sturdy", 1)) },
            { "gen.lampFloor", new Mutation("gen.lampFloor", w => w.Gen.LampFloor = 4) },
            { "gen.lampPlaced", new Mutation("gen.lampPlaced", w => w.Gen.LampPlaced = true) },
            { "dropDecks.category", new Mutation("dropDecks.category", w => w.DropDecks.Category.Draw(OwnStream())) },
            { "dropDecks.kinds", new Mutation("dropDecks.kinds", w => w.DropDecks.SetKind(ItemCategory.Charm, null)) },
            { "dropDecks.kinds.refills", new Mutation("dropDecks.kinds[0].deck.refills", w => Tweak(w.DropDecks.Kinds[ItemCategory.Charm], 0, 0, 1)) },
            { "pending.learnQueue", new Mutation("pending.learnQueue", w => w.Pending.EnqueueLearn(new LearnRequest(2, "mud_toss"))) },
            { "pending.learnWaiting", new Mutation("pending.learnWaiting", w => w.Pending.LearnWaiting = true) },
            { "pending.item", new Mutation("pending.item", w => w.Pending.Item = null) },
            { "pending.item.readAt", new Mutation("pending.item.readAt", w => w.Pending.Item = new ItemChoice("charm_temper",
                new[] { ChoiceRef.Creature(1), ChoiceRef.ItemKind("dew_heal") }, GameTime.FromTurns(4))) },
            { "pending.item.candidates", new Mutation("pending.item.candidates", w => w.Pending.Item = new ItemChoice("charm_temper",
                new[] { ChoiceRef.Creature(1), ChoiceRef.Creature(2) }, GameTime.FromTurns(3))) },
            { "floor.number", new Mutation("floor.number", w => w.Floor.Number = 2) },
            { "floor.region", new Mutation("floor.region", w => w.Floor.RegionId = "kiln") },
            { "floor.kind", new Mutation("floor.kind", w => w.Floor.Kind = FloorKind.Boss) },
            { "floor.testRoom", new Mutation("floor.testRoom", w => w.Floor.IsTestRoom = true) },
            { "floor.width", new Mutation("floor.width", w => w.SetFloor(new FloorState(1, "moss", FloorKind.Normal, new TileGrid(8, 6, Tile.Wall)))) },
            { "floor.height", new Mutation("floor.height", w => w.SetFloor(new FloorState(1, "moss", FloorKind.Normal, new TileGrid(7, 5, Tile.Wall)))) },
            { "floor.tiles", new Mutation("floor.tiles[2]", w => w.Floor.Grid.SetTile(new Pos(2, 2), Tile.Ash)) },
            { "floor.remembered", new Mutation("floor.remembered[1]", w => w.Floor.SetRemembered(new Pos(1, 1), true)) },
            { "floor.rememberedItems", new Mutation("floor.rememberedItems", w => w.Floor.SetRememberedTopItem(new Pos(2, 3), null)) },
            { "floor.traps", new Mutation("floor.traps", w => w.Floor.AddTrap(new Pos(1, 2), "trap_bog", false)) },
            { "floor.traps.trap", new Mutation("floor.traps[0].trap", w => w.Floor.TrapAt(new Pos(4, 4)).TrapId = "trap_bog") },
            { "floor.traps.hidden", new Mutation("floor.traps[0].hidden", w => w.Floor.TrapAt(new Pos(4, 4)).Hidden = false) },
            { "floor.piles", new Mutation("floor.piles[0].stacks", w => w.Floor.PutItem(new Pos(2, 3), "dew_heal", 1)) },
            { "floor.piles.count", new Mutation("floor.piles[0].stacks[0].count", w => w.Floor.PutItem(new Pos(2, 3), "glow_fruit", 1)) },
            { "floor.arrival", new Mutation("floor.arrival", w => w.Floor.Arrival = new Pos(2, 2)) },
            { "floor.stairsDown", new Mutation("floor.stairsDown", w => w.Floor.StairsDown = null) },
            { "floor.bossStairs", new Mutation("floor.bossStairs", w => w.Floor.BossStairsCell = new Pos(3, 3)) },
            { "floor.spawnDeck", new Mutation("floor.spawnDeck", w => w.Floor.SpawnDeck.Draw(OwnStream())) },
            { "floor.spawnDeck.remaining", new Mutation("floor.spawnDeck.cards[1][2]", w => Tweak(w.Floor.SpawnDeck, -1, 0, 0)) },
            { "floor.spawnDeck.draws", new Mutation("floor.spawnDeck.draws", w => Tweak(w.Floor.SpawnDeck, 0, 1, 0)) },
            { "floor.spawnDeck.refills", new Mutation("floor.spawnDeck.refills", w => Tweak(w.Floor.SpawnDeck, 0, 0, 1)) },
            { "floor.initialWilds", new Mutation("floor.initialWilds", w => w.Floor.InitialWildCount = 4) },
            { "floor.arrivalTime", new Mutation("floor.arrivalTime", w => w.Floor.ArrivalTime = GameTime.FromTurns(2)) },
            { "floor.respawn", new Mutation("floor.respawn", w => w.Floor.RespawnEnabled = false) },
            { "floor.respawnsDone", new Mutation("floor.respawnsDone", w => w.Floor.RespawnsDone = 2) },
            { "floor.diagnostics.attempts", new Mutation("floor.diagnostics.attempts", w => w.Floor.Diagnostics.Attempts = 3) },
            { "floor.diagnostics.rooms", new Mutation("floor.diagnostics.rooms", w => w.Floor.Diagnostics.AddRoom(new RoomInfo(2, 2, 1, 1, null, RoomRole.Secret))) },
            { "floor.diagnostics.deckDraws", new Mutation("floor.diagnostics.deckDraws[0][1]", w => w.Floor.Diagnostics.SetDeckDraws("roomDeck", 2)) },
            { "floor.diagnostics.secretExtraKnots", new Mutation("floor.diagnostics.secretExtraKnots", w => w.Floor.Diagnostics.SecretExtraKnots = 0) },
            { "floor.diagnostics.placements", new Mutation("floor.diagnostics.placements", w => w.Floor.Diagnostics.AddPlacement(new ItemPlacement(new Pos(1, 1), "dew_heal", PlacementSource.Random))) },
            { "creature.add", new Mutation("creatures", w => StateFixtures.Put(w, "diverbug", 1, Side.Wild, 5, 4)) },
            { "creature.remove", new Mutation("creatures", w => w.RemoveCreature(w.Get(3), RemovalReason.Fainted)) },
            { "creature.species", new Mutation("creatures[2].species", w => w.Get(3).SpeciesId = "diverbug") },
            { "creature.side", new Mutation("creatures[2].side", w => w.SetSide(w.Get(3), Side.Ally)) },
            { "creature.boss", new Mutation("creatures[2].boss", w => w.Get(3).IsBoss = true) },
            { "creature.summon", new Mutation("creatures[2].summon", w => w.Get(3).IsSummon = true) },
            { "creature.element", new Mutation("creatures[2].element", w => w.Get(3).ElementId = "fire") },
            { "creature.level", new Mutation("creatures[2].level", w => w.Get(3).Level = 3) },
            { "creature.exp", new Mutation("creatures[0].exp", w => w.Get(1).Exp = 13) },
            { "creature.hp", new Mutation("creatures[2].hp", w => w.Get(3).Hp = 1) },
            { "creature.x", new Mutation("creatures[2].x", w => w.Get(3).Pos = new Pos(5, 3)) },
            { "creature.y", new Mutation("creatures[2].y", w => w.Get(3).Pos = new Pos(4, 2)) },
            { "creature.next", new Mutation("creatures[2].next", w => w.Get(3).NextTime = GameTime.FromTurns(4)) },
            { "creature.perm.hp", new Mutation("creatures[0].perm[0]", w => w.Get(1).PermHp = 1) },
            { "creature.perm.atk", new Mutation("creatures[0].perm[1]", w => w.Get(1).PermAtk = 1) },
            { "creature.perm.def", new Mutation("creatures[0].perm[2]", w => w.Get(1).PermDef = 1) },
            { "creature.knot", new Mutation("creatures[0].knot", w => w.Get(1).KnotId = "nimble_knot") },
            { "creature.moves", new Mutation("creatures[0].moves[2]", w => w.Get(1).SetMoveSlot(2, "mud_toss")) },
            { "creature.cooldowns", new Mutation("creatures[0].cooldowns", w => w.Get(1).SetCooldown("spark_flick", GameTime.FromTurns(4))) },
            { "creature.cooldowns.readyAt", new Mutation("creatures[2].cooldowns[0][1]", w => w.Get(3).SetCooldown("snow_lull", GameTime.FromTurns(8))) },
            { "creature.statuses", new Mutation("creatures[0].statuses", w => w.Get(1).AddStatus(new StatusInstance("burn", GameTime.FromTurns(3), 2, 0))) },
            { "creature.statuses.id", new Mutation("creatures[2].statuses[0].id", w => w.Get(3).Statuses[0].StatusId = "icebound") },
            { "creature.statuses.dur", new Mutation("creatures[2].statuses[0].dur", w => w.Get(3).Statuses[0].Duration = 5) },
            { "creature.statuses.at", new Mutation("creatures[2].statuses[0].at", w => w.Get(3).Statuses[0].AppliedAt = GameTime.FromTurns(1)) },
            { "creature.statuses.actions", new Mutation("creatures[2].statuses[0].actions", w => w.Get(3).Statuses[0].ActionsLeft = 1) },
            { "creature.dazeImmuneFrom", new Mutation("creatures[0].dazeImmuneFrom", w => w.Get(1).DazeImmuneFrom = GameTime.FromTurns(2)) },
            { "creature.override", new Mutation("creatures[2].override", w => w.Get(3).Override = new StatOverride(null, 20, null, null)) },
            { "creature.bossPhase", new Mutation("creatures[2].bossPhase", w => w.Get(3).BossPhase = 2) },
            { "creature.forcedMove", new Mutation("creatures[2].forcedMove", w => w.Get(3).ForcedMoveId = "mound_quake") },
            { "creature.ai", new Mutation("creatures[2].ai", w => w.Get(3).Ai = WildAiState.Hunting) },
            { "creature.aiGoal", new Mutation("creatures[2].aiGoal", w => w.Get(3).AiGoal = null) },
            { "creature.lastSeen", new Mutation("creatures[2].lastSeen", w => w.Get(3).LastSeen = new Pos(1, 1)) },
            { "creature.investigateWaits", new Mutation("creatures[2].investigateWaits", w => w.Get(3).InvestigateWaits = 1) },
            { "creature.fleeUntil", new Mutation("creatures[2].fleeUntil", w => w.Get(3).FleeUntil = GameTime.FromTurns(11)) },
            { "creature.traitFleeUsed", new Mutation("creatures[2].traitFleeUsed", w => w.Get(3).TraitFleeUsed = true) },
            { "floor.diagnostics.rooms.x", new Mutation("floor.diagnostics.rooms[0].x", w => w.Floor.Diagnostics = Diagnostics(
                new RoomInfo(2, 1, 5, 4, "room_empty", RoomRole.Entrance), RichPlacement)) },
            { "floor.diagnostics.rooms.y", new Mutation("floor.diagnostics.rooms[0].y", w => w.Floor.Diagnostics = Diagnostics(
                new RoomInfo(1, 2, 5, 4, "room_empty", RoomRole.Entrance), RichPlacement)) },
            { "floor.diagnostics.rooms.w", new Mutation("floor.diagnostics.rooms[0].w", w => w.Floor.Diagnostics = Diagnostics(
                new RoomInfo(1, 1, 4, 4, "room_empty", RoomRole.Entrance), RichPlacement)) },
            { "floor.diagnostics.rooms.h", new Mutation("floor.diagnostics.rooms[0].h", w => w.Floor.Diagnostics = Diagnostics(
                new RoomInfo(1, 1, 5, 3, "room_empty", RoomRole.Entrance), RichPlacement)) },
            { "floor.diagnostics.rooms.type", new Mutation("floor.diagnostics.rooms[0].type", w => w.Floor.Diagnostics = Diagnostics(
                new RoomInfo(1, 1, 5, 4, "room_grass", RoomRole.Entrance), RichPlacement)) },
            { "floor.diagnostics.rooms.role", new Mutation("floor.diagnostics.rooms[0].role", w => w.Floor.Diagnostics = Diagnostics(
                new RoomInfo(1, 1, 5, 4, "room_empty", RoomRole.Exit), RichPlacement)) },
            { "floor.diagnostics.placements.item", new Mutation("floor.diagnostics.placements[0].item", w => w.Floor.Diagnostics = Diagnostics(
                new RoomInfo(1, 1, 5, 4, "room_empty", RoomRole.Entrance), new ItemPlacement(new Pos(2, 3), "dew_heal", PlacementSource.Fruit))) },
            { "floor.diagnostics.placements.source", new Mutation("floor.diagnostics.placements[0].source", w => w.Floor.Diagnostics = Diagnostics(
                new RoomInfo(1, 1, 5, 4, "room_empty", RoomRole.Entrance), new ItemPlacement(new Pos(2, 3), "glow_fruit", PlacementSource.Lamp))) },
            { "floor.diagnostics.placements.x", new Mutation("floor.diagnostics.placements[0].x", w => w.Floor.Diagnostics = Diagnostics(
                new RoomInfo(1, 1, 5, 4, "room_empty", RoomRole.Entrance), new ItemPlacement(new Pos(3, 3), "glow_fruit", PlacementSource.Fruit))) },
            { "log", new Mutation("log", w => w.Log.Add(new LogLine(GameTime.FromTurns(2), "둘째 줄", LogCategory.Combat))) },
            { "log.t", new Mutation("log[0].t", w => RelogFirst(w, GameTime.FromTurns(2), "첫 줄", LogCategory.System)) },
            { "log.c", new Mutation("log[0].c", w => RelogFirst(w, GameTime.FromTurns(1), "첫 줄", LogCategory.Combat)) },
            { "log.text", new Mutation("log[0].text", w => RelogFirst(w, GameTime.FromTurns(1), "다른 줄", LogCategory.System)) },
            { "floor.piles.item", new Mutation("floor.piles[0].stacks[0].item", w =>
            {
                w.Floor.TakeTopItem(new Pos(2, 3), 2);
                w.Floor.PutItem(new Pos(2, 3), "dew_heal", 2);
            }) },
            { "floor.rememberedItems.item", new Mutation("floor.rememberedItems[0][2]", w => w.Floor.SetRememberedTopItem(new Pos(2, 3), "dew_heal")) },
            { "floor.traps.x", new Mutation("floor.traps[0].x", w =>
            {
                w.Floor.RemoveTrap(new Pos(4, 4));
                w.Floor.AddTrap(new Pos(3, 4), "trap_spike", true);
            }) },
            { "pending.learnQueue.member", new Mutation("pending.learnQueue[0].member", w =>
            {
                w.Pending.ClearLearnQueue();
                w.Pending.EnqueueLearn(new LearnRequest(2, "cinder_nip"));
            }) },
            { "pending.learnQueue.move", new Mutation("pending.learnQueue[0].move", w =>
            {
                w.Pending.ClearLearnQueue();
                w.Pending.EnqueueLearn(new LearnRequest(1, "hearth_glow"));
            }) },
            { "pending.item.item", new Mutation("pending.item.item", w => w.Pending.Item = new ItemChoice("charm_identify",
                new[] { ChoiceRef.Creature(1), ChoiceRef.ItemKind("dew_heal") }, GameTime.FromTurns(3))) },
        };

        private static IEnumerable<string> MutationNames() => Mutations.Keys;

        /// <summary>Leaf paths where the two trees differ ("creatures[2].side"); a length/kind change reports the container path.</summary>
        private static void Diff(JsonValue a, JsonValue b, string path, List<string> diffs)
        {
            if (a.Kind != b.Kind)
            {
                diffs.Add(path);
                return;
            }
            switch (a.Kind)
            {
                case JsonKind.Object:
                    if (a.Members.Count != b.Members.Count)
                    {
                        diffs.Add(path);
                        return;
                    }
                    for (int i = 0; i < a.Members.Count; i++)
                    {
                        string key = a.Members[i].Key;
                        string child = path.Length == 0 ? key : path + "." + key;
                        if (b.Members[i].Key != key) diffs.Add(child);
                        else Diff(a.Members[i].Value, b.Members[i].Value, child, diffs);
                    }
                    return;
                case JsonKind.Array:
                    if (a.Items.Count != b.Items.Count)
                    {
                        diffs.Add(path);
                        return;
                    }
                    for (int i = 0; i < a.Items.Count; i++) Diff(a.Items[i], b.Items[i], path + "[" + i + "]", diffs);
                    return;
                default:
                    if (JsonWriter.Write(a) != JsonWriter.Write(b)) diffs.Add(path);
                    return;
            }
        }

        private static bool Under(string diff, string target) =>
            diff == target || diff.StartsWith(target + ".", StringComparison.Ordinal) || diff.StartsWith(target + "[", StringComparison.Ordinal)
            || target.StartsWith(diff + ".", StringComparison.Ordinal) || target.StartsWith(diff + "[", StringComparison.Ordinal);

        [TestCaseSource(nameof(MutationNames))]
        public void DS20_EveryFieldChangesTheEncoding(string field)
        {
            Mutation m = Mutations[field];
            World w = Rich();
            JsonValue before = Parsed(w);
            m.Apply(w);
            var diffs = new List<string>();
            Diff(before, Parsed(w), "", diffs);
            bool hit = false;
            foreach (string d in diffs) hit |= Under(d, m.Path);
            Assert.IsTrue(hit, field + ": expected a change at " + m.Path + ", got [" + string.Join(", ", diffs) + "]");
            if (!m.Path.StartsWith("progress", StringComparison.Ordinal))
                CollectionAssert.DoesNotContain(diffs, "progress.state", field + " must not consume progress rolls");
        }

        // ---- review W7: single-leaf mutations ----
        //
        // Each entry changes exactly one leaf of Rich() (the key) and nothing else, so an encoder that writes a constant or the wrong
        // slot for that leaf produces no diff (or a diff elsewhere) and fails. Stricter than the table above: the diff list must equal [key].

        private static FloorDiagnostics DiagnosticsWithPlacement(ItemPlacement p) =>
            Diagnostics(new RoomInfo(1, 1, 5, 4, "room_empty", RoomRole.Entrance), p);

        private static readonly IReadOnlyDictionary<string, Action<World>> LeafMutations = new Dictionary<string, Action<World>>
        {
            { "floor.arrival[1]", w => w.Floor.Arrival = new Pos(1, 2) },
            { "floor.stairsDown[1]", w => w.Floor.StairsDown = new Pos(5, 2) },
            { "creatures[2].aiGoal[1]", w => w.Get(3).AiGoal = new Pos(2, 3) },
            { "creatures[2].lastSeen[1]", w => w.Get(3).LastSeen = new Pos(3, 3) },
            { "floor.traps[0].y", w =>
            {
                w.Floor.RemoveTrap(new Pos(4, 4));
                w.Floor.AddTrap(new Pos(4, 3), "trap_spike", true);
            } },
            { "floor.piles[0].y", w =>
            {
                w.Floor.TakeTopItem(new Pos(2, 3), 2);
                w.Floor.PutItem(new Pos(2, 2), "glow_fruit", 2);
            } },
            { "floor.diagnostics.placements[0].y", w => w.Floor.Diagnostics =
                DiagnosticsWithPlacement(new ItemPlacement(new Pos(2, 4), "glow_fruit", PlacementSource.Fruit)) },
            { "run.finalAllies[0]", w => w.Run.SetFinalAllies(new[] { "puddlit" }) },
            { "pending.item.candidates[0].creature", w => w.Pending.Item = new ItemChoice("charm_temper",
                new[] { ChoiceRef.Creature(2), ChoiceRef.ItemKind("dew_heal") }, GameTime.FromTurns(3)) },
            { "creatures[1].override[0]", w => w.Get(2).Override = new StatOverride(12, 22, 33, 44) },
            { "creatures[1].override[1]", w => w.Get(2).Override = new StatOverride(11, 23, 33, 44) },
            { "creatures[1].override[2]", w => w.Get(2).Override = new StatOverride(11, 22, 34, 44) },
            { "creatures[1].override[3]", w => w.Get(2).Override = new StatOverride(11, 22, 33, 45) },
        };

        private static IEnumerable<string> LeafMutationPaths() => LeafMutations.Keys;

        [TestCaseSource(nameof(LeafMutationPaths))]
        public void W7_SingleLeafMutationChangesExactlyThatLeaf(string path)
        {
            World w = Rich();
            JsonValue before = Parsed(w);
            LeafMutations[path](w);
            var diffs = new List<string>();
            Diff(before, Parsed(w), "", diffs);
            CollectionAssert.AreEqual(new[] { path }, diffs);
        }

        [Test]
        public void DS20_DiffHarnessDetectsDeckLeafValues()
        {
            // Guard for the harness itself: a remaining-count change is reported at the card leaf, not just "something changed".
            World w = Rich();
            JsonValue before = Parsed(w);
            Tweak(w.Floor.SpawnDeck, -1, 0, 0);
            var diffs = new List<string>();
            Diff(before, Parsed(w), "", diffs);
            CollectionAssert.AreEqual(new[] { "floor.spawnDeck.cards[1][2]" }, diffs);
        }
    }
}
