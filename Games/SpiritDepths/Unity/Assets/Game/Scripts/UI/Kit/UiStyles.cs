namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// <see cref="Systems.UiItem.Style"/> numbers understood by <see cref="UiSkin"/> (AD-32). 0 = the kind's default. A number
    /// that does not belong to the item's kind falls back to that kind's default style.
    /// </summary>
    public static class UiStyles
    {
        public const int Default = 0;

        // ---- Panel ----
        /// <summary>Opaque full-screen backdrop (title, starter).</summary>
        public const int Backdrop = 1;
        /// <summary>Translucent full-screen veil over the board (result).</summary>
        public const int Veil = 2;
        /// <summary>Raised card (party member, starter card, result card, records). Text upper-left, padded past the portrait.</summary>
        public const int Card = 3;
        /// <summary>Empty party slot (dim text).</summary>
        public const int CardEmpty = 4;
        /// <summary>Modal dialog (gold border).</summary>
        public const int Modal = 5;
        /// <summary>HUD info box, text centred (floor, time, mode).</summary>
        public const int Info = 6;
        /// <summary>Plain card with upper-left text and normal padding (records, full log).</summary>
        public const int Sheet = 7;

        /// <summary>Solid bar fills drawn over a Bar's inner rectangle (Panel items).</summary>
        public const int FillHp = 40, FillLight = 41, FillLightDim = 42, FillExp = 43, FillDanger = 44, FillHpLow = 45;

        // ---- Label ----
        /// <summary>Big gold heading (logo, outcome).</summary>
        public const int Heading = 10;
        /// <summary>Gold sub heading.</summary>
        public const int SubHeading = 11;
        /// <summary>Small grey text.</summary>
        public const int Subtle = 12;
        /// <summary>Centred text.</summary>
        public const int Centered = Systems.UiItem.CenteredLabelStyle;
        /// <summary>Small centred value text drawn over a bar.</summary>
        public const int BarText = 14;
        /// <summary>Multi-line upper-left text (log lines, card descriptions).</summary>
        public const int Body = 15;
        /// <summary>Warning text (yellow).</summary>
        public const int Warning = 16;
        /// <summary>Small left-aligned text (knot name on a member card).</summary>
        public const int Small = 17;
        /// <summary>Full-log body: anchored lower-left, no word wrap, vertical padding <see cref="UiLayout.LogBodyPadding"/> — an
        /// overflow hides the oldest lines at the top, never the newest at the bottom (review 016 R-4).</summary>
        public const int LogBody = 18;
        /// <summary>The 1 px drop shadow of <see cref="BarText"/>: same rectangle, dark text one pixel right and down (SPIRITDEPTHS-028).
        /// <see cref="UiItems.AddMeter"/> adds it right before the bar text.</summary>
        public const int BarTextShadow = 19;
        /// <summary>062 (P-28): small right-aligned text (the boss bar's "n/m").</summary>
        public const int SmallRight = 50;

        // ---- Button ----
        /// <summary>Main menu button (bigger text, gold border).</summary>
        public const int Primary = 20;
        /// <summary>Move slot: upper-left multi-line text, room for the element icon on the left.</summary>
        public const int Move = 21;
        /// <summary>Square behind a portrait (no text).</summary>
        public const int Portrait = 22;
        /// <summary>HUD log: translucent, upper-left multi-line text.</summary>
        public const int Log = 23;
        /// <summary>HUD bottom-bar button (wait, rest, search, bag, menu): centred, one line (no word wrap), narrow side padding
        /// <see cref="BarButtonPadding"/> so the label fits the bar's button width at every supported size (SPIRITDEPTHS-028).</summary>
        public const int BarButton = 24;

        /// <summary>Left and right padding (pixels) of <see cref="BarButton"/>.</summary>
        public const int BarButtonPadding = 4;

        // ---- Bar ----
        /// <summary>Bar frame (dark track).</summary>
        public const int BarFrame = 30;
        /// <summary>Bar frame at zero (red track — light gauge "꺼져감").</summary>
        public const int BarFrameDanger = 31;
    }
}
