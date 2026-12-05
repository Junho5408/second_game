using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>
    /// Spawn deck, wild creation and respawn (F-012, R-021, R-002 ① (d)). Turn-engine scenarios use GenFixtures.GenRules
    /// (session + generator + respawn only): no wild brain is installed there, so wilds wait and cannot disturb the timing.
    /// </summary>
    public class RespawnTests
    {
        private static ContentDb Db => GenFixtures.Db;

        private static ScenarioBuilder B() => new ScenarioBuilder(Db, GenFixtures.GenRules());

        [Test]
        public void F012_AC01_TenDrawsEmptyTheFloorOneDeckAndItRefillsBeforeTheEleventh()
        {
            World w = GenFixtures.BlankWorld(1, "sparknut");
            Deck deck = SpawnRules.CreateSpawnDeck(w, Db.Floor(1));
            var rng = new RngStream(StreamKind.Progress, Seeds.Create(1, StreamKind.Progress));
            var counts = new Dictionary<string, int>();
            for (int i = 0; i < 10; i++)
            {
                string id = deck.Draw(rng);
                counts.TryGetValue(id, out int n);
                counts[id] = n + 1;
            }

            Assert.AreEqual(3, counts["frostcap"]);
            Assert.AreEqual(1, counts["diverbug"]);
            Assert.AreEqual(3, counts["clodpup"]);
            Assert.AreEqual(1, counts["staticfluff"]);
            Assert.AreEqual(1, counts["puddlit"], "@unchosen1 of a sparknut run");
            Assert.AreEqual(1, counts["frostbun"], "@unchosen2 of a sparknut run");
            Assert.AreEqual(6, counts.Count);
            Assert.AreEqual(10, deck.Remaining, "full again before the 11th draw");
        }

        [TestCase("sparknut", "puddlit", "frostbun")]
        [TestCase("puddlit", "sparknut", "frostbun")]
        [TestCase("frostbun", "sparknut", "puddlit")]
        public void R021_UnchosenCardsAreTheOtherStartersInStarterOrder(string starter, string first, string second)
        {
            World w = GenFixtures.BlankWorld(1, starter);
            Assert.AreEqual(first, SpawnRules.ResolveDeckId(w, "@unchosen1"));
            Assert.AreEqual(second, SpawnRules.ResolveDeckId(w, "@unchosen2"));
            Assert.AreEqual("clodpup", SpawnRules.ResolveDeckId(w, "clodpup"));
        }

        [Test]
        public void F012_AC02_ClodpupAtLevelSevenAppearsAsCairnhound()
        {
            ScenarioBuilder b = B().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            Creature c = SpawnRules.CreateWild(s.World, "clodpup", 7, new Pos(4, 4), WildAiState.Wandering, s.World.Now, false);

            Assert.AreEqual("cairnhound", c.SpeciesId);
            CollectionAssert.AreEqual(new[] { "mud_toss", "clay_shell", "sludge_snare" }, c.MoveSlots);
            Assert.AreEqual(Side.Wild, c.Side);
            Assert.AreEqual(GameTime.FromTurns(1), c.NextTime, "born at 0 → acts at 1.0 (R-002)");
            Assert.AreEqual(c.MaxHp, c.Hp);
        }

        [TestCase("foxfire", 11, "foxfire", new[] { "cinder_nip", "ash_wave", "bonfire_lance" })]
        [TestCase("hearthtail", 8, "hearthtail", new[] { "spark_flick", "cinder_nip", "hearth_glow" })]
        [TestCase("sparknut", 8, "hearthtail", new[] { "spark_flick", "cinder_nip", "hearth_glow" })]
        public void F012_AC03_WildsKnowTheLastThreeLineageMoves(string species, int level, string shown, string[] moves)
        {
            ScenarioBuilder b = B().Room(5, 5);
            b.Hero("puddlit", 1, 1, 1);
            GameSession s = b.Build();

            Creature c = SpawnRules.CreateWild(s.World, species, level, new Pos(4, 4), WildAiState.Sleeping, s.World.Now, false);

            Assert.AreEqual(shown, c.SpeciesId);
            CollectionAssert.AreEqual(moves, c.MoveSlots);
            Assert.AreEqual(WildAiState.Sleeping, c.Ai);
        }

        [Test]
        public void R021_WildLevelIsUniformInTheFloorRange()
        {
            var rng = new RngStream(StreamKind.Gen, Seeds.Create(3, StreamKind.Gen, 4, 0));
            var seen = new HashSet<int>();
            for (int i = 0; i < 50; i++) seen.Add(SpawnRules.WildLevel(rng, Db.Floor(4), 0));
            CollectionAssert.AreEquivalent(new[] { 4, 5 }, seen);
            Assert.That(SpawnRules.WildLevel(rng, Db.Floor(9), 1), Is.InRange(11, 12), "floor 9 range 10–11 + bonus 1");
        }

        // ---------------------------------------------------------------- respawn timing (F-012 AC-04, AC-05)

        /// <summary>Room(20,3): from the hero at (1,2) the cells x ≥ 11 are ≥ 10 steps away and out of sight (d² ≥ 100 > 72).</summary>
        private static ScenarioBuilder Corridor(int wilds)
        {
            ScenarioBuilder b = B().Room(20, 3).Floor(1);
            b.Hero("sparknut", 1, 1, 2);
            int[][] cells = { new[] { 18, 1 }, new[] { 19, 2 }, new[] { 20, 3 }, new[] { 20, 1 } };
            for (int i = 0; i < wilds; i++) b.Put("clodpup", 1, Side.Wild, cells[i][0], cells[i][1]).Ai(WildAiState.Sleeping);
            return b;
        }

        [Test]
        public void F012_AC04_OneWildShortAtArrivalPlusSixtySpawnsOneOutOfSightAndFar()
        {
            GameSession s = Corridor(3).Spawning(4, 0).Build();

            StepResult before = s.Testing.WaitUntil(59);
            Assert.AreEqual(GameTime.FromTurns(59), s.World.Now);
            Assert.AreEqual(4, s.World.Creatures.Count, "nothing at 59");
            Assert.AreEqual(0, Spawned(before).Count);

            StepResult r = s.Submit(Command.Wait());

            List<CreatureSpawnedEvent> spawned = Spawned(r);
            Assert.AreEqual(1, spawned.Count);
            CreatureSpawnedEvent e = spawned[0];
            Assert.AreEqual(GameTime.FromTurns(60), e.Time);
            Assert.AreEqual(SpawnReason.Respawn, e.Reason);
            Assert.AreEqual(Side.Wild, e.Side);
            World w = s.World;
            Creature c = w.Get(e.Id);
            Assert.AreEqual(5, w.Creatures.Count);
            Assert.AreEqual(WildAiState.Wandering, c.Ai);
            Assert.AreEqual(GameTime.FromTurns(61), c.NextTime);
            Assert.IsFalse(w.IsPartyVisible(c.Pos), "outside party sight");
            Assert.IsTrue(WalkDistance.Between(w.Floor.Grid, w.Hero.Pos, c.Pos) >= 10);
            Assert.That(c.Level, Is.InRange(1, 2), "floor 1 range");
            Assert.AreEqual(1, w.Floor.RespawnsDone);
            Assert.AreEqual(1, w.Floor.SpawnDeck.DrawCount);
        }

        [Test]
        public void F012_AC04_NoSpawnWhenTheInitialCountIsAlive()
        {
            GameSession s = Corridor(4).Spawning(4, 0).Build();

            StepResult r = s.Testing.WaitUntil(61);

            Assert.AreEqual(0, Spawned(r).Count);
            Assert.AreEqual(5, s.World.Creatures.Count);
            Assert.AreEqual(0, s.World.Floor.SpawnDeck.DrawCount, "no draw when nobody spawns");
        }

        [Test]
        public void F012_AC05_ArrivalAtTwelveAndAHalfChecksAtSeventyThreeAndOneThirtyThree()
        {
            GameSession s = Corridor(0).Time(12.5).Spawning(4, 12.5).Build();

            StepResult first = s.Testing.WaitUntil(73); // the hero acts at x.5 → stops at 73.5
            List<CreatureSpawnedEvent> spawned = Spawned(first);
            Assert.AreEqual(1, spawned.Count, "nothing at 60 or 72, one at 73");
            Assert.AreEqual(GameTime.FromTurns(73), spawned[0].Time);
            Assert.AreEqual(GameTime.FromTurns(74), s.World.Get(spawned[0].Id).NextTime);

            spawned = Spawned(s.Testing.WaitUntil(140));
            Assert.AreEqual(1, spawned.Count);
            Assert.AreEqual(GameTime.FromTurns(133), spawned[0].Time);
        }

        [TestCase(12.5, 73, true)]
        [TestCase(12.5, 72, false)]
        [TestCase(12.5, 13, false)]
        [TestCase(12.5, 133, true)]
        [TestCase(12.5, 73.5, false)]
        [TestCase(0, 0, false)]
        [TestCase(0, 60, true)]
        [TestCase(0, 90, false)]
        [TestCase(0, 120, true)]
        public void F012_AC05_CheckTimes(double arrival, double t, bool check)
        {
            GameSession s = Corridor(0).Time(arrival).Spawning(4, arrival).Build();
            Assert.AreEqual(check, RespawnPhase.IsCheckTime(s.World, s.World.Floor, GameTime.FromDouble(t)));
        }

        /// <summary>QA OBS-2: time phases also run at fractional times (status ticks); respawn acts only on its whole schedule.</summary>
        [Test]
        public void OBS2_FractionalPhaseTimesDoNotTriggerRespawn()
        {
            RuleSet rules = RuleSetFactory.CreateSessionOnly();
            rules.Floors = new DungeonGenerator();
            rules.TimePhases.Add(new RespawnPhase());
            var half = new HalfTurnPhase();
            rules.TimePhases.Add(half);
            rules.Freeze();
            var b = new ScenarioBuilder(Db, rules).Room(20, 3).Spawning(4, 0);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            StepResult r = s.Testing.WaitUntil(125);

            List<CreatureSpawnedEvent> spawned = Spawned(r);
            Assert.AreEqual(2, spawned.Count);
            Assert.AreEqual(GameTime.FromTurns(60), spawned[0].Time);
            Assert.AreEqual(GameTime.FromTurns(120), spawned[1].Time);
            Assert.AreEqual(2, s.World.Floor.RespawnsDone);
            Assert.IsTrue(s.World.Now >= GameTime.FromTurns(125));
        }

        /// <summary>A phase with events at every x.5 (like a status tick) — no effect, it only makes the engine call Run there.</summary>
        private sealed class HalfTurnPhase : ITimePhase
        {
            public int Order => 100;

            public GameTime? NextTime(World w, GameTime after)
            {
                GameTime half = GameTime.FromTurns(after.FloorTurns) + new GameTime(2);
                return half > after ? half : half + GameTime.FromTurns(1);
            }

            public void Run(World w, GameTime t)
            {
            }
        }

        [Test]
        public void R021_NoFreeFarCellMeansNoSpawnAndNoDraw()
        {
            ScenarioBuilder b = B().Room(5, 1).Spawning(2, 0);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Testing.WaitUntil(61);

            Assert.AreEqual(0, Spawned(r).Count);
            Assert.AreEqual(0, s.World.Floor.SpawnDeck.DrawCount);
            Assert.AreEqual(0, s.World.Floor.RespawnsDone);
        }

        // ---------------------------------------------------------------- R-021 cell filters, one at a time (review R4, R1)

        private static void AssertNoSpawnBy61(GameSession s, string why)
        {
            StepResult r = s.Testing.WaitUntil(61);
            Assert.AreEqual(0, Spawned(r).Count, why);
            Assert.AreEqual(0, s.World.Floor.SpawnDeck.DrawCount, why + ": no card drawn");
        }

        private static Creature SpawnAt60(GameSession s)
        {
            List<CreatureSpawnedEvent> spawned = Spawned(s.Testing.WaitUntil(60));
            Assert.AreEqual(1, spawned.Count);
            Assert.AreEqual(GameTime.FromTurns(60), spawned[0].Time);
            return s.World.Get(spawned[0].Id);
        }

        /// <summary>Room(11,1), hero (1,1): (11,1) is the only cell at walking distance ≥ 10 (and out of sight, d² = 100).
        /// Control for the single-cell filters below; also pins "≥ 10" as inclusive.</summary>
        [Test]
        public void R021_OnlyFarCellIsChosen()
        {
            ScenarioBuilder b = B().Room(11, 1).Spawning(1, 0);
            b.Hero("sparknut", 1, 1, 1);

            Creature c = SpawnAt60(b.Build());

            Assert.AreEqual(new Pos(11, 1), c.Pos);
        }

        [Test]
        public void R021_FilterTrap_TheOnlyFarCellHoldsATrap()
        {
            ScenarioBuilder b = B().Room(11, 1).Spawning(1, 0).Trap("trap_spike", 11, 1, true);
            b.Hero("sparknut", 1, 1, 1);
            AssertNoSpawnBy61(b.Build(), "no trap cell");
        }

        [Test]
        public void R021_FilterCreature_TheOnlyFarCellHoldsAWild()
        {
            ScenarioBuilder b = B().Room(11, 1).Spawning(2, 0);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 11, 1).Ai(WildAiState.Sleeping);
            AssertNoSpawnBy61(b.Build(), "no occupied cell");
        }

        [Test]
        public void R021_FilterFloorTile_TheOnlyFarCellIsADoor()
        {
            ScenarioBuilder b = B().Room(11, 1).Spawning(1, 0).Door((11, 1));
            b.Hero("sparknut", 1, 1, 1);
            AssertNoSpawnBy61(b.Build(), "doors are not floor cells");
        }

        /// <summary>Room(9,1), tall grass at (2,1): cells 3..9 are out of sight but at most 8 steps away.</summary>
        [Test]
        public void R021_FilterWalk_OutOfSightButNearCellsAreNotUsed()
        {
            ScenarioBuilder b = B().Room(9, 1).Spawning(1, 0).Grass((2, 1));
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(5, 1)), "precondition: behind the grass");
            AssertNoSpawnBy61(s, "walk < 10");
        }

        /// <summary>Room(20,1): cells x ≥ 11 are ≥ 10 steps from the hero but all inside the ally's sight at (19,1).</summary>
        [Test]
        public void R021_FilterSight_FarCellsSeenByAnAllyAreNotUsed()
        {
            ScenarioBuilder b = B().Room(20, 1).Spawning(1, 0);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Ally, 19, 1);
            AssertNoSpawnBy61(b.Build(), "party sight (the ally's)");
        }

        [Test]
        public void R021_SummonsDoNotCountAsLivingWilds()
        {
            ScenarioBuilder b = B().Room(20, 1).Spawning(1, 0);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 20, 1).Ai(WildAiState.Sleeping).Summon();

            Creature c = SpawnAt60(b.Build());

            Assert.IsFalse(c.IsSummon);
        }

        /// <summary>Review R1 (Orchestrator decision: R-021 as written): walking distance ∞ is ≥ 10, so cells the hero cannot
        /// reach are candidates — a hero walled in still gets a respawn on the other side at a + 60.</summary>
        [Test]
        public void R021_UnreachableCellsAreCandidates_WalledInHero()
        {
            ScenarioBuilder b = B().Room(20, 3).Spawning(1, 0).Wall((3, 1), (3, 2), (3, 3));
            b.Hero("sparknut", 1, 1, 2);

            GameSession s = b.Build();

            Creature c = SpawnAt60(s);

            Assert.IsTrue(c.Pos.X >= 4, "spawned behind the wall at " + c.Pos);
            Assert.AreEqual(DistanceField.Unreachable, WalkDistance.Between(s.World.Floor.Grid, s.World.Hero.Pos, c.Pos));
        }

        /// <summary>Review W4: fewer wilds than the initial count, but respawn off (or no deck) → nothing at 60 or 120.</summary>
        [Test]
        public void R021_RespawnOffOrNoDeckMeansNoSpawnEvenWhenShort()
        {
            GameSession off = Corridor(0).Spawning(4, 0).Build();
            off.World.Floor.RespawnEnabled = false; // internal setter (AD-21): no public way to switch a floor's respawn off
            StepResult r = off.Testing.WaitUntil(121);
            Assert.AreEqual(0, Spawned(r).Count);
            Assert.AreEqual(0, off.World.Floor.SpawnDeck.DrawCount);

            GameSession noDeck = Corridor(0).Spawning(4, 0).Build();
            noDeck.World.Floor.SpawnDeck = null;
            Assert.AreEqual(0, Spawned(noDeck.Testing.WaitUntil(121)).Count);
        }

        // ---------------------------------------------------------------- generated floors (F-012 AC-06, AC-07)

        [Test]
        public void F012_AC06_BossFloorsNeverSpawn()
        {
            GameSession s = ScenarioBuilder.FromNewRun(Db, 1, "sparknut", 5, GenFixtures.GenRules()).Build();

            StepResult r = s.Testing.WaitUntil(200);

            Assert.AreEqual(0, Spawned(r).Count);
            Assert.AreEqual(1, GenFixtures.WildsOf(s.World).Count, "the boss only");
            Assert.IsNull(s.World.Floor.SpawnDeck);
        }

        [Test]
        public void F012_AC07_GeneratedWildsUseTheDeckAndRespawnContinuesIt()
        {
            GameSession s = ScenarioBuilder.FromNewRun(Db, 3, "sparknut", 1, GenFixtures.GenRules()).Build();
            World w = s.World;
            Deck deck = w.Floor.SpawnDeck;
            List<Creature> wilds = GenFixtures.WildsOf(w);
            Assert.AreEqual(deck.Size - wilds.Count, deck.Remaining, "one card per generated wild (initial + nest + vault)");

            foreach (Creature c in wilds) s.Testing.Remove(c.Id);
            var before = new Dictionary<string, int>();
            foreach (DeckCard card in deck.Cards) before[card.Id] = card.Remaining;
            int remaining = deck.Remaining;

            StepResult r = s.Testing.WaitUntil(60);

            List<CreatureSpawnedEvent> spawned = Spawned(r);
            Assert.AreEqual(1, spawned.Count);
            string species = spawned[0].SpeciesId;
            Assert.Greater(before[species], 0, "the respawn species is one of the cards left");
            Assert.AreEqual(remaining - 1, deck.Remaining);
            int after = 0;
            foreach (DeckCard card in deck.Cards)
            {
                if (card.Id == species) after = card.Remaining;
            }
            Assert.AreEqual(before[species] - 1, after);
        }

        private static List<CreatureSpawnedEvent> Spawned(StepResult r)
        {
            var list = new List<CreatureSpawnedEvent>();
            foreach (GameEvent e in r.Events)
            {
                if (e is CreatureSpawnedEvent c) list.Add(c);
            }
            return list;
        }
    }
}
