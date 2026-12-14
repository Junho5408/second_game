using System;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>Curve names of PRESENTATION §1.2 (IC-21b).</summary>
    public enum EaseKind
    {
        Linear,
        InQuad,
        OutQuad,
        OutCubic,
        InOutSine,
        OutBack,
    }

    /// <summary>
    /// The easing curves of PRESENTATION §1.2 (IC-21b). Pure functions — tested in PlayMode (Runtime assembly), not by dotnet.
    /// </summary>
    public static class Ease
    {
        /// <summary>OutBack overshoot constant s (PRESENTATION §1.2).</summary>
        public const float BackS = 1.70158f;

        /// <summary>The curve value at <paramref name="t"/> clamped to 0..1: Linear t, InQuad t², OutQuad 1 − (1 − t)², OutCubic
        /// 1 − (1 − t)³, InOutSine (1 − cos πt) / 2, OutBack 1 + (s + 1)(t − 1)³ + s(t − 1)² (peak about 1.10).</summary>
        public static float Apply(EaseKind kind, float t)
        {
            if (float.IsNaN(t) || t < 0f) t = 0f;
            else if (t > 1f) t = 1f;
            float u;
            switch (kind)
            {
                case EaseKind.InQuad:
                    return t * t;
                case EaseKind.OutQuad:
                    u = 1f - t;
                    return 1f - u * u;
                case EaseKind.OutCubic:
                    u = 1f - t;
                    return 1f - u * u * u;
                case EaseKind.InOutSine:
                    return (1f - (float)Math.Cos(Math.PI * t)) / 2f;
                case EaseKind.OutBack:
                    u = t - 1f;
                    return 1f + (BackS + 1f) * u * u * u + BackS * u * u;
                default:
                    return t;
            }
        }

        /// <summary>Exponential follow (PRESENTATION §1.2 Exp(k)): current + (target − current)(1 − e^(−k·dt)); dt ≤ 0 → current.
        /// Never overshoots for k ≥ 0.</summary>
        public static float Exp(float current, float target, float k, float dt)
        {
            if (dt <= 0f || k <= 0f) return current;
            float f = 1f - (float)Math.Exp(-k * dt);
            return current + (target - current) * f;
        }

        /// <summary>Pulse(T): 0.5 − 0.5·cos(2π·time/period); period ≤ 0 → 0.</summary>
        public static float Pulse(float time, float period)
        {
            if (period <= 0f) return 0f;
            return 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * time / period);
        }
    }
}
