using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Economy;
using Origami.Core.Recognition;
using Origami.Core.Run;

namespace Origami.Tests.Run
{
    // C-331 NightRules — R-015 (display order, saturation, popular book), R-016 steps 1-4, R-017, R-022 (function level).
    // Model/book IDs and base prices are literals (CONTENT §1); Run does not reference Catalog (ARCHITECTURE §15.2).
    public class NightRulesTests
    {
        private static SaleItem Plane(Grade g) => new SaleItem("plane", "B1", 6, g);
        private static SaleItem House(Grade g) => new SaleItem("house", "B1", 8, g);
        private static SaleItem Envelope(Grade g) => new SaleItem("envelope", "B1", 5, g);
        private static SaleItem Hat(Grade g) => new SaleItem("hat", "B1", 5, g);
        private static SaleItem Tulip(Grade g) => new SaleItem("tulip", "B6", 36, g);

        private static readonly SaleItem[] None = new SaleItem[0];

        private static int[] Prices(IReadOnlyList<PricedSale> sales) => sales.Select(s => s.Price).ToArray();

        // ---- SaleItem ----

        [Test]
        public void C331_SaleItem_StoresValues()
        {
            var s = new SaleItem("house", "B1", 8, Grade.Star2);
            Assert.AreEqual("house", s.ModelId);
            Assert.AreEqual("B1", s.BookId);
            Assert.AreEqual(8, s.BasePrice);
            Assert.AreEqual(Grade.Star2, s.Grade);
            Assert.AreEqual(0, new SaleItem("x", "B9", 0, Grade.Star1).BasePrice);
        }

        [Test]
        public void C331_SaleItem_InvalidArguments()
        {
            Assert.Throws<ArgumentException>(() => new SaleItem(null, "B1", 8, Grade.Star3));
            Assert.Throws<ArgumentException>(() => new SaleItem("", "B1", 8, Grade.Star3));
            Assert.Throws<ArgumentException>(() => new SaleItem("house", null, 8, Grade.Star3));
            Assert.Throws<ArgumentException>(() => new SaleItem("house", "", 8, Grade.Star3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SaleItem("house", "B1", -1, Grade.Star3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SaleItem("house", "B1", 8, Grade.None));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SaleItem("house", "B1", 8, (Grade)4));
        }

        // ---- Price ----

        [Test]
        public void F010_AC06_PriceTagValues()
        {
            // Day 1 (popular B1): Var(0.06) house ★2, Ref(house) ★3, Var(0.15) house ★1 → [12, 10, 2].
            var display = new[] { House(Grade.Star2), House(Grade.Star3), House(Grade.Star1) };
            var priced = NightRules.Price(display, "B1");
            CollectionAssert.AreEqual(new[] { 12, 10, 2 }, Prices(priced));
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, priced.Select(p => p.CopyIndex).ToArray());
            Assert.IsTrue(priced.All(p => p.Popular));
            Assert.AreEqual("house", priced[0].ModelId);
            Assert.AreEqual("B1", priced[0].BookId);
            CollectionAssert.AreEqual(new[] { Grade.Star2, Grade.Star3, Grade.Star1 }, priced.Select(p => p.Grade).ToArray());
        }

        [Test]
        public void F010_AC06_TagValueNeverChangesWhenMoreIsDisplayed()
        {
            // A3-7: the tag of slot i is the last value of Price(display[0..i]); appending never changes earlier slots.
            var display = new[]
            {
                House(Grade.Star2), Plane(Grade.Star3), House(Grade.Star3), House(Grade.Star1), Plane(Grade.Star1), Hat(Grade.Star3),
            };
            var full = NightRules.Price(display, "B1");
            for (int n = 1; n <= display.Length; n++)
            {
                var prefix = NightRules.Price(display.Take(n).ToArray(), "B1");
                Assert.AreEqual(n, prefix.Count);
                for (int i = 0; i < n; i++)
                {
                    Assert.AreEqual(full[i].Price, prefix[i].Price, "slot " + i + " after " + n);
                    Assert.AreEqual(full[i].CopyIndex, prefix[i].CopyIndex, "slot " + i + " after " + n);
                }
            }
        }

        [Test]
        public void F011_AC03_OrderChangesTheTotal()
        {
            var a = NightRules.Price(new[] { House(Grade.Star2), House(Grade.Star3), House(Grade.Star1) }, "B1");
            CollectionAssert.AreEqual(new[] { 12, 10, 2 }, Prices(a));
            Assert.AreEqual(24, a.Sum(p => p.Price));
            var b = NightRules.Price(new[] { House(Grade.Star3), House(Grade.Star2), House(Grade.Star1) }, "B1");
            CollectionAssert.AreEqual(new[] { 18, 7, 2 }, Prices(b));
            Assert.AreEqual(27, b.Sum(p => p.Price));
        }

