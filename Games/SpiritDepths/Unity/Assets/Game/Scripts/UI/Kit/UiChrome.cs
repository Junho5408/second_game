using System.Collections.Generic;
using SpiritDepths.Core.Media;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>The 9-slice chrome pieces of P-51.</summary>
    public enum ChromePiece
    {
        /// <summary>Window 16×16 up, border 5.</summary>
        Window,
        /// <summary>Button (normal) 8×8, border 3.</summary>
        Button,
        /// <summary>Button pressed 8×8, border 3.</summary>
        ButtonDown,
        /// <summary>Button disabled 8×8, border 3.</summary>
        ButtonOff,
        /// <summary>Slot (bag, skills, key cells) 10×10, border 3.</summary>
        Slot,
        /// <summary>Tag 12×12, border 3 (light greys — multiplied by the tag colour).</summary>
        Tag,
        /// <summary>Toast / tooltip 8×8, border 3.</summary>
        Toast,
        /// <summary>Bar frame 6×6, border 2.</summary>
        Bar,
    }

    /// <summary>
    /// The P-51 chrome pieces as pixels, 1 pixel = 1 up (SPIRITDEPTHS-067). Until 070 draws the pieces this is the fallback the spec
    /// asks for ("대체 표현: 위 색으로 코드가 그린 경사 테두리"): a four-step bevel (#E6D9B8 → #463B2C), the 1 up inner line #2F2940, the
    /// opaque fill #1F1B2A and a 3×3 light seed (#FFD98A, centre #FFF4C8) in each window corner. Arrays are row-major, <b>top row
    /// first</b> (GUI order); <see cref="UiSkin"/> flips them into textures, <see cref="NineSlice.Compose"/> uses them as they are.
    /// Pure functions, no state.
    /// </summary>
    public static class UiChrome
    {
        /// <summary>Size (up, square) of a piece.</summary>
        public static int Size(ChromePiece p)
        {
            switch (p)
            {
                case ChromePiece.Window: return 16;
                case ChromePiece.Slot: return 10;
                case ChromePiece.Tag: return 12;
                case ChromePiece.Bar: return 6;
                default: return 8;
            }
        }

        /// <summary>9-slice border width (up) of a piece.</summary>
        public static int Border(ChromePiece p)
        {
            switch (p)
            {
                case ChromePiece.Window: return 5;
                case ChromePiece.Bar: return 2;
                default: return 3;
            }
        }

        /// <summary>The DS-33 art id of a piece ("ui_frame_window", "ui_frame_button_down", …).</summary>
        public static string Id(ChromePiece p)
        {
            switch (p)
            {
                case ChromePiece.Window: return "ui_frame_window";
                case ChromePiece.Button: return "ui_frame_button";
                case ChromePiece.ButtonDown: return "ui_frame_button_down";
                case ChromePiece.ButtonOff: return "ui_frame_button_off";
                case ChromePiece.Slot: return "ui_frame_slot";
                case ChromePiece.Tag: return "ui_frame_tag";
                case ChromePiece.Toast: return "ui_frame_toast";
                default: return "ui_frame_bar";
            }
        }

        /// <summary>The piece of an art id (<see cref="Id"/>); unknown id → false.</summary>
        public static bool TryPiece(string chromeId, out ChromePiece piece)
        {
            for (ChromePiece p = ChromePiece.Window; p <= ChromePiece.Bar; p++)
            {
                if (string.Equals(Id(p), chromeId, System.StringComparison.Ordinal))
                {
                    piece = p;
                    return true;
                }
            }
            piece = ChromePiece.Window;
            return false;
        }

        /// <summary>IC-21h: the 9-slice border (up) of an art id (unknown → 0).</summary>
        public static int Border(string chromeId) => TryPiece(chromeId, out ChromePiece p) ? Border(p) : 0;

        /// <summary>
        /// The pixels (top row first, <paramref name="n"/>×<paramref name="n"/>, 1 pixel = 1 up) the skin <b>actually draws</b> for
        /// <paramref name="chromeId"/> (review 067 F-13, IC-21h): the DS-33 art from <paramref name="art"/> when it has that id at the
        /// piece's size (070), else the code fallback <see cref="Pixels(ChromePiece, bool, Color32?)"/>; then the hover ring and the
        /// tint. Unknown id → null (n = 0).
        /// <para>Art path, P-51 fill alpha (SPIRITDEPTHS-087, review 070 R-4 route a): DS-30 colours are opaque, so the translucent
        /// fills of the colour table are restored on the art — every pixel of the Slot piece equal to its centre pixel becomes
        /// #000000 α0.35 (<see cref="UiPalette.SlotFill"/>, a = 89) and every pixel of the Toast piece equal to its centre pixel keeps
        /// its RGB at α0.95 (a = 242). Borders (any other colour) and the window's light seeds stay as drawn (opaque). The caller
        /// composes this once per piece and look (UiSkin caches the texture), so nothing is added per frame.</para>
        /// </summary>
        public static Color32[] DrawnPixels(string chromeId, SpriteBank art, out int n, bool hover = false, Color32? tint = null)
        {
            n = 0;
            if (!TryPiece(chromeId, out ChromePiece p)) return null;
            n = Size(p);
            Color32[] px = ArtPixels(chromeId, art, n);
            if (px != null) ArtFillAlpha(p, px, n);
            else px = Base(p, n);
            Look(px, n, hover, tint);
            return px;
        }

        /// <summary>P-51 toast / tooltip fill alpha (0.95 → 242); the slot fill is <see cref="UiPalette.SlotFill"/>.</summary>
        private const byte ToastFillAlpha = 242;

        /// <summary>
        /// Restores the P-51 fill alpha on an art piece (top-first, n×n): Slot fill → <see cref="UiPalette.SlotFill"/>, Toast fill →
        /// its RGB at <see cref="ToastFillAlpha"/>. The fill is every pixel equal to the centre pixel (the art's inside colour); a
        /// transparent centre is left alone. Other pieces are unchanged.
        /// </summary>
        private static void ArtFillAlpha(ChromePiece p, Color32[] px, int n)
        {
            if (p != ChromePiece.Slot && p != ChromePiece.Toast) return;
            Color32 fill = px[(n / 2) * n + n / 2];
            if (fill.a == 0) return;
            Color32 to = p == ChromePiece.Slot ? UiPalette.SlotFill : new Color32(fill.r, fill.g, fill.b, ToastFillAlpha);
            for (int i = 0; i < px.Length; i++)
            {
                Color32 c = px[i];
                if (c.r == fill.r && c.g == fill.g && c.b == fill.b && c.a == fill.a) px[i] = to;
            }
        }

        /// <summary>
        /// IC-21h <c>UiChrome.Piece(chromeId)</c>: the texture the skin draws for that piece at 1 up per pixel — the art when
        /// <paramref name="art"/> has it, else the code fallback (<see cref="DrawnPixels"/>). A new point-filtered texture (Texture2D
        /// order, bottom row first) the caller owns and destroys; unknown id → null. <c>UiSkin</c> draws the same pixels ×U.
        /// </summary>
        public static Texture2D Piece(string chromeId, SpriteBank art = null)
        {
            Color32[] top = DrawnPixels(chromeId, art, out int n);
            if (top == null) return null;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = "UiChrome " + chromeId,
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point,
            };
            tex.SetPixels32(FlipRows(top, n));
            tex.Apply(false);
            return tex;
        }

        /// <summary>Top-first rows ↔ bottom-first rows (Texture2D order) of an n×n square.</summary>
        public static Color32[] FlipRows(Color32[] px, int n)
        {
            var o = new Color32[px.Length];
            for (int y = 0; y < n; y++) System.Array.Copy(px, y * n, o, (n - 1 - y) * n, n);
            return o;
        }

        private static Color32[] ArtPixels(string chromeId, SpriteBank art, int n)
        {
            if (art == null || !art.Has(chromeId) || !art.Library.TryGet(chromeId, out PixelSprite s) || s.Width != n || s.Height != n) return null;
            uint[] rgba = art.Library.Render(s, 0);
            var px = new Color32[n * n];
            for (int i = 0; i < px.Length && i < rgba.Length; i++)
            {
                uint v = rgba[i];
                px[i] = new Color32((byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v);
            }
            return px;
        }

        /// <summary>The piece's pixels (top row first), <see cref="Size"/>² — the code fallback (no art). <paramref name="hover"/> = the
        /// P-51 hover look (outer ring #FFE9A8 at alpha 0.6 over the piece); <paramref name="tint"/> multiplies every pixel (tags; white =
        /// none).</summary>
        public static Color32[] Pixels(ChromePiece p, bool hover = false, Color32? tint = null)
        {
            int n = Size(p);
            Color32[] px = Base(p, n);
            Look(px, n, hover, tint);
            return px;
        }

        private static Color32[] Base(ChromePiece p, int n)
        {
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++) px[y * n + x] = At(p, x, y, n);
            }
            if (p == ChromePiece.Window) Seeds(px, n);
            return px;
        }

        private static void Look(Color32[] px, int n, bool hover, Color32? tint)
        {
            if (tint.HasValue)
            {
                Color32 t = tint.Value;
                for (int i = 0; i < px.Length; i++)
                    px[i] = new Color32((byte)(px[i].r * t.r / 255), (byte)(px[i].g * t.g / 255), (byte)(px[i].b * t.b / 255), px[i].a);
            }
            if (hover)
            {
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        if (x == 0 || y == 0 || x == n - 1 || y == n - 1) px[y * n + x] = Over(px[y * n + x], UiPalette.HoverBorder);
                    }
                }
            }
        }

        /// <summary>Source-over blend of <paramref name="top"/> on <paramref name="under"/>.</summary>
        public static Color32 Over(Color32 under, Color32 top)
        {
            float a = top.a / 255f, b = under.a / 255f;
            float outA = a + b * (1f - a);
            if (outA <= 0f) return new Color32(0, 0, 0, 0);
            byte Mix(byte t, byte u) => (byte)Mathf.Clamp(Mathf.RoundToInt((t * a + u * b * (1f - a)) / outA), 0, 255);
            return new Color32(Mix(top.r, under.r), Mix(top.g, under.g), Mix(top.b, under.b), (byte)Mathf.RoundToInt(outA * 255f));
        }

        private static Color32 At(ChromePiece p, int x, int y, int n)
        {
            int ring = Mathf.Min(Mathf.Min(x, y), Mathf.Min(n - 1 - x, n - 1 - y));
            bool lit = x + y < n - 1;   // the upper-left half of a ring catches the light
            switch (p)
            {
                case ChromePiece.Window:
                    switch (ring)
                    {
                        case 0: return UiPalette.Bevel3;
                        case 1: return lit ? UiPalette.Bevel0 : UiPalette.Bevel2;
                        case 2: return UiPalette.Bevel1;
                        case 3: return lit ? UiPalette.Bevel2 : UiPalette.Bevel3;
                        case 4: return UiPalette.InnerLine;
                        default: return UiPalette.WindowFill;
                    }
                case ChromePiece.Button:
                    if (ring == 0) return UiPalette.Bevel3;
                    if (ring == 1) return lit ? UiPalette.ButtonTop : UiPalette.ButtonBottom;
                    return UiPalette.ButtonFill;
                case ChromePiece.ButtonDown:
                    if (ring == 0) return UiPalette.Bevel3;
                    if (ring == 1) return lit ? UiPalette.ButtonBottom : UiPalette.ButtonTop;
                    return Bright(UiPalette.ButtonFill, 1.2f);
                case ChromePiece.ButtonOff:
                    if (ring == 0) return UiPalette.Bevel3;
                    if (ring == 1) return UiPalette.InnerLine;
                    return UiPalette.WindowFill;
                case ChromePiece.Slot:
                    return ring == 0 ? UiPalette.InnerLine : UiPalette.SlotFill;
                case ChromePiece.Tag:
                    if (ring == 0) return new Color32(0x1B, 0x14, 0x26, 0xFF);
                    if (ring == 1) return lit ? new Color32(0xFF, 0xFF, 0xFF, 0xFF) : new Color32(0x9C, 0x9C, 0x9C, 0xFF);
                    return new Color32(0xD6, 0xD6, 0xD6, 0xFF);
                case ChromePiece.Toast:
                    return ring == 0 ? UiPalette.ToastBorder : UiPalette.ToastFill;
                case ChromePiece.Bar:
                    return ring == 0 ? UiPalette.Bevel3 : (Color32)UiPalette.Track;
                default:
                    return UiPalette.WindowFill;
            }
        }

        /// <summary>The 3×3 light seed in each window corner (up 1–3 from the corner), centre #FFF4C8.</summary>
        private static void Seeds(Color32[] px, int n)
        {
            int[] starts = { 1, n - 4 };
            foreach (int sx in starts)
            {
                foreach (int sy in starts)
                {
                    for (int dy = 0; dy < 3; dy++)
                    {
                        for (int dx = 0; dx < 3; dx++)
                        {
                            bool centre = dx == 1 && dy == 1;
                            bool corner = dx != 1 && dy != 1;
                            if (corner) continue;   // a small plus-shaped seed: the four diagonal pixels keep the bevel
                            px[(sy + dy) * n + sx + dx] = centre ? UiPalette.SeedCentre : UiPalette.Seed;
                        }
                    }
                }
            }
        }

        /// <summary>Colour × <paramref name="k"/> (clamped), alpha kept.</summary>
        public static Color32 Bright(Color32 c, float k) =>
            new Color32((byte)Mathf.Min(255, Mathf.RoundToInt(c.r * k)), (byte)Mathf.Min(255, Mathf.RoundToInt(c.g * k)),
                (byte)Mathf.Min(255, Mathf.RoundToInt(c.b * k)), c.a);
    }

    /// <summary>
    /// CPU 9-slice (AD-78 — pixel acceptance criteria are checked on composed pixels, not on screen captures): exactly what IMGUI draws
    /// for a GUIStyle whose background is the piece upscaled ×U (nearest) and whose border is the piece border ×U — corners 1:1, edges
    /// and middle stretched by nearest sampling. Arrays are row-major, top row first.
    /// </summary>
    public static class NineSlice
    {
        /// <summary>Nearest-neighbour upscale of a top-first n×n piece by <paramref name="scale"/> (≥ 1).</summary>
        public static Color32[] Upscale(Color32[] piece, int n, int scale)
        {
            if (scale < 1) scale = 1;
            int m = n * scale;
            var o = new Color32[m * m];
            for (int y = 0; y < m; y++)
            {
                for (int x = 0; x < m; x++) o[y * m + x] = piece[(y / scale) * n + x / scale];
            }
            return o;
        }

        /// <summary>
        /// The piece (top-first, n×n, border <paramref name="border"/> up) drawn into a <paramref name="w"/>×<paramref name="h"/> pixel
        /// rectangle at zoom <paramref name="scale"/>: returns w×h pixels, top row first. Corners keep their size (border × scale).
        /// </summary>
        public static Color32[] Compose(Color32[] piece, int n, int border, int scale, int w, int h)
        {
            if (scale < 1) scale = 1;
            if (w < 0) w = 0;
            if (h < 0) h = 0;
            var o = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                int sy = Source(y, h, n, border, scale);
                for (int x = 0; x < w; x++) o[y * w + x] = piece[sy * n + Source(x, w, n, border, scale)];
            }
            return o;
        }

        /// <summary>Source pixel (up) of output pixel <paramref name="i"/> along one axis of length <paramref name="len"/>.</summary>
        public static int Source(int i, int len, int n, int border, int scale)
        {
            int b = border * scale;
            if (len < 2 * b)
            {
                // too small for both borders: each half keeps its own corner
                return i < len / 2 ? Mathf.Min(n - 1, i / scale) : Mathf.Max(0, n - 1 - (len - 1 - i) / scale);
            }
            if (i < b) return i / scale;
            if (i >= len - b) return n - 1 - (len - 1 - i) / scale;
            int mid = len - 2 * b, srcMid = n - 2 * border;
            if (srcMid <= 0) return border;
            return border + Mathf.Min(srcMid - 1, (i - b) * srcMid / mid);
        }
    }
}
