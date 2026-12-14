using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// 067 (P-52): the HUD numbers in the 3×5 <see cref="PixelFont"/> as sprites. One sprite per (text, colour, cell size): one glyph
    /// cell = <c>cell</c> up (1, or 2 for big numbers), 1 up between characters, a 1 up drop shadow #000000 alpha 0.8 to the right and
    /// below. The sprite's pixels are up — an Icon item draws it at (width × U, height × U) screen pixels, point-filtered, so the digits
    /// stay as thick as the board's pixels.
    /// <para>Lifetime (CODING_CONVENTION §3): owned by <c>AppServices.PixelText</c>; <see cref="Release"/> (GameApp.OnDestroy) destroys
    /// every texture. The cache keeps at most <see cref="MaxEntries"/> sprites (the oldest are destroyed first) — the HUD time and HP
    /// strings change every step, so the cache must not grow with the run. A sprite handed out stays valid until it is evicted, which
    /// happens only after <see cref="MaxEntries"/> newer strings (an Icon item is rebuilt long before that).</para>
    /// </summary>
    public sealed class PixelTextCache
    {
        /// <summary>Most sprites kept at once.</summary>
        public const int MaxEntries = 192;

        /// <summary>The drop shadow colour (#000000 alpha 0.8, P-52).</summary>
        public static readonly Color32 ShadowColor = new Color32(0, 0, 0, 204);

        private readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly Queue<string> _order = new Queue<string>();
        private readonly HashSet<Sprite> _owned = new HashSet<Sprite>();

        /// <summary>Sprites held now (tests).</summary>
        public int Count => _cache.Count;

        /// <summary>Sprites ever made (tests: a rebuild with the same text makes none).</summary>
        public int Made { get; private set; }

        /// <summary>The sprite of <paramref name="text"/> (null or empty → null). <paramref name="cell"/> &lt; 1 counts as 1.</summary>
        public Sprite Get(string text, Color32 colour, int cell = 1)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (cell < 1) cell = 1;
            string key = cell + ":" + SpriteBankKey(colour) + ":" + text;
            if (_cache.TryGetValue(key, out Sprite s) && s != null) return s;
            Color32[] px = Render(text, colour, cell, out int w, out int h);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "PixelText " + text,
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            tex.SetPixels32(px);
            tex.Apply(false);
            Sprite made = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 16f);
            made.name = "pixeltext:" + text;
            _cache[key] = made;
            _order.Enqueue(key);
            _owned.Add(made);
            Made++;
            while (_order.Count > MaxEntries) Evict(_order.Dequeue());
            return made;
        }

        /// <summary>Whether <paramref name="s"/> is one of this cache's pixel-font sprites (P-52 AC-01 "글자 그림 출처").</summary>
        public bool Owns(Sprite s) => s != null && _owned.Contains(s);

        /// <summary>The size in up of <paramref name="text"/> drawn with <paramref name="cell"/>: (glyph width + shadow, 5 × cell + shadow).</summary>
        public static Vector2Int SizeUp(string text, int cell = 1)
        {
            if (string.IsNullOrEmpty(text)) return Vector2Int.zero;
            if (cell < 1) cell = 1;
            return new Vector2Int(PixelFont.TextWidth(text) * cell + 1, PixelFont.Height * cell + 1);
        }

        /// <summary>
        /// The pixels (texture order — bottom row first) of <paramref name="text"/>: lit cells in <paramref name="colour"/>, their shadow
        /// one pixel right and down in <see cref="ShadowColor"/>, the rest transparent. Pure (tests read it).
        /// </summary>
        public static Color32[] Render(string text, Color32 colour, int cell, out int width, out int height)
        {
            if (cell < 1) cell = 1;
            Vector2Int size = SizeUp(text, cell);
            width = Math.Max(1, size.x);
            height = Math.Max(1, size.y);
            var top = new Color32[width * height];   // top row first while drawing
            if (string.IsNullOrEmpty(text)) return top;
            var lit = new bool[width * height];
            int x0 = 0;
            foreach (char c in text)
            {
                bool[] g = PixelFont.Glyph(c);
                for (int gy = 0; gy < PixelFont.Height; gy++)
                {
                    for (int gx = 0; gx < PixelFont.Width; gx++)
                    {
                        if (!g[gy * PixelFont.Width + gx]) continue;
                        for (int dy = 0; dy < cell; dy++)
                        {
                            for (int dx = 0; dx < cell; dx++) lit[(gy * cell + dy) * width + x0 + gx * cell + dx] = true;
                        }
                    }
                }
                x0 += (PixelFont.Width + 1) * cell;
            }
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (lit[y * width + x]) top[y * width + x] = colour;
                    else if (x > 0 && y > 0 && lit[(y - 1) * width + x - 1]) top[y * width + x] = ShadowColor;
                }
            }
            var bottomFirst = new Color32[top.Length];
            for (int y = 0; y < height; y++) Array.Copy(top, y * width, bottomFirst, (height - 1 - y) * width, width);
            return bottomFirst;
        }

        /// <summary>Destroys every texture and sprite (GameApp.OnDestroy).</summary>
        public void Release()
        {
            foreach (string key in _order) Destroy(key);
            _order.Clear();
            _cache.Clear();
            _owned.Clear();
        }

        private void Evict(string key)
        {
            Destroy(key);
            _cache.Remove(key);
        }

        private void Destroy(string key)
        {
            if (!_cache.TryGetValue(key, out Sprite s) || s == null) return;
            _owned.Remove(s);
            Texture2D t = s.texture;
            UnityEngine.Object.Destroy(s);
            if (t != null) UnityEngine.Object.Destroy(t);
        }

        private static string SpriteBankKey(Color32 c) => ((uint)c.r << 24 | (uint)c.g << 16 | (uint)c.b << 8 | c.a).ToString("X8");
    }
}
