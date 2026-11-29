using UnityEngine;

namespace Origami.Runtime.Systems
{
    /// <summary>
    /// Fixed-seed flicker of fire and candle light (CONTENT §6.4 "흔들림", ARCHITECTURE §7, CODING_CONVENTION: time only from the
    /// accumulated <c>dt</c>). A pure function of (seed, time): the same seed gives the same flicker in every run (R-001 —
    /// nothing here touches game rules). Three sines with seeded frequencies in [minHz, maxHz] and seeded phases, weights
    /// 0.5 / 0.3 / 0.2, so <see cref="Sample"/> stays in [−1, 1].
    /// </summary>
    public static class Flicker
    {
        private static readonly float[] Weights = { 0.5f, 0.3f, 0.2f };

        /// <summary>Flicker value in [−1, 1] at <paramref name="time"/> seconds. Non-finite time counts as 0; minHz &gt; maxHz are swapped.</summary>
        public static float Sample(int seed, float time, float minHz, float maxHz)
        {
            if (float.IsNaN(time) || float.IsInfinity(time)) time = 0f;
            if (minHz > maxHz)
            {
                float tmp = minHz;
                minHz = maxHz;
                maxHz = tmp;
            }
            uint state = unchecked((uint)seed * 2654435761u + 0x9E3779B9u);
            if (state == 0) state = 1;
            float sum = 0f;
            for (int i = 0; i < Weights.Length; i++)
            {
                float hz = Mathf.Lerp(minHz, maxHz, Next(ref state));
                float phase = Next(ref state) * 2f * Mathf.PI;
                // Wrap the argument in double precision so long sessions keep float accuracy.
                double arg = (double)time * hz % 1.0 * 2.0 * System.Math.PI + phase;
                sum += Weights[i] * (float)System.Math.Sin(arg);
            }
            return Mathf.Clamp(sum, -1f, 1f);
        }

        /// <summary><paramref name="baseValue"/> × (1 + <paramref name="amplitude"/> × <see cref="Sample"/>), never negative.</summary>
        public static float Scale(float baseValue, float amplitude, int seed, float time, float minHz, float maxHz) =>
            Mathf.Max(0f, baseValue * (1f + amplitude * Sample(seed, time, minHz, maxHz)));

        /// <summary>xorshift32 step → [0, 1) (the one shared seeded generator of the view code: flicker, star field, books).</summary>
        internal static float Next(ref uint s)
        {
            s ^= s << 13;
            s ^= s >> 17;
            s ^= s << 5;
            return (s & 0xFFFFFF) / (float)0x1000000;
        }
    }
}
