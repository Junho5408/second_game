using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Save.SaveFixtures;

namespace SpiritDepths.Tests.Save
{
    /// <summary>
    /// IC-14b WorldDecoder: Encode(Decode(Encode(w))) == Encode(w) for a world where every DS-20 field is set and for each
    /// single-field mutation of it, plus the review 005 W7 leaf values asserted on the decoded objects (an encoder writing a
    /// constant and a decoder reading it would pass the Encode-only comparison).
    /// </summary>
    public class WorldDecoderTests
    {
        private static string Enc(World w) => WorldJson.Encode(w);

        [Test]
        public void IC14b_RichWorldRoundTrips()
        {
            World w = Rich();
            Assert.AreEqual(Enc(w), Enc(Reload(w)));
        }

        [Test]
        public void IC14b_BlankWorldRoundTrips()
        {
            World w = Blank(3);
            World back = Reload(w);
            Assert.AreEqual(Enc(w), Enc(back));
            Assert.IsNull(back.Floor);
            Assert.AreEqual(0, back.Creatures.Count);
            Assert.IsNull(back.Hero);
        }

        [TestCase("sparknut", 1u)]
        [TestCase("puddlit", 42u)]
        [TestCase("frostbun", 4000000000u)]
        public void IC14b_NewRunWorldRoundTrips(string starter, uint seed)
        {
            GameSession s = GameSession.NewRun(Db, seed, starter, DefaultRules);
            World back = Reload(s.World);
            Assert.AreEqual(s.Fingerprint(), Enc(back));
            Assert.AreEqual(seed, back.Run.Seed);
        }

        [Test]
        public void IC14b_NullableValuesRoundTrip()
        {
            // review 021 W-01: run.cause, gen.specialDeck, ITEMDECKS category and rooms[].type may be null.
            World w = Rich();
            w.Run.DeathCause = null;
            w.Gen.SpecialRoomDeck = null;
            w.Gen.GenDecks.Category = null;
            w.DropDecks.Category = null;
            w.Floor.Diagnostics = Diagnostics(new RoomInfo(1, 1, 5, 4, null, RoomRole.Secret), RichPlacement);
            w.Floor.SpawnDeck = null;
            w.Floor.StairsDown = null;
            w.Pending.Item = null;
            w.LastHeroTargetId = null;
            w.Party.FocusId = null;
            World back = Reload(w);
            Assert.AreEqual(Enc(w), Enc(back));
            Assert.IsNull(back.Gen.SpecialRoomDeck);
            Assert.IsNull(back.Gen.GenDecks.Category);
            Assert.IsNull(back.Floor.Diagnostics.Rooms[0].RoomTypeId);
        }

