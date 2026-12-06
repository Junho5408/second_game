using System;
using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Media;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.MediaData
{
    /// <summary>
    /// The real P13 media files (DS-30..DS-32), read through <see cref="TestContent"/> and parsed once. The art file names are
    /// the ones Runtime <c>SpriteBank</c> loads from Resources "Art/&lt;name&gt;" (creatures, tiles, items, ui); audio is
    /// Resources "Audio/sfx" and "Audio/music" (<c>SoundBoard</c>).
    /// </summary>
    internal static class MediaDataFiles
    {
        internal static readonly string[] ArtFiles = { "creatures", "tiles", "items", "ui" };

        /// <summary>DS-30 outline colour ("외곽선 1 px 어두운 색").</summary>
        internal const uint Outline = 0x1B1426FFu;

        private static readonly Lazy<PixelArtLibrary> LazyArt = new Lazy<PixelArtLibrary>(LoadArt);
        private static readonly Lazy<AudioLibrary> LazyAudio = new Lazy<AudioLibrary>(LoadAudio);
        private static readonly Dictionary<string, PixelArtLibrary> Single = new Dictionary<string, PixelArtLibrary>(StringComparer.Ordinal);

        internal static PixelArtLibrary Art => LazyArt.Value;

        internal static AudioLibrary Audio => LazyAudio.Value;

        /// <summary>One art file parsed on its own (to see which file a sprite lives in).</summary>
        internal static PixelArtLibrary ArtFile(string name)
        {
            lock (Single)
            {
                if (!Single.TryGetValue(name, out PixelArtLibrary lib))
                {
                    lib = PixelArtLibrary.ParseNamed(new[] { new KeyValuePair<string, string>(name + ".json", ReadArt(name)) });
                    Single.Add(name, lib);
                }
                return lib;
            }
        }

        internal static string ReadArt(string name) =>
            TestContent.ReadArt(name) ?? throw new InvalidOperationException("art file missing: " + TestContent.ArtDir + "/" + name + ".json");

        internal static string ReadAudio(string name) =>
            TestContent.ReadAudio(name) ?? throw new InvalidOperationException("audio file missing: " + TestContent.AudioDir + "/" + name + ".json");

        internal static PixelSprite Sprite(string id)
        {
            if (!Art.TryGet(id, out PixelSprite s)) throw new InvalidOperationException("sprite missing: " + id);
            return s;
        }

        /// <summary>Most frequent opaque colour that is not the outline (the "body colour").</summary>
        internal static uint MainColour(uint[] px)
        {
            var count = new Dictionary<uint, int>();
            foreach (uint c in px)
            {
                if ((c & 0xFF) == 0 || c == Outline) continue;
                count.TryGetValue(c, out int n);
                count[c] = n + 1;
            }
            uint best = 0;
            int bestN = -1;
            foreach (KeyValuePair<uint, int> kv in count)
            {
                if (kv.Value > bestN || (kv.Value == bestN && kv.Key < best))
                {
                    best = kv.Key;
                    bestN = kv.Value;
                }
            }
            return best;
        }

        internal static bool Contains(uint[] px, uint colour) => Array.IndexOf(px, colour) >= 0;

        internal static int Transparent(uint[] px)
        {
            int n = 0;
            foreach (uint c in px)
            {
                if ((c & 0xFF) == 0) n++;
            }
            return n;
        }

        internal static string Hex(uint rgba) => "#" + (rgba >> 8).ToString("X6", CultureInfo.InvariantCulture);

        internal static string I(int v) => v.ToString(CultureInfo.InvariantCulture);

        private static PixelArtLibrary LoadArt()
        {
            var files = new List<KeyValuePair<string, string>>();
            foreach (string name in ArtFiles) files.Add(new KeyValuePair<string, string>(name + ".json", ReadArt(name)));
            return PixelArtLibrary.ParseNamed(files);
        }

        private static AudioLibrary LoadAudio() => AudioLibrary.Parse(ReadAudio("sfx"), ReadAudio("music"));
    }
}
