using System.Collections.Generic;
using UnityEngine;

namespace Origami.Runtime.World
{
    /// <summary>
    /// The only "letters" in the room (CONTENT §6.7): 5 × 7 bitmap digits 0–9, the multiplication sign "×" and the decimal point
    /// "." (allowed as part of a number, e.g. the chalkboard "×1.5"), plus the icons drawn on the cards — star, coin and the paper
    /// crane of the calendar header. No fonts (headless CI), no Korean text in the world.
    /// </summary>
    internal static class WorldGlyphs
    {
        /// <summary>Glyph cell rows of a glyph.</summary>
        public const int Rows = 7;

        private static readonly string[][] Digits =
        {
            new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." },
            new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
            new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" },
            new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." },
            new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
            new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
            new[] { "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###." },
            new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
            new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
            new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." },
        };

        private static readonly string[] Times = { ".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "....." };
        private static readonly string[] Point = { "..", "..", "..", "..", "..", "##", "##" };

        /// <summary>The characters <see cref="DrawText"/> can draw: digits, '×' and '.'.</summary>
        public static bool Supports(char ch) => (ch >= '0' && ch <= '9') || ch == '×' || ch == '.';

        /// <summary>Glyph rows of a supported character, null otherwise.</summary>
        public static string[] Glyph(char ch)
        {
            if (ch >= '0' && ch <= '9') return Digits[ch - '0'];
            if (ch == '×') return Times;
            if (ch == '.') return Point;
            return null;
        }

        /// <summary>Width in output pixels of <paramref name="text"/> at cell size <paramref name="scale"/> (1 cell gap between glyphs).</summary>
        public static double TextWidth(string text, double scale)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int cells = 0, n = 0;
            foreach (char ch in text)
            {
                var g = Glyph(ch);
                if (g == null) continue;
                cells += g[0].Length;
                n++;
            }
            return (cells + (n > 0 ? n - 1 : 0)) * scale;
        }

        /// <summary>Draws the supported characters of <paramref name="text"/>, top-left at (left, top); returns the width drawn.</summary>
        public static double DrawText(WorldCanvas c, string text, double left, double top, double scale, Color32 color)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            double x = left;
            bool first = true;
            foreach (char ch in text)
            {
                var g = Glyph(ch);
                if (g == null) continue;
                if (!first) x += scale;
                c.Glyph(g, x, top, scale, color);
                x += g[0].Length * scale;
                first = false;
            }
            return x - left;
        }

        /// <summary>Draws <paramref name="text"/> centred on (cx, cy).</summary>
        public static void DrawCentred(WorldCanvas c, string text, double cx, double cy, double scale, Color32 color) =>
            DrawText(c, text, cx - TextWidth(text, scale) * 0.5, cy + Rows * scale * 0.5, scale, color);

        /// <summary>Five-pointed star (outer radius r, inner 0.45 r), point up.</summary>
        public static void Star(WorldCanvas c, double cx, double cy, double r, Color32 fill, Color32? outline = null, double outlineWidth = 1.5)
        {
            var pts = StarPoints(cx, cy, r);
            if (outline.HasValue)
            {
                c.Polygon(StarPoints(cx, cy, r + outlineWidth), outline.Value);
            }
            c.Polygon(pts, fill);
        }

        private static List<Vector2> StarPoints(double cx, double cy, double r)
        {
            var pts = new List<Vector2>(10);
            for (int i = 0; i < 10; i++)
            {
                double a = Mathf.PI * 0.5 + i * Mathf.PI / 5.0;
                double rr = i % 2 == 0 ? r : r * 0.45;
                pts.Add(new Vector2((float)(cx + rr * System.Math.Cos(a)), (float)(cy + rr * System.Math.Sin(a))));
            }
            return pts;
        }

        /// <summary>Gold coin: dark rim, gold face, an inner ring and a small highlight (the HUD coin uses the same look).</summary>
        public static void Coin(WorldCanvas c, double cx, double cy, double r)
        {
            c.Disc(cx, cy, r, CoinRim);
            c.Disc(cx, cy, r * 0.84, CoinGold);
            c.Ring(cx, cy, r * 0.58, System.Math.Max(1.0, r * 0.1), CoinRim);
            c.Disc(cx - r * 0.32, cy + r * 0.32, r * 0.16, CoinShine);
        }

