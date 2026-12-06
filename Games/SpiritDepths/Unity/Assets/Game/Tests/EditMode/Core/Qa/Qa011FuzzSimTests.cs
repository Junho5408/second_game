#if !UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// [Sim] QA 011 fuzz (AD-22, dotnet only): <see cref="Qa011FuzzTests"/>' driver and invariants on 200 seeds × 400 steps,
    /// each seed replayed. Run with <c>dotnet test Games/SpiritDepths/Core.Tests --filter "TestCategory=Sim&amp;FullyQualifiedName~Qa011"</c>.
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public sealed class Qa011FuzzSimTests
    {
        [Test]
        public void Fuzz_Sim_200Seeds_400Steps_WithReplay()
        {
            var stats = new Qa011FuzzTests.Stats();
            var fails = new List<string>();
            for (uint seed = 1; seed <= 200; seed++) Qa011FuzzTests.RunSeed(seed, 400, fails, stats);
            TestContext.WriteLine(stats.Report());
            Assert.IsEmpty(fails, string.Join("\n", fails.GetRange(0, Math.Min(40, fails.Count))));
        }
    }
}
#endif
