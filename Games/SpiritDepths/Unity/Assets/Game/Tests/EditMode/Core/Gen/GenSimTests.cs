#if !UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>
    /// [Sim] generation ACs (AD-22): dotnet only, run with
    /// <c>dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim</c>. Seeds 1..1000 × floors 1..9 are generated
    /// once (parallel over seeds, collected in seed order; starter = seed mod 3) and every AC reads the per-seed summaries.
    /// AC seed ranges are applied as written (AC-01/AC-09: 1..200, F-001 AC-04 / F-014 AC-02: 1..100, the rest 1..1000).
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public class GenSimTests
    {
        private const int SeedCount = 1000;
        private static readonly int[] Normal = GenFixtures.NormalFloors;
        private SeedSummary[] _runs;
        private long _generateMs;

        private sealed class SeedSummary
        {
            internal readonly List<string> Violations = new List<string>();
            internal readonly List<string> Independent = new List<string>();
            internal readonly List<string> Ac03 = new List<string>();
            internal readonly List<string> Ac06 = new List<string>();
            internal readonly List<string> Ac09 = new List<string>();
            internal readonly List<string> Ac15 = new List<string>();
            internal int Retried;
            internal int MaxAttempts;
            internal int Secret2To9;
            internal int SpecialNotOne;
            internal int Secret1;
            internal int Traps;
            internal int HiddenTraps;
            internal int GrassRooms;
            internal int PondRooms;
            internal int Sleep1;
            internal int Initial1;
            internal int Sleep2To4;
            internal int Initial2To4;
            internal int Sleep6To9;
            internal int Initial6To9;
            internal int Floor6Sturdy;
            internal int Floor1Ribbon;
            internal int LampFloor;
            internal int Lamps;
            internal string Floor1Tiles;
        }

        [OneTimeSetUp]
        public void GenerateAll()
        {
            _ = GenFixtures.Db; // load content once before the parallel loop
            var sw = Stopwatch.StartNew();
            _runs = new SeedSummary[SeedCount + 1];
            Parallel.For(1, SeedCount + 1, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i => _runs[i] = Summarise((uint)i));
            _generateMs = sw.ElapsedMilliseconds;
            TestContext.WriteLine("[Sim] generated " + SeedCount + " runs × 9 floors in " + _generateMs + " ms (" + Environment.ProcessorCount + " threads)");
        }

        private static SeedSummary Summarise(uint seed)
        {
            string starter = GenFixtures.StarterFor(seed);
            List<FloorTrace> t = GenFixtures.Trace(seed, starter, 9);
            var s = new SeedSummary { LampFloor = t[0].LampFloor, Floor1Tiles = GenFixtures.Tiles(t[0].Floor) };
            var bundle = new int[2, 3];
            foreach (int fl in Normal)
            {
                FloorTrace ft = t[fl - 1];
                FloorState f = ft.Floor;
                string at = "seed " + seed + " floor " + fl + ": ";
                foreach (string v in ft.Violations) s.Violations.Add(at + v);
                foreach (string v in GenChecks.R020(ft)) s.Independent.Add(at + v);
                foreach (string v in GenChecks.Ac03(ft, starter)) s.Ac03.Add(at + v);
                foreach (string v in GenChecks.SpawnDeckAfterGeneration(ft)) s.Ac03.Add(at + v);
                List<string> ac06 = GenChecks.Ac06(ft, out int grass, out int pond);
                foreach (string v in ac06) s.Ac06.Add(at + v);
                s.GrassRooms += grass;
                s.PondRooms += pond;
                foreach (string v in GenChecks.Ac09(ft)) s.Ac09.Add(at + v);
                if (f.Diagnostics.Attempts > 1) s.Retried++;
                s.MaxAttempts = Math.Max(s.MaxAttempts, f.Diagnostics.Attempts);
                int secret = GenFixtures.CountRole(f, RoomRole.Secret);
                if (fl == 1) s.Secret1 += secret;
                else s.Secret2To9 += secret;
                if (GenFixtures.CountRole(f, RoomRole.Special) != 1) s.SpecialNotOne++;
                s.Traps += f.Traps.Count;
                foreach (TrapState tr in f.Traps) s.HiddenTraps += tr.Hidden ? 1 : 0;
                int initial = GenFixtures.Db.Floor(fl).InitialWilds;
                for (int i = 0; i < initial; i++)
                {
                    bool asleep = ft.Wilds[i].Ai == WildAiState.Sleeping;
                    // F-010 AC-10 (SPIRITDEPTHS-043): each floor group is counted on its own (sleepPct 70 / 60 / 30).
                    if (fl == 1)
                    {
                        s.Initial1++;
                        s.Sleep1 += asleep ? 1 : 0;
                    }
                    else if (fl <= 4)
                    {
                        s.Initial2To4++;
                        s.Sleep2To4 += asleep ? 1 : 0;
                    }
                    else
                    {
                        s.Initial6To9++;
                        s.Sleep6To9 += asleep ? 1 : 0;
                    }
                }
                int b = fl <= 4 ? 0 : 1;
                bundle[b, 0] += ft.CountPlaced("dew_sturdy", PlacementSource.Guarantee);
                bundle[b, 1] += ft.CountPlaced("charm_temper", PlacementSource.Guarantee);
                bundle[b, 2] += ft.CountPlaced("bond_ribbon", PlacementSource.Guarantee);
                if (fl == 6) s.Floor6Sturdy = ft.CountPlaced("dew_sturdy", PlacementSource.Guarantee);
                if (fl == 1) s.Floor1Ribbon = ft.CountPlaced("bond_ribbon", PlacementSource.Guarantee);
                int fruit = 0;
                foreach (ItemPlacement ip in f.Diagnostics.Placements)
                {
                    bool guaranteed = ip.Source == PlacementSource.Guarantee || ip.Source == PlacementSource.Fruit || ip.Source == PlacementSource.Lamp;
                    if (guaranteed && GenFixtures.InSecret(f, ip.Cell)) s.Ac15.Add(at + ip.ItemId + " (" + ip.Source + ") in the secret room");
                    if (ip.Source == PlacementSource.Fruit) fruit++;
                    if (ip.Source == PlacementSource.Lamp)
                    {
                        s.Lamps++;
                        if (fl != s.LampFloor) s.Ac15.Add(at + "lamp outside the lamp floor " + s.LampFloor);
                    }
                }
                if (fruit < 1) s.Ac15.Add(at + "no floor fruit");
            }
            // F-015 AC-01 (SPIRITDEPTHS-043): floors 1–4 sturdy 0 / temper 0 / ribbon 2 (their sturdy/temper share is the start
            // bag), floors 6–9 sturdy 2 / temper 3 / ribbon 2.
            int[,] need = { { 0, 0, 2 }, { 2, 3, 2 } };
            for (int b = 0; b < 2; b++)
            {
                if (bundle[b, 0] != need[b, 0] || bundle[b, 1] != need[b, 1] || bundle[b, 2] != need[b, 2])
                    s.Ac15.Add("seed " + seed + " bundle " + b + ": " + bundle[b, 0] + "/" + bundle[b, 1] + "/" + bundle[b, 2]
                               + " (need " + need[b, 0] + "/" + need[b, 1] + "/" + need[b, 2] + ")");
            }
            if (s.Lamps != 1) s.Ac15.Add("seed " + seed + ": lamps " + s.Lamps);
            return s;
        }

        private IEnumerable<SeedSummary> Range(int last)
        {
            for (int i = 1; i <= last; i++) yield return _runs[i];
        }

        private static void AssertNone(List<string> all, string what)
        {
            if (all.Count == 0) return;
            Assert.Fail(what + ": " + all.Count + " problems, first: " + string.Join(" | ", all.GetRange(0, Math.Min(5, all.Count))));
        }

        [Test]
        public void F011_AC01_Seeds1To200AllFloorsMeetR020()
        {
            var all = new List<string>();
            var independent = new List<string>();
            int retried = 0;
            foreach (SeedSummary s in Range(200))
            {
                all.AddRange(s.Violations);
                independent.AddRange(s.Independent);
                retried += s.Retried;
            }
            TestContext.WriteLine("[Sim] F-011 AC-01: 1600 floors, FloorConstraints violations " + all.Count + ", independent checker violations "
                                  + independent.Count + ", regenerated floors " + retried);
            AssertNone(all, "F-011 AC-01 (FloorConstraints)");
            AssertNone(independent, "F-011 AC-01 (independent GenChecks.R020)");
        }

        [Test]
        public void F011_AC03_CountsLevelsAndSpeciesMatchTheFloorTable()
        {
            var all = new List<string>();
            foreach (SeedSummary s in Range(SeedCount)) all.AddRange(s.Ac03);
            TestContext.WriteLine("[Sim] F-011 AC-03 + F-012 AC-07: 8000 floors, problems " + all.Count);
            AssertNone(all, "F-011 AC-03");
        }

        [Test]
        public void F011_AC04_OneSpecialRoomAndSecretRoomRatio()
        {
            int secret = 0, special = 0, floor1 = 0;
            foreach (SeedSummary s in Range(SeedCount))
            {
                secret += s.Secret2To9;
                special += s.SpecialNotOne;
                floor1 += s.Secret1;
            }
            double pct = secret * 100.0 / (SeedCount * 7);
            TestContext.WriteLine("[Sim] F-011 AC-04: secret rooms on floors 2–9 " + pct.ToString("F2") + " % (target 30–40), floor 1: " + floor1);
            Assert.AreEqual(0, special, "floors without exactly one special room");
            Assert.AreEqual(0, floor1);
            Assert.That(pct, Is.InRange(30.0, 40.0));
        }

        [Test]
        public void F011_AC05_HiddenTrapRatio()
        {
            int traps = 0, hidden = 0;
            foreach (SeedSummary s in Range(SeedCount))
            {
                traps += s.Traps;
                hidden += s.HiddenTraps;
            }
            double pct = hidden * 100.0 / traps;
            TestContext.WriteLine("[Sim] F-011 AC-05: hidden traps " + pct.ToString("F2") + " % of " + traps);
            Assert.That(pct, Is.InRange(55.0, 65.0));
        }

        [Test]
        public void F011_AC06_GrassAndPondRoomsAndCorridors()
        {
            var all = new List<string>();
            int grass = 0, pond = 0;
            foreach (SeedSummary s in Range(SeedCount))
            {
                all.AddRange(s.Ac06);
                grass += s.GrassRooms;
                pond += s.PondRooms;
            }
            TestContext.WriteLine("[Sim] F-011 AC-06: grass rooms " + grass + ", pond rooms " + pond + ", problems " + all.Count);
            Assert.Greater(grass, 0);
            Assert.Greater(pond, 0);
            AssertNone(all, "F-011 AC-06");
        }

        [Test]
        public void F011_AC09_Seeds1To200DrawsMatchTheFloor()
        {
            var all = new List<string>();
            int retried = 0, max = 0;
            foreach (SeedSummary s in Range(200))
            {
                all.AddRange(s.Ac09);
                retried += s.Retried;
                max = Math.Max(max, s.MaxAttempts);
            }
            TestContext.WriteLine("[Sim] F-011 AC-09: regenerated floors " + retried + " of 1600 (max attempts " + max + "), problems " + all.Count);
            AssertNone(all, "F-011 AC-09");
        }

        [Test]
        public void F010_AC10_SleepingRatioOfInitialWilds()
        {
            int s1 = 0, n1 = 0, s2 = 0, n2 = 0, s6 = 0, n6 = 0;
            foreach (SeedSummary s in Range(SeedCount))
            {
                s1 += s.Sleep1;
                n1 += s.Initial1;
                s2 += s.Sleep2To4;
                n2 += s.Initial2To4;
                s6 += s.Sleep6To9;
                n6 += s.Initial6To9;
            }
            double p1 = s1 * 100.0 / n1;
            double p2 = s2 * 100.0 / n2;
            double p6 = s6 * 100.0 / n6;
            TestContext.WriteLine("[Sim] F-010 AC-10: asleep floor 1 " + p1.ToString("F2") + " % (" + n1 + "), floors 2–4 " + p2.ToString("F2")
                                  + " % (" + n2 + "), floors 6–9 " + p6.ToString("F2") + " % (" + n6 + ")");
            Assert.That(p1, Is.InRange(67.0, 73.0), "floor 1");
            Assert.That(p2, Is.InRange(57.0, 63.0), "floors 2–4");
            Assert.That(p6, Is.InRange(27.0, 33.0), "floors 6–9");
        }

        [Test]
        public void F001_AC04_FloorOneMapsOfSeeds1To100AreDistinct()
        {
            var maps = new HashSet<string>();
            foreach (SeedSummary s in Range(100)) maps.Add(s.Floor1Tiles);
            TestContext.WriteLine("[Sim] F-001 AC-04: distinct floor-1 maps " + maps.Count + " / 100");
            Assert.IsTrue(maps.Count >= 95);
        }

        [Test]
        public void F015_AC01_AC03_AC04_GuaranteesFruitAndLamp()
        {
            var all = new List<string>();
            var lampFloors = new Dictionary<int, int>();
            foreach (SeedSummary s in Range(SeedCount))
            {
                all.AddRange(s.Ac15);
                lampFloors.TryGetValue(s.LampFloor, out int n);
                lampFloors[s.LampFloor] = n + 1;
            }
            AssertNone(all, "F-015 AC-01/03/04");
            CollectionAssert.AreEquivalent(new[] { 2, 3, 4, 6, 7, 8 }, lampFloors.Keys);
            foreach (KeyValuePair<int, int> kv in lampFloors)
            {
                double pct = kv.Value * 100.0 / SeedCount;
                TestContext.WriteLine("[Sim] F-015 AC-04: lamp on floor " + kv.Key + " " + pct.ToString("F1") + " %");
                Assert.That(pct, Is.InRange(12.0, 22.0), "floor " + kv.Key);
            }
        }

        [Test]
        public void F015_AC02_FloorSixSturdyDewAndFloorOneRibbonAverages()
        {
            // F-015 AC-02 (SPIRITDEPTHS-043): floor 6 guaranteed sturdy dew mean and floor 1 guaranteed ribbon mean, both 0.44–0.56.
            int sturdy = 0, ribbon = 0;
            foreach (SeedSummary s in Range(SeedCount))
            {
                sturdy += s.Floor6Sturdy;
                ribbon += s.Floor1Ribbon;
            }
            double sturdyMean = sturdy / (double)SeedCount;
            double ribbonMean = ribbon / (double)SeedCount;
            TestContext.WriteLine("[Sim] F-015 AC-02: floor-6 guaranteed sturdy dew mean " + sturdyMean.ToString("F3")
                                  + ", floor-1 guaranteed ribbon mean " + ribbonMean.ToString("F3"));
            Assert.That(sturdyMean, Is.InRange(0.44, 0.56), "floor 6 sturdy dew");
            Assert.That(ribbonMean, Is.InRange(0.44, 0.56), "floor 1 ribbon");
        }

        [Test]
        public void F014_AC02_HealDewColourSpreadOverSeeds1To100()
        {
            var colours = new HashSet<string>();
            for (uint seed = 1; seed <= 100; seed++) colours.Add(GenFixtures.BlankWorld(seed, "sparknut").Identify.AssignedName["dew_heal"]);
            TestContext.WriteLine("[Sim] F-014 AC-02: heal dew colours " + colours.Count);
            Assert.IsTrue(colours.Count >= 5);
        }

        [Test]
        public void F015_AC06_DecksNeverYieldGuaranteeOnlyItems()
        {
            World w = GenFixtures.BlankWorld(1, "sparknut");
            var rng = new RngStream(StreamKind.Gen, SpiritDepths.Core.Util.Seeds.Create(1, StreamKind.Gen, 99, 0));
            foreach (ItemDeckState decks in new[] { w.Gen.GenDecks, w.DropDecks })
            {
                for (int i = 0; i < 10000; i++)
                {
                    string cat = decks.Category.Draw(rng);
                    string item = decks.Kinds[SpiritDepths.Core.Gen.FloorAttempt.CategoryOf(cat)].Draw(rng);
                    Assert.AreNotEqual("dew_sturdy", item);
                    Assert.AreNotEqual("charm_temper", item);
                    Assert.AreNotEqual("revival_lamp", item);
                }
            }
        }

        /// <summary>ARCHITECTURE §11 budget report (not a pass condition): one normal floor ≤ 5 ms average, ≤ 50 ms max.</summary>
        [Test]
        public void Perf_GenerationTimePerFloor()
        {
            var times = new List<double>();
            for (uint seed = 1; seed <= 200; seed++)
            {
                World w = GenFixtures.BlankWorld(seed, GenFixtures.StarterFor(seed));
                for (int fl = 1; fl <= 9; fl++)
                {
                    for (int i = w.Creatures.Count - 1; i >= 0; i--) w.RemoveCreature(w.Creatures[i], RemovalReason.Released);
                    var sw = Stopwatch.StartNew();
                    FloorState f = w.Rules.Floors.Build(w, fl);
                    sw.Stop();
                    w.SetFloor(f);
                    if (f.Kind == FloorKind.Normal) times.Add(sw.Elapsed.TotalMilliseconds);
                }
            }
            double sum = 0, max = 0;
            foreach (double t in times)
            {
                sum += t;
                max = Math.Max(max, t);
            }
            TestContext.WriteLine("[Sim] §11 floor generation: " + times.Count + " floors, avg " + (sum / times.Count).ToString("F3") + " ms, max " + max.ToString("F2") + " ms; all 9000 floors in " + _generateMs + " ms");
            Assert.Pass();
        }
    }
}
#endif
