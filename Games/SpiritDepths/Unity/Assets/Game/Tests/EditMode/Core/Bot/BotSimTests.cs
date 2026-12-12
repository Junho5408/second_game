#if !UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;
using NUnit.Framework;
using SpiritDepths.Core.Bot;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Bot
{
    /// <summary>
    /// F-025 [Sim] (AD-22: dotnet only, <c>dotnet test … --filter TestCategory=Sim</c>): AC-01 900 runs end inside 15,000,
    /// AC-02 repeat runs match, AC-03 the §13.1 report (printed), AC-06 every §13.1 metric inside its target — the completion
    /// criterion since the first balance pass (SPIRITDEPTHS-043/045: CONTENT §13.4) — and the §11 budgets
    /// (one run ≤ 0.5 s single-threaded on average; 900 runs + aggregation ≤ 3 min on 4 threads — measured and printed, not
    /// asserted: ARCHITECTURE §11). Runs are independent
    /// (each has its own rule set and session); results are kept in seed order whatever thread ran them. The 900 AC-01 runs are
    /// the shared, read-only <see cref="BotSimRuns.F025"/> set (SPIRITDEPTHS-051: played once, also used by the QA 013 Recorder Sim).
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public sealed class BotSimTests
    {
        private static ContentDb Db => TestContent.Db;

        private static readonly string[] Starters = { "sparknut", "puddlit", "frostbun" };

        private const int SeedsPerStarter = 300;

        private static BotRunResult RunOne(int index, int seedsPerStarter)
        {
            string starter = Starters[index / seedsPerStarter];
            uint seed = (uint)(index % seedsPerStarter + 1);
            return BotRunner.Run(Db, RuleSetFactory.CreateDefault(), seed, starter);
        }

        [Test]
        public void F025_AC01_AC03_AC06_900RunsEndAndEveryMetricIsOnTarget()
        {
            int n = Starters.Length * SeedsPerStarter;
            // SPIRITDEPTHS-051: the 900 runs come from the shared run set (BotSimRuns: the same seeds, starters and RunOne call,
            // played once per test process on 4 threads, also read by the QA 013 Recorder Sim); its build time is what §11 measures.
            IReadOnlyList<BotRunResult> results = BotSimRuns.F025.Items;
            Stopwatch sw = Stopwatch.StartNew();
            BalanceSummary summary = BalanceReport.Aggregate(results);
            sw.Stop();
            long elapsed = BotSimRuns.F025.BuildMilliseconds + sw.ElapsedMilliseconds;

            Assert.AreEqual(n, results.Count);
            var unfinished = new List<string>();
            int rejected = 0;
            for (int i = 0; i < n; i++)
            {
                BotRunResult r = results[i];
                Assert.AreEqual(Starters[i / SeedsPerStarter] + "#" + (i % SeedsPerStarter + 1), r.StarterId + "#" + r.Seed, "run order");
                rejected += r.RejectedCommands;
                if (r.Result == RunResult.None) unfinished.Add(r.StarterId + "#" + r.Seed + " t=" + r.EndTime);
            }
            TestContext.WriteLine("F-025 AC-01: " + n + " runs + aggregation on 4 threads: "
                                  + elapsed.ToString(CultureInfo.InvariantCulture) + " ms (§11 budget 180000 ms"
                                  + (elapsed > 180000 ? " — OVER BUDGET)" : ")") + " — runs "
                                  + BotSimRuns.F025.BuildMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms (shared run set), aggregation "
                                  + sw.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms");
            TestContext.WriteLine(summary.ToMarkdown());

            Assert.AreEqual(n, summary.Runs);
            CollectionAssert.IsEmpty(unfinished, "every run ends (victory or defeat) inside time 15,000");
            Assert.AreEqual(n, summary.Finished);
            Assert.AreEqual(0, rejected, "the bot never submits a command the rules reject (no NotSupported)");

            // F-025 AC-06: every §13.1 metric inside its target (CONTENT §13.1, values recorded in §13.4).
            var off = new List<string>();
            foreach (BalanceMetric m in summary.Metrics)
            {
                if (!m.Pass) off.Add(m.Id + " (" + m.Name + "): " + m.ValueText + " — target " + m.TargetText + ", samples " + m.Samples);
            }
            Assert.IsTrue(summary.AllPass, "F-025 AC-06: §13.1 metrics off target:\n" + string.Join("\n", off));
        }

        [Test]
        public void F025_AC02_RepeatRunsGiveTheSameResult()
        {
            const int seeds = 30;
            int n = Starters.Length * seeds;
            var first = new BotRunResult[n];
            var second = new BotRunResult[n];
            Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => first[i] = RunOne(i, seeds));
            Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => second[n - 1 - i] = RunOne(n - 1 - i, seeds));

            for (int i = 0; i < n; i++)
            {
                string who = first[i].StarterId + "#" + first[i].Seed;
                Assert.AreEqual(first[i].Result, second[i].Result, who);
                Assert.AreEqual(first[i].FloorReached, second[i].FloorReached, who);
                Assert.AreEqual(first[i].EndTime, second[i].EndTime, who);
                Assert.AreEqual(first[i].CommandCount, second[i].CommandCount, who);
                CollectionAssert.AreEqual(first[i].Fingerprints, second[i].Fingerprints, who);
            }
            TestContext.WriteLine("F-025 AC-02: " + n + " seed/starter pairs ran twice with identical results");
        }

        [Test]
        public void Perf11_OneRunSingleThreaded_Measured()
        {
            const int seeds = 10;
            int n = Starters.Length * seeds;
            long total = 0, max = 0;
            string slowest = string.Empty;
            for (int i = 0; i < n; i++)
            {
                Stopwatch one = Stopwatch.StartNew();
                BotRunResult r = RunOne(i, seeds);
                one.Stop();
                total += one.ElapsedMilliseconds;
                if (one.ElapsedMilliseconds > max)
                {
                    max = one.ElapsedMilliseconds;
                    slowest = r.StarterId + "#" + r.Seed + " (" + r.Result + ", floor " + r.FloorReached + ", t " + r.EndTime + ")";
                }
            }
            double mean = (double)total / n;
            TestContext.WriteLine("§11 bot run, single thread, " + n + " runs: mean "
                                  + mean.ToString("0.0", CultureInfo.InvariantCulture) + " ms, max " + max.ToString(CultureInfo.InvariantCulture)
                                  + " ms — slowest " + slowest);

            // ARCHITECTURE §11: P11 measures and reports the budgets; going over is reported to the Orchestrator, not a test
            // failure (CI machine variance).
            if (mean > 500.0) TestContext.WriteLine("§11 OVER BUDGET: mean bot run > 0.5 s");
        }
    }
}
#endif
