using SpiritDepths.Core.Session;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>
    /// The presentation settings in one place (IC-21b, <c>AppServices.Fx</c>); written only by <c>AppSettings.Apply</c> (IC-21k)
    /// and tests.
    /// </summary>
    public sealed class FxSettings
    {
        /// <summary>Fast move presentation: Blocking clips × 0.5, at least 1/60 s (PRESENTATION §1.5).</summary>
        public bool Fast { get; set; }

        /// <summary>Screen effects level (PRESENTATION §1.8).</summary>
        public ScreenFxLevel ScreenFx { get; set; } = ScreenFxLevel.Normal;

        /// <summary>Shake size multiplier: Normal 1, Weak 0.5, Off 0 (P-11).</summary>
        public float ShakeScale => ScreenFx == ScreenFxLevel.Off ? 0f : ScreenFx == ScreenFxLevel.Weak ? 0.5f : 1f;

        /// <summary>Screen flash strength multiplier: Normal 1, Weak 0.6, Off 0.3 (P-12).</summary>
        public float FlashScale => ScreenFx == ScreenFxLevel.Off ? 0.3f : ScreenFx == ScreenFxLevel.Weak ? 0.6f : 1f;

        /// <summary>Tests only (F-027 "버퍼 시험 키 타이밍"): multiplies the presentation dt. 1 in the game.</summary>
        public float TimeScale { get; set; } = 1f;

        /// <summary>Length of a Blocking clip of <paramref name="seconds"/> at normal speed under this setting.</summary>
        public float BlockingSeconds(float seconds)
        {
            if (seconds <= 0f || !Fast) return seconds < 0f ? 0f : seconds;
            float half = seconds * 0.5f;
            return half < 1f / 60f ? 1f / 60f : half;
        }
    }
}
