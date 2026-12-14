using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using SpiritDepths.Core.Json;

namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// Pixel art parsed from DS-30 JSON files (IC-17, AD-12). Engine-free: Runtime <c>SpriteBank</c> turns
    /// <see cref="Render"/> output into textures. Ids are unique across all files of one library.
    /// </summary>
    public sealed class PixelArtLibrary
    {
        /// <summary>Largest sprite side of the default size class (bosses are 32; DS-31). Guards against huge textures from typos.</summary>
        public const int MaxSize = 64;

        /// <summary>IC-20a size classes: illustrations ≤ 192×108, title layers 480 wide and 60..360 high (a divisor of 360), the title
        /// logo ≤ 240×64.</summary>
        public const int IllustrationMaxW = 192, IllustrationMaxH = 108, TitleLayerW = 480, TitleLayerMinH = 60, TitleLayerMaxH = 360,
            TitleLogoMaxW = 240, TitleLogoMaxH = 64;

        /// <summary>DS-33 optional animation fields: "fps" 1..30, "seq" 1..8 steps.</summary>
        public const int MaxFps = 30, MaxSequence = 8;

        /// <summary>DS-30: 1..4 frames of the same size.</summary>
        public const int MaxFrames = 4;

        private static readonly IReadOnlyList<string> RootKeys = Array.AsReadOnly(new[] { "version", "palette", "recolor", "sprites" });
        private static readonly IReadOnlyList<string> SpriteKeyNames = Array.AsReadOnly(new[] { "id", "w", "h", "fps", "seq", "frames" });

        private readonly List<PixelSprite> _sprites = new List<PixelSprite>();
        private readonly Dictionary<string, PixelSprite> _byId = new Dictionary<string, PixelSprite>(StringComparer.Ordinal);

        private PixelArtLibrary()
        {
            Sprites = _sprites.AsReadOnly();
        }

        /// <summary>Unnamed files: errors name them "file[i]". Null array → ArgumentNullException; a null element → MediaException.</summary>
        public static PixelArtLibrary Parse(params string[] jsonFiles)
        {
            if (jsonFiles == null) throw new ArgumentNullException(nameof(jsonFiles));
            var named = new List<KeyValuePair<string, string>>();
            for (int i = 0; i < jsonFiles.Length; i++)
                named.Add(new KeyValuePair<string, string>("file[" + i.ToString(CultureInfo.InvariantCulture) + "]", jsonFiles[i]));
            return ParseNamed(named);
        }

        /// <summary>(file name, JSON text) pairs, e.g. ("tiles.json", text). Errors → <see cref="MediaException"/> with that name.</summary>
        public static PixelArtLibrary ParseNamed(IEnumerable<KeyValuePair<string, string>> files)
        {
            if (files == null) throw new ArgumentNullException(nameof(files));
            var lib = new PixelArtLibrary();
            foreach (KeyValuePair<string, string> f in files) lib.ParseFile(f.Key, f.Value);
            return lib;
        }

        /// <summary>All sprites in file order, then sprite order.</summary>
        public IReadOnlyList<PixelSprite> Sprites { get; }

        /// <summary>The sprite ids in definition order (file order, then order in the file) — set checks and tests (IC-20a).</summary>
        public IEnumerable<string> Ids
        {
            get
            {
                for (int i = 0; i < _sprites.Count; i++) yield return _sprites[i].Id;
            }
        }

        /// <summary>IC-20a: the size class of an id by its prefix — "illust_*" Illustration, "title_layer_*" TitleLayer, "title_logo"
        /// TitleLogo, anything else Default. null → Default.</summary>
        public static SizeClass ClassOf(string id)
        {
            if (id == null) return SizeClass.Default;
            if (id.StartsWith("illust_", StringComparison.Ordinal)) return SizeClass.Illustration;
            if (id.StartsWith("title_layer_", StringComparison.Ordinal)) return SizeClass.TitleLayer;
            if (string.Equals(id, "title_logo", StringComparison.Ordinal)) return SizeClass.TitleLogo;
            return SizeClass.Default;
        }

        /// <summary>null when (w, h) fits the class of <paramref name="id"/>, else the reason (IC-20a, DS-30).</summary>
        public static string SizeProblem(string id, int w, int h)
        {
            switch (ClassOf(id))
            {
                case SizeClass.Illustration:
                    return w <= IllustrationMaxW && h <= IllustrationMaxH ? null : "illustration must be at most " + IllustrationMaxW + "x" + IllustrationMaxH;
                case SizeClass.TitleLayer:
                    return w == TitleLayerW && h >= TitleLayerMinH && h <= TitleLayerMaxH && TitleLayerMaxH % h == 0
                        ? null
                        : "title layer must be " + TitleLayerW + " wide and " + TitleLayerMinH + ".." + TitleLayerMaxH + " high (a divisor of 360)";
                case SizeClass.TitleLogo:
                    return w <= TitleLogoMaxW && h <= TitleLogoMaxH ? null : "title logo must be at most " + TitleLogoMaxW + "x" + TitleLogoMaxH;
                default:
                    return w <= MaxSize && h <= MaxSize ? null : "must be at most " + MaxSize + "x" + MaxSize;
            }
        }

        /// <summary>False (and null) when the id is unknown.</summary>
        public bool TryGet(string id, out PixelSprite s)
        {
            if (id != null && _byId.TryGetValue(id, out s)) return true;
            s = null;
            return false;
        }

        /// <summary>
        /// RGBA pixels (0xRRGGBBAA, transparent = 0), Width × Height, top row first. <paramref name="recolor"/> replaces the
        /// colour of the sprite's <see cref="PixelSprite.RecolorKeys"/> only (other keys in the map are ignored).
        /// </summary>
        public uint[] Render(PixelSprite s, int frame, IReadOnlyDictionary<char, uint> recolor = null)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            if (frame < 0 || frame >= s.Frames.Count) throw new ArgumentOutOfRangeException(nameof(frame));
            var pal = new uint[s.Palette.Count];
            for (int i = 0; i < pal.Length; i++) pal[i] = s.Palette[i];
            if (recolor != null)
            {
                for (int k = 0; k < s.RecolorKeys.Count; k++)
                {
                    char key = s.RecolorKeys[k];
                    if (!recolor.TryGetValue(key, out uint colour)) continue;
                    for (int i = 0; i < s.PaletteKeys.Count; i++)
                    {
                        if (s.PaletteKeys[i] == key) pal[i] = colour;
                    }
                }
            }
            int[] src = s.Frames[frame];
            var px = new uint[src.Length];
            for (int i = 0; i < src.Length; i++) px[i] = src[i] < 0 ? 0u : pal[src[i]];
            return px;
        }

        /// <summary>"#RRGGBB" (either case) → 0xRRGGBBFF. Other shapes → FormatException.</summary>
        public static uint ParseColor(string hex)
        {
            if (hex == null) throw new ArgumentNullException(nameof(hex));
            if (hex.Length != 7 || hex[0] != '#') throw new FormatException("colour must be #RRGGBB: " + hex);
            uint rgb = 0;
            for (int i = 1; i < 7; i++)
            {
                int d = HexDigit(hex[i]);
                if (d < 0) throw new FormatException("colour must be #RRGGBB: " + hex);
                rgb = (rgb << 4) | (uint)d;
            }
            return (rgb << 8) | 0xFFu;
        }

        /// <summary>Each colour channel × percent / 100 (rounded down), alpha kept (DS-30 "2 = darker ×0.6" → 60).</summary>
        public static uint Shade(uint rgba, int percent)
        {
            if (percent < 0) throw new ArgumentOutOfRangeException(nameof(percent));
            uint r = Math.Min(255u, (uint)((rgba >> 24) * (uint)percent / 100));
            uint g = Math.Min(255u, (uint)(((rgba >> 16) & 0xFF) * (uint)percent / 100));
            uint b = Math.Min(255u, (uint)(((rgba >> 8) & 0xFF) * (uint)percent / 100));
            return (r << 24) | (g << 16) | (b << 8) | (rgba & 0xFF);
        }

        private static string Num(int n) => n.ToString(CultureInfo.InvariantCulture);

        private static int HexDigit(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }

        private void ParseFile(string file, string text)
        {
            var rd = new MediaReader(file);
            JsonValue root = rd.ParseRoot(text, RootKeys);

            // palette: one character → "#RRGGBB"; '.' is required and is the only transparent entry.
            JsonValue palette = rd.Required(root, "", "palette");
            if (palette.Kind != JsonKind.Object) throw rd.Error("palette", "object expected");
            var keys = new List<char>();
            var colours = new List<uint>();
            bool dot = false;
            foreach (KeyValuePair<string, JsonValue> kv in palette.Members)
            {
                string path = MediaReader.Join("palette", kv.Key);
                if (kv.Key.Length != 1) throw rd.Error(path, "palette keys are single characters");
                char c = kv.Key[0];
                if (c == '.')
                {
                    if (kv.Value.Kind != JsonKind.Null) throw rd.Error(path, "'.' must be null (transparent)");
                    dot = true;
                    continue;
                }
                if (kv.Value.Kind != JsonKind.String) throw rd.Error(path, "colour \"#RRGGBB\" expected (only '.' is transparent)");
                uint colour;
                try
                {
                    colour = ParseColor(kv.Value.AsString);
                }
                catch (FormatException e)
                {
                    throw rd.Error(path, e.Message);
                }
                keys.Add(c);
                colours.Add(colour);
            }
            if (!dot) throw rd.Error("palette", "'.' (transparent) is required");

            var recolor = new List<char>();
            JsonValue rc = root["recolor"];
            if (rc != null)
            {
                if (rc.Kind != JsonKind.Array) throw rd.Error("recolor", "array expected");
                for (int i = 0; i < rc.Items.Count; i++)
                {
                    JsonValue v = rc.Items[i];
                    string path = MediaReader.Index("", "recolor", i);
                    if (v.Kind != JsonKind.String || v.AsString.Length != 1) throw rd.Error(path, "single character expected");
                    char c = v.AsString[0];
                    if (!keys.Contains(c)) throw rd.Error(path, "'" + c + "' is not a palette colour");
                    if (recolor.Contains(c)) throw rd.Error(path, "duplicate");
                    recolor.Add(c);
                }
            }

            IReadOnlyList<uint> paletteView = new ReadOnlyCollection<uint>(colours.ToArray());
            IReadOnlyList<char> keysView = new ReadOnlyCollection<char>(keys.ToArray());
            IReadOnlyList<char> recolorView = new ReadOnlyCollection<char>(recolor.ToArray());

            IReadOnlyList<JsonValue> sprites = rd.Arr(root, "", "sprites");
            for (int si = 0; si < sprites.Count; si++)
            {
                rd.ItemId = null;
                string sp = MediaReader.Index("", "sprites", si);
                JsonValue s = sprites[si];
                if (s.Kind != JsonKind.Object) throw rd.Error(sp, "object expected");
                string id = rd.Id(s, sp);
                rd.ItemId = id;   // later errors name the sprite (review L6)
                rd.Obj(s, sp, SpriteKeyNames);
                if (_byId.ContainsKey(id)) throw rd.Error(sp, "duplicate sprite id (ids are unique across files)");
                int w = rd.Int(s, sp, "w", 1, TitleLayerW);
                int h = rd.Int(s, sp, "h", 1, TitleLayerMaxH);
                string sizeProblem = SizeProblem(id, w, h);
                if (sizeProblem != null) throw rd.Error(sp, Num(w) + "x" + Num(h) + ": " + sizeProblem);
                int fps = s["fps"] != null ? rd.Int(s, sp, "fps", 1, MaxFps) : 0;
                IReadOnlyList<JsonValue> frames = rd.Arr(s, sp, "frames");
                if (frames.Count < 1 || frames.Count > MaxFrames) throw rd.Error(MediaReader.Join(sp, "frames"), "1.." + MaxFrames + " frames expected");
                var parsed = new List<int[]>();
                for (int fi = 0; fi < frames.Count; fi++)
                {
                    string fp = MediaReader.Index(sp, "frames", fi);
                    JsonValue frame = frames[fi];
                    if (frame.Kind != JsonKind.Array) throw rd.Error(fp, "array of rows expected");
                    if (frame.Items.Count != h) throw rd.Error(fp, h + " rows expected, got " + frame.Items.Count);
                    var px = new int[w * h];
                    for (int y = 0; y < h; y++)
                    {
                        JsonValue row = frame.Items[y];
                        if (row.Kind != JsonKind.String) throw rd.Error(fp, "row must be a string", y);
                        string line = row.AsString;
                        if (line.Length != w) throw rd.Error(fp, "row length " + line.Length + ", expected " + w, y);
                        for (int x = 0; x < w; x++)
                        {
                            char c = line[x];
                            int idx = c == '.' ? -1 : keys.IndexOf(c);
                            if (c != '.' && idx < 0) throw rd.Error(fp, "'" + c + "' is not in the palette", y);
                            px[y * w + x] = idx;
                        }
                    }
                    parsed.Add(px);
                }
                IReadOnlyList<int> seq = null;
                JsonValue sq = s["seq"];
                if (sq != null)
                {
                    string qp = MediaReader.Join(sp, "seq");
                    if (sq.Kind != JsonKind.Array || sq.Items.Count < 1 || sq.Items.Count > MaxSequence)
                        throw rd.Error(qp, "1.." + MaxSequence + " frame numbers expected");
                    var steps = new int[sq.Items.Count];
                    for (int k = 0; k < steps.Length; k++)
                    {
                        string kp = MediaReader.Index(sp, "seq", k);
                        JsonValue v = sq.Items[k];
                        int n;
                        try
                        {
                            if (v.Kind != JsonKind.Number) throw rd.Error(kp, "integer expected");
                            n = v.AsInt;
                        }
                        catch (JsonException)
                        {
                            throw rd.Error(kp, "integer expected");
                        }
                        if (n < 0 || n >= parsed.Count) throw rd.Error(kp, "frame " + Num(n) + " does not exist (0.." + Num(parsed.Count - 1) + ")");
                        steps[k] = n;
                    }
                    seq = Array.AsReadOnly(steps);
                }
                var sprite = new PixelSprite(id, w, h, parsed.AsReadOnly(), paletteView, keysView, recolorView, fps, seq);
                _sprites.Add(sprite);
                _byId.Add(id, sprite);
            }
        }
    }
}