        [Test]
        public void IC14b_W7_LeafValuesOfTheDecodedWorld()
        {
            World w = Rich();
            // Leaf values that differ between x and y, between slots and from the defaults.
            w.Floor.Arrival = new Pos(1, 2);
            w.Floor.RemoveTrap(new Pos(4, 4));
            w.Floor.AddTrap(new Pos(3, 4), "trap_bog", false);
            w.Floor.BossStairsCell = new Pos(4, 1);
            w.Run.SetFinalAllies(new[] { "clodpup", "puddlit" });
            w.Run.DeathCause = "그을음";
            w.Pending.Item = new ItemChoice("charm_temper", new[] { ChoiceRef.Creature(2), ChoiceRef.Creature(1) }, GameTime.FromTurns(3));
            w.Get(3).FleeUntil = GameTime.FromTurns(11);
            w.Get(3).DazeImmuneFrom = GameTime.FromDouble(2.5); // set when a daze ends: never after now (DS-20 값 범위)
            w.Get(3).TraitFleeUsed = true;
            w.Get(3).ForcedMoveId = "snow_lull";
            w.Get(3).InvestigateWaits = 2;
            w.Get(3).Ai = WildAiState.Hunting;
            w.Get(1).KnotId = "nimble_knot";
            w.Get(1).PermHp = 5;
            w.Get(1).PermAtk = 6;
            w.Get(1).PermDef = 7;
            w.Get(4).Hp = 2;
            w.Progress.Below(10);

            World b = Reload(w);

            Assert.AreEqual(new Pos(1, 2), b.Floor.Arrival);
            Assert.AreEqual(new Pos(5, 1), b.Floor.StairsDown);
            Assert.AreEqual(new Pos(4, 1), b.Floor.BossStairsCell);
            Assert.AreEqual(1, b.Floor.Traps.Count);
            Assert.AreEqual(new Pos(3, 4), b.Floor.Traps[0].Cell);
            Assert.AreEqual("trap_bog", b.Floor.Traps[0].TrapId);
            Assert.IsFalse(b.Floor.Traps[0].Hidden);
            Assert.AreEqual(new Pos(2, 3), b.Floor.Piles[0].Cell);
            Assert.AreEqual("glow_fruit", b.Floor.Piles[0].Stacks[0].ItemId);
            Assert.AreEqual(2, b.Floor.Piles[0].Stacks[0].Count);
            Assert.AreEqual(new Pos(2, 3), b.Floor.Diagnostics.Placements[0].Cell);
            Assert.AreEqual(PlacementSource.Fruit, b.Floor.Diagnostics.Placements[0].Source);
            Assert.IsTrue(b.Floor.IsRemembered(new Pos(2, 3)));
            Assert.IsFalse(b.Floor.IsRemembered(new Pos(3, 2)));
            Assert.AreEqual(Tile.Door, b.Floor.Grid[new Pos(3, 1)]);
            Assert.AreEqual(Tile.Water, b.Floor.Grid[new Pos(1, 4)]);

            Assert.AreEqual(w.Progress.Core.State, b.Progress.Core.State);
            Assert.AreEqual(w.Progress.Core.Inc, b.Progress.Core.Inc, "progress.inc");
            Assert.AreEqual(Seeds.Create(7, StreamKind.Progress).Inc, b.Progress.Core.Inc);
            Assert.AreEqual(StreamKind.Progress, b.Progress.Kind);

            StatOverride o = b.Get(2).Override;
            CollectionAssert.AreEqual(new int?[] { 11, 22, 33, 44 }, new[] { o.Hp, o.Atk, o.Def, o.Agi }, "override slot order");
            CollectionAssert.AreEqual(new[] { "charm_map" }, b.Identify.IdentifiedIds);
            Assert.AreEqual("red", b.Identify.AssignedName["dew_heal"]);
            CollectionAssert.AreEqual(new[] { "clodpup", "puddlit" }, b.Run.FinalAllySpeciesIds);
            Assert.AreEqual("그을음", b.Run.DeathCause);
            Assert.AreEqual(2, b.Run.MaxFloorReached);
            CollectionAssert.AreEqual(new[] { ChoiceRef.Creature(2), ChoiceRef.Creature(1) }, b.Pending.Item.Candidates,
                "candidate creature id");
            Assert.AreEqual("charm_temper", b.Pending.Item.ItemId);
            Assert.AreEqual(GameTime.FromTurns(3), b.Pending.Item.ReadAt);
            Assert.AreEqual(1, b.Pending.LearnQueue.Count);
            Assert.AreEqual(1, b.Pending.LearnQueue[0].MemberId);
            Assert.AreEqual("cinder_nip", b.Pending.LearnQueue[0].MoveId);

            Creature wild = b.Get(3);
            Assert.AreEqual(new Pos(4, 3), wild.Pos, "pos y");
            Assert.AreEqual(new Pos(2, 2), wild.AiGoal);
            Assert.AreEqual(new Pos(3, 2), wild.LastSeen);
            Assert.AreEqual(GameTime.FromTurns(11), wild.FleeUntil);
            Assert.AreEqual(GameTime.FromDouble(2.5), wild.DazeImmuneFrom);
            Assert.IsTrue(wild.TraitFleeUsed);
            Assert.AreEqual("snow_lull", wild.ForcedMoveId);
            Assert.AreEqual(2, wild.InvestigateWaits);
            Assert.AreEqual(WildAiState.Hunting, wild.Ai);
            Assert.AreEqual(GameTime.FromTurns(6), wild.CooldownReadyAt("snow_lull"));
            Assert.AreEqual("slowed", wild.Statuses[0].StatusId);
            Assert.AreEqual(GameTime.FromTurns(2), wild.Statuses[0].AppliedAt);
            Assert.AreEqual(4, wild.Statuses[0].Duration);
            Assert.AreEqual(Side.Wild, wild.Side);
            Creature hero = b.Get(1);
            Assert.AreEqual("nimble_knot", hero.KnotId);
            CollectionAssert.AreEqual(new[] { 5, 6, 7 }, new[] { hero.PermHp, hero.PermAtk, hero.PermDef });
            Assert.AreEqual(12, hero.Exp);
            Assert.AreEqual(3, hero.Level);
            Assert.AreEqual(2, b.Get(4).Hp);
            Assert.AreEqual(new Pos(5, 2), b.Get(4).Pos);

            Assert.AreEqual(1, b.Party.HeroId);
            CollectionAssert.AreEqual(new[] { 2, 4 }, new[] { b.Allies[0].Id, b.Allies[1].Id });
            Assert.AreEqual(PartyMode.Fight, b.Party.Mode);
            Assert.AreEqual(3, b.Party.FocusId);
            Assert.AreEqual(1, b.Party.FocusUnseenTurns);
            Assert.AreEqual(3, b.LastHeroTargetId);
            Assert.AreEqual(400, b.Light);
            Assert.AreEqual(5, b.NextCreatureIdPeek);
            Assert.AreEqual("첫 줄", b.Log.Lines[0].Text);
            Assert.AreEqual(LogCategory.System, b.Log.Lines[0].Category);
        }

