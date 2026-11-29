using UnityEngine;

namespace Origami.Runtime.World
{
    /// <summary>
    /// Colours of the world cards (CONTENT §6.5 palette, §6.7): ink #2E170A and paper #E9E2D0, red ink #661710, brass #EFDDA1,
    /// chalk #E9E7E1 on the board, and the <b>card brightness</b> factors. The number/icon cards are unlit (C-195: "Unlit (숫자·아이콘
    /// 카드)") so they stay readable in the dark room; a factor below 1 keeps them at the level of a lamp-lit sheet instead of
    /// glowing (values not in the design docs, recorded in <c>Scripts/World/README.md</c>).
    /// </summary>
    internal static class WorldPalette
    {
        public static readonly Color32 Paper = new Color32(0xE9, 0xE2, 0xD0, 255);
        public static readonly Color32 Ink = new Color32(0x2E, 0x17, 0x0A, 255);
        public static readonly Color32 InkFaint = new Color32(0x2E, 0x17, 0x0A, 90);
        public static readonly Color32 RedInk = new Color32(0x66, 0x17, 0x10, 255);

        /// <summary>
        /// Popular price on the price tags (ORIGAMI-034, review 029 W-8): a brighter vermilion #C0301C so "popular" does not read as
        /// ink at viewing distance. The calendar and the book cover keep <see cref="RedInk"/>.
        /// </summary>
        public static readonly Color32 PopularRed = new Color32(0xC0, 0x30, 0x1C, 255);
        public static readonly Color32 Brass = new Color32(0xEF, 0xDD, 0xA1, 255);
        public static readonly Color32 Chalk = new Color32(0xE9, 0xE7, 0xE1, 255);
        public static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        /// <summary>Unlit brightness of the calendar (far, on the dim east wall).</summary>
        public const float CalendarBrightness = 0.38f;   // review 029 W-4 (was 0.45)

        /// <summary>Unlit brightness of the price tags (under the counter lantern).</summary>
        public const float TagBrightness = 0.5f;

        /// <summary>Unlit brightness of the paper-stack tag (under the desk lamp, below the hero paper).</summary>
        public const float StackTagBrightness = 0.6f;

        /// <summary>Unlit brightness of the chalk drawing on the (lit) board.</summary>
        public const float ChalkBrightness = 0.55f;

        /// <summary>Unlit card colour of a brightness factor (opaque grey × texture).</summary>
        public static Color Grey(float k) => new Color(k, k, k, 1f);
    }
}
