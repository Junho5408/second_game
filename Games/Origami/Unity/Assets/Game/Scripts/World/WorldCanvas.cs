using System;
using System.Collections.Generic;
using UnityEngine;

namespace Origami.Runtime.World
{
    /// <summary>
    /// CPU pixel buffer for the world-prop cards (C-195: calendar, paper-stack tag, price tags, chalkboard). Like
    /// <c>Book.PixelCanvas</c> but with straight (non-premultiplied) alpha "source over" blending, so cards with a transparent
    /// background (the chalk drawing) keep clean edges. Coordinates in <b>output</b> pixels with (0, 0) at the bottom-left; the
    /// buffer is supersampled by <see cref="Super"/> and box-downsampled (alpha-weighted) by <see cref="ToTexture"/>. Hard-edged
    /// shapes; no GPU, no fonts (headless CI).
    /// </summary>
    internal sealed class WorldCanvas
    {
        /// <summary>Supersampling factor of the buffer.</summary>
        public const int Super = 2;

        private readonly Color32[] _px;
        private readonly int _w, _h;
        private readonly List<double> _xs = new List<double>();

        /// <summary>A canvas of <paramref name="width"/> × <paramref name="height"/> output pixels filled with <paramref name="background"/>.</summary>
        public WorldCanvas(int width, int height, Color32 background)
        {
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width));
            Width = width;
            Height = height;
            _w = width * Super;
            _h = height * Super;
            _px = new Color32[_w * _h];
            for (int i = 0; i < _px.Length; i++) _px[i] = background;
        }

        public int Width { get; }
        public int Height { get; }

        /// <summary>Straight-alpha source-over of <paramref name="c"/> onto buffer pixel (x, y) (buffer coordinates).</summary>
        private void Blend(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= _w || y >= _h || c.a == 0) return;
            int i = y * _w + x;
            if (c.a == 255)
            {
                _px[i] = c;
                return;
            }
            var d = _px[i];
            float sa = c.a / 255f, da = d.a / 255f;
            float oa = sa + da * (1f - sa);
            if (oa <= 0f)
            {
                _px[i] = new Color32(0, 0, 0, 0);
                return;
            }
            float k = da * (1f - sa);
            _px[i] = new Color32(
                (byte)Mathf.RoundToInt((c.r * sa + d.r * k) / oa),
                (byte)Mathf.RoundToInt((c.g * sa + d.g * k) / oa),
                (byte)Mathf.RoundToInt((c.b * sa + d.b * k) / oa),
                (byte)Mathf.RoundToInt(oa * 255f));
        }

        /// <summary>Overwrites output pixel (x, y) (all its sub-pixels) with <paramref name="c"/>.</summary>
        public void Put(int x, int y, Color32 c)
        {
            for (int sy = 0; sy < Super; sy++)
            for (int sx = 0; sx < Super; sx++)
            {
                int bx = x * Super + sx, by = y * Super + sy;
                if (bx >= 0 && by >= 0 && bx < _w && by < _h) _px[by * _w + bx] = c;
            }
        }

        /// <summary>Filled rectangle [x0, x1) × [y0, y1) in output pixels.</summary>
        public void Rect(double x0, double y0, double x1, double y1, Color32 c)
        {
            int bx0 = Math.Max(0, (int)Math.Round(x0 * Super)), bx1 = Math.Min(_w, (int)Math.Round(x1 * Super));
            int by0 = Math.Max(0, (int)Math.Round(y0 * Super)), by1 = Math.Min(_h, (int)Math.Round(y1 * Super));
            for (int y = by0; y < by1; y++)
            for (int x = bx0; x < bx1; x++)
                Blend(x, y, c);
        }

        /// <summary>Rectangle outline of the given stroke width (inside the rectangle).</summary>
        public void Frame(double x0, double y0, double x1, double y1, double width, Color32 c)
        {
            Rect(x0, y0, x1, y0 + width, c);
            Rect(x0, y1 - width, x1, y1, c);
            Rect(x0, y0 + width, x0 + width, y1 - width, c);
            Rect(x1 - width, y0 + width, x1, y1 - width, c);
        }

        /// <summary>Solid segment with round caps.</summary>
        public void Line(double ax, double ay, double bx, double by, double width, Color32 c)
        {
            ax *= Super; ay *= Super; bx *= Super; by *= Super;
            double r = Math.Max(0.5, width * Super * 0.5);
            int x0 = Math.Max(0, (int)Math.Floor(Math.Min(ax, bx) - r - 1)), x1 = Math.Min(_w - 1, (int)Math.Ceiling(Math.Max(ax, bx) + r + 1));
            int y0 = Math.Max(0, (int)Math.Floor(Math.Min(ay, by) - r - 1)), y1 = Math.Min(_h - 1, (int)Math.Ceiling(Math.Max(ay, by) + r + 1));
            double dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy, r2 = r * r;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    double px = x + 0.5 - ax, py = y + 0.5 - ay;
                    double t = len2 > 0 ? Math.Max(0, Math.Min(1, (px * dx + py * dy) / len2)) : 0;
                    double ex = px - t * dx, ey = py - t * dy;
                    if (ex * ex + ey * ey <= r2) Blend(x, y, c);
                }
            }
        }

        /// <summary>Ring of radius <paramref name="r"/> and stroke <paramref name="width"/> (output pixels).</summary>
        public void Ring(double cx, double cy, double r, double width, Color32 c)
        {
            cx *= Super; cy *= Super; r *= Super;
            double h = Math.Max(0.5, width * Super * 0.5);
            int x0 = Math.Max(0, (int)Math.Floor(cx - r - h - 1)), x1 = Math.Min(_w - 1, (int)Math.Ceiling(cx + r + h + 1));
            int y0 = Math.Max(0, (int)Math.Floor(cy - r - h - 1)), y1 = Math.Min(_h - 1, (int)Math.Ceiling(cy + r + h + 1));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                double ex = x + 0.5 - cx, ey = y + 0.5 - cy;
                if (Math.Abs(Math.Sqrt(ex * ex + ey * ey) - r) <= h) Blend(x, y, c);
            }
        }

        /// <summary>Filled disc.</summary>
        public void Disc(double cx, double cy, double r, Color32 c)
        {
            cx *= Super; cy *= Super; r *= Super;
            int x0 = Math.Max(0, (int)Math.Floor(cx - r - 1)), x1 = Math.Min(_w - 1, (int)Math.Ceiling(cx + r + 1));
            int y0 = Math.Max(0, (int)Math.Floor(cy - r - 1)), y1 = Math.Min(_h - 1, (int)Math.Ceiling(cy + r + 1));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                double ex = x + 0.5 - cx, ey = y + 0.5 - cy;
                if (ex * ex + ey * ey <= r * r) Blend(x, y, c);
            }
        }

        /// <summary>Even-odd scanline fill of a polygon (output-pixel points).</summary>
        public void Polygon(IReadOnlyList<Vector2> pts, Color32 c)
        {
            int n = pts.Count;
            if (n < 3) return;
            double minY = double.MaxValue, maxY = double.MinValue;
            for (int i = 0; i < n; i++)
            {
                minY = Math.Min(minY, pts[i].y * Super);
                maxY = Math.Max(maxY, pts[i].y * Super);
            }
            int row0 = Math.Max(0, (int)Math.Floor(minY - 0.5)), row1 = Math.Min(_h - 1, (int)Math.Ceiling(maxY + 0.5));
            for (int row = row0; row <= row1; row++)
            {
                double yc = row + 0.5;
                _xs.Clear();
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    double y0 = pts[i].y * Super, y1 = pts[j].y * Super;
                    if ((y0 <= yc && yc < y1) || (y1 <= yc && yc < y0))
                        _xs.Add(pts[i].x * Super + (yc - y0) / (y1 - y0) * (pts[j].x - pts[i].x) * Super);
                }
                _xs.Sort();
                for (int k = 0; k + 1 < _xs.Count; k += 2)
                {
                    int a = Math.Max(0, (int)Math.Ceiling(_xs[k] - 0.5)), b = Math.Min(_w - 1, (int)Math.Floor(_xs[k + 1] - 0.5));
                    for (int x = a; x <= b; x++) Blend(x, row, c);
                }
            }
        }

        /// <summary>Bitmap glyph (rows top → bottom, '#' = ink) with its top-left corner at (left, top), cell = <paramref name="scale"/> px.</summary>
        public void Glyph(string[] rows, double left, double top, double scale, Color32 c)
        {
            for (int r = 0; r < rows.Length; r++)
            for (int col = 0; col < rows[r].Length; col++)
            {
                if (rows[r][col] != '#') continue;
                double x = left + col * scale, y = top - (r + 1) * scale;
                Rect(x, y, x + scale, y + scale, c);
            }
        }

        /// <summary>Colour of output pixel (x, y) before downsampling (its first sub-pixel; tests).</summary>
        public Color32 Get(int x, int y) => _px[(y * Super) * _w + x * Super];

        /// <summary>
        /// Alpha-weighted box downsample into a new RGBA32 texture (clamp, bilinear, mipmaps, readable — the tests read it; the
        /// owner destroys it). <paramref name="name"/> names the texture.
        /// </summary>
        public Texture2D ToTexture(string name)
        {
            var outPx = new Color32[Width * Height];
            const int n = Super * Super;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int sy = 0; sy < Super; sy++)
                    for (int sx = 0; sx < Super; sx++)
                    {
                        var p = _px[(y * Super + sy) * _w + x * Super + sx];
                        r += p.r * p.a;
                        g += p.g * p.a;
                        b += p.b * p.a;
                        a += p.a;
                    }
                    outPx[y * Width + x] = a == 0
                        ? new Color32(0, 0, 0, 0)
                        : new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / n));
                }
            }
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, true)
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
            };
            tex.SetPixels32(outPx);
            tex.Apply(true, false);
            return tex;
        }
    }
}
