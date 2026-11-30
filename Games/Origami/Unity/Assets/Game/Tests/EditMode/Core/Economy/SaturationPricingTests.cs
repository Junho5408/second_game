using System;
using NUnit.Framework;
using Origami.Core.Economy;
using Origami.Core.Recognition;

namespace Origami.Tests.Economy
{
    // C-330 (T4) — R-015 v3 saturation, CONTENT §5 price table (F-011 AC-05, formula part: base-price literals, no catalog).
    public class SaturationPricingTests
    {
        [Test]
        public void C330_V3RuleConstants()
        {
            Assert.AreEqual(12, RuleConstants.WorkDays);
            Assert.AreEqual(13, RuleConstants.BossDay);
            Assert.AreEqual(3, RuleConstants.ChapterDays);
            Assert.AreEqual(4, RuleConstants.ChapterCount);
            Assert.AreEqual(RuleConstants.WorkDays, RuleConstants.ChapterDays * RuleConstants.ChapterCount);
            Assert.AreEqual(100, RuleConstants.SaturationPct1);
            Assert.AreEqual(60, RuleConstants.SaturationPct2);
            Assert.AreEqual(30, RuleConstants.SaturationPct3);
            Assert.AreEqual(100, RuleConstants.SaturationDivisor);
            Assert.AreEqual(1000, RuleConstants.DebtTotal);
            Assert.AreEqual(100, RuleConstants.LampOilPrice);
            Assert.AreEqual(1, RuleConstants.LampOilMax);
            Assert.AreEqual(2, RuleConstants.LampOilBossSheets);
            Assert.AreEqual(12, RuleConstants.BossHp);
            Assert.AreEqual(3, RuleConstants.BossLamps);
            Assert.AreEqual(9, RuleConstants.BossSheets);
            Assert.AreEqual(4, RuleConstants.BossDemandCount);
            Assert.AreEqual(300, RuleConstants.EpilogueMoney);
        }

