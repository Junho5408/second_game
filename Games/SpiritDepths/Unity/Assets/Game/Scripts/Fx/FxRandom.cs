using System;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>
    /// Presentation randomness (IC-21b, PRESENTATION §1.7): particle directions, pitch wobble, shake directions. Wraps Core's
    /// <see cref="Pcg32"/> but is never a Core roll — run results do not depend on it. GameApp makes one with seed 1 at boot
    /// (<c>AppServices.FxRandom</c>) so tests repeat.
    /// </summary>
    public sealed class FxRandom
    {
        private readonly Pcg32 _rng;

        public FxRandom(ulong seed)
        {
            _rng = Pcg32.Seed(seed, 0xF1F1UL);
        }

        /// <summary>A float in [min, max); max ≤ min → min.</summary>
        public float Range(float min, float max)
        {
            if (!(max > min)) return min;
            double u = _rng.NextUInt() / 4294967296.0;
            float v = (float)(min + (max - min) * u);
            return v >= max ? min : v;
        }

        /// <summary>An int in [0, n); n ≤ 0 → ArgumentOutOfRangeException.</summary>
        public int Below(int n)
        {
            if (n <= 0) throw new ArgumentOutOfRangeException(nameof(n));
            return _rng.NextBelow(n);
        }
    }
}
