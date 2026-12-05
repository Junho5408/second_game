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
        /// <summary>Largest sprite side (bosses are 32; DS-31). Guards against huge textures from typos.</summary>
        public const int MaxSize = 64;

        /// <summary>DS-30: 1..4 frames of the same size.</summary>
        public const int MaxFrames = 4;

        private static readonly IReadOnlyList<string> RootKeys = Array.AsReadOnly(new[] { "version", "palette", "recolor", "sprites" });
        private static readonly IReadOnlyList<string> SpriteKeyNames = Array.AsReadOnly(new[] { "id", "w", "h", "frames" });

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
                int w = rd.Int(s, sp, "w", 1, MaxSize);
                int h = rd.Int(s, sp, "h", 1, MaxSize);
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
                var sprite = new PixelSprite(id, w, h, parsed.AsReadOnly(), paletteView, keysView, recolorView);
                _sprites.Add(sprite);
                _byId.Add(id, sprite);
            }
        }
    }
}
