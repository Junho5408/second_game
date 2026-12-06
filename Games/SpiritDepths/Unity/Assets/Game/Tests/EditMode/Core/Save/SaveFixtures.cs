using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Save
{
    /// <summary>
    /// P10 save tests: real content (the decoder checks every id against the ContentDb) and the full default rule set (one
    /// frozen instance — behaviour objects are stateless, ARCHITECTURE §3.2).
    /// </summary>
    internal static class SaveFixtures
    {
        private static readonly Lazy<RuleSet> LazyRules = new Lazy<RuleSet>(RuleSetFactory.CreateDefault);

        internal static ContentDb Db => TestContent.Db;

        internal static RuleSet DefaultRules => LazyRules.Value;

        internal static ScenarioBuilder Builder() => new ScenarioBuilder(Db, DefaultRules);

        internal static Deck MakeDeck(params string[] ids)
        {
            var cards = new List<DeckCard>();
            for (int i = 0; i < ids.Length; i++) cards.Add(new DeckCard(ids[i], i + 1));
            return new Deck(cards);
        }

        /// <summary>Room(w, h): interior (1,1)..(w,h) floor, border walls, floor 1 of region "moss".</summary>
        internal static FloorState Room(int w, int h)
        {
            var g = new TileGrid(w + 2, h + 2, Tile.Wall);
            for (int y = 1; y <= h; y++)
            {
                for (int x = 1; x <= w; x++) g.SetTile(new Pos(x, y), Tile.Floor);
            }
            return new FloorState(1, "moss", FloorKind.Normal, g);
        }

        /// <summary>A creature whose next action is now (a saved world never has a creature acting in the past, R-2).</summary>
        internal static Creature Put(World w, string speciesId, int level, Side side, int x, int y) =>
            w.AddCreature(new CreatureInit(speciesId, level, side, new Pos(x, y), w.Now));

        internal static World Blank(uint seed = 1) => World.CreateBlank(Db, DefaultRules, seed, "sparknut");

        /// <summary>The one room and one placement of <see cref="Rich"/> (rebuilt by mutations that change a single leaf).</summary>
        internal static FloorDiagnostics Diagnostics(RoomInfo room, ItemPlacement placement)
        {
            var d = new FloorDiagnostics { Attempts = 2, SecretExtraKnots = 1 };
            d.AddRoom(room);
            d.SetDeckDraws("roomDeck", 1);
            d.AddPlacement(placement);
            return d;
        }

        internal static readonly ItemPlacement RichPlacement = new ItemPlacement(new Pos(2, 3), "glow_fruit", PlacementSource.Fruit);

        /// <summary>
        /// A world where every DS-20 field holds a non-default value (the WorldJsonTests world, on real content ids so that the
        /// decoder accepts it). Hero #1 sparknut (1,1), ally #2 clodpup (2,1) with an override, wild #3 frostcap (4,3) with a
        /// cooldown, a status and AI memory, ally #4 puddlit (5,2). Pending tempering charm over #1 and #2. (floor.respawnsDone is 0:
        /// no respawn check has passed at turn 3 — the field's non-default value needs a later clock, WorldDecoderTests.)
        /// </summary>
        internal static World Rich()
        {
            World w = Blank(7);
            w.Run.MaxFloorReached = 2;
            w.Run.SetFinalAllies(new[] { "clodpup" });
            w.SetNow(GameTime.FromTurns(3));
            w.SetTimeEventsDoneAt(GameTime.FromTurns(3));
            w.SetLight(400);
            w.LastHeroTargetId = 3;

            FloorState f = Room(5, 4);
            f.Grid.SetTile(new Pos(3, 1), Tile.Door);
            f.Grid.SetTile(new Pos(5, 4), Tile.TallGrass);
            f.Grid.SetTile(new Pos(1, 4), Tile.Water);
            f.Arrival = new Pos(1, 1);
            f.StairsDown = new Pos(5, 1);
            f.SpawnDeck = MakeDeck("clodpup", "frostcap");
            f.InitialWildCount = 3;
            f.ArrivalTime = GameTime.FromDouble(1.5);
            f.RespawnEnabled = true;
            f.RespawnsDone = 0; // no respawn check has passed by turn 3 (DS-20 값 범위); WorldDecoderTests moves the clock for 1
            f.AddTrap(new Pos(4, 4), "trap_spike", true);
            f.PutItem(new Pos(2, 3), "glow_fruit", 2);
            f.SetRemembered(new Pos(2, 3), true);
            f.SetRememberedTopItem(new Pos(2, 3), "glow_fruit");
            f.Diagnostics = Diagnostics(new RoomInfo(1, 1, 5, 4, "room_empty", RoomRole.Entrance), RichPlacement);
            w.SetFloor(f);

            Creature hero = Put(w, "sparknut", 3, Side.Hero, 1, 1);
            hero.Exp = 12;
            Creature ally = Put(w, "clodpup", 2, Side.Ally, 2, 1);
            ally.Override = new StatOverride(11, 22, 33, 44);
            Creature wild = Put(w, "frostcap", 2, Side.Wild, 4, 3);
            wild.SetCooldown("snow_lull", GameTime.FromTurns(6));
            wild.AddStatus(new StatusInstance("slowed", GameTime.FromTurns(2), 4, 0));
            wild.AiGoal = new Pos(2, 2);
            wild.LastSeen = new Pos(3, 2);
            Put(w, "puddlit", 1, Side.Ally, 5, 2);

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
            w.Gen.SetGuarantee(0, "bond_ribbon", 2); // bundle 0 (floors 1–4) = bond_ribbon 2 only since SPIRITDEPTHS-043
            w.Gen.LampFloor = 3;
            w.DropDecks.Category = MakeDeck("dew");
            w.DropDecks.SetKind(ItemCategory.Charm, MakeDeck("charm_map"));

            w.Pending.EnqueueLearn(new LearnRequest(hero.Id, "cinder_nip"));
            // A choice tempering can take (review 012 W-7): two party members. Item-kind candidates: WorldDecoderTests.
            w.Pending.Item = new ItemChoice("charm_temper", new[] { ChoiceRef.Creature(1), ChoiceRef.Creature(2) }, GameTime.FromTurns(3));
            w.Log.Add(new LogLine(GameTime.FromTurns(1), "첫 줄", LogCategory.System));
            return w;
        }

        /// <summary>SaveCodec.Encode → Decode; asserts the load succeeded.</summary>
        internal static World Reload(World w)
        {
            LoadResult r = SaveCodec.Decode(SaveCodec.Encode(w), Db, DefaultRules);
            Assert.IsTrue(r.Ok, "load failed: " + r.Error + " " + r.Message);
            Assert.AreEqual(SaveCodec.Version, r.FoundVersion);
            return r.World;
        }

        /// <summary>A loaded session (FromWorld + Start), as GameHost.ContinueRun does.</summary>
        internal static GameSession ReloadSession(GameSession s)
        {
            GameSession loaded = GameSession.FromWorld(Reload(s.World));
            loaded.Start();
            return loaded;
        }

        /// <summary>The world JSON wrapped as a v1 save.</summary>
        internal static string SaveText(JsonValue world) =>
            JsonWriter.Write(new JsonObjectBuilder().Add("saveVersion", 1).Add("gameVersion", GameInfo.Version).Add("world", world).Build());

        internal static List<T> Of<T>(IReadOnlyList<GameEvent> events) where T : GameEvent
        {
            var list = new List<T>();
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] is T t) list.Add(t);
            }
            return list;
        }

        /// <summary>A save of <paramref name="w"/> edited at a path inside "world" (JsonEdit paths).</summary>
        internal static string EditedSave(World w, string worldPath, string rawValue) =>
            JsonEdit.Set(SaveCodec.Encode(w), "world." + worldPath, rawValue);

        internal static string RemovedSave(World w, string worldPath) => JsonEdit.Remove(SaveCodec.Encode(w), "world." + worldPath);

        internal static LoadResult Load(string json) => SaveCodec.Decode(json, Db, DefaultRules);

        internal static void AssertCorrupt(string json, string tag)
        {
            LoadResult r = Load(json);
            Assert.IsFalse(r.Ok, tag + ": must not load");
            Assert.AreEqual(LoadError.Corrupt, r.Error, tag + ": " + r.Message);
            Assert.IsNull(r.World, tag);
            Assert.IsNotNull(r.Message, tag);
        }

        /// <summary>Hero on the down stairs, then Descend (internal setter, AD-21: walking there is not the point).</summary>
        internal static StepResult DescendNow(GameHost h)
        {
            World w = h.Session.World;
            w.Hero.Pos = w.Floor.StairsDown.Value;
            StepResult r = h.Submit(Command.Descend());
            Assert.IsTrue(r.Accepted, "descend from floor " + w.Floor.Number + ": " + r.Reject);
            return r;
        }
    }
}
