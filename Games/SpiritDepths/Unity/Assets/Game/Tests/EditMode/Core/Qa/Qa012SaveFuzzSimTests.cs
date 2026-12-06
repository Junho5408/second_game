#if !UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// [Sim] QA 012 save round-trip fuzz (AD-22, dotnet only): <see cref="Qa012SaveFuzzTests"/>' driver on many seeds — real
    /// floors 1..10, the moundmother fight and the bellcrab fight — with a round trip after every step and lock-step reloads.
    /// Run with <c>dotnet test Games/SpiritDepths/Core.Tests --filter "TestCategory=Sim&amp;FullyQualifiedName~Qa012"</c>.
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public sealed class Qa012SaveFuzzSimTests
    {
        [Test]
        public void SaveFuzz_Sim_RealFloors_100Seeds_300Steps()
        {
            var stats = new Qa012SaveFuzzTests.Stats();
            var fails = new List<string>();
            for (uint seed = 1; seed <= 100; seed++) Qa012SaveFuzzTests.RunRealFloor(seed, 1 + (int)((seed - 1) % 10), 300, fails, stats);
            TestContext.WriteLine(stats.Report());
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(30, fails.Count))));
        }

        [Test]
        public void SaveFuzz_Sim_Moundmother_60Seeds_300Steps()
        {
            var stats = new Qa012SaveFuzzTests.Stats();
            var fails = new List<string>();
            for (uint seed = 1; seed <= 60; seed++) Qa012SaveFuzzTests.RunBoss(seed, 5, 300, fails, stats);
            TestContext.WriteLine(stats.Report());
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(30, fails.Count))));
            Assert.Greater(stats.ReloadsWithSummons, 10, "lock-step reloads with summons alive");
            Assert.Greater(stats.FocusOnSummonChecks, 10, "round trips with the focus on a summon");
            Assert.Greater(stats.BossDefeats, 10, "boss defeats");
        }

        [Test]
        public void SaveFuzz_Sim_Bellcrab_60Seeds_300Steps()
        {
            var stats = new Qa012SaveFuzzTests.Stats();
            var fails = new List<string>();
            for (uint seed = 1; seed <= 60; seed++) Qa012SaveFuzzTests.RunBoss(seed, 10, 300, fails, stats);
            TestContext.WriteLine(stats.Report());
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(30, fails.Count))));
            Assert.Greater(stats.ReloadsInPhase2, 10, "lock-step reloads in phase 2");
            Assert.Greater(stats.Victories, 10, "victories");
        }
    }
}
#endif
