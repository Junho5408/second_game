using System.Collections.Generic;

namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// One parsed sprite (DS-30). Frames hold palette indices (−1 = transparent), row-major, top row first.
    /// <see cref="Palette"/> and <see cref="PaletteKeys"/> are the file's palette without '.', in file order (shared by the
    /// sprites of that file). Immutable.
    /// </summary>
    public sealed class PixelSprite
    {
        internal PixelSprite(string id, int width, int height, IReadOnlyList<int[]> frames, IReadOnlyList<uint> palette,
            IReadOnlyList<char> paletteKeys, IReadOnlyList<char> recolorKeys)
        {
            Id = id;
            Width = width;
            Height = height;
            Frames = frames;
            Palette = palette;
            PaletteKeys = paletteKeys;
            RecolorKeys = recolorKeys;
        }

        public string Id { get; }

        public int Width { get; }

        public int Height { get; }

        /// <summary>1..4 frames of Width × Height palette indices (−1 transparent). Do not modify the arrays.</summary>
        public IReadOnlyList<int[]> Frames { get; }

        /// <summary>0xRRGGBBAA colours; index i belongs to <see cref="PaletteKeys"/>[i].</summary>
        public IReadOnlyList<uint> Palette { get; }

        /// <summary>The palette characters (without '.'), same order as <see cref="Palette"/>.</summary>
        public IReadOnlyList<char> PaletteKeys { get; }

        /// <summary>Characters whose colour may be replaced at run time (file "recolor", possibly empty).</summary>
        public IReadOnlyList<char> RecolorKeys { get; }
    }
}