        [Test]
        public void IC14b_W7_ItemKindCandidatesOfTheDecodedWorld()
        {
            // The appraisal charm's candidates are item kinds (bag-slot order); the leaf ids and their order come back.
            World w = Rich();
            w.Pending.Item = new ItemChoice("charm_identify", new[] { ChoiceRef.ItemKind("glow_fruit"), ChoiceRef.ItemKind("dew_heal") },
                GameTime.FromTurns(3));
            World b = Reload(w);
            Assert.AreEqual("charm_identify", b.Pending.Item.ItemId);
            CollectionAssert.AreEqual(new[] { ChoiceRef.ItemKind("glow_fruit"), ChoiceRef.ItemKind("dew_heal") }, b.Pending.Item.Candidates);
        }

        [Test]
        public void IC14b_PartyRecruitOrderIsRestored()
        {
            World w = Rich();
            w.RestoreParty(1, new[] { 4, 2 });
            World b = Reload(w);
            CollectionAssert.AreEqual(new[] { 4, 2 }, new[] { b.Allies[0].Id, b.Allies[1].Id });
        }

        [Test]
        public void IC14b_NextCreatureIdIsTheStoredValue()
        {
            World w = Rich();
            w.SetNextCreatureId(10);
            World b = Reload(w);
            Assert.AreEqual(10, b.NextCreatureIdPeek);
            Creature c = Put(b, "clodpup", 1, Side.Wild, 3, 3);
            Assert.AreEqual(10, c.Id, "new creatures continue at the saved id");
        }

        [Test]
        public void AD43_CreatureIndexAndCachesAreValidAfterDecode()
        {
            World b = Reload(Rich());
            Assert.IsTrue(b.CreatureIndexActiveForTests, "index built for the decoded floor");
            int before = b.CreatureIndexHitsForTests;
            Assert.AreEqual(1, b.CreatureAt(new Pos(1, 1)).Id);
            Assert.AreEqual(2, b.CreatureAt(new Pos(2, 1)).Id);
            Assert.AreEqual(3, b.CreatureAt(new Pos(4, 3)).Id);
            Assert.AreEqual(4, b.CreatureAt(new Pos(5, 2)).Id);
            Assert.IsNull(b.CreatureAt(new Pos(3, 3)));
            Assert.AreEqual(5, unchecked(b.CreatureIndexHitsForTests - before), "answered from the index");

            // Moving a decoded creature keeps the index right (the index is the live one, not a stale copy).
            b.Get(3).Pos = new Pos(3, 3);
            Assert.AreEqual(3, b.CreatureAt(new Pos(3, 3)).Id);
            Assert.IsNull(b.CreatureAt(new Pos(4, 3)));
            // Vision cache starts empty and answers like the original world.
            World w = Rich();
            Assert.AreEqual(w.IsPartyVisible(new Pos(3, 3)), Reload(Rich()).IsPartyVisible(new Pos(3, 3)));
        }

