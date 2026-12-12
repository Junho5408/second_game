#if !UNITY_5_3_OR_NEWER
using SpiritDepths.Core.Bot;
using SpiritDepths.Core.Session;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Bot
{
    /// <summary>
    /// SPIRITDEPTHS-051 (AD-69): the 900 runs of F-025 AC-01 — <c>BotRunner.Run(TestContent.Db, RuleSetFactory.CreateDefault(),
    /// seed, starter)</c> for seeds 1–300 of sparknut, puddlit, frostbun; run index i = starter i / 300, seed i % 300 + 1 — played
    /// once per test process and shared (read-only) by <see cref="BotSimTests"/> (AC-01/03/06) and
    /// <c>Qa013BotPolicySimTests</c> (the Recorder equals QA's measurement on the same 900 runs). Each run has its own rule set
    /// and session, exactly as before; only the second, identical replay of the same 900 runs is gone.
    /// </summary>
    internal static class BotSimRuns
    {
        internal static readonly string[] Starters = { "sparknut", "puddlit", "frostbun" };

        internal const int SeedsPerStarter = 300;

        internal static readonly SimRunCache<BotRunResult> F025 = new SimRunCache<BotRunResult>("F-025 900 bot runs",
            Starters.Length * SeedsPerStarter,
            i => BotRunner.Run(TestContent.Db, RuleSetFactory.CreateDefault(), Seed(i), Starter(i)));

        internal static uint Seed(int index) => (uint)(index % SeedsPerStarter + 1);

        internal static string Starter(int index) => Starters[index / SeedsPerStarter];
    }
}
#endif
