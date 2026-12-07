using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Colours of the code-built skin (cave night: deep blue panels, pale text, warm gold accents). Immutable values only.
    /// F-024 light gauge: normal blue "spirit light", ≤ balance.lightDim (150) dark yellow, 0 red track.
    /// </summary>
    public static class UiPalette
    {
        public static readonly Color Backdrop = Hex(0x0B0E18, 1f);
        public static readonly Color Veil = Hex(0x070A12, 0.84f);
        public static readonly Color Panel = Hex(0x161D2E, 0.92f);
        public static readonly Color PanelBorder = Hex(0x4C6488, 1f);
        public static readonly Color Card = Hex(0x1F2840, 0.95f);
        public static readonly Color CardBorder = Hex(0x6A88B2, 1f);
        public static readonly Color ModalFill = Hex(0x1A2136, 0.98f);
        public static readonly Color Gold = Hex(0xF2D27A, 1f);
        public static readonly Color LogFill = Hex(0x090C16, 0.74f);
        public static readonly Color LogHover = Hex(0x141A2A, 0.82f);
        public static readonly Color LogBorder = Hex(0x2C3850, 1f);
        public static readonly Color Button = Hex(0x2A3856, 0.96f);
        public static readonly Color ButtonHover = Hex(0x3A4D76, 0.98f);
        public static readonly Color ButtonActive = Hex(0x1C263C, 0.98f);
        public static readonly Color ButtonBorder = Hex(0x7E9BC6, 1f);
        public static readonly Color PrimaryFill = Hex(0x34507E, 0.97f);
        public static readonly Color PrimaryHover = Hex(0x44649A, 0.98f);
        public static readonly Color Track = Hex(0x0A0D16, 0.95f);
        public static readonly Color TrackDanger = Hex(0x4A1416, 0.95f);
        public static readonly Color Text = Hex(0xE8ECF4, 1f);
        public static readonly Color TextSubtle = Hex(0x9AA6BD, 1f);
        public static readonly Color TextDim = Hex(0x6B7790, 1f);
        public static readonly Color TextWarning = Hex(0xFFD54A, 1f);

        // Bar fills (SPIRITDEPTHS-028): saturated mid-dark colours so the white bar text (BarText) keeps a WCAG contrast of at least
        // 4.5:1 on every fill — the first light gauge (pale blue under white text, about 1.1:1) was unreadable on the CI capture.
        // The dark track behind the empty part contrasts with the white text anyway.
        public static readonly Color FillHp = Hex(0x2E8238, 1f);
        public static readonly Color FillHpLow = Hex(0xA8540E, 1f);
        public static readonly Color FillLight = Hex(0x3474B4, 1f);
        public static readonly Color FillLightDim = Hex(0x8A6A00, 1f);
        public static readonly Color FillExp = Hex(0x7050C8, 1f);
        public static readonly Color FillDanger = Hex(0xB0342C, 1f);
        /// <summary>Text drawn over a bar (white) and its 1 px drop shadow.</summary>
        public static readonly Color BarText = Hex(0xFFFFFF, 1f);
        public static readonly Color BarTextShadow = Hex(0x000000, 0.85f);
        public static readonly Color Danger = Hex(0xE0524A, 1f);

        /// <summary>0xRRGGBB + alpha → Color.</summary>
        public static Color Hex(int rgb, float alpha) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
    }
}
