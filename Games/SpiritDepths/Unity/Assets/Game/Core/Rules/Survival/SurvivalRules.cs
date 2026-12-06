using System;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Survival
{
    /// <summary>
    /// R-011 light gauge (IC-10g): the hero's light, kept in 0..balance.lightMax. Bands (IC-05 <see cref="LightChangedEvent"/>):
    /// <see cref="LightBand.Out"/> at 0, <see cref="LightBand.Dim"/> at 1..balance.lightDim, otherwise
    /// <see cref="LightBand.Normal"/>; Crossed = the band differs from the band before the change. Stateless.
    /// </summary>
    public static class SurvivalRules
    {
        /// <summary>
        /// Glow fruit (R-011): light += <paramref name="amount"/>, cut at balance.lightMax (and at 0), then LightChanged — always
        /// emitted, even when the value did not move (a fruit eaten at full light still reports the gauge).
        /// </summary>
        public static void AddLight(World w, int amount)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            int max = w.Content.Balance.Get("lightMax");
            long sum = (long)w.Light + amount;
            int value = sum > max ? max : sum < 0 ? 0 : (int)sum;
            SetAndReport(w, value);
        }

        /// <summary>The band of a light value (class summary).</summary>
        internal static LightBand BandOf(World w, int value)
        {
            if (value <= 0) return LightBand.Out;
            return value <= w.Content.Balance.Get("lightDim") ? LightBand.Dim : LightBand.Normal;
        }

        /// <summary>The per-turn decrease (R-011): light − 1, never below 0; LightChanged only when the value moved.</summary>
        internal static void Decay(World w)
        {
            if (w.Light <= 0) return;
            SetAndReport(w, w.Light - 1);
        }

        private static void SetAndReport(World w, int value)
        {
            LightBand before = BandOf(w, w.Light);
            w.SetLight(value);
            LightBand after = BandOf(w, value);
            w.Emit(new LightChangedEvent(w.Now, value, after, after != before));
        }
    }
}
