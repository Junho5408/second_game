using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>Generator behaviour on real content (IC-12, R-001, R-019, R-020, R-024). [Sim] ACs have a light 1–3 seed version
    /// here; the full seed ranges are in GenSimTests (AD-22).</summary>
    public class DungeonGeneratorTests
    {
        private static ContentDb Db => GenFixtures.Db;

        // ---------------------------------------------------------------- new run (M1)

        /// <summary>F-001 AC-01 _Part: floor, time, hero stats/moves, no allies, on the entrance, not ended.
        /// Light 500 and the start bag are P09 (F-001 AC-01 light/bag part), the resumable save is P10.</summary>
        [Test]
        public void F001_AC01_Part_NewRunStartsOnFloorOneAtTheEntrance()
        {
            GameSession s = GameSession.NewRun(Db, 1, "sparknut", RuleSetFactory.CreateDefault());
            World w = s.World;
            Creature hero = w.Hero;

            Assert.AreEqual(1, w.Floor.Number);
            Assert.AreEqual(GameTime.Zero, w.Now);
            Assert.AreEqual(1, hero.Level);
            Assert.AreEqual(24, hero.Hp);
            Assert.AreEqual(24, hero.MaxHp);
            Assert.AreEqual(7, StatCalculator.Get(w, hero, StatKind.Atk));
            Assert.AreEqual(5, StatCalculator.Get(w, hero, StatKind.Def));
            Assert.AreEqual(6, StatCalculator.Get(w, hero, StatKind.Agi));
            Assert.AreEqual(0, hero.Exp);
            CollectionAssert.AreEqual(new[] { "spark_flick", null, null }, hero.MoveSlots);
            Assert.AreEqual(0, w.Allies.Count);
            Assert.AreEqual(w.Floor.Arrival, hero.Pos, "the hero stands on the entrance");
            Assert.AreEqual(Tile.StairsUp, w.Floor.Grid[hero.Pos], "the entrance is the up stairs");
            Assert.IsFalse(w.Run.Ended);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.AreEqual(FloorKind.Normal, w.Floor.Kind);
            Assert.AreEqual(40, w.Floor.Grid.Width, "a generated 40×30 floor, not the fallback room");
            Assert.AreEqual(30, w.Floor.Grid.Height);
        }

        [TestCase("puddlit", 23, "splash_shot")]
        [TestCase("frostbun", 25, "frost_flick")]
        public void F001_AC02_OtherStartersStartWithTheirStatsAndMove(string starter, int hp, string move)
        {
            Creature hero = GameSession.NewRun(Db, 1, starter, RuleSetFactory.CreateDefault()).World.Hero;

            Assert.AreEqual(hp, hero.Hp);
            CollectionAssert.AreEqual(new[] { move, null, null }, hero.MoveSlots);
        }

        // ---------------------------------------------------------------- arrival times (F-002 AC-05)

        [Test]
        public void F002_AC05_DescendKeepsTimesAndNewWildsActOneTurnAfterArrival()
        {
            var b = new ScenarioBuilder(Db, GenFixtures.GenRules()).Room(5, 3).Stairs(2, 2).Time(37.5);
            b.Hero("sparknut", 1, 2, 2);
            b.Put("clodpup", 1, Side.Ally, 3, 2).Next(38);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Descend());

            World w = s.World;
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(2, w.Floor.Number);
            Assert.AreEqual(GameTime.FromDouble(37.5), w.Floor.ArrivalTime);
            Assert.AreEqual(GameTime.FromDouble(37.5), w.Now);
            Assert.AreEqual(GameTime.FromDouble(37.5), w.Hero.NextTime);
            Assert.AreEqual(GameTime.FromDouble(38), w.Allies[0].NextTime);
            List<Creature> wilds = GenFixtures.WildsOf(w);
            Assert.IsTrue(wilds.Count >= 5, "floor 2: 5 initial wilds (+ nest/vault)");
            foreach (Creature c in wilds) Assert.AreEqual(GameTime.FromDouble(38.5), c.NextTime, "wild #" + c.Id);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
        }

        // ---------------------------------------------------------------- determinism (F-011 AC-02)

        [Test]
        public void F011_AC02_Part_SameSeedStarterFloorGeneratesTheSameFloorTwice()
        {
            IReadOnlyList<PreviewFloor> a = GenPreview.Generate(Db, GenFixtures.GenRules(), 7, "puddlit", 3);
            IReadOnlyList<PreviewFloor> b = GenPreview.Generate(Db, RuleSetFactory.CreateDefault(), 7, "puddlit", 3);

            Assert.AreEqual(3, a.Count);
            Assert.AreEqual(3, a[2].Floor.Number);
            Assert.IsNotEmpty(a[2].Wilds);
            Assert.AreEqual(GenFixtures.Signature(a[2].Floor, a[2].Wilds), GenFixtures.Signature(b[2].Floor, b[2].Wilds));
            Assert.AreNotEqual(GenFixtures.Tiles(a[1].Floor), GenFixtures.Tiles(a[2].Floor), "floors differ from each other");
        }

        /// <summary>
        /// F-011 AC-02 _Part: floors 1 and 2 passed with different moves, waits and times give the same floor 3 (as the
        /// preview). Kills, drops and item use are P09 (F-011 AC-02 full). The hero is put on the down stairs through the
        /// internal Creature.Pos setter (AD-21): walking there needs a known path the test cannot rely on.
        /// </summary>
        [Test]
        public void F011_AC02_Part_DifferentPlayOnFloorsOneAndTwoGivesTheSameFloorThree()
        {
            GameSession a = Play(new[] { 5, 0 }, new[] { Dir.E, Dir.S });
            GameSession b = Play(new[] { 0, 7 }, new Dir[0]);
            IReadOnlyList<PreviewFloor> preview = GenPreview.Generate(Db, GenFixtures.GenRules(), 7, "puddlit", 3);

            Assert.AreEqual(3, a.World.Floor.Number);
            Assert.AreEqual(3, b.World.Floor.Number);
            Assert.AreNotEqual(a.World.Now, b.World.Now, "the runs took different times");
            string sa = GenFixtures.Signature(a.World.Floor, GenFixtures.WildsOf(a.World));
            string sb = GenFixtures.Signature(b.World.Floor, GenFixtures.WildsOf(b.World));
            Assert.AreEqual(sa, sb);
            Assert.AreEqual(GenFixtures.Signature(preview[2].Floor, preview[2].Wilds), sa);
        }

        private static GameSession Play(int[] waits, Dir[] moves)
        {
            GameSession s = GameSession.NewRun(Db, 7, "puddlit", GenFixtures.GenRules());
            for (int floor = 0; floor < 2; floor++)
            {
                foreach (Dir d in moves) s.Submit(Command.Move(d)); // a wall bump is rejected — still a different play
                if (waits[floor] > 0) s.Testing.Repeat(Command.Wait(), waits[floor]);
                s.World.Hero.Pos = s.World.Floor.StairsDown.Value;
                StepResult r = s.Submit(Command.Descend());
                Assert.IsTrue(r.Accepted, "descend from floor " + (floor + 1));
            }
            return s;
        }

        [Test]
        public void R001_PreviewEqualsANewRunWalkedDown()
        {
            GameSession s = ScenarioBuilder.FromNewRun(Db, 11, "frostbun", 4, GenFixtures.GenRules()).Build();
            IReadOnlyList<PreviewFloor> preview = GenPreview.Generate(Db, GenFixtures.GenRules(), 11, "frostbun", 4);

            Assert.AreEqual(GenFixtures.Signature(preview[3].Floor, preview[3].Wilds), GenFixtures.Signature(s.World.Floor, GenFixtures.WildsOf(s.World)));
        }

        [Test]
        public void R001_DifferentSeedsGiveDifferentFloors()
        {
            string a = GenFixtures.Tiles(GenFixtures.Trace(1, "sparknut", 1)[0].Floor);
            string b = GenFixtures.Tiles(GenFixtures.Trace(2, "sparknut", 1)[0].Floor);
            Assert.AreNotEqual(a, b);
        }

        // ---------------------------------------------------------------- boss maps (F-011 AC-07)

        private static readonly string[] MoundMap =
        {
            "#####################", "#####################", "#####################", "###...............###",
            "###.......x.......###", "###...............###", "###...P.......P...###", "###.......B.......###",
            "###...............###", "###...............###", "###...............###", "###...............###",
            "###...............###", "###...............###", "###...P.......P...###", "###...............###",
            "###...............###", "###...............###", "##########.##########", "##########<##########",
            "#####################",
        };

        private static readonly string[] BellMap =
        {
            "#####################", "#####################", "#####################", "###...............###",
            "###.ww.........ww.###", "###.ww.........ww.###", "###...............###", "###....P.....P....###",
            "###.......B.......###", "###...............###", "###...............###", "###...............###",
            "###...............###", "###....P.....P....###", "###...............###", "###.ww.........ww.###",
            "###.ww.........ww.###", "###...............###", "##########.##########", "##########<##########",
            "#####################",
        };

        [Test]
        public void F011_AC07_BossFloorsMatchContentSpecMaps()
        {
            IReadOnlyList<PreviewFloor> floors = GenPreview.Generate(Db, GenFixtures.GenRules(), 1, "sparknut", 10);

            AssertMap(MoundMap, floors[4], "moundmother", 8, new Pos(10, 7), new Pos(10, 4));
            AssertMap(BellMap, floors[9], "bellcrab", 15, new Pos(10, 8), null);
        }

        private static void AssertMap(string[] rows, PreviewFloor pf, string boss, int level, Pos bossCell, Pos? stairs)
        {
            FloorState f = pf.Floor;
            Assert.AreEqual(FloorKind.Boss, f.Kind);
            Assert.AreEqual(21, f.Grid.Width);
            Assert.AreEqual(21, f.Grid.Height);
            for (int y = 0; y < 21; y++)
            {
                for (int x = 0; x < 21; x++)
                {
                    char c = rows[y][x];
                    Tile want = c == '#' || c == 'P' ? Tile.Wall : c == 'w' ? Tile.Water : c == '<' ? Tile.StairsUp : Tile.Floor;
                    Assert.AreEqual(want, f.Grid[new Pos(x, y)], "(" + x + "," + y + ") '" + c + "'");
                }
            }
            Assert.AreEqual(new Pos(10, 19), f.Arrival);
            Assert.AreEqual(stairs, f.BossStairsCell);
            Assert.IsNull(f.StairsDown, "no down stairs before the boss falls");
            Assert.IsNull(f.SpawnDeck, "R-021: no spawning on boss floors");
            Assert.IsFalse(f.RespawnEnabled);
            Assert.AreEqual(1, pf.Wilds.Count);
            Creature c0 = pf.Wilds[0];
            Assert.AreEqual(boss, c0.SpeciesId);
            Assert.IsTrue(c0.IsBoss);
            Assert.AreEqual(level, c0.Level);
            Assert.AreEqual(bossCell, c0.Pos);
            Assert.AreEqual(WildAiState.Sleeping, c0.Ai, "CONTENT §10: the boss starts asleep");
            Assert.AreEqual(1, c0.BossPhase);
            Assert.AreEqual(0, f.Traps.Count);
            Assert.AreEqual(0, f.Piles.Count);
        }

        // ---------------------------------------------------------------- trap decks (F-011 AC-08)

        [TestCase(1u, "sparknut")]
        [TestCase(2u, "puddlit")]
        [TestCase(3u, "frostbun")]
        public void F011_AC08_FirstTrapsOfEachRegionAreOneFullTrapDeck(uint seed, string starter)
        {
            List<FloorTrace> t = GenFixtures.Trace(seed, starter, 8);
            var moss = new Dictionary<string, int>();
            for (int fl = 1; fl <= 4; fl++) AddTraps(moss, t[fl - 1].Floor);
            Assert.AreEqual(8, Sum(moss), "floors 1–4 have 1 + 2 + 2 + 3 traps");
            AssertCounts(moss, 3, 3, 1, 1);

            // 6~9: floors 6 and 7 hold the first 7 kiln traps; floor 8 draws the 8th and 9th = the 2 cards left in the cycle
            var kiln = new Dictionary<string, int>();
            AddTraps(kiln, t[5].Floor);
            AddTraps(kiln, t[6].Floor);
            Assert.AreEqual(7, Sum(kiln));
            Deck left = t[6].TrapDeckAfter;
            Assert.AreEqual(2, left.Remaining);
            var floor8 = new Dictionary<string, int>();
            AddTraps(floor8, t[7].Floor);
            foreach (DeckCard card in left.Cards)
            {
                if (card.Remaining == 0) continue;
                kiln.TryGetValue(card.Id, out int n);
                kiln[card.Id] = n + card.Remaining;
                floor8.TryGetValue(card.Id, out int m);
                Assert.IsTrue(m >= card.Remaining, "floor 8 drew the remaining " + card.Id);
            }
            AssertCounts(kiln, 3, 2, 2, 2);
        }

        private static void AddTraps(Dictionary<string, int> counts, FloorState f)
        {
            foreach (TrapState tr in f.Traps)
            {
                counts.TryGetValue(tr.TrapId, out int n);
                counts[tr.TrapId] = n + 1;
            }
        }

        private static int Sum(Dictionary<string, int> d)
        {
            int s = 0;
            foreach (int v in d.Values) s += v;
            return s;
        }

        private static void AssertCounts(Dictionary<string, int> d, int spike, int bog, int alarm, int warp)
        {
            Assert.AreEqual(spike, Get(d, "trap_spike"), "spike");
            Assert.AreEqual(bog, Get(d, "trap_bog"), "bog");
            Assert.AreEqual(alarm, Get(d, "trap_alarm"), "alarm");
            Assert.AreEqual(warp, Get(d, "trap_warp"), "warp");
        }

        private static int Get(Dictionary<string, int> d, string k) => d.TryGetValue(k, out int v) ? v : 0;

        // ---------------------------------------------------------------- regeneration (AD-03, R-020)

        [Test]
        public void R020_RetriedFloorsLeaveNoTraceInDecksOrGuarantees()
        {
            // minStairsWalk 34: the stairs are 27..37 columns apart, so some attempts fail and are retried
            ContentDb db = GenFixtures.DbWith("rooms", "layout.minStairsWalk", "34");
            int retried = 0;
            for (uint seed = 1; seed <= 6; seed++)
            {
                List<FloorTrace> t = GenFixtures.Trace(seed, "sparknut", 4, null, db);
                foreach (FloorTrace ft in t)
                {
                    if (ft.Floor.Diagnostics.Attempts > 1) retried++;
                    CollectionAssert.IsEmpty(ft.Violations, "seed " + seed + " floor " + ft.Floor.Number);
                    CollectionAssert.IsEmpty(GenChecks.Ac09(ft), "seed " + seed + " floor " + ft.Floor.Number);
                }
            }
            Assert.Greater(retried, 0, "the edited layout must make some attempts fail");
        }

        [Test]
        public void R020_AllAttemptsFailingThrowsAndChangesNothing()
        {
            ContentDb db = GenFixtures.DbWith("rooms", "layout.minStairsWalk", "200");
            RuleSet rules = GenFixtures.GenRules();
            World w = World.CreateBlank(db, rules, 3, "sparknut");
            rules.Floors.SetupRun(w);
            GenState before = w.Gen;
            string print = WorldJson.Encode(w);

            GenerationFailedException e = Assert.Throws<GenerationFailedException>(() => rules.Floors.Build(w, 1));

            Assert.AreEqual(100, e.Attempts, "rooms.json maxAttempts");
            Assert.AreEqual(1, e.Floor);
            Assert.AreSame(before, w.Gen, "the run's generation state is untouched");
            Assert.AreEqual(print, WorldJson.Encode(w), "no creature, deck or guarantee change");
        }

        /// <summary>
        /// Review R3: attempts that fail AFTER trap, item, guarantee and spawn deck draws (wild placement, minWildWalk raised)
        /// must leave the run exactly as the kept attempt alone would: GenState after the floor = a replay of only the kept
        /// attempt on the pre-floor state, AC-09 draw counts and the spawn deck (F-012 AC-07) match the floor.
        /// The failed attempts are replayed (internal FloorAttempt, AD-21) to prove they failed late and had drawn cards.
        /// </summary>
        [Test]
        public void R020_LateFailingAttemptsAfterDrawsLeaveNoTrace()
        {
            ContentDb db = GenFixtures.DbWith("rooms", "layout.minWildWalk", LateFailWildWalk);
            int late = 0;
            for (uint seed = 1; seed <= 6; seed++)
            {
                foreach (FloorTrace ft in GenFixtures.Trace(seed, "sparknut", 4, null, db))
                {
                    string at = "seed " + seed + " floor " + ft.Floor.Number;
                    CollectionAssert.IsEmpty(ft.Violations, at);
                    CollectionAssert.IsEmpty(GenChecks.Ac09(ft), at);
                    CollectionAssert.IsEmpty(GenChecks.SpawnDeckAfterGeneration(ft), at);
                    int kept = ft.Floor.Diagnostics.Attempts - 1;
                    for (int k = 0; k < kept; k++)
                    {
                        FloorAttempt failed = Replay(db, ft, seed, k, out GenState clone, out Deck spawn);
                        Assert.IsFalse(failed.Run(), at + " attempt " + k);
                        if (!failed.Failure.StartsWith("wilds:", StringComparison.Ordinal)) continue; // an early (layout) failure
                        Assert.Greater(spawn.DrawCount, 0, "the failed attempt had drawn spawn cards");
                        Assert.IsNotEmpty(GenChecks.GenStateDiff(ft.GenBefore, clone), "the failed attempt had drawn generation cards");
                        late++;
                    }
                    FloorAttempt ok = Replay(db, ft, seed, kept, out GenState keptClone, out _);
                    Assert.IsTrue(ok.Run(), at);
                    CollectionAssert.IsEmpty(GenChecks.GenStateDiff(keptClone, ft.GenAfter), at + ": state = pre-floor state + kept attempt only");
                }
            }
            Assert.Greater(late, 0, "the edited layout must make some attempts fail late");
        }

        /// <summary>minWildWalk that makes some (not all) attempts fail at wild placement.</summary>
        private const string LateFailWildWalk = "26";

        private static FloorAttempt Replay(ContentDb db, FloorTrace ft, uint seed, int k, out GenState clone, out Deck spawn)
        {
            FloorDef def = db.Floor(ft.Floor.Number);
            clone = ft.GenBefore.Clone();
            spawn = SpawnRules.CreateSpawnDeck(ft.World, def);
            var rng = new RngStream(StreamKind.Gen, Seeds.Create(seed, StreamKind.Gen, def.Floor, k));
            return new FloorAttempt(ft.World, def, clone, ft.GenBefore, rng, spawn, new DungeonGenerator().Painters);
        }

        [Test]
        public void R020_AllAttemptsFailingLateThrowsAndChangesNothing()
        {
            ContentDb db = GenFixtures.DbWith("rooms", "layout.minWildWalk", "200");
            RuleSet rules = GenFixtures.GenRules();
            World w = World.CreateBlank(db, rules, 3, "sparknut");
            rules.Floors.SetupRun(w);
            GenState before = w.Gen;
            string print = WorldJson.Encode(w);

            GenerationFailedException e = Assert.Throws<GenerationFailedException>(() => rules.Floors.Build(w, 1));

            StringAssert.Contains("wilds:", e.Message, "failed after traps, items and spawn draws");
            Assert.AreSame(before, w.Gen);
            Assert.AreEqual(print, WorldJson.Encode(w));
        }

        /// <summary>
        /// Fix pass 1 (found by the independent R-020 checker): before the fix these seeds generated doors touching at a room
        /// corner (seed 126 floor 7: entrance corridor and special-room corridor met at a normal room's two corner doors;
        /// seeds 123/129 floor 9, 187 floor 1, 188 floor 2 similar). No door may touch another door, even diagonally.
        /// </summary>
        [TestCase(123u)]
        [TestCase(126u)]
        [TestCase(129u)]
        [TestCase(187u)]
        [TestCase(188u)]
        public void R020_NoTwoDoorsTouch(uint seed)
        {
            foreach (FloorTrace ft in GenFixtures.Trace(seed, GenFixtures.StarterFor(seed), 9))
            {
                if (ft.Floor.Kind != FloorKind.Normal) continue;
                string at = "seed " + seed + " floor " + ft.Floor.Number;
                TileGrid g = ft.Floor.Grid;
                for (int y = 1; y < g.Height - 1; y++)
                {
                    for (int x = 1; x < g.Width - 1; x++)
                    {
                        if (!IsDoor(g[new Pos(x, y)])) continue;
                        foreach (Dir d in Dirs.All) Assert.IsFalse(IsDoor(g[new Pos(x, y).Step(d)]), at + ": doors touch at (" + x + "," + y + ")");
                    }
                }
                CollectionAssert.IsEmpty(GenChecks.R020(ft), at);
            }
        }

        private static bool IsDoor(Tile t) => t == Tile.Door || t == Tile.SecretDoor;

        [Test]
        public void W3_AcCheckPairsEvolvedFormsWithTheirLevel()
        {
            var cards = new List<string> { "clodpup", "cairnhound", "frostcap" };
            Assert.IsTrue(GenChecks.FromDeck(cards, "clodpup", 6));
            Assert.IsFalse(GenChecks.FromDeck(new List<string> { "clodpup" }, "cairnhound", 6), "evolved below evolveLevel");
            Assert.IsTrue(GenChecks.FromDeck(new List<string> { "clodpup" }, "cairnhound", 7));
            Assert.IsFalse(GenChecks.FromDeck(new List<string> { "clodpup" }, "clodpup", 7), "first stage at evolveLevel");
            Assert.IsTrue(GenChecks.FromDeck(cards, "cairnhound", 3), "a cairnhound card is the evolved form itself");
            Assert.IsTrue(GenChecks.FromDeck(cards, "frostcap", 9));
            Assert.IsFalse(GenChecks.FromDeck(cards, "diverbug", 2));
        }

        [Test]
        public void IC12_BuildNeedsSetupAndAKnownFloor()
        {
            RuleSet rules = GenFixtures.GenRules();
            World w = World.CreateBlank(Db, rules, 1, "sparknut");

            Assert.Throws<InvalidOperationException>(() => rules.Floors.Build(w, 1), "before SetupRun");
            rules.Floors.SetupRun(w);
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.Floors.Build(w, 11));
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.Floors.Build(w, 0));
        }

        [Test]
        public void IC12_DiagnosticsRecordAttemptsRoomsAndDraws()
        {
            FloorTrace t = GenFixtures.Trace(4, "sparknut", 1)[0];
            FloorDiagnostics d = t.Floor.Diagnostics;

            Assert.IsTrue(d.Attempts >= 1);
            Assert.AreEqual(RoomRole.Entrance, d.Rooms[0].Role);
            Assert.AreEqual(RoomRole.Exit, d.Rooms[1].Role);
            Assert.AreEqual("room_empty", d.Rooms[0].RoomTypeId);
            foreach (string key in new[] { "roomDeck", "specialDeck", "trapDeck", "genCategory", "genKind:dew", "genKind:charm", "genKind:fruit", "genKind:ribbon", "genKind:knot" })
                Assert.IsTrue(d.DeckDraws.ContainsKey(key), key);
            Assert.AreEqual(t.Floor.Piles.Count, d.Placements.Count);
        }

        // ---------------------------------------------------------------- light versions of the [Sim] ACs (seeds 1–3)

        [TestCase(1u)]
        [TestCase(2u)]
        [TestCase(3u)]
        public void F011_AC01_AC03_AC06_AC09_Light_EveryNormalFloorPassesTheChecks(uint seed)
        {
            string starter = GenFixtures.StarterFor(seed);
            List<FloorTrace> t = GenFixtures.Trace(seed, starter, 9);
            foreach (int fl in GenFixtures.NormalFloors)
            {
                FloorTrace ft = t[fl - 1];
                string at = "seed " + seed + " floor " + fl;
                CollectionAssert.IsEmpty(ft.Violations, at + " R-020");
                CollectionAssert.IsEmpty(GenChecks.R020(ft), at + " R-020 (independent checker)");
                CollectionAssert.IsEmpty(GenChecks.Ac03(ft, starter), at + " AC-03");
                CollectionAssert.IsEmpty(GenChecks.Ac06(ft, out _, out _), at + " AC-06");
                CollectionAssert.IsEmpty(GenChecks.Ac09(ft), at + " AC-09");
                CollectionAssert.IsEmpty(GenChecks.SpawnDeckAfterGeneration(ft), at + " F-012 AC-07");
                Assert.AreEqual(1, GenFixtures.CountRole(ft.Floor, RoomRole.Special), at + " AC-04 one special room");
                if (fl == 1) Assert.AreEqual(0, GenFixtures.CountRole(ft.Floor, RoomRole.Secret), "AC-04: no secret room on floor 1");
            }
        }

        [TestCase(1u)]
        [TestCase(2u)]
        [TestCase(3u)]
        public void F015_AC01_AC03_AC04_Light_GuaranteesFruitAndLampOverARun(uint seed)
        {
            List<FloorTrace> t = GenFixtures.Trace(seed, "sparknut", 9);
            int lamps = 0;
            int lampFloor = t[0].LampFloor;
            for (int b = 0; b < 2; b++)
            {
                int start = b == 0 ? 1 : 6;
                int sturdy = 0, temper = 0, ribbon = 0;
                for (int fl = start; fl < start + 4; fl++)
                {
                    FloorTrace ft = t[fl - 1];
                    sturdy += ft.CountPlaced("dew_sturdy", PlacementSource.Guarantee);
                    temper += ft.CountPlaced("charm_temper", PlacementSource.Guarantee);
                    ribbon += ft.CountPlaced("bond_ribbon", PlacementSource.Guarantee);
                    Assert.IsTrue(ft.CountPlaced("glow_fruit", PlacementSource.Fruit) >= 1, "AC-03 floor " + fl);
                    foreach (ItemPlacement ip in ft.Floor.Diagnostics.Placements)
                    {
                        bool guaranteed = ip.Source == PlacementSource.Guarantee || ip.Source == PlacementSource.Fruit || ip.Source == PlacementSource.Lamp;
                        if (guaranteed) Assert.IsFalse(GenFixtures.InSecret(ft.Floor, ip.Cell), ip.ItemId + " in a secret room");
                        if (ip.Source == PlacementSource.Lamp)
                        {
                            lamps++;
                            Assert.AreEqual(lampFloor, fl);
                        }
                    }
                }
                // F-015 AC-01 (SPIRITDEPTHS-043): floors 1–4 ribbon 2 / sturdy 0 / temper 0 (their share is the start bag),
                // floors 6–9 sturdy 2 / temper 3 / ribbon 2.
                Assert.AreEqual(b == 0 ? 0 : 2, sturdy, "AC-01 bundle " + b);
                Assert.AreEqual(b == 0 ? 0 : 3, temper, "AC-01 bundle " + b);
                Assert.AreEqual(2, ribbon, "AC-01 bundle " + b);
            }
            Assert.AreEqual(1, lamps, "AC-04 exactly one lamp");
            CollectionAssert.Contains(new[] { 2, 3, 4, 6, 7, 8 }, lampFloor);
        }

        /// <summary>F-010 AC-10 light version: the initial wilds are asleep or wandering, the special room ones asleep
        /// (the per-group ratios over 1000 seeds — floor 1 67–73 %, floors 2–4 57–63 %, floors 6–9 27–33 % — are the Sim).</summary>
        [Test]
        public void F010_AC10_Light_InitialWildsSleepOrWander()
        {
            int sleeping = 0, total = 0;
            for (uint seed = 1; seed <= 3; seed++)
            {
                foreach (FloorTrace ft in GenFixtures.Trace(seed, "sparknut", 9))
                {
                    if (ft.Floor.Kind != FloorKind.Normal) continue;
                    int initial = Db.Floor(ft.Floor.Number).InitialWilds;
                    for (int i = 0; i < initial; i++)
                    {
                        total++;
                        if (ft.Wilds[i].Ai == WildAiState.Sleeping) sleeping++;
                        else Assert.AreEqual(WildAiState.Wandering, ft.Wilds[i].Ai);
                    }
                }
            }
            Assert.Greater(sleeping, 0);
            Assert.Less(sleeping, total);
        }

        // ---------------------------------------------------------------- room painters

        [Test]
        public void IC12_PillarsKeepTheRoomConnectedAndStayAwayFromDoors()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                PaintContext ctx = Ctx(seed, out RoomInfo room, 6, 7);
                new PillarsRoomPainter().Paint(ctx, room);
                int pillars = Count(ctx, room, Tile.Wall);
                Assert.That(pillars, Is.InRange(2, 4), "seed " + seed);
                Assert.IsTrue(ctx.IsInteriorConnected(room));
                for (int y = room.Y; y < room.Y + room.H; y++)
                {
                    for (int x = room.X; x < room.X + room.W; x++)
                    {
                        var p = new Pos(x, y);
                        if (ctx.Grid[p] == Tile.Wall) Assert.IsFalse(ctx.IsNextToDoor(p), "pillar next to the door at " + p);
                    }
                }
            }
            PaintContext small = Ctx(1, out RoomInfo r5, 5, 8);
            new PillarsRoomPainter().Paint(small, r5);
            Assert.AreEqual(0, Count(small, r5, Tile.Wall), "below minInner 6 → empty room");
        }

        [Test]
        public void IC12_GrassPondAshShrinePainters()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                PaintContext g = Ctx(seed, out RoomInfo room, 6, 6);
                new GrassRoomPainter().Paint(g, room);
                Assert.That(Count(g, room, Tile.TallGrass), Is.InRange(15, 21), "36 cells: ceil(14.4)..floor(21.6)");

                PaintContext p = Ctx(seed, out room, 6, 6);
                new PondRoomPainter().Paint(p, room);
                Assert.That(Count(p, room, Tile.Water), Is.InRange(11, 18), "36 cells: ceil(10.8)..floor(18)");
            }
            PaintContext a = Ctx(1, out RoomInfo ar, 4, 5);
            new AshRoomPainter().Paint(a, ar);
            Assert.AreEqual(20, Count(a, ar, Tile.Ash));
            PaintContext s = Ctx(1, out RoomInfo sr, 5, 4);
            new ShrineRoomPainter().Paint(s, sr);
            Assert.AreEqual(Tile.Spring, s.Grid[new Pos(sr.X + 2, sr.Y + 1)]);
            Assert.AreEqual(1, Count(s, sr, Tile.Spring));
        }

        /// <summary>A w×h room at (2,2) in a wall grid with one door on its west wall at (1,3).</summary>
        private static PaintContext Ctx(int seed, out RoomInfo room, int w, int h)
        {
            var grid = new TileGrid(w + 4, h + 4, Tile.Wall);
            for (int y = 2; y < 2 + h; y++)
            {
                for (int x = 2; x < 2 + w; x++) grid.SetTile(new Pos(x, y), Tile.Floor);
            }
            grid.SetTile(new Pos(1, 3), Tile.Door);
            room = new RoomInfo(2, 2, w, h, "room_empty", RoomRole.Normal);
            var rng = new RngStream(StreamKind.Gen, Seeds.Create((uint)seed, StreamKind.Gen, 1, 0));
            return new PaintContext(grid, rng, Db, Db.Floor(1));
        }

        private static int Count(PaintContext ctx, RoomInfo room, Tile t)
        {
            int n = 0;
            for (int y = room.Y; y < room.Y + room.H; y++)
            {
                for (int x = room.X; x < room.X + room.W; x++)
                {
                    if (ctx.Grid[new Pos(x, y)] == t) n++;
                }
            }
            return n;
        }
    }
}
