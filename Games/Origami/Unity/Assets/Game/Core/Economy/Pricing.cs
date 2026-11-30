using System;
using Origami.Core.Recognition;

namespace Origami.Core.Economy
{
    /// <summary>R-015 sale price (C-330). Pure functions, integer arithmetic (multiply, then floor-divide).</summary>
    public static class Pricing
    {
        /// <summary>★3 150, ★2 100, ★1 60.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><see cref="Grade.None"/> or an undefined grade value.</exception>
        public static int GradePct(Grade grade)
        {
            switch (grade)
            {
                case Grade.Star3: return RuleConstants.GradePctStar3;
                case Grade.Star2: return RuleConstants.GradePctStar2;
                case Grade.Star1: return RuleConstants.GradePctStar1;
                default: throw new ArgumentOutOfRangeException(nameof(grade), grade, "no price for this grade");
            }
        }

        /// <summary>floor(basePrice × GradePct(grade) × (popular ? 150 : 100) / 10000). Max product 52 × 150 × 150 fits int.</summary>
        /// <exception cref="ArgumentOutOfRangeException">basePrice &lt; 0, or invalid grade.</exception>
        public static int SalePrice(int basePrice, Grade grade, bool popular)
        {
            if (basePrice < 0) throw new ArgumentOutOfRangeException(nameof(basePrice));
            int demand = popular ? RuleConstants.PopularPct : RuleConstants.NormalPct;
            return basePrice * GradePct(grade) * demand / RuleConstants.PriceDivisor;
        }

        /// <summary>R-015 v3 saturation percent of the k-th copy of the same model in one night: 1 → 100, 2 → 60, ≥ 3 → 30.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="copyIndex"/> &lt; 1.</exception>
        public static int SaturationPct(int copyIndex)
        {
            if (copyIndex < 1) throw new ArgumentOutOfRangeException(nameof(copyIndex), copyIndex, "copy index starts at 1");
            if (copyIndex == 1) return RuleConstants.SaturationPct1;
            if (copyIndex == 2) return RuleConstants.SaturationPct2;
            return RuleConstants.SaturationPct3;
        }

        /// <summary>
        /// R-015 v3 (C-330): floor(floor(basePrice × GradePct × (popular ? 150 : 100) / 10000) × SaturationPct(copyIndex) / 100),
        /// integer arithmetic (multiply, then floor-divide; largest product 52 × 150 × 150 = 1,170,000).
        /// <paramref name="copyIndex"/> = 1 equals <see cref="SalePrice(int, Grade, bool)"/>.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">basePrice &lt; 0, invalid grade, or copyIndex &lt; 1.</exception>
        public static int SalePrice(int basePrice, Grade grade, bool popular, int copyIndex)
        {
            int saturation = SaturationPct(copyIndex);
            return SalePrice(basePrice, grade, popular) * saturation / RuleConstants.SaturationDivisor;
        }
    }
}
