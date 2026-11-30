using System;
using NUnit.Framework;
using Origami.Core.Run;
using Origami.Tests.Folding;

namespace Origami.Tests.Run
{
    // C-331: pins the public surface of Origami.Core.Run (INTERFACE_CONTRACTS — a change needs a contract change request).
    public class RunSurfaceTests
    {
        [Test]
        public void Namespace_ContainsOnlyContractTypes()
        {
            SurfaceAssert.NamespaceHasOnly(typeof(RunCalendar).Assembly, "Origami.Core.Run",
                "NightOutcome", "NightRules", "PricedSale", "QuotaInfo", "QuotaOutcome", "QuotaStatus", "RunCalendar", "SaleItem");
        }

        [Test]
        public void QuotaInfo_Surface()
        {
            var t = typeof(QuotaInfo);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            Assert.IsTrue(typeof(IEquatable<QuotaInfo>).IsAssignableFrom(t));
            SurfaceAssert.Is(t,
                "Int32 Number {get;}", "Int32 Night {get;}", "Int32 Amount {get;}",
                "Boolean Equals(QuotaInfo)", "Boolean Equals(Object)", "Int32 GetHashCode()");
        }

        [Test]
        public void RunCalendar_Surface()
        {
            var t = typeof(RunCalendar);
            Assert.IsTrue(t.IsSealed && t.IsAbstract, "static");
            SurfaceAssert.Is(t,
                "const Int32 FinalChapter",
                "static Int32 ChapterOf(Int32)",
                "static Int32 ChapterStartDay(Int32)",
                "static Boolean IsSnapshotMorning(Int32)",
                "static IReadOnlyList`1 Quotas {get;}",
                "static QuotaInfo QuotaOn(Int32)",
                "static QuotaInfo NextQuota(Int32)",
                "static IReadOnlyList`1 PaidBefore(Int32)");
        }

        [Test]
        public void SaleItem_Surface()
        {
            var t = typeof(SaleItem);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            SurfaceAssert.Is(t,
                ".ctor(String,String,Int32,Grade)",
                "String ModelId {get;}", "String BookId {get;}", "Int32 BasePrice {get;}", "Grade Grade {get;}");
        }

        [Test]
        public void PricedSale_Surface()
        {
            var t = typeof(PricedSale);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            SurfaceAssert.Is(t,
                "String ModelId {get;}", "String BookId {get;}", "Grade Grade {get;}",
                "Int32 CopyIndex {get;}", "Boolean Popular {get;}", "Int32 Price {get;}");
        }

        [Test]
        public void QuotaStatus_Values() => SurfaceAssert.EnumIs(typeof(QuotaStatus), "None=0", "Paid=1", "Failed=2");

        [Test]
        public void QuotaOutcome_Surface()
        {
            var t = typeof(QuotaOutcome);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            SurfaceAssert.Is(t,
                "QuotaStatus Status {get;}", "QuotaInfo Quota {get;}", "Int32 MoneyBefore {get;}", "Int32 Shortfall {get;}");
        }

        [Test]
        public void NightOutcome_Surface()
        {
            var t = typeof(NightOutcome);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            SurfaceAssert.Is(t,
                "Int32 SettledDay {get;}", "IReadOnlyList`1 Sales {get;}", "Int32 Total {get;}", "QuotaOutcome Quota {get;}",
                "Int32 MoneyAfter {get;}", "RunEndReason EndReason {get;}", "Int32 NextDay {get;}", "Boolean ReachedBossEve {get;}");
        }

        [Test]
        public void NightRules_Surface()
        {
            var t = typeof(NightRules);
            Assert.IsTrue(t.IsSealed && t.IsAbstract, "static");
            SurfaceAssert.Is(t,
                "static IReadOnlyList`1 Price(IReadOnlyList`1,String)",
                "static NightOutcome Settle(Int32,Int32,IReadOnlyList`1,String)");
        }
    }
}