        [Test]
        public void IC14b_DecodedSessionPlaysLikeTheOriginal()
        {
            // A generated floor with wilds: same commands → same fingerprints (vision, index, AI memory all restored).
            GameSession a = GameSession.NewRun(Db, 11, "puddlit", DefaultRules);
            GameSession b = ReloadSession(a);
            Assert.AreEqual(a.Fingerprint(), b.Fingerprint());
            Dir[] dirs = { Dir.E, Dir.S, Dir.W, Dir.N, Dir.SE, Dir.NW };
            for (int i = 0; i < 30; i++)
            {
                Command c = i % 7 == 6 ? Command.Wait() : Command.Move(dirs[i % dirs.Length]);
                StepResult ra = a.Submit(c);
                StepResult rb = b.Submit(c);
                Assert.AreEqual(ra.Accepted, rb.Accepted, "command " + i);
                Assert.AreEqual(a.Fingerprint(), b.Fingerprint(), "after command " + i);
            }
        }

        // ---- every field: mutate → the encoding changes and the mutated world round-trips ----

        private static RngStream OwnStream() => new RngStream(StreamKind.Gen, Seeds.Create(99, StreamKind.Gen));

        private static void Tweak(Deck d, int remainingDelta, int drawsDelta, int refillsDelta)
        {
            var remaining = new List<int>();
            foreach (DeckCard c in d.Cards) remaining.Add(c.Remaining);
            remaining[remaining.Count - 1] += remainingDelta;
            d.Restore(remaining, d.DrawCount + drawsDelta, d.RefillCount + refillsDelta);
        }

        /// <summary>Rich() at a later time <paramref name="t"/>: now, the event clock, every creature's next action and the
        /// wild's cooldown and status move with it, so every DS-20 time range still holds.</summary>
        private static void ShiftClock(World w, GameTime t)
        {
            w.SetNow(t);
            w.SetTimeEventsDoneAt(t);
            foreach (Creature c in w.Creatures) c.NextTime = t;
            Creature wild = w.Get(3);
            wild.SetCooldown("snow_lull", t + GameTime.FromTurns(3));
            wild.Statuses[0].AppliedAt = t;
        }

        private static void RelogFirst(World w, GameTime t, string text, LogCategory c)
        {
            w.Log.Clear();
            w.Log.Add(new LogLine(t, text, c));
        }

