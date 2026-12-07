using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA SPIRITDEPTHS-009 — R-021 / F-012 respawn on real generated floors reached by Descend: exact schedule a + 60k with
    /// a = ceil(arrival) (whole, fractional and quarter arrivals), noise phases at every quarter, one wild per check, stop at the
    /// initial count, the candidate rules re-checked with QA's own BFS, and the spawn deck continued across many respawns
    /// (aligned blocks of deck size are exact permutations of the deck, refills on time).
    /// </summary>
    public class QaRespawnTests
    {
        private static ContentDb Db => QaGen.Db;

        /// <summary>Asks the engine for a time event at every non-whole quarter (like status ticks); does nothing.</summary>
        private sealed class QuarterNoise : ITimePhase
        {
            internal int Calls;

            public int Order => 50;

            public GameTime? NextTime(World w, GameTime after)
            {
                var t = new GameTime(after.Quarters + 1);
                if (t.IsWhole) t = new GameTime(t.Quarters + 1);
                return t;
            }

            public void Run(World w, GameTime t)
            {
                if (!t.IsWhole) Calls++;
            }
        }

        private static List<CreatureSpawnedEvent> Spawns(StepResult r)
        {
            var list = new List<CreatureSpawnedEvent>();
            foreach (GameEvent e in r.Events)
            {
                if (e is CreatureSpawnedEvent c && c.Reason == SpawnReason.Respawn) list.Add(c);
            }
            return list;
        }

        /// <summary>
        /// Room → Descend at <paramref name="arrival"/> to the generated floor 2 (initial 5); all its wilds removed; the hero
        /// waits to t = a + 400. Respawns exactly at a+60, …, a+300 (five, one each), none at a+360 (5 alive = initial).
        /// </summary>
        [TestCase(37.25, 38)]
        [TestCase(37.5, 38)]
        [TestCase(37.75, 38)]
        [TestCase(90.0, 90)]
        [TestCase(0.0, 0)]
        [TestCase(119.5, 120)]
        public void R021_RealFloorScheduleIsEverySixtyFromTheCeiledArrival(double arrival, int a)
        {
            var noise = new QuarterNoise();
            var b = new ScenarioBuilder(Db, QaGen.Rules(noise)).Room(5, 3).Stairs(2, 2).Time(arrival).Floor(1);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.Descend()).Accepted);
            World w = s.World;
            Assert.AreEqual(2, w.Floor.Number);
            Assert.AreEqual(GameTime.FromDouble(arrival), w.Floor.ArrivalTime);
            foreach (Creature c in QaGen.Wilds(w)) s.Testing.Remove(c.Id);
            int deckBefore = w.Floor.SpawnDeck.DrawCount;
            Pos hero = w.Hero.Pos;

            StepResult first = s.Testing.WaitUntil(a + 60);
            List<CreatureSpawnedEvent> spawned = Spawns(first);
            Assert.AreEqual(1, spawned.Count, "one respawn by a+60");
            Assert.AreEqual(GameTime.FromTurns(a + 61), w.Get(spawned[0].Id).NextTime, "R-002: first action at spawn time + 1.0");
            Assert.IsTrue(w.Now < GameTime.FromTurns(a + 61), "observed before the new wild acted");
            spawned.AddRange(Spawns(s.Testing.WaitUntil(a + 400)));
            var times = new List<int>();
            foreach (CreatureSpawnedEvent e in spawned)
            {
                Assert.IsTrue(e.Time.IsWhole, "respawn at a whole time");
                times.Add(e.Time.FloorTurns);
            }
            CollectionAssert.AreEqual(new[] { a + 60, a + 120, a + 180, a + 240, a + 300 }, times, "no respawn at a+360: 5 alive");
            Assert.AreEqual(5, w.Floor.RespawnsDone);
            Assert.AreEqual(5, QaGen.Wilds(w).Count);
            Assert.AreEqual(deckBefore + 5, w.Floor.SpawnDeck.DrawCount, "one card per respawn");
            Assert.Greater(noise.Calls, 100, "the engine really ran phases at fractional times");
            Assert.AreEqual(hero, w.Hero.Pos, "the hero never moved");

            int[,] walk = QaGen.Walk(w.Floor.Grid, hero);
            foreach (CreatureSpawnedEvent e in spawned)
            {
                Creature c = w.Get(e.Id);
                Assert.AreEqual(WildAiState.Wandering, c.Ai);
                Assert.That(c.Level, Is.InRange(1, 2), "floor 2 range (CONTENT §7 Lv 1–2, SPIRITDEPTHS-043)");
                Assert.IsFalse(c.IsSummon);
                Assert.IsTrue(Tiles.IsFloorLike(w.Floor.Grid[e.Cell]), "floor-like cell");
                Assert.IsNull(w.Floor.TrapAt(e.Cell), "no trap");
                int d = walk[e.Cell.X, e.Cell.Y];
                Assert.IsTrue(d < 0 || d >= 10, "walk " + d + " from the hero");
                Assert.IsFalse(w.IsPartyVisible(e.Cell), "out of party sight (static scene: nobody moves)");
            }
        }

        /// <summary>Several wilds missing → still one per check (R-021 "1마리").</summary>
        [Test]
        public void R021_OneWildPerCheckEvenWhenManyAreMissing()
        {
            GameSession s = ScenarioBuilder.FromNewRun(Db, 8, "puddlit", 4, QaGen.Rules()).Build();
            World w = s.World;
            foreach (Creature c in QaGen.Wilds(w)) s.Testing.Remove(c.Id);
            StepResult r = s.Testing.WaitUntil(61);
            Assert.AreEqual(1, Spawns(r).Count);
            Assert.AreEqual(1, QaGen.Wilds(w).Count);
        }

        /// <summary>
        /// F-012 AC-07 / R-021 over many respawns on floor <paramref name="floor"/>: the sequence "generated wilds (Id order),
        /// then respawns" mapped back to deck cards splits into aligned blocks of the deck size; every full block is exactly
        /// the deck's multiset, the last block is part of one, and Remaining/RefillCount agree.
        /// </summary>
        [TestCase(11u, "sparknut", 1, 47)]
        [TestCase(12u, "frostbun", 6, 41)]
        [TestCase(13u, "puddlit", 9, 33)]
        public void R021_SpawnDeckIsContinuedAcrossManyRespawns(uint seed, string starter, int floor, int respawns)
        {
            GameSession s = ScenarioBuilder.FromNewRun(Db, seed, starter, floor, QaGen.Rules()).Build();
            World w = s.World;
            FloorState f = w.Floor;
            Deck deck = f.SpawnDeck;
            var cards = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (DeckCard c in deck.Cards)
            {
                if (c.Weight > 0) cards[c.Id] = c.Weight;
            }
            var seq = new List<string>();
            foreach (Creature c in QaGen.Wilds(w)) seq.Add(CardOf(cards, c.SpeciesId));
            int[] row = QaGen.Table[floor];
            var levels = new HashSet<int>();

            for (int k = 1; k <= respawns; k++)
            {
                foreach (Creature c in QaGen.Wilds(w)) s.Testing.Remove(c.Id);
                StepResult r = s.Testing.WaitUntil(60 * k);
                List<CreatureSpawnedEvent> sp = Spawns(r);
                Assert.AreEqual(1, sp.Count, "check " + k);
                Creature c0 = w.Get(sp[0].Id);
                seq.Add(CardOf(cards, c0.SpeciesId));
                Assert.That(c0.Level, Is.InRange(row[2], row[3]));
                levels.Add(c0.Level);
            }

            int size = deck.Size;
            Assert.AreEqual(seq.Count, deck.DrawCount);
            Assert.AreEqual(seq.Count / size, deck.RefillCount);
            Assert.AreEqual(size - seq.Count % size, deck.Remaining);
            for (int start = 0; start < seq.Count; start += size)
            {
                var count = new Dictionary<string, int>(StringComparer.Ordinal);
                for (int i = start; i < Math.Min(seq.Count, start + size); i++)
                {
                    count.TryGetValue(seq[i], out int n);
                    count[seq[i]] = n + 1;
                }
                foreach (KeyValuePair<string, int> kv in count)
                    Assert.LessOrEqual(kv.Value, cards[kv.Key], "block at " + start + ": " + kv.Key);
                if (start + size <= seq.Count)
                {
                    foreach (KeyValuePair<string, int> kv in cards)
                    {
                        count.TryGetValue(kv.Key, out int n);
                        Assert.AreEqual(kv.Value, n, "full block at " + start + ": " + kv.Key);
                    }
                }
            }
            Assert.AreEqual(row[3] - row[2] + 1, levels.Count, "every floor level appears (floor 1 has one since SPIRITDEPTHS-043)");
            Assert.AreEqual(respawns, f.RespawnsDone);
        }

        /// <summary>A species back to its deck card: itself, or the first-stage card that evolves into it (R-021).</summary>
        private static string CardOf(Dictionary<string, int> cards, string species)
        {
            string found = null;
            foreach (string id in cards.Keys)
            {
                SpeciesDef d = Db.Species(id);
                bool match = id == species || (d.Stage == SpeciesStage.First && d.EvolvesToId == species);
                if (!match) continue;
                Assert.IsNull(found, species + " maps to two cards");
                found = id;
            }
            Assert.IsNotNull(found, species + " is not a card of the floor deck");
            return found;
        }

        /// <summary>Same seed and commands → the same respawn species, levels, cells (progress stream).</summary>
        [Test]
        public void R001_RespawnsAreReproducible()
        {
            string Run()
            {
                GameSession s = ScenarioBuilder.FromNewRun(Db, 3, "frostbun", 2, QaGen.Rules()).Build();
                foreach (Creature c in QaGen.Wilds(s.World)) s.Testing.Remove(c.Id);
                StepResult r = s.Testing.WaitUntil(400);
                var sb = new System.Text.StringBuilder();
                foreach (CreatureSpawnedEvent e in Spawns(r)) sb.Append(e.Time).Append(' ').Append(e.SpeciesId).Append(' ').Append(e.Cell).Append(' ').Append(s.World.Get(e.Id).Level).Append(';');
                return sb.ToString();
            }

            string a = Run();
            Assert.IsNotEmpty(a);
            Assert.AreEqual(a, Run());
        }

        /// <summary>Respawn cells are uniform-ish over the candidates: over many respawns from one fixed hero cell the cells
        /// spread (not stuck on the first candidate) and the hero's own region is never used.</summary>
        [Test]
        public void R021_RespawnCellsSpreadOverTheFloor()
        {
            GameSession s = ScenarioBuilder.FromNewRun(Db, 19, "sparknut", 3, QaGen.Rules()).Build();
            World w = s.World;
            var cells = new HashSet<Pos>();
            int[,] walk = QaGen.Walk(w.Floor.Grid, w.Hero.Pos);
            for (int k = 1; k <= 40; k++)
            {
                foreach (Creature c in QaGen.Wilds(w)) s.Testing.Remove(c.Id);
                foreach (CreatureSpawnedEvent e in Spawns(s.Testing.WaitUntil(60 * k)))
                {
                    cells.Add(e.Cell);
                    int d = walk[e.Cell.X, e.Cell.Y];
                    Assert.IsTrue(d < 0 || d >= 10);
                }
            }
            Assert.Greater(cells.Count, 30, "40 respawns on " + cells.Count + " distinct cells");
        }
    }
}
