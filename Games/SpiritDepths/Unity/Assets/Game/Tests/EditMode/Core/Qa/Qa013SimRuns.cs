#if !UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using SpiritDepths.Tests.Bot;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// SPIRITDEPTHS-051 (AD-69): the QA 013 Sim runs, played once per test process and shared read-only (<see cref="SimRunCache{T}"/>).
    /// <list type="bullet">
    /// <item>The policy Sim: <see cref="Qa013.Play"/> on the 900 F-025 runs (seeds 1–300 of each starter, policy checked) →
    /// <see cref="Traces"/>, index i = starter i / 300, seed i % 300 + 1 (as before).</item>
    /// <item>The leak fuzz Sim: <see cref="Qa013.LeakFuzz"/> on seeds 1–100 of each starter, every 2nd decision, up to 100,000
    /// samples → <see cref="LeakReports"/>, index j = starter j / 100, seed j % 100 + 1 (as before). Those 300 runs are among the
    /// 900: the leak probe (<see cref="Qa013.LeakProbe"/>, which only reads the session) rides on the policy Play of the same seed
    /// instead of a second play of the same run. The probe sees the same decisions with the same index (the policy checks run
    /// after it and do not change the session either — both ends are compared with <c>BotRunner.Run</c> in the Sims), so every
    /// sample, view and comparison is the one the separate LeakFuzz made.</item>
    /// </list>
    /// The 300 runs with a leak probe (the expensive ones) are started first.
    /// </summary>
    internal static class Qa013SimRuns
    {
        internal const int PolicySeedsPerStarter = 300;
        internal const int LeakSeedsPerStarter = 100;
        internal const int LeakEvery = 2;
        internal const int LeakMaxSamples = 100000;

        private sealed class Run
        {
            internal Qa013.Trace Trace;
            internal Qa013.LeakReport Leak;
        }

        private static readonly SimRunCache<Run> Runs = new SimRunCache<Run>("QA 013 policy / leak runs",
            Qa013.Starters.Length * PolicySeedsPerStarter, PlayOne, LeakFirst());

        private static Run PlayOne(int i)
        {
            uint seed = (uint)(i % PolicySeedsPerStarter + 1);
            string starter = Qa013.Starters[i / PolicySeedsPerStarter];
            if (seed > LeakSeedsPerStarter) return new Run { Trace = Qa013.Play(seed, starter) };
            var rep = new Qa013.LeakReport();
            Qa013.Trace t = Qa013.Play(seed, starter, probe: Qa013.LeakProbe(rep, LeakEvery, LeakMaxSamples));
            rep.FinalFingerprint = t.FinalFingerprint;
            return new Run { Trace = t, Leak = rep };
        }

        private static IReadOnlyList<int> LeakFirst()
        {
            var order = new List<int>();
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < Qa013.Starters.Length * PolicySeedsPerStarter; i++)
                {
                    bool leak = i % PolicySeedsPerStarter < LeakSeedsPerStarter;
                    if (leak == (pass == 0)) order.Add(i);
                }
            }
            return order;
        }

        /// <summary>The 900 policy traces (read-only, checked unchanged on every call).</summary>
        internal static IReadOnlyList<Qa013.Trace> Traces()
        {
            IReadOnlyList<Run> runs = Runs.Items;
            var t = new Qa013.Trace[runs.Count];
            for (int i = 0; i < t.Length; i++) t[i] = runs[i].Trace;
            return t;
        }

        /// <summary>The 300 leak reports (read-only, checked unchanged on every call).</summary>
        internal static IReadOnlyList<Qa013.LeakReport> LeakReports()
        {
            IReadOnlyList<Run> runs = Runs.Items;
            var r = new Qa013.LeakReport[Qa013.Starters.Length * LeakSeedsPerStarter];
            for (int j = 0; j < r.Length; j++) r[j] = runs[j / LeakSeedsPerStarter * PolicySeedsPerStarter + j % LeakSeedsPerStarter].Leak;
            return r;
        }
    }
}
#endif
