using System;

namespace SpiritDepths.Core.Util
{
    /// <summary>Integer helpers for rule arithmetic (AD-15). No floating point.</summary>
    public static class IntMath
    {
        /// <summary>floor(a / b). Intended for a ≥ 0 (rule values), but rounds toward −∞ for negative a too.
        /// b ≤ 0 → <see cref="ArgumentOutOfRangeException"/>; a result outside int → <see cref="OverflowException"/>.</summary>
        public static int FloorDiv(long a, long b)
        {
            if (b <= 0) throw new ArgumentOutOfRangeException(nameof(b), "divisor must be > 0");
            long q = a / b;
            if (a % b != 0 && a < 0) q--;
            return checked((int)q);
        }

        public static int Clamp(int v, int lo, int hi)
        {
            if (lo > hi) throw new ArgumentException("lo > hi");
            return v < lo ? lo : (v > hi ? hi : v);
        }

        /// <summary>floor(v × pct / 100), multiplication first (long intermediate).</summary>
        public static int Pct(int v, int pct) => FloorDiv((long)v * pct, 100);
    }
}