        /// <summary>Paper crane silhouette (wings, body, neck and tail) fitted in a box of half-width <paramref name="s"/> around (cx, cy).</summary>
        public static void Crane(WorldCanvas c, double cx, double cy, double s, Color32 color)
        {
            Vector2 P(double x, double y) => new Vector2((float)(cx + x * s), (float)(cy + y * s));
            c.Polygon(new List<Vector2> { P(-0.55, 0.05), P(0.0, 0.95), P(0.15, 0.05) }, color);           // back wing
            c.Polygon(new List<Vector2> { P(-0.6, -0.05), P(0.6, -0.05), P(0.15, -0.45), P(-0.25, -0.45) }, color);   // body
            c.Polygon(new List<Vector2> { P(-0.35, -0.1), P(-1.0, 0.55), P(-0.9, 0.62), P(-0.2, 0.0) }, color);      // neck
            c.Polygon(new List<Vector2> { P(-1.0, 0.55), P(-1.0, 0.35), P(-0.82, 0.5) }, color);                    // head
            c.Polygon(new List<Vector2> { P(0.35, -0.1), P(1.0, 0.5), P(0.95, 0.58), P(0.2, 0.0) }, color);         // tail
        }

        /// <summary>Crescent moon (a disc of radius r minus an offset disc, drawn as a polygon) — calendar cell 13, the boss night.</summary>
        public static void Moon(WorldCanvas c, double cx, double cy, double r, Color32 color)
        {
            // Outer arc on the left (90° → 270° through 180°), inner arc of the cut-out disc back (offset +0.45 r, radius 0.85 r).
            var pts = new List<Vector2>(48);
            const int n = 24;
            for (int i = 0; i <= n; i++)
            {
                double a = System.Math.PI * 0.5 + System.Math.PI * i / n;
                pts.Add(new Vector2((float)(cx + r * System.Math.Cos(a)), (float)(cy + r * System.Math.Sin(a))));
            }
            double ox = cx + 0.45 * r, ir = 0.85 * r;
            double top = System.Math.Asin(System.Math.Min(1.0, r / ir));
            for (int i = 0; i <= n; i++)
            {
                double a = -top + 2.0 * top * i / n;   // the cut-out arc from the bottom tip back to the top tip, bulging left
                double x = ox - ir * System.Math.Cos(a), y = cy + ir * System.Math.Sin(a);
                pts.Add(new Vector2((float)x, (float)System.Math.Max(cy - r, System.Math.Min(cy + r, y))));
            }
            c.Polygon(pts, color);
        }

        /// <summary>
        /// A book spine icon (the chalkboard's popular book, F-011 AC-08): an upright rounded-off rectangle outline of the given stroke,
        /// two bands near the top and bottom, and the book number (1–6) in the middle.
        /// </summary>
        public static void Spine(WorldCanvas c, double cx, double cy, double w, double h, string number, double digitScale, double stroke,
            Color32 color)
        {
            double x0 = cx - w * 0.5, x1 = cx + w * 0.5, y0 = cy - h * 0.5, y1 = cy + h * 0.5;
            c.Frame(x0, y0, x1, y1, stroke, color);
            c.Rect(x0, y1 - h * 0.16, x1, y1 - h * 0.16 + stroke, color);
            c.Rect(x0, y0 + h * 0.16 - stroke, x1, y0 + h * 0.16, color);
            DrawCentred(c, number, cx, cy, digitScale, color);
        }

        /// <summary>Coin colours (CONTENT §6.5 gold #F9CA20 face).</summary>
        public static readonly Color32 CoinGold = new Color32(0xF9, 0xCA, 0x20, 255);
        public static readonly Color32 CoinRim = new Color32(0x8A, 0x62, 0x10, 255);
        public static readonly Color32 CoinShine = new Color32(0xFF, 0xF1, 0xB8, 255);
    }
}
