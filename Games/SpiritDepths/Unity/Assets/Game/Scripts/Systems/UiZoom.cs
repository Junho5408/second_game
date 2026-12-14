using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>Text sizes of P-52 (<see cref="UiZoom.FontPx"/>).</summary>
    public enum UiFont
    {
        Body,
        Small,
        Title,
        Banner,
    }

    /// <summary>
    /// The integer UI zoom of P-50 (IC-21h, SPIRITDEPTHS-071 formula): one UI pixel (up) = <see cref="U"/> screen pixels. Pure
    /// functions of the screen size — computed apart from the board zoom Z (<c>CameraRig.ZoomFor</c>, review 057 W-1).
    /// <para>Virtual screen = screen / U (floored). The full-screen frame (480 × 360 up) sits in the middle of the virtual screen; its
    /// origin uses floor division also for negative values (virtual height 345 → −8), so up to 8 up are cut off at the top/bottom and
    /// frame content stays in y 8–352 (<see cref="SafeTop"/>, <see cref="SafeBottom"/>). Sizes below 480 × 344 still use U = 1.</para>
    /// </summary>
    public static class UiZoom
    {
        public const int FrameW = 480, FrameH = 360, MinH = 344, SafeTop = 8, SafeBottom = 352;

        /// <summary>max(1, min(floor(w / 480), floor(h / 344))).</summary>
        public static int U(int width, int height)
        {
            int u = Mathf.Min(FloorDiv(width, FrameW), FloorDiv(height, MinH));
            return u < 1 ? 1 : u;
        }

        /// <summary>The virtual screen (floor(w / U), floor(h / U)) in up.</summary>
        public static Vector2Int Virtual(int width, int height)
        {
            int u = U(width, height);
            return new Vector2Int(FloorDiv(width, u), FloorDiv(height, u));
        }

        /// <summary>Top-left of the 480 × 360 frame inside the virtual screen (up): (floor((Vw − 480) / 2), floor((Vh − 360) / 2)).</summary>
        public static Vector2Int FrameOrigin(int width, int height)
        {
            Vector2Int v = Virtual(width, height);
            return new Vector2Int(FloorDiv(v.x - FrameW, 2), FloorDiv(v.y - FrameH, 2));
        }

        /// <summary>The frame in screen pixels (GUI coordinates): (ox·U, oy·U, 480·U, 360·U).</summary>
        public static RectInt Frame(int width, int height)
        {
            int u = U(width, height);
            Vector2Int o = FrameOrigin(width, height);
            return new RectInt(o.x * u, o.y * u, FrameW * u, FrameH * u);
        }

        /// <summary>P-60 board safe area (0, 28, Vw − 34, Vh − 60) up in screen pixels (GUI coordinates, × U). The camera keeps the
        /// hero at its centre (P-07); 1280 × 720 → centre (303, 178) up.</summary>
        public static Rect BoardSafeArea(int width, int height)
        {
            int u = U(width, height);
            Vector2Int v = Virtual(width, height);
            int w = v.x - 34, h = v.y - 60;
            if (w < 0) w = 0;
            if (h < 0) h = 0;
            return new Rect(0f, 28f * u, w * u, h * u);
        }

        /// <summary>P-52 text size in screen pixels: Body 8, Small 7 (8 when U = 1), Title 10, Banner 16 up × U. u &lt; 1 counts as 1.</summary>
        public static int FontPx(UiFont font, int u)
        {
            if (u < 1) u = 1;
            switch (font)
            {
                case UiFont.Small: return (u == 1 ? 8 : 7) * u;
                case UiFont.Title: return 10 * u;
                case UiFont.Banner: return 16 * u;
                default: return 8 * u;
            }
        }

        /// <summary>Floor division (rounds towards −∞ also for negative numerators). d must be positive.</summary>
        private static int FloorDiv(int n, int d)
        {
            int q = n / d;
            if (n % d != 0 && n < 0) q--;
            return q;
        }
    }
}
