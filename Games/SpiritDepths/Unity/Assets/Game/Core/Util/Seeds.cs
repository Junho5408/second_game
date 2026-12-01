namespace SpiritDepths.Core.Util
{
    /// <summary>Seed derivation for the R-001 streams (IC-01). Changing this formula changes every seeded result (contract).</summary>
    public static class Seeds
    {
        /// <summary>
        /// x = ((ulong)runSeed &lt;&lt; 32) ^ ((ulong)(uint)kind &lt;&lt; 16) ^ (ulong)(uint)a * 0x9E3779B97F4A7C15 ^ (ulong)(uint)b * 0xC2B2AE3D27D4EB4F;
        /// initState = SplitMix64(x); initSeq = SplitMix64(x + 1); returns Pcg32.Seed(initState, initSeq).
        /// Streams: Gen (a = floor, b = attempt), Progress (0, 0), Setup (0, 0), Cosmetic (a = floor, 0).
        /// </summary>
        public static Pcg32 Create(uint runSeed, StreamKind kind, int a = 0, int b = 0)
        {
            ulong x = unchecked(((ulong)runSeed << 32)
                                ^ ((ulong)(uint)kind << 16)
                                ^ ((ulong)(uint)a * 0x9E3779B97F4A7C15UL)
                                ^ ((ulong)(uint)b * 0xC2B2AE3D27D4EB4FUL));
            ulong initState = SplitMix64(x);
            ulong initSeq = SplitMix64(unchecked(x + 1UL));
            return Pcg32.Seed(initState, initSeq);
        }

        internal static ulong SplitMix64(ulong s)
        {
            unchecked
            {
                ulong z = s + 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }
}