        /// <summary>One mutation per DS-20 field (the WorldJsonTests table, on real content ids, plus the P08/P09/AI fields).</summary>
        private static readonly IReadOnlyDictionary<string, Action<World>> Mutations = new Dictionary<string, Action<World>>
        {
            { "run.seed", w => w.Run.Seed = 8 },
            { "run.starter", w => w.Run.StarterId = "puddlit" },
            { "run.result", w => w.Run.Result = RunResult.Defeat },
            { "run.result.victory", w => w.Run.Result = RunResult.Victory },
            { "run.cause", w => w.Run.DeathCause = "그을음" },
            { "run.maxFloor", w => w.Run.MaxFloorReached = 3 },
            { "run.finalAllies", w => w.Run.SetFinalAllies(new[] { "clodpup", "puddlit" }) },
            { "now", w =>
            {
                // Not later than the creatures' next action (R-2); the event clock and the pending charm's readAt are never
                // after now (DS-20 값 범위), so they move with it.
                GameTime t = GameTime.FromDouble(2.75);
                w.SetNow(t);
                w.SetTimeEventsDoneAt(t);
                w.Pending.Item = new ItemChoice("charm_temper", new[] { ChoiceRef.Creature(1), ChoiceRef.Creature(2) }, t);
            } },
            { "timeEventsDoneAt", w => w.SetTimeEventsDoneAt(GameTime.FromTurns(2)) },
            { "nextCreatureId", w => w.SetNextCreatureId(10) },
            { "progress", w => w.Progress.Below(10) },
            { "progress.inc", w => w.Progress = new RngStream(StreamKind.Progress, new Pcg32(w.Progress.Core.State, w.Progress.Core.Inc + 2)) },
            { "light", w => w.SetLight(399) },
            { "lastHeroTarget", w => w.LastHeroTargetId = null },
            { "party.allies", w => w.RestoreParty(1, new[] { 4, 2 }) },
            { "party.mode", w => w.Party.Mode = PartyMode.Hold },
            { "party.focus", w => w.Party.FocusId = null },
            { "party.focusUnseen", w => w.Party.FocusUnseenTurns = 2 },
            { "bag.item", w => w.Bag.Add("small_glow_fruit", 1, 20) },
            { "bag.count", w => w.Bag.RemoveAt(0, 1) },
            { "bag.last", w => w.Bag.SetSlot(Bag.Slots - 1, "bond_ribbon", 2) },
            { "identify.assigned", w => w.Identify.Assign("dew_heal", "blue") },
            { "identify.identified", w => w.Identify.Identify("dew_heal") },
            { "gen.roomDecks", w => w.Gen.RoomDecks["moss"].Draw(OwnStream()) },
            { "gen.roomDecks.remaining", w => Tweak(w.Gen.RoomDecks["moss"], -1, 1, 0) },
            { "gen.specialDeck", w => w.Gen.SpecialRoomDeck = null },
            { "gen.specialDeck.refills", w => w.Gen.SpecialRoomDeck.Draw(OwnStream()) },
            { "gen.trapDecks", w => w.Gen.SetTrapDeck("kiln", MakeDeck("trap_bog")) },
            { "gen.genDecks.category", w => w.Gen.GenDecks.Category.Draw(OwnStream()) },
            { "gen.genDecks.kinds", w => w.Gen.GenDecks.SetKind(ItemCategory.Charm, MakeDeck("charm_map")) },
            { "gen.genDecks.kinds.draws", w => w.Gen.GenDecks.Kinds[ItemCategory.Dew].Draw(OwnStream()) },
            { "gen.guarantees", w => w.Gen.SetGuarantee(0, "bond_ribbon", 1) },
            { "gen.lampFloor", w => w.Gen.LampFloor = 4 },
            { "gen.lampPlaced", w => w.Gen.LampPlaced = true },
            { "dropDecks.category", w => w.DropDecks.Category.Draw(OwnStream()) },
            { "dropDecks.kinds", w => w.DropDecks.SetKind(ItemCategory.Charm, null) },
            { "dropDecks.kinds.refills", w => Tweak(w.DropDecks.Kinds[ItemCategory.Charm], 0, 1, 1) },
            { "pending.learnQueue", w => w.Pending.EnqueueLearn(new LearnRequest(2, "mud_toss")) },
            { "pending.learnWaiting", w => w.Pending.LearnWaiting = true },
            { "pending.item", w => w.Pending.Item = null },
            { "pending.item.readAt", w => w.Pending.Item = new ItemChoice("charm_temper",
                new[] { ChoiceRef.Creature(1), ChoiceRef.Creature(2) }, GameTime.FromDouble(2.5)) },
            { "pending.item.candidates", w => w.Pending.Item = new ItemChoice("charm_temper",
                new[] { ChoiceRef.Creature(1), ChoiceRef.Creature(4) }, GameTime.FromTurns(3)) },
            // Item-kind candidates come with the appraisal charm only (review 012 W-7: the effect must take the choice).
            { "pending.item.item", w => w.Pending.Item = new ItemChoice("charm_identify",
                new[] { ChoiceRef.ItemKind("dew_heal"), ChoiceRef.ItemKind("glow_fruit") }, GameTime.FromTurns(3)) },
            { "pending.learnQueue.member", w =>
            {
                w.Pending.ClearLearnQueue();
                w.Pending.EnqueueLearn(new LearnRequest(2, "cinder_nip"));
            } },
            { "pending.learnQueue.move", w =>
            {
                w.Pending.ClearLearnQueue();
                w.Pending.EnqueueLearn(new LearnRequest(1, "hearth_glow"));
            } },
            { "floor.number", w => w.Floor.Number = 2 },
            { "floor.region", w => w.Floor.RegionId = "kiln" },
            { "floor.kind", w => w.Floor.Kind = FloorKind.Boss },
            { "floor.testRoom", w => w.Floor.IsTestRoom = true },
            { "floor.tiles", w => w.Floor.Grid.SetTile(new Pos(2, 2), Tile.Ash) },
            { "floor.tiles.all", w =>
            {
                Tile[] all = { Tile.ShortGrass, Tile.StairsUp, Tile.StairsDown, Tile.SecretDoor, Tile.Spring, Tile.SpringDry };
                for (int i = 0; i < all.Length; i++) w.Floor.Grid.SetTile(new Pos(i + 1, 0), all[i]);
            } },
            { "floor.remembered", w => w.Floor.SetRemembered(new Pos(1, 1), true) },
            { "floor.rememberedItems", w => w.Floor.SetRememberedTopItem(new Pos(2, 3), null) },
            { "floor.rememberedItems.item", w => w.Floor.SetRememberedTopItem(new Pos(2, 3), "dew_heal") },
            { "floor.traps", w => w.Floor.AddTrap(new Pos(1, 2), "trap_bog", false) },
            { "floor.traps.trap", w => w.Floor.TrapAt(new Pos(4, 4)).TrapId = "trap_bog" },
            { "floor.traps.hidden", w => w.Floor.TrapAt(new Pos(4, 4)).Hidden = false },
            { "floor.traps.y", w =>
            {
                w.Floor.RemoveTrap(new Pos(4, 4));
                w.Floor.AddTrap(new Pos(4, 2), "trap_spike", true);
            } },
            { "floor.piles", w => w.Floor.PutItem(new Pos(2, 3), "dew_heal", 1) },
            { "floor.piles.count", w => w.Floor.PutItem(new Pos(2, 3), "glow_fruit", 1) },
            { "floor.piles.item", w =>
            {
                w.Floor.TakeTopItem(new Pos(2, 3), 2);
                w.Floor.PutItem(new Pos(2, 3), "dew_heal", 2);
            } },
            { "floor.piles.y", w =>
            {
                w.Floor.TakeTopItem(new Pos(2, 3), 2);
                w.Floor.PutItem(new Pos(2, 2), "glow_fruit", 2);
            } },
            { "floor.arrival", w => w.Floor.Arrival = new Pos(2, 2) },
            { "floor.stairsDown", w => w.Floor.StairsDown = null },
            { "floor.bossStairs", w => w.Floor.BossStairsCell = new Pos(3, 3) },
            { "floor.spawnDeck", w => w.Floor.SpawnDeck.Draw(OwnStream()) },
            { "floor.spawnDeck.null", w => w.Floor.SpawnDeck = null },
            { "floor.spawnDeck.remaining", w => Tweak(w.Floor.SpawnDeck, -1, 1, 0) },
            { "floor.spawnDeck.draws", w => Tweak(w.Floor.SpawnDeck, -2, 2, 0) },
            { "floor.spawnDeck.refills", w => Tweak(w.Floor.SpawnDeck, 0, 3, 1) },
            { "floor.initialWilds", w => w.Floor.InitialWildCount = 4 },
            { "floor.arrivalTime", w => w.Floor.ArrivalTime = GameTime.FromTurns(2) },
            { "floor.respawn", w => w.Floor.RespawnEnabled = false },
            { "floor.respawnsDone", w =>
            {
                // DS-20 값 범위: at most one respawn per check time since arrival — move the clock past the first check
                // (arrival 1.5 → checks at 2 + k × respawnInterval).
                ShiftClock(w, GameTime.FromTurns(2 + Db.Balance.Get("respawnInterval")));
                w.Floor.RespawnsDone = 1;
            } },
            { "floor.diagnostics.attempts", w => w.Floor.Diagnostics.Attempts = 3 },
            { "floor.diagnostics.rooms", w => w.Floor.Diagnostics.AddRoom(new RoomInfo(2, 2, 1, 1, null, RoomRole.Secret)) },
            { "floor.diagnostics.deckDraws", w => w.Floor.Diagnostics.SetDeckDraws("roomDeck", 2) },
            { "floor.diagnostics.deckDraws.key", w => w.Floor.Diagnostics.SetDeckDraws("genKind:dew", 4) },
            { "floor.diagnostics.secretExtraKnots", w => w.Floor.Diagnostics.SecretExtraKnots = 0 },
            { "floor.diagnostics.placements", w => w.Floor.Diagnostics.AddPlacement(new ItemPlacement(new Pos(1, 1), "dew_heal", PlacementSource.Random)) },
            { "floor.diagnostics.rooms.x", w => w.Floor.Diagnostics = Diagnostics(new RoomInfo(2, 1, 5, 4, "room_empty", RoomRole.Entrance), RichPlacement) },
            { "floor.diagnostics.rooms.y", w => w.Floor.Diagnostics = Diagnostics(new RoomInfo(1, 2, 5, 4, "room_empty", RoomRole.Entrance), RichPlacement) },
            { "floor.diagnostics.rooms.w", w => w.Floor.Diagnostics = Diagnostics(new RoomInfo(1, 1, 4, 4, "room_empty", RoomRole.Entrance), RichPlacement) },
            { "floor.diagnostics.rooms.h", w => w.Floor.Diagnostics = Diagnostics(new RoomInfo(1, 1, 5, 3, "room_empty", RoomRole.Entrance), RichPlacement) },
            { "floor.diagnostics.rooms.type", w => w.Floor.Diagnostics = Diagnostics(new RoomInfo(1, 1, 5, 4, "room_grass", RoomRole.Entrance), RichPlacement) },
            { "floor.diagnostics.rooms.role", w => w.Floor.Diagnostics = Diagnostics(new RoomInfo(1, 1, 5, 4, "room_empty", RoomRole.Exit), RichPlacement) },
            { "floor.diagnostics.placements.item", w => w.Floor.Diagnostics = Diagnostics(new RoomInfo(1, 1, 5, 4, "room_empty", RoomRole.Entrance),
                new ItemPlacement(new Pos(2, 3), "dew_heal", PlacementSource.Fruit)) },
            { "floor.diagnostics.placements.source", w => w.Floor.Diagnostics = Diagnostics(new RoomInfo(1, 1, 5, 4, "room_empty", RoomRole.Entrance),
                new ItemPlacement(new Pos(2, 3), "glow_fruit", PlacementSource.Lamp)) },
            { "floor.diagnostics.placements.y", w => w.Floor.Diagnostics = Diagnostics(new RoomInfo(1, 1, 5, 4, "room_empty", RoomRole.Entrance),
                new ItemPlacement(new Pos(2, 4), "glow_fruit", PlacementSource.Fruit)) },
            { "creature.add", w => Put(w, "diverbug", 1, Side.Wild, 5, 4) },
            { "creature.remove", w =>
            {
                // As CombatRules does: the focus is released, lastHeroTarget keeps the gone id (MoveUse never clears it).
                w.RemoveCreature(w.Get(3), RemovalReason.Fainted);
                w.Party.FocusId = null;
            } },
            { "creature.species", w => w.Get(3).SpeciesId = "diverbug" },
            { "creature.boss", w =>
            {
                w.Get(3).IsBoss = true;
                w.Get(3).BossPhase = 1; // a boss is always in a phase (DS-20 값 범위)
            } },
            { "creature.summon", w => w.Get(3).IsSummon = true },
            { "creature.element", w => w.Get(3).ElementId = "fire" },
            { "creature.level", w => w.Get(3).Level = 3 },
            { "creature.exp", w => w.Get(1).Exp = 13 },
            { "creature.hp", w => w.Get(3).Hp = 1 },
            { "creature.hp.zero", w => w.Get(4).Hp = 0 },
            { "creature.x", w => w.Get(3).Pos = new Pos(5, 3) },
            { "creature.y", w => w.Get(3).Pos = new Pos(4, 2) },
            { "creature.next", w => w.Get(3).NextTime = GameTime.FromTurns(4) },
            { "creature.perm.hp", w => w.Get(1).PermHp = 1 },
            { "creature.perm.atk", w => w.Get(1).PermAtk = 1 },
            { "creature.perm.def", w => w.Get(1).PermDef = 1 },
            { "creature.knot", w => w.Get(1).KnotId = "nimble_knot" },
            { "creature.moves", w => w.Get(1).SetMoveSlot(2, "mud_toss") },
            { "creature.cooldowns", w => w.Get(1).SetCooldown("spark_flick", GameTime.FromTurns(4)) },
            { "creature.cooldowns.readyAt", w => w.Get(3).SetCooldown("snow_lull", GameTime.FromTurns(8)) },
            { "creature.statuses", w => w.Get(1).AddStatus(new StatusInstance("burn", GameTime.FromTurns(3), 2, 0)) },
            { "creature.statuses.id", w => w.Get(3).Statuses[0].StatusId = "icebound" },
            { "creature.statuses.dur", w => w.Get(3).Statuses[0].Duration = 5 },
            { "creature.statuses.at", w => w.Get(3).Statuses[0].AppliedAt = GameTime.FromTurns(1) },
            { "creature.statuses.actions", w => w.Get(3).Statuses[0].ActionsLeft = 1 },
            { "creature.dazeImmuneFrom", w => w.Get(1).DazeImmuneFrom = GameTime.FromTurns(2) },
            { "creature.override", w => w.Get(3).Override = new StatOverride(null, 20, null, null) },
            { "creature.override.slot3", w => w.Get(2).Override = new StatOverride(11, 22, 33, 45) },
            { "creature.bossPhase", w =>
            {
                // Only a boss has a phase, and phase 2 needs a species with two (DS-20 값 범위).
                Creature c = w.Get(3);
                c.SpeciesId = "moundmother";
                c.IsBoss = true;
                c.BossPhase = 2;
            } },
            { "creature.forcedMove", w => w.Get(3).ForcedMoveId = "mound_quake" },
            { "creature.ai", w => w.Get(3).Ai = WildAiState.Hunting },
            { "creature.aiGoal", w => w.Get(3).AiGoal = null },
            { "creature.lastSeen", w => w.Get(3).LastSeen = new Pos(1, 1) },
            { "creature.investigateWaits", w => w.Get(3).InvestigateWaits = 1 },
            { "creature.fleeUntil", w => w.Get(3).FleeUntil = GameTime.FromTurns(11) },
            { "creature.traitFleeUsed", w => w.Get(3).TraitFleeUsed = true },
            { "log", w => w.Log.Add(new LogLine(GameTime.FromTurns(2), "둘째 줄", LogCategory.Combat)) },
            { "log.t", w => RelogFirst(w, GameTime.FromTurns(2), "첫 줄", LogCategory.System) },
            { "log.c", w => RelogFirst(w, GameTime.FromTurns(1), "첫 줄", LogCategory.Combat) },
            { "log.text", w => RelogFirst(w, GameTime.FromTurns(1), "다른 \"줄\"\n", LogCategory.System) },
        };

        private static IEnumerable<string> MutationNames() => Mutations.Keys;

        [TestCaseSource(nameof(MutationNames))]
        public void IC14b_EveryFieldRoundTrips(string field)
        {
            World w = Rich();
            string before = Enc(w);
            Mutations[field](w);
            string mutated = Enc(w);
            Assert.AreNotEqual(before, mutated, field + " must change the encoding");
            Assert.AreEqual(mutated, Enc(Reload(w)), field + " must survive save → load");
        }
    }
}
