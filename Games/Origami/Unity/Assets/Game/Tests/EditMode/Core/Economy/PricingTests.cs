using System;
using NUnit.Framework;
using Origami.Core.Economy;
using Origami.Core.Recognition;

namespace Origami.Tests.Economy
{
    // C-330 RuleConstants / Pricing — R-015, GAME_RULES 기본 수치 v3. The per-day / per-copy price table is SaturationPricingTests
    // (formula, T4) and CatalogCompleteTests (catalogue base prices, T9).
    public class PricingTests
    {
        [Test]
        public void RuleConstants_MatchGameRules()
        {
            Assert.AreEqual(20, RuleConstants.StartMoney);
            Assert.AreEqual(2, RuleConstants.PaperCost);
            Assert.AreEqual(6, RuleConstants.DailySheets);
            Assert.AreEqual(150, RuleConstants.GradePctStar3);
            Assert.AreEqual(100, RuleConstants.GradePctStar2);
            Assert.AreEqual(60, RuleConstants.GradePctStar1);
            Assert.AreEqual(150, RuleConstants.PopularPct);
            Assert.AreEqual(100, RuleConstants.NormalPct);
            Assert.AreEqual(10000, RuleConstants.PriceDivisor);
            Assert.AreEqual(12, RuleConstants.WorkDays);
            Assert.AreEqual(13, RuleConstants.BossDay);
            Assert.AreEqual(3, RuleConstants.ChapterDays);
            Assert.AreEqual(4, RuleConstants.ChapterCount);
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
        public void R015_GradePct()
        {
            Assert.AreEqual(150, Pricing.GradePct(Grade.Star3));
            Assert.AreEqual(100, Pricing.GradePct(Grade.Star2));
            Assert.AreEqual(60, Pricing.GradePct(Grade.Star1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.GradePct(Grade.None));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.GradePct((Grade)4));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.GradePct((Grade)(-1)));
        }

        [Test]
        public void R015_Examples()
        {
            Assert.AreEqual(40, Pricing.SalePrice(18, Grade.Star3, true));   // 강아지 ★3 인기
            Assert.AreEqual(26, Pricing.SalePrice(26, Grade.Star2, false));  // 기본가 26 ★2 일반
            Assert.AreEqual(0, Pricing.SalePrice(0, Grade.Star3, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(6, Grade.None, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(-1, Grade.Star1, false));
        }

        [Test]
        public void SalePrice_InvalidArguments_OfTheV3Overloads()
        {
            // was SalePriceById_InvalidArguments (v2 model/day overload — now a Runtime shim, not called by Core tests).
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(-1, Grade.Star3, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(6, Grade.None, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(6, (Grade)4, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(-1, Grade.Star3, false, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(6, Grade.None, false, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(6, Grade.Star3, false, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pricing.SalePrice(6, Grade.Star3, false, int.MinValue));
            Assert.AreEqual(13, Pricing.SalePrice(6, Grade.Star3, true, 1));
            Assert.AreEqual(7, Pricing.SalePrice(6, Grade.Star3, true, 2));
            Assert.AreEqual(3, Pricing.SalePrice(6, Grade.Star3, true, int.MaxValue));
        }
    }
}
