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
    /// every texture. The cache keeps at most <see cref="MaxEntries"/> sprites and evicts the <b>least recently used</b> one (LRU,
    /// review 067 F-1): a <see cref="Get"/> hit and a <see cref="Touch"/> both make an entry the newest. <c>UiRoot.Refresh</c> touches
    /// every sprite of the items it built, so a sprite on screen (e.g. the static HUD's "LV1", rebuilt only when its key changes) is
    /// never the oldest entry and is never destroyed while it is shown — only after <see cref="MaxEntries"/> other strings were used
    /// since it was last on screen.</para>
    /// <para>No allocation on a hit (CODING_CONVENTION §3, review 067 F-12): the key is a struct (cell, packed colour, text) and the
    /// recency list re-links its existing node.</para>
    /// </summary>
    public sealed class PixelTextCache
    {
        /// <summary>Most sprites kept at once.</summary>
        public const int MaxEntries = 192;

        /// <summary>The drop shadow colour (#000000 alpha 0.8, P-52).</summary>
        public static readonly Color32 ShadowColor = new Color32(0, 0, 0, 204);

        private readonly Dictionary<Key, LinkedListNode<Entry>> _cache = new Dictionary<Key, LinkedListNode<Entry>>();
        private readonly Dictionary<Sprite, LinkedListNode<Entry>> _bySprite = new Dictionary<Sprite, LinkedListNode<Entry>>();
        private readonly LinkedList<Entry> _order = new LinkedList<Entry>();   // first = least recently used

        /// <summary>Sprites held now (tests).</summary>
        public int Count => _cache.Count;

        /// <summary>Sprites ever made (tests: a rebuild with the same text makes none).</summary>
        public int Made { get; private set; }

        /// <summary>Sprites destroyed by eviction so far (tests).</summary>
        public int Evicted { get; private set; }

        /// <summary>The sprite of <paramref name="text"/> (null or empty → null). <paramref name="cell"/> &lt; 1 counts as 1. A hit makes
        /// the entry the most recently used and allocates nothing.</summary>
        public Sprite Get(string text, Color32 colour, int cell = 1)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (cell < 1) cell = 1;
            var key = new Key(cell, Pack(colour), text);
            if (_cache.TryGetValue(key, out LinkedListNode<Entry> hit))
            {
                if (hit.Value.Sprite != null)
                {
                    MakeNewest(hit);
                    return hit.Value.Sprite;
                }
                Drop(hit);   // destroyed from outside: make it again
            }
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
            LinkedListNode<Entry> node = _order.AddLast(new Entry(key, made));
            _cache[key] = node;
            _bySprite[made] = node;
            Made++;
            while (_order.Count > MaxEntries)
            {
                LinkedListNode<Entry> oldest = _order.First;
                DestroySprite(oldest.Value.Sprite);
                Drop(oldest);
                Evicted++;
            }
            return made;
        }

        /// <summary>
        /// Marks every cache sprite among <paramref name="items"/> as just used (UiRoot.Refresh calls it with the items it built), so a
        /// shown number is never evicted. Other sprites and null items are skipped; allocates nothing.
        /// </summary>
        public void Touch(IReadOnlyList<UiItem> items)
        {
            if (items == null || _bySprite.Count == 0) return;
            for (int i = 0; i < items.Count; i++)
            {
                UiItem it = items[i];
                if (ReferenceEquals(it, null)) continue;
                Sprite sp = it.Sprite;
                if (ReferenceEquals(sp, null)) continue;
                if (_bySprite.TryGetValue(sp, out LinkedListNode<Entry> node)) MakeNewest(node);
            }
        }

        /// <summary>Whether <paramref name="s"/> is one of this cache's pixel-font sprites (P-52 AC-01 "글자 그림 출처").</summary>
        public bool Owns(Sprite s) => s != null && _bySprite.ContainsKey(s);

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
            foreach (Entry e in _order) DestroySprite(e.Sprite);
            _order.Clear();
            _cache.Clear();
            _bySprite.Clear();
        }

        private void MakeNewest(LinkedListNode<Entry> node)
        {
            if (ReferenceEquals(node, _order.Last)) return;
            _order.Remove(node);
            _order.AddLast(node);
        }

        private void Drop(LinkedListNode<Entry> node)
        {
            _order.Remove(node);
            _cache.Remove(node.Value.Key);
            if (!ReferenceEquals(node.Value.Sprite, null)) _bySprite.Remove(node.Value.Sprite);
        }

        private static void DestroySprite(Sprite s)
        {
            if (s == null) return;
            Texture2D t = s.texture;
            UnityEngine.Object.Destroy(s);
            if (t != null) UnityEngine.Object.Destroy(t);
        }

        private static uint Pack(Color32 c) => (uint)c.r << 24 | (uint)c.g << 16 | (uint)c.b << 8 | c.a;

        /// <summary>Cache key: no string is built on a lookup (F-12).</summary>
        private readonly struct Key : IEquatable<Key>
        {
            public readonly int Cell;
            public readonly uint Colour;
            public readonly string Text;

            public Key(int cell, uint colour, string text)
            {
                Cell = cell;
                Colour = colour;
                Text = text;
            }

            public bool Equals(Key o) => Cell == o.Cell && Colour == o.Colour && string.Equals(Text, o.Text, StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is Key k && Equals(k);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = (Cell * 397) ^ (int)Colour;
                    return (h * 397) ^ (Text != null ? StringComparer.Ordinal.GetHashCode(Text) : 0);
                }
            }
        }

        private readonly struct Entry
        {
            public readonly Key Key;
            public readonly Sprite Sprite;

            public Entry(Key key, Sprite sprite)
            {
                Key = key;
                Sprite = sprite;
            }
        }
    }
}
