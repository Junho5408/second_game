using System;
using System.Collections.Generic;
using SpiritDepths.Core.Media;
using UnityEngine;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// Pixel art → Unity sprites (ARCHITECTURE §9, IC-17/18). Reads Resources "Art/{creatures,tiles,items,ui}" (DS-17) into a
    /// <see cref="PixelArtLibrary"/>; every texture is point-filtered, 16 pixels per unit. Missing files or ids are not errors:
    /// callers ask for a placeholder (element-coloured square with a dark outline and a 3×5 letter) and one warning is logged for
    /// the whole bank. A broken art file is also one warning (the bank is then empty). Owns every texture and sprite it creates —
    /// <see cref="Destroy"/> releases them (GameApp.OnDestroy).
    /// </summary>
    public sealed class SpriteBank
    {
        public const int PixelsPerUnit = 16;
        public const string ResourcesFolder = "Art/";

        public static readonly IReadOnlyList<string> ArtFiles = Array.AsReadOnly(new[] { "creatures", "tiles", "items", "ui" });

        /// <summary>
        /// IC-20a (064): DS-33 optional art files — loaded like <see cref="ArtFiles"/> when present, skipped silently when absent
        /// (065 makes "fx", 070 "title"). <see cref="LoadedFiles"/> counts only files that were found.
        /// </summary>
        public static readonly IReadOnlyList<string> OptionalArtFiles = Array.AsReadOnly(new[] { "fx", "title" });

        private static readonly Color32 Outline = new Color32(0x1B, 0x14, 0x26, 0xFF);

        private readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>();
        private readonly HashSet<string> _missing = new HashSet<string>(StringComparer.Ordinal);
        private bool _missingWarned;

        /// <summary>A bank over an already parsed library (tests: inline art).</summary>
        public SpriteBank(PixelArtLibrary library)
        {
            Library = library ?? PixelArtLibrary.Parse();
        }

        /// <summary>Loads the art files that exist in Resources. A MediaException → one warning, empty bank.</summary>
        public static SpriteBank FromResources()
        {
            var files = new List<KeyValuePair<string, string>>();
            foreach (string name in ArtFiles)
            {
                var asset = Resources.Load<TextAsset>(ResourcesFolder + name);
                if (asset != null) files.Add(new KeyValuePair<string, string>(name + ".json", asset.text));
            }
            foreach (string name in OptionalArtFiles)
            {
                var asset = Resources.Load<TextAsset>(ResourcesFolder + name);
                if (asset != null) files.Add(new KeyValuePair<string, string>(name + ".json", asset.text));
            }
            try
            {
                return new SpriteBank(PixelArtLibrary.ParseNamed(files)) { LoadedFiles = files.Count };
            }
            catch (MediaException e)
            {
                Debug.LogWarning("[SpriteBank] art data invalid — placeholders are drawn: " + e.Message);
                return new SpriteBank(null) { LoadError = e.Message, LoadedFiles = files.Count };
            }
        }

        public PixelArtLibrary Library { get; }

        /// <summary>Art files found in Resources (0 before P13).</summary>
        public int LoadedFiles { get; private set; }

        /// <summary>The MediaException message when the art could not be parsed; null otherwise.</summary>
        public string LoadError { get; private set; }

        /// <summary>Ids asked for but missing (placeholders drawn).</summary>
        public IReadOnlyCollection<string> MissingKeys => _missing;

        /// <summary>Textures created so far (tests).</summary>
        public int TextureCount
        {
            get
            {
                int n = 0;
                foreach (UnityEngine.Object o in _owned)
                {
                    if (o is Texture2D) n++;
                }
                return n;
            }
        }

        public bool Has(string key) => key != null && Library.TryGet(key, out _);

        /// <summary>Frames of that sprite; 0 when missing.</summary>
        public int FrameCount(string key) => key != null && Library.TryGet(key, out PixelSprite s) ? s.Frames.Count : 0;

        /// <summary>The sprite (frame wraps around); missing → null (recorded in <see cref="MissingKeys"/>).</summary>
        public Sprite Get(string key, int frame = 0) => GetRecolored(key, frame, null, null);

        /// <summary>
        /// Recoloured frame (unidentified dew: '1' = assigned colour, '2' = darker, DS-30). <paramref name="variant"/> names the
        /// recolour in the cache key (e.g. the colour id); null recolour = plain. Missing → null.
        /// </summary>
        public Sprite GetRecolored(string key, int frame, IReadOnlyDictionary<char, uint> recolor, string variant)
        {
            if (key == null) return null;
            if (!Library.TryGet(key, out PixelSprite s))
            {
                NoteMissing(key);
                return null;
            }
            int f = Wrap(frame, s.Frames.Count);
            string cacheKey = key + "#" + f + (variant != null ? "@" + variant : "");
            if (_cache.TryGetValue(cacheKey, out Sprite cached)) return cached;
            uint[] px = Library.Render(s, f, recolor);
            Sprite sprite = Make(cacheKey, s.Width, s.Height, px);
            _cache.Add(cacheKey, sprite);
            return sprite;
        }

        /// <summary>A base sprite with an overlay centred on it (charm paper + glyph, DS-30). Missing base → null; missing
        /// overlay → the base alone.</summary>
        public Sprite GetComposite(string baseKey, string overlayKey)
        {
            if (baseKey == null) return null;
            if (!Library.TryGet(baseKey, out PixelSprite b))
            {
                NoteMissing(baseKey);
                return null;
            }
            if (overlayKey == null || !Library.TryGet(overlayKey, out PixelSprite o))
            {
                if (overlayKey != null) NoteMissing(overlayKey);
                return Get(baseKey);
            }
            string cacheKey = baseKey + "+" + overlayKey;
            if (_cache.TryGetValue(cacheKey, out Sprite cached)) return cached;
            uint[] px = Library.Render(b, 0);
            uint[] ov = Library.Render(o, 0);
            int ox = (b.Width - o.Width) / 2, oy = (b.Height - o.Height) / 2;
            for (int y = 0; y < o.Height; y++)
            {
                for (int x = 0; x < o.Width; x++)
                {
                    int tx = ox + x, ty = oy + y;
                    uint c = ov[y * o.Width + x];
                    if ((c & 0xFF) == 0 || tx < 0 || ty < 0 || tx >= b.Width || ty >= b.Height) continue;
                    px[ty * b.Width + tx] = c;
                }
            }
            Sprite sprite = Make(cacheKey, b.Width, b.Height, px);
            _cache.Add(cacheKey, sprite);
            return sprite;
        }

        /// <summary>The RGBA pixels (top row first) of a sprite frame; missing → null (recorded in <see cref="MissingKeys"/>).</summary>
        public uint[] RenderPixels(string key, int frame, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (key == null) return null;
            if (!Library.TryGet(key, out PixelSprite s))
            {
                NoteMissing(key);
                return null;
            }
            width = s.Width;
            height = s.Height;
            return Library.Render(s, Wrap(frame, s.Frames.Count));
        }

        /// <summary>
        /// Placeholder for a missing picture: <paramref name="size"/>² square of <paramref name="fill"/> with a 1 px outline
        /// (<paramref name="outline"/>, default dark) and <paramref name="letter"/> (3×5 font, doubled when it fits; '\0' = no
        /// letter). Cached per (size, colours, letter).
        /// </summary>
        public Sprite Placeholder(int size, Color32 fill, char letter, Color32? outline = null)
        {
            size = Mathf.Clamp(size, 4, PixelArtLibrary.MaxSize);
            Color32 line = outline ?? Outline;
            string cacheKey = "placeholder:" + size + ":" + Pack(fill) + ":" + Pack(line) + ":" + (int)letter;
            if (_cache.TryGetValue(cacheKey, out Sprite cached)) return cached;
            var px = new uint[size * size];
            uint body = Pack(fill), edge = Pack(line);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool border = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                    px[y * size + x] = border ? edge : body;
                }
            }
            if (letter != '\0')
            {
                int scale = size >= 12 ? 2 : 1;
                bool[] glyph = PixelFont.Glyph(letter);
                int gw = PixelFont.Width * scale, gh = PixelFont.Height * scale;
                int x0 = (size - gw) / 2, y0 = (size - gh) / 2;
                uint ink = (fill.r + fill.g + fill.b) > 3 * 150 ? Pack(Outline) : 0xFFFFFFFFu;
                for (int gy = 0; gy < gh; gy++)
                {
                    for (int gx = 0; gx < gw; gx++)
                    {
                        if (glyph[(gy / scale) * PixelFont.Width + gx / scale]) px[(y0 + gy) * size + x0 + gx] = ink;
                    }
                }
            }
            Sprite sprite = Make(cacheKey, size, size, px);
            _cache.Add(cacheKey, sprite);
            return sprite;
        }

        /// <summary>White 3×5 glyph sprite (tint with SpriteRenderer.color) for floating numbers.</summary>
        public Sprite GlyphSprite(char c)
        {
            string cacheKey = "glyph5:" + char.ToUpperInvariant(c);
            if (_cache.TryGetValue(cacheKey, out Sprite cached)) return cached;
            bool[] g = PixelFont.Glyph(c);
            var px = new uint[g.Length];
            for (int i = 0; i < g.Length; i++) px[i] = g[i] ? 0xFFFFFFFFu : 0u;
            Sprite sprite = Make(cacheKey, PixelFont.Width, PixelFont.Height, px);
            _cache.Add(cacheKey, sprite);
            return sprite;
        }

        /// <summary>
        /// 060: a white pattern sprite (rows top first, '#' = white, other = transparent), PPU 16, centred pivot — particle shapes
        /// (P-10) and the 1×1 pixel of HP bars, tints and particles. Cached by <paramref name="name"/> (one texture each).
        /// </summary>
        public Sprite Pattern(string name, int w, int h, string rows)
        {
            string cacheKey = "pattern:" + name;
            if (_cache.TryGetValue(cacheKey, out Sprite cached)) return cached;
            var px = new uint[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = rows != null && i < rows.Length && rows[i] == '#' ? 0xFFFFFFFFu : 0u;
            Sprite sprite = Make(cacheKey, w, h, px);
            _cache.Add(cacheKey, sprite);
            return sprite;
        }

        /// <summary>
        /// 060 (P-09): the same picture with every non-transparent pixel white (#FFFFFF, alpha kept), cached per source sprite. null
        /// or a sprite without a readable texture → null.
        /// </summary>
        public Sprite Silhouette(Sprite source)
        {
            if (source == null) return null;
            if (_derived.TryGetValue(source, out Dictionary<int, Sprite> map) && map.TryGetValue(-1, out Sprite done)) return done;
            uint[] px = PixelsOf(source, out int w, out int h);
            if (px == null) return null;
            for (int i = 0; i < px.Length; i++)
            {
                if ((px[i] & 0xFF) != 0) px[i] = 0xFFFFFF00u | (px[i] & 0xFF);
            }
            return Remember(source, -1, Make(source.name + "#white", w, h, px));
        }

        /// <summary>
        /// 060 (P-16 / P-17 cast fallback, review 060 M-3): a 1 px outline of the picture — a canvas 1 px larger on every side, white
        /// (#FFFFFF, opaque) on each transparent pixel whose left, right, upper or lower neighbour is part of the picture, transparent
        /// elsewhere (the body itself stays clear, so the outline can be drawn over or under it). Same centre as the source when
        /// both use the centre pivot. Cached per source sprite. null or a sprite without a readable texture → null.
        /// </summary>
        public Sprite OutlineOf(Sprite source)
        {
            if (source == null) return null;
            if (_derived.TryGetValue(source, out Dictionary<int, Sprite> map) && map.TryGetValue(-2, out Sprite done)) return done;
            uint[] px = PixelsOf(source, out int w, out int h);
            if (px == null) return null;
            int ow = w + 2, oh = h + 2;
            var outPx = new uint[ow * oh];
            bool Solid(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && (px[y * w + x] & 0xFF) != 0;
            for (int y = 0; y < oh; y++)
            {
                for (int x = 0; x < ow; x++)
                {
                    int sx = x - 1, sy = y - 1;
                    if (Solid(sx, sy)) continue;
                    if (Solid(sx - 1, sy) || Solid(sx + 1, sy) || Solid(sx, sy - 1) || Solid(sx, sy + 1)) outPx[y * ow + x] = 0xFFFFFFFFu;
                }
            }
            return Remember(source, -2, Make(source.name + "#outline", ow, oh, outPx));
        }

        /// <summary>
        /// 060 (P-15 generated faint): the picture squashed to <paramref name="percent"/>% height, bottom fixed, rows dropped nearest
        /// neighbour (same width and canvas; the top becomes transparent). Cached per source and percent. 100 → the source.
        /// </summary>
        public Sprite Squash(Sprite source, int percent)
        {
            if (source == null) return null;
            if (percent >= 100) return source;
            if (_derived.TryGetValue(source, out Dictionary<int, Sprite> map) && map.TryGetValue(percent, out Sprite done)) return done;
            uint[] px = PixelsOf(source, out int w, out int h);
            if (px == null) return null;
            int nh = Math.Max(1, (int)Math.Round(h * percent / 100.0));
            var outPx = new uint[w * h];
            for (int y = 0; y < nh; y++)
            {
                // Destination row (from the top of the squashed body) ← nearest source row.
                int src = Math.Min(h - 1, (int)Math.Floor((y + 0.5) * h / nh));
                int dst = h - nh + y;
                Array.Copy(px, src * w, outPx, dst * w, w);
            }
            return Remember(source, percent, Make(source.name + "#squash" + percent, w, h, outPx));
        }

        /// <summary>
        /// 064 (P-29 tint): a white mask of the picture's pixels that are not the outline colour #1B1426 ("외곽선 제외"), cached per source
        /// sprite. Drawn over the picture in a tint colour at the tint strength it mixes the body towards that colour. null or unreadable → null.
        /// </summary>
        public Sprite TintMask(Sprite source)
        {
            if (source == null) return null;
            if (_derived.TryGetValue(source, out Dictionary<int, Sprite> map) && map.TryGetValue(-3, out Sprite done)) return done;
            uint[] px = PixelsOf(source, out int w, out int h);
            if (px == null) return null;
            uint outline = Pack(Outline);
            for (int i = 0; i < px.Length; i++)
            {
                bool body = (px[i] & 0xFF) != 0 && (px[i] | 0xFFu) != outline;
                px[i] = body ? 0xFFFFFFFFu : 0u;
            }
            return Remember(source, -3, Make(source.name + "#tintmask", w, h, px));
        }

        /// <summary>
        /// 064: a sprite from RGBA pixels (top row first), centred pivot, PPU 16, cached by <paramref name="name"/> — terrain pieces of
        /// the board overlays (door phases, cross-fades, front leaves) and code-drawn fallbacks. The first call with a name makes it;
        /// later calls return the cached sprite whatever the pixels. null pixels or a wrong length → null.
        /// </summary>
        public Sprite FromPixels(string name, int w, int h, uint[] rgbaTopFirst)
        {
            if (name == null || w <= 0 || h <= 0) return null;
            string cacheKey = "pixels:" + name;
            if (_cache.TryGetValue(cacheKey, out Sprite cached)) return cached;
            if (rgbaTopFirst == null || rgbaTopFirst.Length != w * h) return null;
            Sprite sprite = Make(cacheKey, w, h, rgbaTopFirst);
            _cache.Add(cacheKey, sprite);
            return sprite;
        }

        private readonly Dictionary<Sprite, Dictionary<int, Sprite>> _derived = new Dictionary<Sprite, Dictionary<int, Sprite>>();

        private Sprite Remember(Sprite source, int key, Sprite made)
        {
            if (!_derived.TryGetValue(source, out Dictionary<int, Sprite> map))
            {
                map = new Dictionary<int, Sprite>();
                _derived.Add(source, map);
            }
            map[key] = made;
            return made;
        }

        /// <summary>RGBA (top row first) of a sprite's rect in its texture; null when unreadable.</summary>
        public static uint[] PixelsOf(Sprite s, out int w, out int h)
        {
            w = 0;
            h = 0;
            if (s == null || s.texture == null) return null;
            Rect r = s.rect;
            w = Mathf.RoundToInt(r.width);
            h = Mathf.RoundToInt(r.height);
            int x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y);
            Color32[] all;
            try
            {
                all = s.texture.GetPixels32();
            }
            catch (Exception)
            {
                return null;
            }
            int tw = s.texture.width;
            var px = new uint[w * h];
            for (int y = 0; y < h; y++)
            {
                int srcRow = y0 + (h - 1 - y);   // textures are bottom row first
                for (int x = 0; x < w; x++) px[y * w + x] = Pack(all[srcRow * tw + x0 + x]);
            }
            return px;
        }

        /// <summary>"#RRGGBB" → Color32; invalid or null → light grey.</summary>
        public static Color32 ColorOf(string hex)
        {
            if (hex == null) return new Color32(0xC8, 0xC8, 0xC8, 0xFF);
            try
            {
                return Unpack(PixelArtLibrary.ParseColor(hex));
            }
            catch (FormatException)
            {
                return new Color32(0xC8, 0xC8, 0xC8, 0xFF);
            }
        }

        public static uint Pack(Color32 c) => ((uint)c.r << 24) | ((uint)c.g << 16) | ((uint)c.b << 8) | c.a;

        public static Color32 Unpack(uint rgba) =>
            new Color32((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);

        /// <summary>Destroys every texture and sprite this bank created.</summary>
        public void Destroy()
        {
            for (int i = _owned.Count - 1; i >= 0; i--)
            {
                if (_owned[i] != null) UnityEngine.Object.Destroy(_owned[i]);
            }
            _owned.Clear();
            _cache.Clear();
            _derived.Clear();
        }

        private void NoteMissing(string key)
        {
            if (!_missing.Add(key) || _missingWarned) return;
            _missingWarned = true;
            Debug.LogWarning("[SpriteBank] picture '" + key + "' missing (" + Library.Sprites.Count + " sprites loaded) — placeholders are drawn");
        }

        private Sprite Make(string name, int w, int h, uint[] rgbaTopFirst)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var colors = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                int dst = (h - 1 - y) * w;   // textures are bottom row first
                for (int x = 0; x < w; x++) colors[dst + x] = Unpack(rgbaTopFirst[y * w + x]);
            }
            tex.SetPixels32(colors);
            tex.Apply(false);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PixelsPerUnit);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            _owned.Add(tex);
            _owned.Add(sprite);
            return sprite;
        }

        private static int Wrap(int frame, int count)
        {
            if (count <= 0) return 0;
            int f = frame % count;
            return f < 0 ? f + count : f;
        }
    }
}
