using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Testing
{
    /// <summary>IC-13: every FEATURE_SPECS 공통 표기 maps to the builder (one test or more per notation). Session-only rules, so
    /// nothing here depends on what later modules install.</summary>
    public class ScenarioBuilderTests
    {
        private static ContentDb Db => TestContent.Db;

        private static RuleSet Rules()
        {
            RuleSet r = RuleSetFactory.CreateSessionOnly();
            r.Freeze();
            return r;
        }

        private static ScenarioBuilder B() => new ScenarioBuilder(Db, Rules());

        // ---- terrain ----

        [Test]
        public void IC13_RoomIsAWalledInteriorWithNothingRemembered()
        {
            var b = B();
            b.Room(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            World w = b.Build().World;

            Assert.AreEqual(17, w.Floor.Grid.Width);
            Assert.AreEqual(5, w.Floor.Grid.Height);
            Assert.AreEqual(Tile.Floor, w.Floor.Grid[new Pos(1, 1)]);
            Assert.AreEqual(Tile.Floor, w.Floor.Grid[new Pos(15, 3)]);
            Assert.AreEqual(Tile.Wall, w.Floor.Grid[new Pos(0, 2)]);
            Assert.AreEqual(Tile.Wall, w.Floor.Grid[new Pos(16, 4)]);
            Assert.IsTrue(w.Floor.IsTestRoom);
            CollectionAssert.IsEmpty(w.Floor.Traps);
            CollectionAssert.IsEmpty(w.Floor.Piles);
            Assert.IsFalse(w.Floor.RespawnEnabled);
            Assert.IsTrue(w.IsRemembered(new Pos(2, 2)), "cells in sight are remembered at once");
            Assert.IsFalse(w.IsRemembered(new Pos(15, 2)), "out of sight: not remembered");
            Assert.AreEqual(new Pos(1, 2), w.Floor.Arrival);
        }

        [Test]
        public void IC13_RoomKnownRemembersEveryCell()
        {
            var b = B();
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            World w = b.Build().World;

            Assert.IsTrue(w.IsRemembered(new Pos(15, 2)));
            Assert.IsTrue(w.IsRemembered(new Pos(16, 4)), "walls too");
        }

        [Test]
        public void IC13_TerrainNotations()
        {
            var b = B();
            b.Room(6, 3).Wall((1, 3)).Grass((2, 3)).Water((3, 3)).Door((4, 3)).SecretDoor((5, 3)).Stairs(6, 3);
            b.Hero("sparknut", 1, 1, 1);
            World w = b.Build().World;
            TileGrid g = w.Floor.Grid;

            Assert.AreEqual(Tile.Wall, g[new Pos(1, 3)]);
            Assert.AreEqual(Tile.TallGrass, g[new Pos(2, 3)]);
            Assert.AreEqual(Tile.Water, g[new Pos(3, 3)]);
            Assert.AreEqual(Tile.Door, g[new Pos(4, 3)]);
            Assert.AreEqual(Tile.SecretDoor, g[new Pos(5, 3)]);
            Assert.AreEqual(Tile.StairsDown, g[new Pos(6, 3)]);
            Assert.AreEqual(new Pos(6, 3), w.Floor.StairsDown);
        }

        /// <summary>AD-52 / IC-13 <c>Spring((x,y), …)</c>: unused springs (Tile.Spring) on every listed cell, in call order with the
        /// other terrain setters (a later setter on the same cell wins); a spring cell outside the grid → InvalidOperationException
        /// at Build, not at the call.</summary>
        [Test]
        public void IC13_SpringNotation()
        {
            var b = B();
            b.Room(5, 3).Spring((2, 2), (4, 3)).Wall((4, 3));
            b.Hero("sparknut", 1, 1, 1);
            TileGrid g = b.Build().World.Floor.Grid;

            Assert.AreEqual(Tile.Spring, g[new Pos(2, 2)]);
            Assert.AreEqual(Tile.Wall, g[new Pos(4, 3)], "call order: the later Wall wins");
            Assert.AreEqual(Tile.Floor, g[new Pos(3, 2)]);

            var outside = B();
            outside.Room(5, 3);
            outside.Hero("sparknut", 1, 1, 1);
            Assert.DoesNotThrow(() => outside.Spring((9, 1)), "checked at Build"); // the 7x5 grid is (0,0)..(6,4)
            Assert.Throws<InvalidOperationException>(() => outside.Build());
            Assert.Throws<ArgumentNullException>(() => B().Spring(null));
        }

        /// <summary>FEATURE_SPECS 공통 표기: <c>Put</c> on a spring is not entering it — with the full default rules (shrine
        /// installed) a hurt hero and ally put on springs leave both unused and keep their HP. A spring may hold traps and items
        /// (floor-like and passable — the generator, not the builder, keeps them off springs, R-020).</summary>
        [Test]
        public void IC13_PutOnASpringIsNotEntering()
        {
            var b = new ScenarioBuilder(Db);
            b.Room(5, 3).Spring((1, 1), (3, 1), (5, 3)).Trap("trap_spike", 5, 3, hidden: true).Item(5, 3, "dew_heal");
            b.Hero("sparknut", 1, 1, 1).Hp(5);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 3, 1).Hp(4).Next(100);
            GameSession s = b.Build();
            World w = s.World;

            Assert.AreEqual(Tile.Spring, w.Floor.Grid[new Pos(1, 1)]);
            Assert.AreEqual(Tile.Spring, w.Floor.Grid[new Pos(3, 1)]);
            Assert.AreEqual(5, w.Hero.Hp);
            Assert.AreEqual(4, w.Get(ally.Id).Hp);
            Assert.IsNotNull(w.Floor.TrapAt(new Pos(5, 3)));
            Assert.IsNotNull(w.Floor.PileAt(new Pos(5, 3)));
        }

        [Test]
        public void IC13_TrapAndItemNotations()
        {
            var b = B();
            b.Room(5, 5).Trap("trap_spike", 2, 2, hidden: true).Trap("trap_bog", 3, 3, hidden: false);
            b.Item(4, 4, "glow_fruit").Item(4, 4, "dew_heal", 3);
            b.Hero("sparknut", 1, 1, 1);
            World w = b.Build().World;

            Assert.AreEqual("trap_spike", w.Floor.TrapAt(new Pos(2, 2)).TrapId);
            Assert.IsTrue(w.Floor.TrapAt(new Pos(2, 2)).Hidden);
            Assert.IsFalse(w.Floor.TrapAt(new Pos(3, 3)).Hidden);
            ItemPile pile = w.Floor.PileAt(new Pos(4, 4));
            Assert.AreEqual(2, pile.Stacks.Count);
            Assert.AreEqual("glow_fruit", pile.Stacks[0].ItemId, "bottom");
            Assert.AreEqual("dew_heal", pile.Top.ItemId, "the last Item is on top");
            Assert.AreEqual(3, pile.Top.Count);
        }

        // ---- run state ----

        [Test]
        public void IC13_DefaultsSeedStarterFloorTimeLight()
        {
            var b = B();
            b.Room(3, 3);
            b.Hero("puddlit", 1, 1, 1);
            World w = b.Build().World;

            Assert.AreEqual(1u, w.Run.Seed);
            Assert.AreEqual("puddlit", w.Run.StarterId, "the hero's species when it is a starter");
            Assert.AreEqual(1, w.Floor.Number);
            Assert.AreEqual(GameTime.Zero, w.Now);
            Assert.AreEqual(500, w.Light, "FEATURE_SPECS Room: 빛 500");
            Assert.AreEqual(GameTime.Zero, w.Hero.NextTime);
        }

        [Test]
        public void IC13_StarterDefaultsToTheFirstStarterForANonStarterHero()
        {
            var b = B();
            b.Room(3, 3);
            b.Hero("clodpup", 1, 1, 1);
            Assert.AreEqual("sparknut", b.Build().World.Run.StarterId);

            var c = B().Starter("frostbun");
            c.Room(3, 3);
            c.Hero("clodpup", 1, 1, 1);
            Assert.AreEqual("frostbun", c.Build().World.Run.StarterId);
            Assert.Throws<ArgumentException>(() => B().Starter("clodpup"));
        }

        [Test]
        public void IC13_SeedSetsTheRunSeedAndTheProgressStream()
        {
            var b = B().Seed(7);
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            World w = b.Build().World;
            var expected = new RngStream(StreamKind.Progress, Seeds.Create(7, StreamKind.Progress));

            Assert.AreEqual(7u, w.Run.Seed);
            Assert.AreEqual(expected.Below(1000000), w.Progress.Below(1000000));
        }

        [Test]
        public void IC13_FloorAndTime()
        {
            var b = B().Floor(6).Time(12.5);
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 3, 3);
            World w = b.Build().World;

            Assert.AreEqual(6, w.Floor.Number);
            Assert.AreEqual("kiln", w.Floor.RegionId, "CONTENT §7: floor 6 = 가마 광맥");
            Assert.AreEqual(6, w.Run.MaxFloorReached);
            Assert.AreEqual(GameTime.FromDouble(12.5), w.Now);
            Assert.AreEqual(GameTime.FromDouble(12.5), w.TimeEventsDoneAt);
            Assert.AreEqual(GameTime.FromDouble(12.5), w.Get(wild.Id).NextTime, "Next defaults to the start time");
        }

        [Test]
        public void IC13_LightBagFillBagIdentifiedMode()
        {
            var b = B().Light(100).Bag("glow_fruit", 2).Bag("dew_heal", 25).Identified("dew_heal").Mode(PartyMode.Fight);
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            World w = b.Build().World;

            Assert.AreEqual(100, w.Light);
            Assert.AreEqual("glow_fruit", w.Bag[0].ItemId);
            Assert.AreEqual(2, w.Bag[0].Count);
            Assert.AreEqual(20, w.Bag[1].Count, "stackMax 20");
            Assert.AreEqual(5, w.Bag[2].Count);
            Assert.IsNull(w.Bag[3]);
            Assert.IsTrue(w.Identify.IsIdentified("dew_heal"));
            Assert.IsFalse(w.Identify.IsIdentified("dew_cleanse"));
            Assert.AreEqual(PartyMode.Fight, w.Party.Mode);

            var f = B().Bag("glow_fruit", 1).FillBag();
            f.Room(3, 3);
            f.Hero("sparknut", 1, 1, 1);
            World full = f.Build().World;
            Assert.AreEqual(0, full.Bag.FreeSlots);
            Assert.AreEqual("glow_fruit", full.Bag[0].ItemId);
            Assert.AreEqual(20 * (SlotCount() - 1), full.Bag.Count("dew_heal"), "every empty slot gets 20 dew_heal");
        }

        [Test]
        public void IC13_RespawnDefaultsOffAndOnBuildsTheFloorDeck()
        {
            var off = B();
            off.Room(5, 5);
            off.Hero("sparknut", 1, 1, 1);
            World w0 = off.Build().World;
            Assert.IsFalse(w0.Floor.RespawnEnabled);
            Assert.IsNull(w0.Floor.SpawnDeck);

            var on = B().Respawn(true).Time(3);
            on.Room(5, 5);
            on.Hero("sparknut", 1, 1, 1);
            on.Put("clodpup", 1, Side.Wild, 5, 5);
            on.Put("frostcap", 1, Side.Wild, 5, 4);
            on.Put("clodpup", 1, Side.Wild, 5, 3).Summon();
            World w = on.Build().World;
            FloorState f = w.Floor;

            Assert.IsTrue(f.RespawnEnabled);
            Assert.AreEqual(0, f.RespawnsDone);
            Assert.AreEqual(2, f.InitialWildCount, "wild Puts without summons");
            Assert.AreEqual(GameTime.FromTurns(3), f.ArrivalTime);
            Assert.AreEqual(10, f.SpawnDeck.Size, "floor 1 deck");
            var ids = new List<string>();
            foreach (DeckCard c in f.SpawnDeck.Cards) ids.Add(c.Id + ":" + c.Weight);
            CollectionAssert.AreEqual(new[] { "frostcap:3", "diverbug:1", "clodpup:3", "staticfluff:1", "puddlit:1", "frostbun:1" }, ids,
                "@unchosen1/2 = the starters not chosen (sparknut run), starter order");
        }

        [Test]
        public void IC13_SpawningSetsInitialCountAndArrival()
        {
            var b = B().Floor(2).Spawning(4, 12.5);
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 5, 5);
            World w = b.Build().World;

            Assert.IsTrue(w.Floor.RespawnEnabled);
            Assert.AreEqual(4, w.Floor.InitialWildCount);
            Assert.AreEqual(GameTime.FromDouble(12.5), w.Floor.ArrivalTime);
            Assert.AreEqual(6, w.Floor.SpawnDeck.Cards.Count, "CONTENT §7.1: floor 2 deck, 6 columns");
            Assert.AreEqual(11, w.Floor.SpawnDeck.Size, "CONTENT §7.1: floor 2 deck size 11");
        }

        [Test]
        public void IC13_RespawnOnABossFloorIsAnError()
        {
            var b = B().Floor(5).Respawn(true);
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);

            Assert.Throws<ArgumentException>(() => b.Build());
        }

        [Test]
        public void IC13_RollForcesProgressRolls()
        {
            var b = B().Roll(5, 95);
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            World w = b.Build().World;

            Assert.AreEqual(2, w.Progress.ForcedRemaining);
            Assert.AreEqual(5, w.Progress.D100());
            Assert.AreEqual(95, w.Progress.Variance());
        }

        [Test]
        public void IC13_ApplyAtIsHeldByTheSessionAndNotSaved()
        {
            var b = B();
            b.Room(3, 3);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            b.ApplyAt(2, hero, "burn", 3);
            GameSession s = b.Build();
            string before = s.Fingerprint();
            var plain = B();
            plain.Room(3, 3);
            plain.Hero("sparknut", 1, 1, 1);
            Assert.AreEqual(plain.Build().Fingerprint(), before, "ApplyAt is not part of the state");

            s.Testing.WaitUntil(2);

            StatusInstance burn = s.World.Hero.FindStatus("burn");
            Assert.IsNotNull(burn, "applied through Rules.Status (bare slot here) at time 2");
            Assert.AreEqual(GameTime.FromTurns(2), burn.AppliedAt);
            Assert.AreEqual(3, burn.Duration);
        }

        // ---- creatures ----

        [Test]
        public void IC13_PutIdsFollowCallOrderAndStatsFollowR005()
        {
            var b = B();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5);
            PutSpec ally = b.Put("frostbun", 1, Side.Ally, 2, 1);
            World w = b.Build().World;

            Assert.AreEqual(1, hero.Id);
            Assert.AreEqual(2, wild.Id);
            Assert.AreEqual(3, ally.Id);
            Creature h = w.Get(1);
            Creature x = w.Get(2);
            Assert.AreEqual(Side.Hero, h.Side);
            Assert.AreEqual(Side.Wild, x.Side);
            Assert.AreEqual(Side.Ally, w.Get(3).Side);
            CollectionAssert.AreEqual(new[] { 3 }, w.Party.AllyIds);
            // FEATURE_SPECS 자주 쓰는 값 (SPIRITDEPTHS-043): 불씨톨 Lv1 24·7·5·6, 야생 흙강아지 Lv1 16·4·6·4.
            Assert.AreEqual(new[] { 24, 7, 5, 6 }, Stats(w, h));
            Assert.AreEqual(new[] { 16, 4, 6, 4 }, Stats(w, x));
            Assert.AreEqual(24, h.Hp, "HP = max");
            Assert.AreEqual(WildAiState.Wandering, x.Ai, "default AI");
        }

        [Test]
        public void IC13_HpMovesAndDefaults()
        {
            var b = B();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Hp(1);
            PutSpec bare = b.Put("clodpup", 1, Side.Wild, 5, 5).Moves();
            PutSpec chosen = b.Put("clodpup", 1, Side.Wild, 5, 4).Moves("cinder_nip", "spark_flick");
            World w = b.Build().World;

            Assert.AreEqual(1, w.Get(hero.Id).Hp);
            CollectionAssert.AreEqual(new[] { "spark_flick", null, null }, w.Get(hero.Id).MoveSlots, "R-021 default");
            CollectionAssert.AreEqual(new string[] { null, null, null }, w.Get(bare.Id).MoveSlots, "Moves[] = basic attack only");
            CollectionAssert.AreEqual(new[] { "cinder_nip", "spark_flick", null }, w.Get(chosen.Id).MoveSlots);
        }

        [Test]
        public void IC13_AiNotations()
        {
            var b = B();
            b.Room(9, 3).Wall((5, 1), (5, 2), (5, 3));
            b.Hero("sparknut", 1, 1, 2);
            PutSpec seen = b.Put("clodpup", 1, Side.Wild, 3, 3).Ai(WildAiState.Hunting);    // sees the hero → ①
            PutSpec hidden = b.Put("clodpup", 1, Side.Wild, 8, 2).Ai(WildAiState.Hunting);  // behind the wall → ③ own cell
            PutSpec given = b.Put("frostcap", 1, Side.Wild, 7, 1).Hunting(6, 3);
            PutSpec look = b.Put("frostcap", 1, Side.Wild, 7, 3).Investigating(9, 1);
            PutSpec walk = b.Put("diverbug", 1, Side.Wild, 9, 3).Wandering(6, 1);
            PutSpec sleep = b.Put("diverbug", 1, Side.Wild, 2, 3).Ai(WildAiState.Sleeping);
            World w = b.Build().World;

            Assert.AreEqual(new Pos(1, 2), w.Get(seen.Id).LastSeen, "R-017 ①: the visible party member's cell");
            Assert.AreEqual(new Pos(8, 2), w.Get(hidden.Id).LastSeen, "R-017 ③: own cell");
            Assert.AreEqual(WildAiState.Hunting, w.Get(given.Id).Ai);
            Assert.AreEqual(new Pos(6, 3), w.Get(given.Id).LastSeen);
            Assert.AreEqual(WildAiState.Investigating, w.Get(look.Id).Ai);
            Assert.AreEqual(new Pos(9, 1), w.Get(look.Id).AiGoal);
            Assert.AreEqual(WildAiState.Wandering, w.Get(walk.Id).Ai);
            Assert.AreEqual(new Pos(6, 1), w.Get(walk.Id).AiGoal);
            Assert.AreEqual(WildAiState.Sleeping, w.Get(sleep.Id).Ai);
        }

        [Test]
        public void IC13_StatsOverrideStagesOneToThree()
        {
            var b = B();
            b.Room(3, 3);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Stats(30, null, null, 9);
            World w = b.Build().World;
            Creature h = w.Get(hero.Id);

            Assert.AreEqual(new[] { 30, 7, 5, 9 }, Stats(w, h), "· keeps the computed value");
            Assert.AreEqual(30, h.Hp);
        }

        [Test]
        public void IC13_NextExpStatusKnotPermCooldownSummonDazeImmune()
        {
            var b = B().Time(2);
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1)
                .Next(2.5).Exp(15).Status("burn", 3).Status("dazed", 2).Knot("sturdy_knot").Perm(5, 2, 1)
                .Cooldown("spark_flick", 4).DazeImmuneFrom(1.5);
            PutSpec summon = b.Put("clodpup", 5, Side.Wild, 5, 5).Summon();
            World w = b.BuildWithoutStart().World;
            Creature h = w.Get(hero.Id);

            Assert.AreEqual(GameTime.FromDouble(2.5), h.NextTime);
            Assert.AreEqual(15, h.Exp);
            StatusInstance burn = h.FindStatus("burn");
            Assert.AreEqual(GameTime.FromTurns(2), burn.AppliedAt, "t0 = start time");
            Assert.AreEqual(3, burn.Duration);
            StatusInstance dazed = h.FindStatus("dazed");
            Assert.AreEqual(2, dazed.ActionsLeft, "action-count status");
            Assert.AreEqual(0, dazed.Duration);
            Assert.AreEqual("sturdy_knot", h.KnotId);
            Assert.AreEqual(5, h.PermHp);
            Assert.AreEqual(2, h.PermAtk);
            Assert.AreEqual(1, h.PermDef);
            Assert.AreEqual(GameTime.FromTurns(4), h.CooldownReadyAt("spark_flick"));
            Assert.AreEqual(GameTime.FromDouble(1.5), h.DazeImmuneFrom);
            Assert.IsTrue(w.Get(summon.Id).IsSummon);
        }

        [Test]
        public void IC13_PhaseStartsABossInThatPhase()
        {
            var b = B();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec boss = b.Put("bellcrab", 1, Side.Wild, 4, 4).Hp(1).Phase(2);
            World w = b.Build().World;
            Creature c = w.Get(boss.Id);

            Assert.AreEqual(2, c.BossPhase);
            Assert.AreEqual("fire", c.ElementId);
            CollectionAssert.AreEqual(new[] { "molten_rain", "ash_wave", "cinder_nip" }, c.MoveSlots, "CONTENT §2 bellcrab phase 2");
            Assert.AreEqual(1, c.Hp);

            var bad = B();
            bad.Room(3, 3);
            bad.Hero("sparknut", 1, 1, 1);
            bad.Put("clodpup", 1, Side.Wild, 3, 3).Phase(2);
            Assert.Throws<InvalidOperationException>(() => bad.Build());
        }

        [TestCase("overlap")]
        [TestCase("wall")]
        [TestCase("outside")]
        [TestCase("noHero")]
        [TestCase("twoHeroes")]
        [TestCase("hpZero")]
        [TestCase("nextBeforeStart")]
        [TestCase("noRoom")]
        public void IC13_BuildRejectsInvalidScenarios(string what)
        {
            var b = B();
            if (what != "noRoom") b.Room(3, 3).Wall((3, 3));
            if (what != "noHero") b.Hero("sparknut", 1, 1, 1);
            switch (what)
            {
                case "overlap": b.Put("clodpup", 1, Side.Wild, 1, 1); break;
                case "wall": b.Put("clodpup", 1, Side.Wild, 3, 3); break;
                case "outside": b.Put("clodpup", 1, Side.Wild, 9, 9); break;
                case "twoHeroes": b.Hero("puddlit", 1, 2, 2); break;
                case "hpZero": b.Put("clodpup", 1, Side.Wild, 2, 2).Hp(0); break;
                case "nextBeforeStart": b.Time(5).Put("clodpup", 1, Side.Wild, 2, 2).Next(4); break;
            }

            Assert.Throws<InvalidOperationException>(() => b.Build());
        }

        [TestCase("moveHeroOntoWall")]
        [TestCase("wallUnderHero")]
        [TestCase("secretDoorUnderHero")]
        [TestCase("moveHeroOutside")]
        [TestCase("moveOntoAnother")]
        public void IC13_FromNewRunBuildRejectsCreaturesOnWallsOutsideOrOverlapping(string what)
        {
            // Review F1: the wall / overlap check covers existing creatures after every base, move and terrain step.
            ScenarioBuilder b = ScenarioBuilder.FromNewRun(Db, 1, "sparknut", rules: Rules());
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5);
            switch (what)
            {
                case "moveHeroOntoWall": b.MoveHero(0, 0); break;
                case "wallUnderHero": b.Wall((1, 1)); break;
                case "secretDoorUnderHero": b.SecretDoor((1, 1)); break;
                case "moveHeroOutside": b.MoveHero(40, 40); break;
                case "moveOntoAnother": b.MoveCreature(wild.Id, 1, 1); break;
            }

            Assert.Throws<InvalidOperationException>(() => b.Build());
        }

        [Test]
        public void IC13_BuildWithoutStartAndBuildOnce()
        {
            var b = B();
            b.Room(3, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.BuildWithoutStart();

            Assert.IsNull(s.LastResult);
            Assert.Throws<InvalidOperationException>(() => b.Build());
            Assert.AreEqual(SessionState.AwaitingCommand, s.Start().State);

            var c = B();
            c.Room(3, 3);
            c.Hero("sparknut", 1, 1, 1);
            Assert.IsNotNull(c.Build().LastResult, "Build starts: the start events are LastResult");
        }

        // ---- FromNewRun ----

        [Test]
        public void IC13_FromNewRunWalksDownWithoutPlay()
        {
            ScenarioBuilder b = ScenarioBuilder.FromNewRun(Db, 1, "sparknut", floor: 3, rules: Rules());
            PutSpec wild = b.Put("clodpup", 2, Side.Wild, 5, 5);
            b.FindFirst("sparknut").Hp(5);
            b.MoveHero(4, 4);
            b.MoveCreature(wild.Id, 6, 6);
            GameSession s = b.Build();
            World w = s.World;

            Assert.AreEqual(3, w.Floor.Number);
            Assert.AreEqual(3, w.Run.MaxFloorReached);
            Assert.AreEqual(GameTime.Zero, w.Now, "no play");
            Assert.AreEqual(new Pos(4, 4), w.Hero.Pos);
            Assert.AreEqual(5, w.Hero.Hp);
            Assert.AreEqual(2, wild.Id, "the next creature Id after the hero");
            Assert.AreEqual(new Pos(6, 6), w.Get(wild.Id).Pos);
            Assert.AreEqual(2, w.Get(wild.Id).Level);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        [TestCase("trapOnWall")]
        [TestCase("trapOnOuterWall")]
        [TestCase("trapOnStairs")]
        [TestCase("trapOnSecretDoor")]
        [TestCase("itemOnWall")]
        [TestCase("itemOnOuterWall")]
        public void IC13_TrapsAndItemsNeedAFloorCell(string what)
        {
            // Review L5: traps only on floor-like cells (not walls, doors, stairs — R-020), items only on passable cells.
            var b = B();
            b.Room(5, 5).Wall((3, 3)).Stairs(4, 4).SecretDoor((5, 5));
            b.Hero("sparknut", 1, 1, 1);
            switch (what)
            {
                case "trapOnWall": b.Trap("trap_spike", 3, 3, hidden: true); break;
                case "trapOnOuterWall": b.Trap("trap_spike", 0, 2, hidden: false); break;
                case "trapOnStairs": b.Trap("trap_bog", 4, 4, hidden: false); break;
                case "trapOnSecretDoor": b.Trap("trap_bog", 5, 5, hidden: true); break;
                case "itemOnWall": b.Item(3, 3, "glow_fruit"); break;
                case "itemOnOuterWall": b.Item(6, 1, "glow_fruit"); break;
            }

            Assert.Throws<InvalidOperationException>(() => b.Build());
        }

        [Test]
        public void IC13_ItemsMayLieOnStairsAndGrass()
        {
            var b = B();
            b.Room(5, 5).Stairs(4, 4).Grass((2, 4));
            b.Hero("sparknut", 1, 1, 1);
            b.Item(4, 4, "glow_fruit").Item(2, 4, "dew_heal").Trap("trap_spike", 2, 4, hidden: true);

            World w = b.Build().World;

            Assert.IsNotNull(w.Floor.PileAt(new Pos(4, 4)));
            Assert.IsNotNull(w.Floor.TrapAt(new Pos(2, 4)));
        }

        [Test]
        public void IC13_FromNewRunBossOnFloorTenInPhaseTwo()
        {
            // IC-13 row "10층에서 벼락종게…" (review L7): the generator (P07/P10) is replaced by a fake that puts the boss.
            RuleSet r = RuleSetFactory.CreateSessionOnly();
            r.Floors = new BossFloorBuilder();
            r.Freeze();

            ScenarioBuilder b = ScenarioBuilder.FromNewRun(Db, 1, "sparknut", floor: 10, rules: r);
            PutSpec boss = b.FindFirst("bellcrab").Hp(1).Phase(2);
            World w = b.Build().World;
            Creature c = w.Get(boss.Id);

            Assert.AreEqual("bellcrab", c.SpeciesId);
            Assert.AreEqual(2, c.BossPhase);
            Assert.AreEqual("fire", c.ElementId);
            CollectionAssert.AreEqual(new[] { "molten_rain", "ash_wave", "cinder_nip" }, c.MoveSlots);
            Assert.AreEqual(1, c.Hp);
        }

        [Test]
        public void IC13_FloorsBeyondTheLastAreRejected()
        {
            // Review L4: floors.json has floors 1..10 (CONTENT §7).
            Assert.Throws<ArgumentOutOfRangeException>(() => ScenarioBuilder.FromNewRun(Db, 1, "sparknut", floor: 11, rules: Rules()));
            Assert.Throws<ArgumentOutOfRangeException>(() => B().Floor(11));
            Assert.Throws<ArgumentOutOfRangeException>(() => B().Floor(0));
            Assert.AreEqual(10, ScenarioBuilder.FromNewRun(Db, 1, "sparknut", floor: 10, rules: Rules()).Build().World.Floor.Number);
        }

        [Test]
        public void IC13_FromNewRunModifyAndRestrictions()
        {
            ScenarioBuilder b = ScenarioBuilder.FromNewRun(Db, 1, "sparknut", rules: Rules());
            b.Modify(1).Stats(null, 20, null, null).Status("hasted", 10);

            Assert.Throws<InvalidOperationException>(() => b.Room(3, 3));
            Assert.Throws<InvalidOperationException>(() => b.Time(4));
            Assert.Throws<InvalidOperationException>(() => b.Seed(4));
            Assert.Throws<InvalidOperationException>(() => b.Floor(4));
            Assert.Throws<InvalidOperationException>(() => b.Respawn(true));
            Assert.Throws<InvalidOperationException>(() => b.Modify(42));
            Assert.Throws<InvalidOperationException>(() => b.FindFirst("bellcrab"));
            World w = b.Build().World;
            Assert.AreEqual(20, StatCalculator.Get(w, w.Hero, StatKind.Atk));
            Assert.IsTrue(w.Hero.HasStatus("hasted"));
            Assert.AreEqual(w.Hero.MaxHp, w.Hero.Hp);
        }

        [Test]
        public void IC13_ModifyAndFindFirstOnRoomPuts()
        {
            var b = B();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("frostcap", 1, Side.Wild, 5, 5);

            Assert.AreSame(wild, b.Modify(wild.Id));
            Assert.AreSame(wild, b.FindFirst("frostcap"));
            b.MoveHero(2, 2);
            World w = b.Build().World;
            Assert.AreEqual(new Pos(2, 2), w.Hero.Pos);
        }

        private static int SlotCount() => SpiritDepths.Core.State.Bag.Slots;

        private static int[] Stats(World w, Creature c) => new[]
        {
            StatCalculator.Get(w, c, StatKind.Hp), StatCalculator.Get(w, c, StatKind.Atk),
            StatCalculator.Get(w, c, StatKind.Def), StatCalculator.Get(w, c, StatKind.Agi),
        };
    }
}
