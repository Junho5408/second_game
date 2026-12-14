using UnityEngine;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>
    /// PRESENTATION §1.3 presentation colours (060): text colours of P-13, the HP bar colours of P-14, the screen flash red of P-12 and
    /// the "light element colour" (element colour mixed 40% towards white: c + round((255 − c) × 0.4) per channel).
    /// </summary>
    public static class FxColors
    {
        public static readonly Color32 Outline = Hex(0x1B1426);
        public static readonly Color32 Damage = Hex(0xFF6B5A), Strong = Hex(0xFFD84A), Weak = Hex(0xA9A9B3), Heal = Hex(0x7CE68A);
        public static readonly Color32 Burn = Hex(0xFF9A3C), Miss = Hex(0xBFE3FF), BadStatus = Hex(0xFFA04A), GoodStatus = Hex(0x8FE3FF);
        public static readonly Color32 Growth = Hex(0xB6F27A), Evolve = Hex(0xFFE08A), Recruit = Hex(0xFF9EC8), Immune = Hex(0xC8C8D0);
        public static readonly Color32 WaitDots = Hex(0xF4F1E8);
        public static readonly Color32 HurtRed = Hex(0xE8402E), White = Hex(0xFFFFFF), Gold = Hex(0xFFD98A);

        /// <summary>P-14: bar background, fill, fill at ≤ 25% HP, the lost part (0.15 s).</summary>
        public static readonly Color32 BarBack = Hex(0x5A1A22), BarFill = Hex(0x5BD16A), BarLow = Hex(0xFF9A3C), BarLost = Hex(0xF4F1E8);

        /// <summary>P-10 puff, P-10 ember alternate pair.</summary>
        public static readonly Color32 Puff = Hex(0xB8B0A8), EmberA = Hex(0xFF9A3C), EmberB = Hex(0xFFD84A);

        /// <summary>0xRRGGBB → opaque colour.</summary>
        public static Color32 Hex(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 0xFF);

        /// <summary>PRESENTATION §1.3 "밝은 속성 색": each channel c + round((255 − c) × 0.4), alpha kept.</summary>
        public static Color32 Light(Color32 c) => new Color32(Mix(c.r), Mix(c.g), Mix(c.b), c.a);

        private static byte Mix(byte c) => (byte)(c + Mathf.RoundToInt((255 - c) * 0.4f));
    }
}
