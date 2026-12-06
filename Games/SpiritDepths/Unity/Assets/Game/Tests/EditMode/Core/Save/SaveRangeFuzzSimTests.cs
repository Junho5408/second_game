#if !UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SpiritDepths.Tests.Save
{
    /// <summary>
    /// [Sim] DS-20 값 범위 principle 1 by play (review 012 R-7): 20 seeds × floors 1–10 × 300 steps with each driver of
    /// <see cref="SaveRangeFuzz"/> (QA 008 AI driver, items driver); after every step the save of the world must load and
    /// encode back the same. <c>dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim</c>.
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public sealed class SaveRangeFuzzSimTests
    {
        [Test]
        public void SaveRangeFuzz_Sim_AiDriver_20Seeds_Floors1To10_300Steps() => Run(SaveRangeFuzz.Driver.Ai);

        [Test]
        public void SaveRangeFuzz_Sim_ItemsDriver_20Seeds_Floors1To10_300Steps() => Run(SaveRangeFuzz.Driver.Items);

        private static void Run(SaveRangeFuzz.Driver driver)
        {
            var fails = new List<string>();
            var stats = new SaveRangeFuzz.Stats();
            for (uint seed = 1; seed <= 20; seed++)
            {
                for (int floor = 1; floor <= 10; floor++) SaveRangeFuzz.Play(seed, floor, 300, driver, fails, stats);
            }
            TestContext.WriteLine(driver + ": " + stats.Report());
            Assert.IsEmpty(fails, fails.Count + " failures:\n" + string.Join("\n", fails.GetRange(0, Math.Min(40, fails.Count))));
        }
    }
}
#endif
