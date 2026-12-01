using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.State
{
    public class WorldTests
    {
        [Test]
        public void IC07_CreateBlankDefaults()
        {
            World w = StateFixtures.Blank(seed: 42);
            Assert.AreEqual(42u, w.Run.Seed);
            Assert.AreEqual("sparknut", w.Run.StarterId);
            Assert.AreEqual(RunResult.None, w.Run.Result);
            Assert.IsFalse(w.Run.Ended);
            Assert.IsNull(w.Run.DeathCause);
            Assert.AreEqual(0, w.Run.FinalAllySpeciesIds.Count);
            Assert.AreEqual(GameTime.Zero, w.Now);
            Assert.AreEqual(GameTime.Zero, w.TimeEventsDoneAt);
            Pcg32 expected = Seeds.Create(42, StreamKind.Progress);
            Assert.AreEqual(StreamKind.Progress, w.Progress.Kind);
            Assert.AreEqual(expected.State, w.Progress.Core.State);
            Assert.AreEqual(expected.Inc, w.Progress.Core.Inc);
            Assert.IsNull(w.Floor);
            Assert.AreEqual(0, w.Creatures.Count);
            Assert.IsNull(w.Hero);
            Assert.AreEqual(Bag.Slots, w.Bag.FreeSlots);
            Assert.AreEqual(500, w.Light, "balance.lightStart");
            Assert.AreEqual(0, w.Identify.AssignedName.Count);
            Assert.AreEqual(0, w.Gen.RoomDecks.Count);
            Assert.IsNull(w.Gen.SpecialRoomDeck);
            Assert.IsNull(w.DropDecks.Category);
            Assert.IsFalse(w.Pending.Any);
            Assert.AreEqual(0, w.Pending.LearnQueue.Count);
            Assert.AreEqual(0, w.Log.Lines.Count);
            Assert.IsNull(w.LastHeroTargetId);
            Assert.AreEqual(1, w.NextCreatureIdPeek);
            Assert.AreEqual(PartyMode.Follow, w.Party.Mode);
            Assert.IsFalse(w.IsPartyVisible(new Pos(0, 0)));
            Assert.IsFalse(w.IsRemembered(new Pos(0, 0)));
        }

        [Test]
        public void IC07_CreateBlankRejectsUnknownStarter()
        {
            Assert.Throws<KeyNotFoundException>(() => World.CreateBlank(StateFixtures.Db, StateFixtures.FrozenBare(), 1, "nobody"));
            Assert.Throws<ArgumentNullException>(() => World.CreateBlank(null, StateFixtures.FrozenBare(), 1, "sparknut"));
        }

        [Test]
        public void IC07_AddCreatureAssignsIdsAndKeepsPartyLists()
        {
            World w = StateFixtures.WithRoom(9, 9);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            Creature ally1 = StateFixtures.Put(w, "clodpup", 1, Side.Ally, 2, 1);
            Creature wild = StateFixtures.Put(w, "frostcap", 1, Side.Wild, 5, 5);
            Creature ally2 = StateFixtures.Put(w, "puddlit", 1, Side.Ally, 3, 1);
            Assert.AreEqual(new[] { 1, 2, 3, 4 }, new[] { hero.Id, ally1.Id, wild.Id, ally2.Id });
            Assert.AreEqual(5, w.NextCreatureIdPeek);
            Assert.AreSame(hero, w.Hero);
            Assert.AreEqual(1, w.Party.HeroId);
            CollectionAssert.AreEqual(new[] { 2, 4 }, new List<int>(w.Party.AllyIds));
            CollectionAssert.AreEqual(new[] { ally1, ally2 }, new List<Creature>(w.Allies));
            CollectionAssert.AreEqual(new[] { hero, ally1, ally2 }, new List<Creature>(w.PartyOrder));
            CollectionAssert.AreEqual(new[] { hero, ally1, wild, ally2 }, new List<Creature>(w.Creatures));
            Assert.AreSame(wild, w.CreatureAt(new Pos(5, 5)));
            Assert.IsNull(w.CreatureAt(new Pos(6, 6)));
            Assert.AreSame(ally2, w.Get(4));
            Assert.IsNull(w.Get(99));
            Assert.Throws<InvalidOperationException>(() => StateFixtures.Put(w, "frostbun", 1, Side.Hero, 4, 4));
        }

        [Test]
        public void IC07_AddCreatureDefaults()
        {
            World w = StateFixtures.WithRoom(9, 9);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            Assert.AreEqual(20, hero.Hp, "HP defaults to max");
            Assert.AreEqual(20, hero.MaxHp);
            Assert.AreEqual("fire", hero.ElementId);
            Assert.AreEqual("hero", hero.BrainId);
            Assert.IsFalse(hero.IsBoss);
            Assert.AreEqual(0, hero.BossPhase);
            CollectionAssert.AreEqual(new[] { "spark_flick", null, null }, new List<string>(hero.MoveSlots), "R-021 moves at Lv1");

            Creature lv5 = StateFixtures.Put(w, "sparknut", 5, Side.Ally, 2, 1);
            CollectionAssert.AreEqual(new[] { "spark_flick", "cinder_nip", "hearth_glow" }, new List<string>(lv5.MoveSlots));
            Assert.AreEqual("ally", lv5.BrainId);

            // Evolved form: lineage list (sparknut 1·3·5 + hearthtail 9·11·13), level ≤ 11 → last 3.
            Creature evolved = StateFixtures.Put(w, "hearthtail", 11, Side.Wild, 3, 1);
            CollectionAssert.AreEqual(new[] { "hearth_glow", "ash_wave", "boulder_ram" }, new List<string>(evolved.MoveSlots));
            Assert.AreEqual("wild", evolved.BrainId);
            Assert.AreEqual(WildAiState.Wandering, evolved.Ai);

            // Boss: base stats, phase 1, all phase-1 moves, brain "boss".
            Creature boss = StateFixtures.Put(w, "moundmother", 5, Side.Wild, 5, 5);
            Assert.IsTrue(boss.IsBoss);
            Assert.AreEqual(1, boss.BossPhase);
            Assert.AreEqual("boss", boss.BrainId);
            Assert.AreEqual(180, boss.MaxHp, "boss uses base values, no wild correction");
            CollectionAssert.AreEqual(new[] { "mud_toss", "sludge_snare", "mound_quake" }, new List<string>(boss.MoveSlots));
        }

        [Test]
        public void IC07_CreatureInternalMutationApi()
        {
            World w = StateFixtures.WithRoom(9, 9);
            Creature c = w.AddCreature(new CreatureInit("clodpup", 4, Side.Wild, new Pos(4, 4), GameTime.FromTurns(3))
            {
                Hp = 5,
                MoveSlots = new[] { "mud_toss" },
                Ai = WildAiState.Sleeping,
                KnotId = "sturdy_knot",
                PermHp = 2,
            });
            Assert.AreEqual(5, c.Hp);
            Assert.AreEqual(GameTime.FromTurns(3), c.NextTime);
            CollectionAssert.AreEqual(new[] { "mud_toss", null, null }, new List<string>(c.MoveSlots));
            Assert.AreEqual(WildAiState.Sleeping, c.Ai);
            Assert.AreEqual("sturdy_knot", c.KnotId);
            c.SetMoveSlot(2, "clay_shell");
            Assert.AreEqual("clay_shell", c.MoveSlots[2]);
            Assert.Throws<ArgumentException>(() => c.SetMoveSlots(new[] { "a", "b", "c", "d" }));
            c.SetCooldown("mud_toss", GameTime.FromTurns(7));
            Assert.AreEqual(GameTime.FromTurns(7), c.CooldownReadyAt("mud_toss"));
            Assert.AreEqual(GameTime.Zero, c.CooldownReadyAt("clay_shell"));
            c.Pos = new Pos(5, 4);
            Assert.AreSame(c, w.CreatureAt(new Pos(5, 4)));
            Assert.Throws<KeyNotFoundException>(() => c.SpeciesId = "nobody");
            c.SpeciesId = "cairnhound";
            Assert.AreEqual("돌무지견", c.Species.Name);
        }

        [Test]
        public void IC07_RemoveCreatureUpdatesListsAndParty()
        {
            World w = StateFixtures.WithRoom(9, 9);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            Creature ally = StateFixtures.Put(w, "clodpup", 1, Side.Ally, 2, 1);
            Creature wild = StateFixtures.Put(w, "frostcap", 1, Side.Wild, 5, 5);
            w.RemoveCreature(ally, RemovalReason.Released);
            w.RemoveCreature(wild, RemovalReason.Fainted);
            CollectionAssert.AreEqual(new[] { hero }, new List<Creature>(w.Creatures));
            Assert.AreEqual(0, w.Party.AllyIds.Count);
            Assert.AreEqual(0, w.Allies.Count);
            Assert.IsNull(w.Get(ally.Id));
            Assert.AreEqual(4, w.NextCreatureIdPeek, "Ids are never reused");
            w.RemoveCreature(hero, RemovalReason.Fainted);
            Assert.IsNull(w.Hero);
            Assert.AreEqual(0, w.Party.HeroId);
        }

        [Test]
        public void IC07_SetSideKeepsPartyInSync()
        {
            World w = StateFixtures.WithRoom(9, 9);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            Creature a = StateFixtures.Put(w, "clodpup", 1, Side.Wild, 3, 3);
            Creature b = StateFixtures.Put(w, "frostcap", 1, Side.Wild, 4, 4);
            w.SetSide(b, Side.Ally);
            w.SetSide(a, Side.Ally);
            CollectionAssert.AreEqual(new[] { b.Id, a.Id }, new List<int>(w.Party.AllyIds), "recruit order");
            CollectionAssert.AreEqual(new[] { hero, b, a }, new List<Creature>(w.PartyOrder));
            w.SetSide(b, Side.Wild);
            CollectionAssert.AreEqual(new[] { a }, new List<Creature>(w.Allies));
            Assert.Throws<InvalidOperationException>(() => w.SetSide(a, Side.Hero));
        }

        [Test]
        public void IC07_BrainIdFollowsSideAndBossFlag()
        {
            // Review R1: the brain is derived from Side/IsBoss (not saved, DS-20), so it must never go stale.
            World w = StateFixtures.WithRoom(9, 9);
            StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            Creature a = StateFixtures.Put(w, "clodpup", 1, Side.Wild, 3, 3);
            Creature boss = StateFixtures.Put(w, "moundmother", 5, Side.Wild, 6, 6);
            Assert.AreEqual("wild", a.BrainId);
            w.SetSide(a, Side.Ally); // recruit
            Assert.AreEqual("ally", a.BrainId);
            w.SetSide(a, Side.Wild); // release
            Assert.AreEqual("wild", a.BrainId);
            Assert.AreEqual("boss", boss.BrainId);
            a.IsBoss = true;
            Assert.AreEqual("boss", a.BrainId);
        }

        [Test]
        public void IC07_DirectPartyMutationKeepsWorldListsAndVisionInSync()
        {
            // Review W1: Party's internal mutators must not desync World.Allies/PartyOrder or party vision.
            World w = StateFixtures.WithRoom(9, 3);
            for (int y = 1; y <= 3; y++) w.Floor.Grid.SetTile(new Pos(5, y), Tile.Wall);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 2);
            Creature a = StateFixtures.Put(w, "clodpup", 1, Side.Ally, 2, 2);
            Creature b = StateFixtures.Put(w, "frostcap", 1, Side.Ally, 9, 2);
            Assert.IsTrue(w.IsPartyVisible(new Pos(8, 1)), "b sees beyond the wall");
            w.Party.RemoveAlly(b.Id);
            CollectionAssert.AreEqual(new[] { a }, new List<Creature>(w.Allies));
            CollectionAssert.AreEqual(new[] { hero, a }, new List<Creature>(w.PartyOrder));
            Assert.IsFalse(w.IsPartyVisible(new Pos(8, 1)), "removed ally no longer feeds party vision");
        }

        [Test]
        public void IC07_RestorePartySetsHeroAndRecruitOrder()
        {
            // Review W1: the save decoder (P10) restores a recruit order that differs from Id order.
            World w = StateFixtures.WithRoom(9, 9);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            Creature a = StateFixtures.Put(w, "clodpup", 1, Side.Ally, 2, 1);
            Creature b = StateFixtures.Put(w, "frostcap", 1, Side.Ally, 3, 1);
            w.RestoreParty(hero.Id, new[] { b.Id, a.Id });
            CollectionAssert.AreEqual(new[] { b.Id, a.Id }, new List<int>(w.Party.AllyIds));
            CollectionAssert.AreEqual(new[] { hero, b, a }, new List<Creature>(w.PartyOrder));
            Assert.Throws<ArgumentException>(() => w.RestoreParty(hero.Id, new[] { 99 }), "unknown creature");
            Assert.Throws<ArgumentException>(() => w.RestoreParty(a.Id, new[] { b.Id }), "hero id must be a hero-side creature");
            Assert.Throws<ArgumentException>(() => w.RestoreParty(hero.Id, new[] { b.Id }), "every ally-side creature must be listed");
        }

        [Test]
        public void IC07_TimeLightAndEvents()
        {
            World w = StateFixtures.Blank();
            w.SetNow(GameTime.FromDouble(2.5));
            w.SetTimeEventsDoneAt(GameTime.FromTurns(2));
            w.SetLight(123);
            Assert.AreEqual(GameTime.FromDouble(2.5), w.Now);
            Assert.AreEqual(GameTime.FromTurns(2), w.TimeEventsDoneAt);
            Assert.AreEqual(123, w.Light);
            w.Emit(new VisionChangedEvent(w.Now));
            w.Emit(new LogLineEvent(w.Now, "x", LogCategory.System));
            Assert.AreEqual(2, w.PendingEvents.Count);
            List<GameEvent> taken = w.TakeEvents();
            Assert.AreEqual(EventKind.VisionChanged, taken[0].Kind);
            Assert.AreEqual(EventKind.LogLine, taken[1].Kind);
            Assert.AreEqual(0, w.PendingEvents.Count);
        }

        [Test]
        public void R004_WorldVisionClosedDoorAndOccupiedDoor()
        {
            // Corridor: hero (1,1) | door (4,1) | wild (6,1).
            World w = StateFixtures.WithRoom(7, 1);
            w.Floor.Grid.SetTile(new Pos(4, 1), Tile.Door);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            Creature wild = StateFixtures.Put(w, "clodpup", 1, Side.Wild, 6, 1);
            Assert.IsTrue(w.IsPartyVisible(new Pos(4, 1)), "the door itself is visible");
            Assert.IsFalse(w.IsPartyVisible(new Pos(6, 1)));
            Assert.IsFalse(w.Sees(hero, wild));
            Assert.IsFalse(w.Sees(wild, hero), "AD-14: judged by the party member's view");

            hero.Pos = new Pos(4, 1); // standing on the door opens it
            Assert.IsTrue(w.IsPartyVisible(new Pos(6, 1)));
            Assert.IsTrue(w.Sees(wild, hero));

            hero.Pos = new Pos(3, 1);
            Assert.IsFalse(w.IsPartyVisible(new Pos(6, 1)), "door closes when empty (cache invalidated)");

            // A wild standing in the doorway also keeps it open.
            wild.Pos = new Pos(4, 1);
            Assert.IsTrue(w.IsPartyVisible(new Pos(6, 1)));
            wild.Pos = new Pos(5, 1);
            Assert.IsFalse(w.IsPartyVisible(new Pos(6, 1)));
        }

        [Test]
        public void F003_AC05_WorldPartyVisionRadiusBoundary()
        {
            // Review R5: the world's vision radius comes from balance.sightRadiusSq (72). Room(21,21), hero (11,11).
            World w = StateFixtures.WithRoom(21, 21);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 11, 11);
            Assert.IsTrue(w.IsPartyVisible(new Pos(19, 11)), "(19,11) d²=64");
            Assert.IsTrue(w.IsPartyVisible(new Pos(17, 17)), "(17,17) d²=72");
            Assert.IsTrue(w.IsPartyVisible(new Pos(18, 15)), "(18,15) d²=65");
            Assert.IsFalse(w.IsPartyVisible(new Pos(18, 16)), "(18,16) d²=74");
            Assert.IsFalse(w.IsPartyVisible(new Pos(20, 11)), "(20,11) d²=81");
            Creature edge = StateFixtures.Put(w, "clodpup", 1, Side.Wild, 17, 17);
            Creature beyond = StateFixtures.Put(w, "frostcap", 1, Side.Wild, 18, 16);
            Assert.IsTrue(w.Sees(edge, hero));
            Assert.IsFalse(w.Sees(beyond, hero));
            w.UpdateMemory();
            Assert.IsTrue(w.IsRemembered(new Pos(17, 17)));
            Assert.IsFalse(w.IsRemembered(new Pos(18, 16)));
        }

        [Test]
        public void R004_PartyVisionIsUnionAndTracksTileChanges()
        {
            // Wall column at x=4 with the hero on the left and an ally on the right.
            World w = StateFixtures.WithRoom(7, 3);
            for (int y = 1; y <= 3; y++) w.Floor.Grid.SetTile(new Pos(4, y), Tile.Wall);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 2);
            Creature ally = StateFixtures.Put(w, "clodpup", 1, Side.Ally, 7, 2);
            Creature wild = StateFixtures.Put(w, "frostcap", 1, Side.Wild, 6, 1);
            Assert.IsFalse(w.SeesFromMember(hero, wild.Pos));
            Assert.IsTrue(w.SeesFromMember(ally, wild.Pos));
            Assert.IsTrue(w.IsPartyVisible(wild.Pos), "union of hero and ally views");
            Assert.IsTrue(w.Sees(wild, ally));

            w.RemoveCreature(ally, RemovalReason.Released);
            Assert.IsFalse(w.IsPartyVisible(wild.Pos), "party membership change invalidates the union");

            Assert.IsFalse(w.SeesFromMember(hero, new Pos(6, 2)));
            w.Floor.Grid.SetTile(new Pos(4, 2), Tile.Floor); // grid version change invalidates caches
            Assert.IsTrue(w.SeesFromMember(hero, new Pos(6, 2)));
            Assert.IsTrue(w.IsPartyVisible(new Pos(6, 2)));
        }

        [Test]
        public void R004_UpdateMemoryRemembersVisibleCellsAndTopItem()
        {
            // Room(15,3), hero (1,2): (15,2) is beyond radius (d² = 196) and stays unremembered (F-003 AC-10 setup).
            World w = StateFixtures.WithRoom(15, 3);
            StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 2);
            w.Floor.PutItem(new Pos(3, 2), "glow_fruit", 1);
            w.UpdateMemory();
            Assert.IsTrue(w.IsRemembered(new Pos(1, 2)));
            Assert.IsTrue(w.IsRemembered(new Pos(0, 2)), "visible wall is remembered");
            Assert.IsFalse(w.IsRemembered(new Pos(15, 2)));
            Assert.AreEqual("glow_fruit", w.Floor.RememberedTopItem[w.Floor.Grid.Index(new Pos(3, 2))]);
        }

        [Test]
        public void IC07_MessageLogKeepsLast100()
        {
            World w = StateFixtures.Blank();
            for (int i = 0; i < 105; i++) w.Log.Add(new LogLine(GameTime.FromTurns(i), "line " + i, LogCategory.System));
            Assert.AreEqual(MessageLog.Capacity, w.Log.Lines.Count);
            Assert.AreEqual("line 5", w.Log.Lines[0].Text);
            Assert.AreEqual("line 104", w.Log.Lines[99].Text);
        }

        [Test]
        public void IC07_PendingStateLearnQueue()
        {
            World w = StateFixtures.Blank();
            w.Pending.EnqueueLearn(new LearnRequest(1, "cinder_nip"));
            w.Pending.EnqueueLearn(new LearnRequest(2, "mud_toss"));
            Assert.IsNull(w.Pending.CurrentLearn, "queued is not yet waiting");
            Assert.IsFalse(w.Pending.Any);
            w.Pending.LearnWaiting = true;
            Assert.AreEqual("cinder_nip", w.Pending.CurrentLearn.MoveId);
            Assert.IsTrue(w.Pending.Any);
            Assert.AreEqual(1, w.Pending.DequeueLearn().MemberId);
            Assert.AreEqual("mud_toss", w.Pending.CurrentLearn.MoveId);
            w.Pending.ClearLearnQueue();
            Assert.IsFalse(w.Pending.Any);
            w.Pending.Item = new ItemChoice("charm_temper", new[] { ChoiceRef.Creature(1), ChoiceRef.Creature(2) }, GameTime.Zero);
            Assert.IsTrue(w.Pending.Any);
        }

        [Test]
        public void IC07_StatusInstanceTickTimes()
        {
            // R-009: applied at t0 = 0.5 for 3 turns → ticks 1.5, 2.5, 3.5; ends at 3.5.
            var s = new StatusInstance("burn", GameTime.FromDouble(0.5), 3, 0);
            Assert.AreEqual(GameTime.FromDouble(3.5), s.EndsAt);
            Assert.AreEqual(GameTime.FromDouble(1.5), s.NextTickAt(GameTime.FromDouble(0.5)));
            Assert.AreEqual(GameTime.FromDouble(1.5), s.NextTickAt(GameTime.Zero));
            Assert.AreEqual(GameTime.FromDouble(2.5), s.NextTickAt(GameTime.FromDouble(1.5)));
            Assert.AreEqual(GameTime.FromDouble(3.5), s.NextTickAt(GameTime.FromDouble(3.25)));
            Assert.IsTrue(s.NextTickAt(GameTime.FromDouble(3.5)) > s.EndsAt, "no tick left after the end");
        }

        [Test]
        public void IC07_GenStateCloneIsDeep()
        {
            World w = StateFixtures.Blank();
            var deck = new Deck(new[] { new DeckCard("room_empty", 2) });
            w.Gen.SetRoomDeck("moss", deck);
            w.Gen.SetGuarantee(0, "dew_sturdy", 2);
            w.Gen.LampFloor = 3;
            GenState copy = w.Gen.Clone();
            w.Gen.RoomDecks["moss"].Draw(w.Progress);
            w.Gen.SetGuarantee(0, "dew_sturdy", 1);
            Assert.AreEqual(2, copy.RoomDecks["moss"].Remaining);
            Assert.AreEqual(2, copy.GuaranteeRemaining["0:dew_sturdy"]);
            Assert.AreEqual(3, copy.LampFloor);
        }

        [Test]
        public void IC07_IdentifyState()
        {
            World w = StateFixtures.Blank();
            Assert.IsTrue(w.Identify.IsIdentified("glow_fruit"), "not an unidentified kind");
            Assert.IsFalse(w.Identify.IsIdentified("dew_heal"));
            w.Identify.Identify("charm_map");
            w.Identify.Identify("dew_heal");
            w.Identify.Identify("glow_fruit");
            CollectionAssert.AreEqual(new[] { "dew_heal", "charm_map" }, new List<string>(w.Identify.IdentifiedIds), "item definition order");
            Assert.IsTrue(w.Identify.IsIdentified("dew_heal"));
            Assert.AreSame(w.Identify.IdentifiedIds, w.Identify.IdentifiedIds, "cached between changes (W6)");
            w.Identify.Identify("dew_haste");
            CollectionAssert.AreEqual(new[] { "dew_heal", "dew_haste", "charm_map" }, new List<string>(w.Identify.IdentifiedIds));
        }
    }
}