        [Test]
        public void R015_SaturationPct()
        {
            Assert.AreEqual(100, Pricing.SaturationPct(1));
            Assert.AreEqual(60, Pricing.SaturationPct(2));
            Assert.AreEqual(30, Pricing.SaturationPct(3));
            Assert.AreEqual(30, Pricing.SaturationPct(4));
            Assert.AreEqual(30, Pricing.SaturationPct(6));
            Assert.AreEqual(30, Pricing.SaturationPct(int.MaxValue));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SaturationPct(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SaturationPct(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SaturationPct(int.MinValue));
        }

        [Test]
        public void R015_SaturationExamples()
        {
            // GAME_RULES R-015: plane ★3 day 1 (popular B1) 13 → 7 → 3; house ★3 18 → 10 → 5; house ★3 normal 12.
            Assert.AreEqual(13, Pricing.SalePrice(6, Grade.Star3, true, 1));
            Assert.AreEqual(7, Pricing.SalePrice(6, Grade.Star3, true, 2));
            Assert.AreEqual(3, Pricing.SalePrice(6, Grade.Star3, true, 3));
            Assert.AreEqual(18, Pricing.SalePrice(8, Grade.Star3, true, 1));
            Assert.AreEqual(10, Pricing.SalePrice(8, Grade.Star3, true, 2));
            Assert.AreEqual(5, Pricing.SalePrice(8, Grade.Star3, true, 3));
            Assert.AreEqual(12, Pricing.SalePrice(8, Grade.Star3, false, 1));
            // CONTENT §5: cicada ★3 popular 117 → 70 (largest product 52 × 150 × 150).
            Assert.AreEqual(117, Pricing.SalePrice(52, Grade.Star3, true, 1));
            Assert.AreEqual(70, Pricing.SalePrice(52, Grade.Star3, true, 2));
            Assert.AreEqual(0, Pricing.SalePrice(0, Grade.Star3, true, 1));
        }

        [Test]
        public void R015_CopyIndexOneEqualsThreeArgumentOverload()
        {
            foreach (var g in new[] { Grade.Star1, Grade.Star2, Grade.Star3 })
                for (int b = 0; b <= 60; b++)
                {
                    Assert.AreEqual(Pricing.SalePrice(b, g, false), Pricing.SalePrice(b, g, false, 1));
                    Assert.AreEqual(Pricing.SalePrice(b, g, true), Pricing.SalePrice(b, g, true, 1));
                }
        }

        [Test]
        public void R015_SaturatedSalePrice_InvalidArguments()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(-1, Grade.Star3, false, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(6, Grade.None, false, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(6, (Grade)4, true, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(6, Grade.Star3, false, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(6, Grade.Star3, true, -3));
        }

        // CONTENT §5 price table, literally: (id, book, base price,
        //   normal k1 ★3/★2/★1, normal k2 ★3/★2/★1, normal k≥3 ★3/★2/★1,
        //   popular k1 ★3/★2/★1, popular k2 ★3/★2/★1, popular k≥3 ★3/★2/★1).
        private static readonly (string Id, string Book, int Base, int[] Prices)[] Table =
        {
            ("plane", "B1", 6, new[] { 9, 6, 3, 5, 3, 1, 2, 1, 0, 13, 9, 5, 7, 5, 3, 3, 2, 1 }),
            ("house", "B1", 8, new[] { 12, 8, 4, 7, 4, 2, 3, 2, 1, 18, 12, 7, 10, 7, 4, 5, 3, 2 }),
            ("envelope", "B1", 5, new[] { 7, 5, 3, 4, 3, 1, 2, 1, 0, 11, 7, 4, 6, 4, 2, 3, 2, 1 }),
            ("hat", "B1", 5, new[] { 7, 5, 3, 4, 3, 1, 2, 1, 0, 11, 7, 4, 6, 4, 2, 3, 2, 1 }),
            ("pencil", "B2", 10, new[] { 15, 10, 6, 9, 6, 3, 4, 3, 1, 22, 15, 9, 13, 9, 5, 6, 4, 2 }),
            ("rocket", "B2", 9, new[] { 13, 9, 5, 7, 5, 3, 3, 2, 1, 20, 13, 8, 12, 7, 4, 6, 3, 2 }),
            ("crown", "B2", 11, new[] { 16, 11, 6, 9, 6, 3, 4, 3, 1, 24, 16, 9, 14, 9, 5, 7, 4, 2 }),
            ("cup", "B2", 12, new[] { 18, 12, 7, 10, 7, 4, 5, 3, 2, 27, 18, 10, 16, 10, 6, 8, 5, 3 }),
            ("rabbit", "B3", 15, new[] { 22, 15, 9, 13, 9, 5, 6, 4, 2, 33, 22, 13, 19, 13, 7, 9, 6, 3 }),
            ("fox", "B3", 16, new[] { 24, 16, 9, 14, 9, 5, 7, 4, 2, 36, 24, 14, 21, 14, 8, 10, 7, 4 }),
            ("cat", "B3", 17, new[] { 25, 17, 10, 15, 10, 6, 7, 5, 3, 38, 25, 15, 22, 15, 9, 11, 7, 4 }),
            ("dog", "B3", 18, new[] { 27, 18, 10, 16, 10, 6, 8, 5, 3, 40, 27, 16, 24, 16, 9, 12, 8, 4 }),
            ("sailboat", "B4", 20, new[] { 30, 20, 12, 18, 12, 7, 9, 6, 3, 45, 30, 18, 27, 18, 10, 13, 9, 5 }),
            ("fish", "B4", 22, new[] { 33, 22, 13, 19, 13, 7, 9, 6, 3, 49, 33, 19, 29, 19, 11, 14, 9, 5 }),
            ("whale", "B4", 24, new[] { 36, 24, 14, 21, 14, 8, 10, 7, 4, 54, 36, 21, 32, 21, 12, 16, 10, 6 }),
            ("boat", "B4", 28, new[] { 42, 28, 16, 25, 16, 9, 12, 8, 4, 63, 42, 25, 37, 25, 15, 18, 12, 7 }),
            ("icecream", "B5", 26, new[] { 39, 26, 15, 23, 15, 9, 11, 7, 4, 58, 39, 23, 34, 23, 13, 17, 11, 6 }),
            ("tie", "B5", 28, new[] { 42, 28, 16, 25, 16, 9, 12, 8, 4, 63, 42, 25, 37, 25, 15, 18, 12, 7 }),
            ("penguin", "B5", 30, new[] { 45, 30, 18, 27, 18, 10, 13, 9, 5, 67, 45, 27, 40, 27, 16, 20, 13, 8 }),
            ("bird", "B5", 34, new[] { 51, 34, 20, 30, 20, 12, 15, 10, 6, 76, 51, 30, 45, 30, 18, 22, 15, 9 }),
            ("blintz", "B6", 30, new[] { 45, 30, 18, 27, 18, 10, 13, 9, 5, 67, 45, 27, 40, 27, 16, 20, 13, 8 }),
            ("tulip", "B6", 36, new[] { 54, 36, 21, 32, 21, 12, 16, 10, 6, 81, 54, 32, 48, 32, 19, 24, 16, 9 }),
            ("star", "B6", 44, new[] { 66, 44, 26, 39, 26, 15, 19, 13, 7, 99, 66, 39, 59, 39, 23, 29, 19, 11 }),
            ("cicada", "B6", 52, new[] { 78, 52, 31, 46, 31, 18, 23, 15, 9, 117, 78, 46, 70, 46, 27, 35, 23, 13 }),
        };

        private static readonly Grade[] Grades = { Grade.Star3, Grade.Star2, Grade.Star1 };

        [Test]
        public void F011_AC05_PriceTableAllCells()
        {
            Assert.AreEqual(24, Table.Length, "24 sellable models");
            int cells = 0;
            foreach (var row in Table)
            {
                Assert.AreEqual(18, row.Prices.Length, row.Id);
                for (int demand = 0; demand < 2; demand++)
                    for (int k = 1; k <= 3; k++)
                        for (int g = 0; g < 3; g++)
                        {
                            int expected = row.Prices[demand * 9 + (k - 1) * 3 + g];
                            Assert.AreEqual(expected, Pricing.SalePrice(row.Base, Grades[g], demand == 1, k),
                                row.Id + " popular=" + (demand == 1) + " k=" + k + " " + Grades[g]);
                            cells++;
                        }
            }
            Assert.AreEqual(24 * 18, cells);
        }

        [Test]
        public void F011_AC05_CopiesBeyondThirdKeepThirdPrice()
        {
            foreach (var row in Table)
                for (int demand = 0; demand < 2; demand++)
                    for (int g = 0; g < 3; g++)
                    {
                        int third = row.Prices[demand * 9 + 6 + g];
                        for (int k = 4; k <= 6; k++)
                            Assert.AreEqual(third, Pricing.SalePrice(row.Base, Grades[g], demand == 1, k), row.Id + " k=" + k);
                    }
        }
    }
}
