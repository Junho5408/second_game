using UnityEngine;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>P-10 particle shapes: whole-ap squares, a 3×3 cross, a 3×3 heart, a drop twice as tall as wide (1×2 ap; review 060
    /// L-4) (no rotation).</summary>
    public enum ParticleShape
    {
        Square,
        Cross3,
        Heart3,
        Tall,
    }

    /// <summary>
    /// P-10 "사라짐": alpha linear / alpha over the second half / size 2→1→0 / cross→dot→none / at the floor. <see cref="AtFloor"/>
    /// (review 060 L-4): full alpha while it falls, gone on the frame it lands — its life is the fall to the floor (drip: ½ × 80 ×
    /// 0.35² ≈ 4.9 ap, from the source down to the floor line), so it is removed when the life ends, never faded.
    /// </summary>
    public enum ParticleFade
    {
        Linear,
        LateHalf,
        SizeSteps,
        CrossToDot,
        AtFloor,
    }

    /// <summary>
    /// One particle kind (IC-21b, 060) — immutable. The P-10 table (8 kinds) and the P-47 ambient kinds are static fields. Speeds are
    /// ap per second, gravity ap per second² (up +), angles in degrees (0 = east, 90 = up; width 360 = every direction).
    /// <see cref="BothSides"/>: each particle's fan is mirrored left / right at random (leaf "옆": ±20° around east or west).
    /// </summary>
    public sealed class ParticleSpec
    {
        public static readonly ParticleSpec Spark = new ParticleSpec("spark", ParticleShape.Square, 2, 1, 0.4f, FxColors.White, null,
            30f, 70f, 0f, 360f, new Vector2(0f, -120f), 0f, 0f, 0.35f, 0.60f, ParticleFade.SizeSteps);

        public static readonly ParticleSpec Puff = new ParticleSpec("puff", ParticleShape.Square, 2, 2, 0f, FxColors.Puff, null,
            10f, 25f, 90f, 180f, new Vector2(0f, 10f), 0f, 0f, 0.40f, 0.40f, ParticleFade.Linear);

        public static readonly ParticleSpec Mote = new ParticleSpec("mote", ParticleShape.Square, 1, 1, 0f, FxColors.White, null,
            12f, 20f, 90f, 0f, Vector2.zero, 3f, 1.5f, 1.20f, 1.20f, ParticleFade.LateHalf);

        public static readonly ParticleSpec Sparkle = new ParticleSpec("sparkle", ParticleShape.Cross3, 3, 3, 0f, FxColors.White, null,
            0f, 5f, 90f, 0f, Vector2.zero, 0f, 0f, 0.60f, 0.60f, ParticleFade.CrossToDot);

        public static readonly ParticleSpec Drip = new ParticleSpec("drip", ParticleShape.Tall, 1, 1, 0f, FxColors.Hex(0x8FD0E8), null,
            0f, 0f, 270f, 0f, new Vector2(0f, -80f), 0f, 0f, 0.35f, 0.35f, ParticleFade.AtFloor);

        public static readonly ParticleSpec Ember = new ParticleSpec("ember", ParticleShape.Square, 1, 1, 0f, FxColors.EmberA, FxColors.EmberB,
            8f, 22f, 90f, 0f, Vector2.zero, 0f, 0f, 0.50f, 1.20f, ParticleFade.LateHalf);

        public static readonly ParticleSpec Leaf = new ParticleSpec("leaf", ParticleShape.Square, 2, 2, 0f, FxColors.Hex(0x5C9A4C), null,
            10f, 30f, 0f, 40f, new Vector2(0f, -40f), 0f, 0f, 0.50f, 0.50f, ParticleFade.Linear, bothSides: true);

        public static readonly ParticleSpec Heart = new ParticleSpec("heart", ParticleShape.Heart3, 3, 3, 0f, FxColors.Recruit, null,
            15f, 25f, 90f, 0f, Vector2.zero, 0f, 0f, 0.70f, 0.70f, ParticleFade.LateHalf);

        /// <summary>P-47 (066 emits them): spore #C8F08A pulsing 0.5 ↔ 1 over 1.0 s, up 4–6 ap/s, 3.0 s.</summary>
        public static readonly ParticleSpec Spore = new ParticleSpec("spore", ParticleShape.Square, 1, 1, 0f, FxColors.Hex(0xC8F08A), null,
            4f, 6f, 90f, 60f, Vector2.zero, 0f, 0f, 3.0f, 3.0f, ParticleFade.Linear, 1.0f, 0.5f);

        public static readonly ParticleSpec WallDrip = new ParticleSpec("wall_drip", ParticleShape.Tall, 1, 1, 0f, FxColors.Hex(0x8FD0E8), null,
            0f, 0f, 270f, 0f, new Vector2(0f, -80f), 0f, 0f, 0.39f, 0.39f, ParticleFade.AtFloor);

        public static readonly ParticleSpec KilnEmber = new ParticleSpec("kiln_ember", ParticleShape.Square, 1, 1, 0f, FxColors.EmberA, FxColors.EmberB,
            8f, 14f, 90f, 0f, Vector2.zero, 0f, 0f, 1.20f, 1.20f, ParticleFade.LateHalf);

        public static readonly ParticleSpec VentDust = new ParticleSpec("vent_dust", ParticleShape.Square, 2, 2, 0f, FxColors.Hex(0x6A6060), null,
            6f, 12f, 90f, 40f, Vector2.zero, 0f, 0f, 1.20f, 1.20f, ParticleFade.Linear);

        private ParticleSpec(string kind, ParticleShape shape, int size, int smallSize, float smallChance, Color32 color, Color32? alt,
            float speedMin, float speedMax, float arcCenter, float arcWidth, Vector2 gravity, float sway, float swayHz,
            float lifeMin, float lifeMax, ParticleFade fade, float pulsePeriod = 0f, float pulseMinAlpha = 1f, bool bothSides = false)
        {
            BothSides = bothSides;
            Kind = kind;
            Shape = shape;
            SizeAp = size;
            SmallSizeAp = smallSize;
            SmallChance = smallChance;
            Color = color;
            AltColor = alt;
            SpeedMin = speedMin;
            SpeedMax = speedMax;
            ArcCenterDeg = arcCenter;
            ArcWidthDeg = arcWidth;
            Gravity = gravity;
            SwayAp = sway;
            SwayHz = swayHz;
            LifeMin = lifeMin;
            LifeMax = lifeMax;
            Fade = fade;
            PulsePeriod = pulsePeriod;
            PulseMinAlpha = pulseMinAlpha;
        }

        public string Kind { get; }
        public ParticleShape Shape { get; }
        public int SizeAp { get; }
        public int SmallSizeAp { get; }
        public float SmallChance { get; }
        public Color32 Color { get; }
        public Color32? AltColor { get; }
        public float SpeedMin { get; }
        public float SpeedMax { get; }
        public float ArcCenterDeg { get; }
        public float ArcWidthDeg { get; }
        public Vector2 Gravity { get; }
        public float SwayAp { get; }
        public float SwayHz { get; }
        public float LifeMin { get; }
        public float LifeMax { get; }
        public ParticleFade Fade { get; }
        public float PulsePeriod { get; }
        public float PulseMinAlpha { get; }

        /// <summary>The fan is mirrored left / right per particle (leaf).</summary>
        public bool BothSides { get; }

        /// <summary>Height of a particle of size <paramref name="sizeAp"/>: twice the size for <see cref="ParticleShape.Tall"/>.</summary>
        public int HeightOf(int sizeAp) => Shape == ParticleShape.Tall ? 2 * sizeAp : sizeAp;

        /// <summary>Same kind in another colour (the alternate colour is dropped).</summary>
        public ParticleSpec WithColor(Color32 c) => new ParticleSpec(Kind, Shape, SizeAp, SmallSizeAp, SmallChance, c, null, SpeedMin, SpeedMax,
            ArcCenterDeg, ArcWidthDeg, Gravity, SwayAp, SwayHz, LifeMin, LifeMax, Fade, PulsePeriod, PulseMinAlpha, BothSides);

        /// <summary>Same kind with another start-direction fan (P-10 hit sparks: the attack direction ± 50°).</summary>
        public ParticleSpec WithArc(float centerDeg, float widthDeg) => new ParticleSpec(Kind, Shape, SizeAp, SmallSizeAp, SmallChance, Color,
            AltColor, SpeedMin, SpeedMax, centerDeg, widthDeg, Gravity, SwayAp, SwayHz, LifeMin, LifeMax, Fade, PulsePeriod, PulseMinAlpha, false);

        public override string ToString() => Kind;
    }
}
