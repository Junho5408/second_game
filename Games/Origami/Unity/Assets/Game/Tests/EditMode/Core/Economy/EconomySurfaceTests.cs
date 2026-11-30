using System;
using NUnit.Framework;
using Origami.Core.Economy;
using Origami.Core.Recognition;
using Origami.Tests.Folding;
using Origami.Tests.Game;

namespace Origami.Tests.Economy
{
    // C-330 (v3, ORIGAMI-046): pins the public surface (INTERFACE_CONTRACTS — a change needs a contract change request).
    public class EconomySurfaceTests
    {
        [Test]
        public void Namespace_ContainsOnlyContractTypes()
        {
            SurfaceAssert.NamespaceHasOnly(typeof(Pricing).Assembly, "Origami.Core.Economy",
                "CompletionCounts", "Pricing", "RuleConstants", "RunEndReason", "SalesCounts");
        }

        [Test]
        public void RuleConstants_Surface()
        {
            var t = typeof(RuleConstants);
            Assert.IsTrue(t.IsSealed && t.IsAbstract, "static");
            SurfaceAssert.Is(t,
                "const Int32 TotalDays", "const Int32 StartMoney", "const Int32 PaperCost", "const Int32 DailySheets",
                "const Int32 GradePctStar3", "const Int32 GradePctStar2", "const Int32 GradePctStar1",
                "const Int32 PopularPct", "const Int32 NormalPct", "const Int32 PriceDivisor",
                "const Int32 WorkDays", "const Int32 BossDay", "const Int32 ChapterDays", "const Int32 ChapterCount",
                "const Int32 SaturationPct1", "const Int32 SaturationPct2", "const Int32 SaturationPct3", "const Int32 SaturationDivisor",
                "const Int32 DebtTotal", "const Int32 LampOilPrice", "const Int32 LampOilMax", "const Int32 LampOilBossSheets",
                "const Int32 BossHp", "const Int32 BossLamps", "const Int32 BossSheets", "const Int32 BossDemandCount",
                "const Int32 EpilogueMoney");
            ShimAssert.IsShim(t, "TotalDays");
            ShimAssert.IsNotShim(t, "WorkDays");
            Assert.AreEqual(RuleConstants.WorkDays, ShimAssert.Invoke(t, null, "TotalDays", Type.EmptyTypes), "shim TotalDays = WorkDays (12)");
        }

        [Test]
        public void Pricing_Surface()
        {
            var t = typeof(Pricing);
            Assert.IsTrue(t.IsSealed && t.IsAbstract, "static");
            SurfaceAssert.Is(t,
                "static Int32 GradePct(Grade)",
                "static Int32 SalePrice(Int32,Grade,Boolean)",
                "static Int32 SalePrice(String,Grade,Int32)",
                "static Int32 SaturationPct(Int32)",
                "static Int32 SalePrice(Int32,Grade,Boolean,Int32)");
            ShimAssert.IsShim(t, "SalePrice", typeof(string), typeof(Grade), typeof(int));
            ShimAssert.IsNotShim(t, "SalePrice", typeof(int), typeof(Grade), typeof(bool), typeof(int));
        }

        [Test]
        public void CompletionCounts_Surface()
        {
            var t = typeof(CompletionCounts);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            Assert.IsTrue(typeof(IEquatable<CompletionCounts>).IsAssignableFrom(t));
            SurfaceAssert.Is(t,
                "static readonly CompletionCounts Empty",
                "Int32 Get(String,Grade)",
                "Int32 Total(String)",
                "CompletionCounts With(String,Grade,Int32)",
                "CompletionCounts Increment(String,Grade)",
                "Boolean Equals(CompletionCounts)",
                "Boolean Equals(Object)",
                "Int32 GetHashCode()");
        }

        [Test]
        public void SalesCounts_Surface()
        {
            var t = typeof(SalesCounts);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            Assert.IsTrue(typeof(IEquatable<SalesCounts>).IsAssignableFrom(t));
            SurfaceAssert.Is(t,
                "static readonly SalesCounts Empty",
                "Int32 Get(String)",
                "Int32 Sum {get;}",
                "SalesCounts With(String,Int32)",
                "SalesCounts Increment(String)",
                "Boolean Equals(SalesCounts)",
                "Boolean Equals(Object)",
                "Int32 GetHashCode()");
        }

        // A3-9 / C-330 delete v2 Completed (value 1); it stays declared only while GT/Endings/EndingRulesTests (outside ORIGAMI-046's
        // file scope) still names it. No rule produces it (every v3 end test checks the reason).
        [Test]
        public void RunEndReason_Values() =>
            SurfaceAssert.EnumIs(typeof(RunEndReason), "None=0", "Completed=1", "Bankrupt=2", "QuotaFailed=3", "BossLost=4", "BossWon=5");
    }
}
