using System;

namespace SpiritDepths.Core.Util
{
    /// <summary>
    /// PCG32 XSH-RR (M. O'Neill), 64-bit state. Integer arithmetic only, so every platform (dotnet, Mono, IL2CPP)
    /// produces the same sequence (AD-03, IC-01). The test vector in GT/Util/Pcg32Tests is part of the contract.
    /// </summary>
    public sealed class Pcg32
    {
        private const ulong Multiplier = 6364136223846793005UL;

        private ulong _state;
        private readonly ulong _inc;

        /// <summary>Restores a generator from saved state. <paramref name="inc"/> must be odd.</summary>
        public Pcg32(ulong state, ulong inc)
        {
            if ((inc & 1UL) == 0) throw new ArgumentException("Pcg32: inc must be odd", nameof(inc));
            _state = state;
            _inc = inc;
        }

        /// <summary>pcg32_srandom_r: state = 0; inc = (initSeq &lt;&lt; 1) | 1; Next(); state += initState; Next().</summary>
        public static Pcg32 Seed(ulong initState, ulong initSeq)
        {
            var g = new Pcg32(0UL, (initSeq << 1) | 1UL);
            g.NextUInt();
            g._state = unchecked(g._state + initState);
            g.NextUInt();
            return g;
        }

        public ulong State => _state;
        public ulong Inc => _inc;

        public uint NextUInt()
        {
            ulong old = _state;
            _state = unchecked(old * Multiplier + _inc);
            uint xorshifted = (uint)(((old >> 18) ^ old) >> 27);
            int rot = (int)(old >> 59);
            return (xorshifted >> rot) | (xorshifted << ((-rot) & 31));
        }

        /// <summary>Uniform integer in [0, n) by the PCG rejection method. n ≤ 0 → <see cref="ArgumentOutOfRangeException"/>.</summary>
        public int NextBelow(int n)
        {
            if (n <= 0) throw new ArgumentOutOfRangeException(nameof(n), "n must be > 0");
            uint bound = (uint)n;
            uint threshold = unchecked(0u - bound) % bound;
            uint r;
            do
            {
                r = NextUInt();
            } while (r < threshold);
            return (int)(r % bound);
        }

        public Pcg32 Clone() => new Pcg32(_state, _inc);
    }
}