        [Test]
        public void F011_AC01_SixPlanes()
        {
            var display = Enumerable.Range(0, 6).Select(_ => Plane(Grade.Star3)).ToArray();
            var priced = NightRules.Price(display, "B1");
            CollectionAssert.AreEqual(new[] { 13, 7, 3, 3, 3, 3 }, Prices(priced));
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6 }, priced.Select(p => p.CopyIndex).ToArray());
        }

        [Test]
        public void F011_AC02_MixedModelsCountSeparately()
        {
            var display = new[]
            {
                Plane(Grade.Star3), House(Grade.Star3), Plane(Grade.Star3), House(Grade.Star3), House(Grade.Star3), Plane(Grade.Star3),
            };
            var priced = NightRules.Price(display, "B1");
            CollectionAssert.AreEqual(new[] { 13, 18, 7, 10, 5, 3 }, Prices(priced));
            CollectionAssert.AreEqual(new[] { 1, 1, 2, 2, 3, 3 }, priced.Select(p => p.CopyIndex).ToArray());
            Assert.AreEqual(56, priced.Sum(p => p.Price));
        }

        [Test]
        public void F011_AC04_NotPopularBook()
        {
            // Day 2 popular book B2: house ★3 12, plane ★3 9.
            var priced = NightRules.Price(new[] { House(Grade.Star3), Plane(Grade.Star3) }, "B2");
            CollectionAssert.AreEqual(new[] { 12, 9 }, Prices(priced));
            Assert.IsFalse(priced.Any(p => p.Popular));
        }

        [Test]
        public void F015_AC04_DayMenuWithoutPopularBook()
        {
            // Days 4-6 (B1 not popular): plane, house, envelope, hat, house, plane → 9 + 12 + 7 + 7 + 7 + 5 = 47.
            var display = new[]
            {
                Plane(Grade.Star3), House(Grade.Star3), Envelope(Grade.Star3), Hat(Grade.Star3), House(Grade.Star3), Plane(Grade.Star3),
            };
            foreach (var popular in new[] { "B3", "B2", "B4" })
            {
                var priced = NightRules.Price(display, popular);
                CollectionAssert.AreEqual(new[] { 9, 12, 7, 7, 7, 5 }, Prices(priced), popular);
                Assert.AreEqual(47, priced.Sum(p => p.Price));
            }
        }

        [Test]
        public void R015_SaturationIgnoresGrade_PopularIsPerBook()
        {
            var display = new[] { Tulip(Grade.Star1), House(Grade.Star3), Tulip(Grade.Star3), Tulip(Grade.Star2) };
            var priced = NightRules.Price(display, "B6");
            CollectionAssert.AreEqual(new[] { 1, 1, 2, 3 }, priced.Select(p => p.CopyIndex).ToArray());
            CollectionAssert.AreEqual(new[] { true, false, true, true }, priced.Select(p => p.Popular).ToArray());
            // CONTENT §5 tulip popular ★1 k1 32, house normal ★3 k1 12, tulip popular ★3 k2 48, tulip popular ★2 k3 16.
            CollectionAssert.AreEqual(new[] { 32, 12, 48, 16 }, Prices(priced));
        }

        [Test]
        public void R015_NullPopularBookMeansNoPopular()
        {
            var priced = NightRules.Price(new[] { House(Grade.Star3), House(Grade.Star3) }, null);
            CollectionAssert.AreEqual(new[] { 12, 7 }, Prices(priced));
            Assert.IsFalse(priced.Any(p => p.Popular));
        }

        [Test]
        public void R015_PopularComparisonIsOrdinal()
        {
            var priced = NightRules.Price(new[] { House(Grade.Star3) }, "b1");
            Assert.IsFalse(priced[0].Popular);
            Assert.AreEqual(12, priced[0].Price);
        }

        [Test]
        public void R015_EmptyDisplay()
        {
            var priced = NightRules.Price(None, "B1");
            Assert.AreEqual(0, priced.Count);
        }

        [Test]
        public void C331_Price_IsReadOnlyCopyAndDeterministic()
        {
            var display = new List<SaleItem> { House(Grade.Star3), House(Grade.Star3) };
            var a = NightRules.Price(display, "B1");
            display.Add(House(Grade.Star3));
            Assert.AreEqual(2, a.Count, "result does not follow the input list");
            Assert.IsTrue(((IList<PricedSale>)a).IsReadOnly);
            var b = NightRules.Price(display.Take(2).ToList(), "B1");
            CollectionAssert.AreEqual(Prices(a), Prices(b));
        }

        [Test]
        public void C331_Price_NullArguments()
        {
            Assert.Throws<ArgumentNullException>(() => NightRules.Price(null, "B1"));
            Assert.Throws<ArgumentNullException>(() => NightRules.Price(new[] { House(Grade.Star3), null }, "B1"));
        }

        // ---- Settle ----

        private static void AssertQuota(QuotaOutcome q, QuotaStatus status, int number, int night, int amount)
        {
            Assert.AreEqual(status, q.Status);
            Assert.IsNotNull(q.Quota);
            Assert.AreEqual(number, q.Quota.Number);
            Assert.AreEqual(night, q.Quota.Night);
            Assert.AreEqual(amount, q.Quota.Amount);
        }

        [Test]
        public void F011_AC06_NoSalesNoQuota()
        {
            var o = NightRules.Settle(1, 20, None, "B1");
            Assert.AreEqual(1, o.SettledDay);
            Assert.AreEqual(0, o.Sales.Count);
            Assert.AreEqual(0, o.Total);
            Assert.AreEqual(QuotaStatus.None, o.Quota.Status);
            Assert.IsNull(o.Quota.Quota);
            Assert.AreEqual(0, o.Quota.Shortfall);
            Assert.AreEqual(20, o.Quota.MoneyBefore);
            Assert.AreEqual(20, o.MoneyAfter);
            Assert.AreEqual(RunEndReason.None, o.EndReason);
            Assert.AreEqual(2, o.NextDay);
            Assert.IsFalse(o.ReachedBossEve);
        }

        [Test]
        public void F011_AC07_SettlementLines()
        {
            // AC-03 first order: 3 lines, k = 1·2·3, total 24, no quota, money after 40 (16 + 24).
            var o = NightRules.Settle(1, 16, new[] { House(Grade.Star2), House(Grade.Star3), House(Grade.Star1) }, "B1");
            Assert.AreEqual(3, o.Sales.Count);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, o.Sales.Select(s => s.CopyIndex).ToArray());
            CollectionAssert.AreEqual(new[] { 12, 10, 2 }, Prices(o.Sales));
            Assert.AreEqual(24, o.Total);
            Assert.AreEqual(QuotaStatus.None, o.Quota.Status);
            Assert.AreEqual(40, o.MoneyAfter);
            Assert.AreEqual(2, o.NextDay);
            Assert.IsTrue(((IList<PricedSale>)o.Sales).IsReadOnly);
        }

        [Test]
        public void F011_AC01_SixPlanesNight()
        {
            var display = Enumerable.Range(0, 6).Select(_ => Plane(Grade.Star3)).ToArray();
            var o = NightRules.Settle(1, 10, display, "B1");
            Assert.AreEqual(32, o.Total);
            Assert.AreEqual(42, o.MoneyAfter);
            Assert.AreEqual(2, o.NextDay);
            Assert.AreEqual(RunEndReason.None, o.EndReason);
        }

        [Test]
        public void F001_AC03_QuotaFailed()
        {
            var o = NightRules.Settle(3, 20, None, "B1");
            AssertQuota(o.Quota, QuotaStatus.Failed, 1, 3, 30);
            Assert.AreEqual(20, o.Quota.MoneyBefore);
            Assert.AreEqual(10, o.Quota.Shortfall);
            Assert.AreEqual(20, o.MoneyAfter, "money is not taken");
            Assert.AreEqual(RunEndReason.QuotaFailed, o.EndReason);
            Assert.AreEqual(3, o.NextDay, "day stays");
            Assert.IsFalse(o.ReachedBossEve);
        }

        [Test]
        public void F001_AC08_QuotaPaidNight3()
        {
            // Day 1: plane ★3 ×6 (money 10) → 42; day 2: nothing → 42; day 3: pays 30 → 12, day 4.
            var d1 = NightRules.Settle(1, 10, Enumerable.Range(0, 6).Select(_ => Plane(Grade.Star3)).ToArray(), "B1");
            Assert.AreEqual(42, d1.MoneyAfter);
            var d2 = NightRules.Settle(d1.NextDay, d1.MoneyAfter, None, "B2");
            Assert.AreEqual(2, d2.SettledDay);
            Assert.AreEqual(42, d2.MoneyAfter);
            Assert.AreEqual(3, d2.NextDay);
            var d3 = NightRules.Settle(d2.NextDay, d2.MoneyAfter, None, "B1");
            Assert.AreEqual(0, d3.Sales.Count);
            Assert.AreEqual(0, d3.Total);
            AssertQuota(d3.Quota, QuotaStatus.Paid, 1, 3, 30);
            Assert.AreEqual(42, d3.Quota.MoneyBefore);
            Assert.AreEqual(0, d3.Quota.Shortfall);
            Assert.AreEqual(12, d3.MoneyAfter);
            Assert.AreEqual(4, d3.NextDay);
            Assert.AreEqual(RunEndReason.None, d3.EndReason);
        }

        [Test]
        public void F001_AC09_ExactQuotaThenBankrupt()
        {
            // Ref(house) day 1 popular ★3 18, money 12 → 30; day 2 → 30; day 3 pays 30 → 0 → day 4 morning bankrupt.
            var d1 = NightRules.Settle(1, 12, new[] { House(Grade.Star3) }, "B1");
            Assert.AreEqual(30, d1.MoneyAfter);
            var d2 = NightRules.Settle(2, 30, None, "B2");
            Assert.AreEqual(30, d2.MoneyAfter);
            var d3 = NightRules.Settle(3, 30, None, "B1");
            AssertQuota(d3.Quota, QuotaStatus.Paid, 1, 3, 30);
            Assert.AreEqual(0, d3.MoneyAfter);
            Assert.AreEqual(RunEndReason.Bankrupt, d3.EndReason);
            Assert.AreEqual(4, d3.NextDay, "bankrupt on the new day");
            Assert.IsFalse(d3.ReachedBossEve);
        }

        [Test]
        public void F001_AC10_OneShort()
        {
            var d1 = NightRules.Settle(1, 10, new[] { House(Grade.Star3) }, "B1");
            Assert.AreEqual(28, d1.MoneyAfter);
            var d3 = NightRules.Settle(3, 28, None, "B1");
            AssertQuota(d3.Quota, QuotaStatus.Failed, 1, 3, 30);
            Assert.AreEqual(2, d3.Quota.Shortfall);
            Assert.AreEqual(28, d3.MoneyAfter);
            Assert.AreEqual(3, d3.NextDay);
            Assert.AreEqual(RunEndReason.QuotaFailed, d3.EndReason);
        }

        [Test]
        public void F001_AC11_Night12ReachesBossEve()
        {
            var o = NightRules.Settle(12, 610, None, "B6");
            AssertQuota(o.Quota, QuotaStatus.Paid, 4, 12, 610);
            Assert.AreEqual(0, o.MoneyAfter);
            Assert.AreEqual(13, o.NextDay);
            Assert.AreEqual(RuleConstants.BossDay, o.NextDay);
            Assert.AreEqual(RunEndReason.None, o.EndReason, "no bankruptcy check after night 12");
            Assert.IsTrue(o.ReachedBossEve);

            var f = NightRules.Settle(12, 609, None, "B6");
            AssertQuota(f.Quota, QuotaStatus.Failed, 4, 12, 610);
            Assert.AreEqual(1, f.Quota.Shortfall);
            Assert.AreEqual(609, f.MoneyAfter);
            Assert.AreEqual(12, f.NextDay);
            Assert.AreEqual(RunEndReason.QuotaFailed, f.EndReason);
            Assert.IsFalse(f.ReachedBossEve);
        }

        [Test]
        public void R016_Night12SalesCountBeforeQuota()
        {
            // tulip ★3 popular B6 k1 = 81: 600 + 81 = 681 ≥ 610 → 71.
            var o = NightRules.Settle(12, 600, new[] { Tulip(Grade.Star3) }, "B6");
            Assert.AreEqual(81, o.Total);
            Assert.AreEqual(681, o.Quota.MoneyBefore);
            Assert.AreEqual(QuotaStatus.Paid, o.Quota.Status);
            Assert.AreEqual(71, o.MoneyAfter);
            Assert.IsTrue(o.ReachedBossEve);
        }

        [Test]
        public void F001_AC12_NonQuotaNights()
        {
            var o = NightRules.Settle(4, 5, None, "B3");
            Assert.AreEqual(QuotaStatus.None, o.Quota.Status);
            Assert.AreEqual(5, o.MoneyAfter);
            Assert.AreEqual(5, o.NextDay);
            Assert.AreEqual(RunEndReason.None, o.EndReason);

            var b = NightRules.Settle(5, 1, None, "B2");
            Assert.AreEqual(RunEndReason.Bankrupt, b.EndReason);
            Assert.AreEqual(6, b.NextDay);
            Assert.AreEqual(1, b.MoneyAfter);
        }

        [Test]
        public void R017_MoneyTwoIsNotBankrupt()
        {
            Assert.AreEqual(RunEndReason.None, NightRules.Settle(2, 2, None, "B2").EndReason);
            Assert.AreEqual(RunEndReason.Bankrupt, NightRules.Settle(2, 1, None, "B2").EndReason);
            Assert.AreEqual(RunEndReason.Bankrupt, NightRules.Settle(1, 0, None, "B1").EndReason);
            // Sales that night rescue the morning: 0 + plane ★1 normal 3 → 3.
            var rescued = NightRules.Settle(2, 0, new[] { Plane(Grade.Star1) }, "B2");
            Assert.AreEqual(3, rescued.MoneyAfter);
            Assert.AreEqual(RunEndReason.None, rescued.EndReason);
        }

        [Test]
        public void F015_AC03_Night9()
        {
            var paid = NightRules.Settle(9, 300, None, "B4");
            AssertQuota(paid.Quota, QuotaStatus.Paid, 3, 9, 260);
            Assert.AreEqual(40, paid.MoneyAfter);
            Assert.AreEqual(10, paid.NextDay);
            Assert.AreEqual(RunEndReason.None, paid.EndReason);

            var exact = NightRules.Settle(9, 260, None, "B4");
            Assert.AreEqual(QuotaStatus.Paid, exact.Quota.Status);
            Assert.AreEqual(0, exact.MoneyAfter);
            Assert.AreEqual(10, exact.NextDay);
            Assert.AreEqual(RunEndReason.Bankrupt, exact.EndReason, "paid, then bankrupt on day 10 morning");
        }

        [Test]
        public void R022_EveryQuotaNight()
        {
            foreach (var q in RunCalendar.Quotas)
            {
                var paid = NightRules.Settle(q.Night, q.Amount + 2, None, "B1");
                Assert.AreEqual(QuotaStatus.Paid, paid.Quota.Status, "night " + q.Night);
                Assert.AreEqual(2, paid.MoneyAfter);
                Assert.AreEqual(RunEndReason.None, paid.EndReason);
                Assert.AreEqual(q.Night + 1, paid.NextDay);
                Assert.AreSame(q, paid.Quota.Quota);

                var failed = NightRules.Settle(q.Night, q.Amount - 1, None, "B1");
                Assert.AreEqual(QuotaStatus.Failed, failed.Quota.Status, "night " + q.Night);
                Assert.AreEqual(q.Night, failed.NextDay);
            }
        }

        [Test]
        public void R016_NextDayForEveryDay()
        {
            for (int day = 1; day <= 12; day++)
            {
                var o = NightRules.Settle(day, 5000, None, "B1");
                Assert.AreEqual(day + 1, o.NextDay, "day " + day);
                Assert.AreEqual(RunEndReason.None, o.EndReason);
                Assert.AreEqual(day == 12, o.ReachedBossEve, "day " + day);
                Assert.AreEqual(RunCalendar.QuotaOn(day) == null ? QuotaStatus.None : QuotaStatus.Paid, o.Quota.Status);
            }
        }

        [Test]
        public void C331_Settle_UsesPriceForSales()
        {
            var display = new[] { House(Grade.Star2), Plane(Grade.Star3), House(Grade.Star3), Tulip(Grade.Star1) };
            var priced = NightRules.Price(display, "B1");
            var o = NightRules.Settle(7, 0, display, "B1");
            CollectionAssert.AreEqual(Prices(priced), Prices(o.Sales));
            CollectionAssert.AreEqual(priced.Select(p => p.CopyIndex).ToArray(), o.Sales.Select(p => p.CopyIndex).ToArray());
            Assert.AreEqual(priced.Sum(p => p.Price), o.Total);
            Assert.AreEqual(o.Total, o.MoneyAfter);
        }

        [Test]
        public void C331_Settle_InvalidArguments()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NightRules.Settle(0, 20, None, "B1"));
            Assert.Throws<ArgumentOutOfRangeException>(() => NightRules.Settle(13, 20, None, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => NightRules.Settle(1, -1, None, "B1"));
            Assert.Throws<ArgumentNullException>(() => NightRules.Settle(1, 20, null, "B1"));
            Assert.Throws<ArgumentNullException>(() => NightRules.Settle(1, 20, new SaleItem[] { null }, "B1"));
        }
    }
}
