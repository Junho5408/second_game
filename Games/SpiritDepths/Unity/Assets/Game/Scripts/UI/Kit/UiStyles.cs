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

        /// <summary>067 (P-51): slot chrome (bag, skill slots, key cells) — black α 0.35 with the inner line #2F2940.</summary>
        public const int Slot = 8;
        /// <summary>067 (P-51): toast / tooltip chrome (#1F1B2A α 0.95, border #B5A47E), small text upper-left, 3 up padding.</summary>
        public const int Toast = 9;
        /// <summary>067 (P-51): no background, no text (a transparent hit area or a text holder drawn elsewhere).</summary>
        public const int Clear = 68;
        /// <summary>067 (P-57): the five tag chromes tinted by their colour (danger, attack, loot, stairs, resume).</summary>
        public const int TagDanger = 60, TagAttack = 61, TagLoot = 62, TagStairs = 63, TagResume = 64;
        /// <summary>067 (P-51): full-screen modal scrim #000000 α 0.5.</summary>
        public const int Scrim = 65;
        /// <summary>067 (P-51): the window shadow (#000000 α 0.5, drawn 2 up right / down of the window).</summary>
        public const int Shadow = 66;
        /// <summary>067 (P-51): a selected slot (slot chrome + 1 up border #FFE9A8).</summary>
        public const int SlotSelected = 67;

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
        /// <summary>067 (P-52): title text 10 up #FFE9A8 (window titles).</summary>
        public const int Title = 51;
        /// <summary>067 (P-52): small (7 up; 8 at U = 1) dim text #A9A3B8, left aligned.</summary>
        public const int Dim = 52;
        /// <summary>067 (P-52): small (7 up) body text, left aligned, word-wrapped (tooltips, guide toasts).</summary>
        public const int SmallBody = 53;
        /// <summary>067 (P-52): small (7 up) centred text (key cells).</summary>
        public const int SmallCentered = 54;
        /// <summary>067 (P-52): banner text 16 up (P-22).</summary>
        public const int Banner = 55;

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

        /// <summary>067 (P-51): the pressed look of a button (pressed piece, content 1 up lower) — <c>UiRoot</c> uses it for the 0.10 s
        /// after a press (<c>UiRoot.ShowsPressed</c>).</summary>
        public const int ButtonDown = 25;
        /// <summary>067 (P-53): a toolbar / skill icon button (button chrome, no text — the icon is a separate Icon item).</summary>
        public const int Tool = 26;
        /// <summary>067 (P-56): a bag slot button (slot chrome; hover border).</summary>
        public const int SlotButton = 28;
        /// <summary>067 (P-56): the selected bag slot (slot chrome + 1 up #FFE9A8 border).</summary>
        public const int SlotButtonSelected = 29;
        /// <summary>067 (P-57): a tag button — transparent (the tinted tag chrome is the Panel under it).</summary>
        public const int ClearButton = 32;
        /// <summary>067 (P-67): a key cell button (slot chrome, small centred text).</summary>
        public const int KeyCell = 33;

        /// <summary>Left and right padding (pixels) of <see cref="BarButton"/>.</summary>
        public const int BarButtonPadding = 4;

        // ---- Bar ----
        /// <summary>Bar frame (dark track).</summary>
        public const int BarFrame = 30;
        /// <summary>Bar frame at zero (red track — light gauge "꺼져감").</summary>
        public const int BarFrameDanger = 31;
    }
}
