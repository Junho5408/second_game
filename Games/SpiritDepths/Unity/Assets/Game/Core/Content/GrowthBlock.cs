using System;

namespace SpiritDepths.Core.Content
{
    /// <summary>Growth per level in tenths (species.json growth, 4.5 → 45, AD-15). Bosses have all zeros.</summary>
    public sealed class GrowthBlock
    {
        public GrowthBlock(int hpTenths, int atkTenths, int defTenths, int agiTenths)
        {
            HpTenths = hpTenths;
            AtkTenths = atkTenths;
            DefTenths = defTenths;
            AgiTenths = agiTenths;
        }

        public static readonly GrowthBlock Zero = new GrowthBlock(0, 0, 0, 0);

        public int GetTenths(StatKind k)
        {
            switch (k)
            {
                case StatKind.Hp: return HpTenths;
                case StatKind.Atk: return AtkTenths;
                case StatKind.Def: return DefTenths;
                case StatKind.Agi: return AgiTenths;
                default: throw new ArgumentOutOfRangeException(nameof(k));
            }
        }

        public int HpTenths { get; }

        public int AtkTenths { get; }

        public int DefTenths { get; }

        public int AgiTenths { get; }
    }
}
