using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Colours of the code-built skin. 067 (P-51, P-52): the "night forest wood and stone" chrome — bevelled frame in four steps, opaque
    /// fill #1F1B2A, light-seed corners — and the five text colours (title #FFE9A8, body #F4F1E8, dim #A9A3B8, warning #FF9A3C, danger
    /// #FF6B5A). The old gold heading and the blue-grey mix are gone. Immutable values only.
    /// F-024 light gauge: normal blue "spirit light", ≤ balance.lightDim (150) dark yellow, 0 red track (kept).
    /// </summary>
    public static class UiPalette
    {
        // ---- P-51 chrome ----
        /// <summary>The window frame's bevel, light → dark (#E6D9B8, #B5A47E, #7A6A4E, #463B2C).</summary>
        public static readonly Color32 Bevel0 = Hex32(0xE6D9B8), Bevel1 = Hex32(0xB5A47E), Bevel2 = Hex32(0x7A6A4E), Bevel3 = Hex32(0x463B2C);
        /// <summary>Opaque window fill.</summary>
        public static readonly Color32 WindowFill = Hex32(0x1F1B2A);
        /// <summary>The 1 up inner line inside the frame (also slots, separators).</summary>
        public static readonly Color32 InnerLine = Hex32(0x2F2940);
        /// <summary>Corner light seed 3×3 up and its centre.</summary>
        public static readonly Color32 Seed = Hex32(0xFFD98A), SeedCentre = Hex32(0xFFF4C8);
        /// <summary>Button fill / top edge / bottom edge.</summary>
        public static readonly Color32 ButtonFill = Hex32(0x3A3350), ButtonTop = Hex32(0x6E6290), ButtonBottom = Hex32(0x221E30);
        /// <summary>Slot fill (bag, skills): black alpha 0.35.</summary>
        public static readonly Color32 SlotFill = new Color32(0, 0, 0, 89);
        /// <summary>Toast / tooltip fill (#1F1B2A alpha 0.95) and border (#B5A47E).</summary>
        public static readonly Color32 ToastFill = new Color32(0x1F, 0x1B, 0x2A, 242), ToastBorder = Hex32(0xB5A47E);
        /// <summary>Modal scrim (#000000 alpha 0.5) and the window shadow (alpha 0.5, 2 up right / down).</summary>
        public static readonly Color32 Scrim = new Color32(0, 0, 0, 128);
        /// <summary>Hover border (#FFE9A8 alpha 0.6) and the selected-slot border.</summary>
        public static readonly Color32 HoverBorder = new Color32(0xFF, 0xE9, 0xA8, 153);

        // ---- P-52 text ----
        public static readonly Color32 TitleText = Hex32(0xFFE9A8), BodyText = Hex32(0xF4F1E8), DimText = Hex32(0xA9A3B8),
                                        WarnText = Hex32(0xFF9A3C), DangerText = Hex32(0xFF6B5A);

        /// <summary>"Lv n" on a party card (P-54).</summary>
        public static readonly Color32 LevelText = Hex32(0xFFF0A8);

        /// <summary>P-55 tooltip status name: a good status #8FE3FF, a bad one #FFA04A.</summary>
        public static readonly Color32 StatusGood = Hex32(0x8FE3FF), StatusBad = Hex32(0xFFA04A);

        /// <summary>P-54: the lost part of an HP bar for 0.15 s (#F4F1E8).</summary>
        public static readonly Color32 HpLost = Hex32(0xF4F1E8);

        // ---- P-57 tag tints ----
        public static readonly Color32 TagDanger = Hex32(0x8E3B6E), TagAttack = Hex32(0xB0552A), TagLoot = Hex32(0x2F7A6A), TagStairs = Hex32(0x5A5290),
                                        TagResume = Hex32(0x6E7A3E);

        // ---- older skin colours still used by bars, the title and the full-screen screens ----
        public static readonly Color Backdrop = Hex(0x0B0E18, 1f);
        public static readonly Color Veil = Hex(0x070A12, 0.84f);
        public static readonly Color Track = Hex(0x0A0D16, 0.95f);
        public static readonly Color TrackDanger = Hex(0x4A1416, 0.95f);
        public static readonly Color Danger = Hex(0xE0524A, 1f);

        // Bar fills (SPIRITDEPTHS-028): saturated mid-dark colours so the light text keeps a WCAG contrast of at least 4.5:1 on every
        // fill. The HP fills follow P-14 (060 FxColors) on the cards; these stay for the light / experience meters.
        public static readonly Color FillHp = Hex(0x2E8238, 1f);
        public static readonly Color FillHpLow = Hex(0xA8540E, 1f);
        public static readonly Color FillLight = Hex(0x3474B4, 1f);
        public static readonly Color FillLightDim = Hex(0x8A6A00, 1f);
        /// <summary>P-54 experience bar #A88AF0.</summary>
        public static readonly Color FillExp = Hex(0xA88AF0, 1f);
        public static readonly Color FillDanger = Hex(0xB0342C, 1f);
        /// <summary>Text drawn over a bar and its 1 px drop shadow.</summary>
        public static readonly Color BarText = Hex(0xFFFFFF, 1f);   // white over the bar fills (WCAG ≥ 4.5 on every fill, T-028)
        public static readonly Color BarTextShadow = Hex(0x000000, 0.8f);

        /// <summary>0xRRGGBB + alpha → Color.</summary>
        public static Color Hex(int rgb, float alpha) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);

        /// <summary>0xRRGGBB → opaque Color32.</summary>
        public static Color32 Hex32(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 0xFF);
    }
}
