#if !UNITY_5_3_OR_NEWER
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.State;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA SPIRITDEPTHS-009 [Sim] (dotnet only): <c>dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim</c>.
    /// Seeds 1..2000 × floors 1..10 (starter = seed mod 3): generation never throws, FloorConstraints and QA's own R-020
    /// checker accept every normal floor, boss floors are the fixed maps, R-024 bundles are exact for every seed and the
    /// per-floor guarantee means follow the 1/(floors left) law (each unit uniform over the 4 bundle floors).
    /// Identification and lamp-floor spread over 2000 seeds.
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public class QaGenSimTests
    {
        private const int Seeds = 2000;

        [Test]
        public void Sim_Seeds1To2000Floors1To10_NeverThrowAndMeetR020AndR024()
        {
            _ = QaGen.Db;
            var errors = new ConcurrentBag<string>();
            var sums = new long[11, 3];
            var lampFloors = new int[11];
            var attempts = new int[Seeds + 1];
            var maxAttempts = new int[Seeds + 1];
            var loopHist = new int[8];
            string boss5 = QaGen.FloorSignature(QaGen.Run(1, "sparknut", 5)[4].Floor, QaGen.Run(1, "sparknut", 5)[4].Wilds);
            var boss10Run = QaGen.Run(1, "sparknut", 10);
            string boss10 = QaGen.FloorSignature(boss10Run[9].Floor, boss10Run[9].Wilds);
            var sw = Stopwatch.StartNew();
            object gate = new object();
            Parallel.For(1, Seeds + 1, i =>
            {
                uint seed = (uint)i;
                string starter = QaGen.StarterOf(seed);
                try
                {
                    var floors = QaGen.Run(seed, starter, 10);
                    for (int n = 1; n <= 10; n++)
                    {
                        FloorState f = floors[n - 1].Floor;
                        List<Creature> wilds = floors[n - 1].Wilds;
                        if (f.Kind == FloorKind.Boss)
                        {
                            string sig = QaGen.FloorSignature(f, wilds);
                            if (sig != (n == 5 ? boss5 : boss10)) errors.Add("seed " + seed + " boss floor " + n + " differs");
                            continue;
                        }
                        if (f.Diagnostics.Attempts > 1) attempts[i]++;
                        maxAttempts[i] = Math.Max(maxAttempts[i], f.Diagnostics.Attempts);
                        foreach (string v in QaR020.Check(f, wilds)) errors.Add("seed " + seed + " floor " + n + " [qa] " + v);
                        int loops = QaR020.Loops(f, out _);
                        lock (gate) loopHist[Math.Max(0, Math.Min(7, loops))]++;
                    }
                    // FloorConstraints on a fresh run that keeps the world (the checker needs it)
                    World w = World.CreateBlank(QaGen.Db, QaGen.Rules(), seed, starter);
                    w.Rules.Floors.SetupRun(w);
                    for (int n = 1; n <= 10; n++)
                    {
                        foreach (Creature c in QaGen.Wilds(w)) w.RemoveCreature(c, SpiritDepths.Core.Events.RemovalReason.Released);
                        FloorState f = w.Rules.Floors.Build(w, n);
                        w.SetFloor(f);
                        foreach (string v in FloorConstraints.Check(w, f)) errors.Add("seed " + seed + " floor " + n + " [FloorConstraints] " + v);
                    }
                    List<string> r024 = QaGenItemsAndSetupTests.R024(seed, starter, out int[,] per, out int lampFloor);
                    foreach (string v in r024) errors.Add(v);
                    lock (gate)
                    {
                        for (int n = 1; n <= 10; n++)
                            for (int k = 0; k < 3; k++) sums[n, k] += per[n, k];
                        lampFloors[lampFloor]++;
                    }
                }
                catch (Exception e)
                {
                    errors.Add("seed " + seed + " threw " + e.GetType().Name + ": " + e.Message);
                }
            });
            long ms = sw.ElapsedMilliseconds;
            int retriedFloors = 0, worst = 0;
            for (int i = 1; i <= Seeds; i++)
            {
                retriedFloors += attempts[i];
                worst = Math.Max(worst, maxAttempts[i]);
            }
            TestContext.WriteLine("[Sim QA] " + Seeds + " seeds × 10 floors (each run generated 3×: QA check, FloorConstraints, R-024) in " + ms + " ms");
            TestContext.WriteLine("[Sim QA] room-graph loops histogram 0..7: " + string.Join(",", loopHist));
            TestContext.WriteLine("[Sim QA] regenerated normal floors: " + retriedFloors + " of " + (Seeds * 8) + ", max attempts " + worst);
            var means = new System.Text.StringBuilder();
            foreach (int n in QaGen.NormalFloors)
            {
                means.Append("floor ").Append(n).Append(':');
                // a bundle of 4 floors spreads its count evenly: need / 4 per floor (floors 1–4: 0 / 0 / 0.5, floors 6–9:
                // 0.5 / 0.75 / 0.5 — CONTENT §9, SPIRITDEPTHS-043)
                int bundleIndex = n <= 4 ? 0 : 1;
                for (int k = 0; k < 3; k++)
                {
                    double expectK = QaGenItemsAndSetupTests.BundleNeed[bundleIndex, k] / 4.0;
                    double m = sums[n, k] / (double)Seeds;
                    means.Append(' ').Append(m.ToString("0.000"));
                    if (Math.Abs(m - expectK) > 0.07) errors.Add("floor " + n + " guarantee item " + k + " mean " + m + " (expected " + expectK + ")");
                }
                means.Append(" | ");
            }
            TestContext.WriteLine("[Sim QA] guarantee means sturdy/temper/ribbon " + means);
            var lamp = new System.Text.StringBuilder();
            foreach (int f in new[] { 2, 3, 4, 6, 7, 8 })
            {
                double pct = 100.0 * lampFloors[f] / Seeds;
                lamp.Append(f).Append('=').Append(pct.ToString("0.0")).Append("% ");
                if (pct < 12 || pct > 22) errors.Add("lamp floor " + f + " " + pct + "%");
            }
            TestContext.WriteLine("[Sim QA] lamp floors " + lamp);
            var list = new List<string>(errors);
            list.Sort(StringComparer.Ordinal);
            Assert.IsEmpty(list, list.Count + " problems, first: " + string.Join(" | ", list.GetRange(0, Math.Min(10, list.Count))));
        }

        [Test]
        public void Sim_Seeds1To2000_IdentificationPermutations()
        {
            var perPair = new Dictionary<string, int>();
            var perms = new HashSet<string>();
            var problems = new List<string>();
            for (uint seed = 1; seed <= Seeds; seed++)
            {
                World w = World.CreateBlank(QaGen.Db, QaGen.Rules(), seed, QaGen.StarterOf(seed));
                new DungeonGenerator().SetupRun(w);
                foreach (string s in QaGenItemsAndSetupTests.NamingProblems(w)) problems.Add("seed " + seed + ": " + s);
                var sb = new System.Text.StringBuilder();
                foreach (KeyValuePair<string, string> kv in w.Identify.AssignedName)
                {
                    string key = kv.Key + "=" + kv.Value;
                    perPair.TryGetValue(key, out int n);
                    perPair[key] = n + 1;
                }
                var keys = new List<string>(w.Identify.AssignedName.Keys);
                keys.Sort(StringComparer.Ordinal);
                foreach (string k in keys) sb.Append(w.Identify.AssignedName[k]).Append(',');
                perms.Add(sb.ToString());
            }
            Assert.IsEmpty(problems);
            Assert.AreEqual(7 * 8 + 6 * 8, perPair.Count, "every (kind, name) pair occurs");
            int min = int.MaxValue, max = 0;
            foreach (int n in perPair.Values)
            {
                min = Math.Min(min, n);
                max = Math.Max(max, n);
            }
            TestContext.WriteLine("[Sim QA] (kind, name) pair counts over " + Seeds + " seeds: min " + min + " max " + max + " (uniform 250); distinct full assignments " + perms.Count);
            Assert.That(min, Is.GreaterThanOrEqualTo(170));
            Assert.That(max, Is.LessThanOrEqualTo(330));
            Assert.GreaterOrEqual(perms.Count, Seeds - 10);
        }
    }
}
#endif
