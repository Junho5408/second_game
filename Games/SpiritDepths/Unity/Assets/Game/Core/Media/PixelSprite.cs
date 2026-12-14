using System;
using System.Collections.Generic;

namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// One parsed sprite (DS-30, DS-33). Frames hold palette indices (−1 = transparent), row-major, top row first.
    /// <see cref="Palette"/> and <see cref="PaletteKeys"/> are the file's palette without '.', in file order (shared by the
    /// sprites of that file). Optional animation fields <see cref="Fps"/> and <see cref="Sequence"/> (IC-20a). Immutable.
    /// </summary>
    public sealed class PixelSprite
    {
        /// <summary>Frames per second used when the file gives none (IC-20a: "Fps 0 → 2").</summary>
        public const int DefaultFps = 2;

        /// <summary>P-06 default idle of a two-frame sprite without "seq": [0, 0, 0, 1] (2.0 s at 2 fps, frame 1 for 0.5 s).</summary>
        private static readonly IReadOnlyList<int> TwoFrameIdle = Array.AsReadOnly(new[] { 0, 0, 0, 1 });

        private readonly IReadOnlyList<int> _steps;

        internal PixelSprite(string id, int width, int height, IReadOnlyList<int[]> frames, IReadOnlyList<uint> palette,
            IReadOnlyList<char> paletteKeys, IReadOnlyList<char> recolorKeys, int fps = 0, IReadOnlyList<int> sequence = null)
        {
            Id = id;
            Width = width;
            Height = height;
            Frames = frames;
            Palette = palette;
            PaletteKeys = paletteKeys;
            RecolorKeys = recolorKeys;
            Fps = fps;
            Sequence = sequence;
            if (sequence != null) _steps = sequence;
            else if (frames.Count == 2) _steps = TwoFrameIdle;
            else
            {
                var all = new int[Math.Max(1, frames.Count)];
                for (int i = 0; i < all.Length; i++) all[i] = i;
                _steps = Array.AsReadOnly(all);
            }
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

        /// <summary>JSON "fps" (1..30); 0 = absent (the user's default).</summary>
        public int Fps { get; }

        /// <summary>JSON "seq" (1..8 frame numbers, each 0..frames−1); null = absent (0, 1, …, n−1 — or [0, 0, 0, 1] for 2 frames).</summary>
        public IReadOnlyList<int> Sequence { get; }

        /// <summary>The steps one cycle walks through: <see cref="Sequence"/>, else [0, 0, 0, 1] for 2 frames (P-06), else 0..n−1.</summary>
        public IReadOnlyList<int> Steps => _steps;

        /// <summary>One cycle in seconds: steps / (Fps, or <see cref="DefaultFps"/> when 0). Default 2-frame idle → 2.0.</summary>
        public double CycleSeconds => _steps.Count / (double)(Fps > 0 ? Fps : DefaultFps);

        /// <summary>
        /// The frame number of a repeating playback at <paramref name="seconds"/> (+ <paramref name="phaseSeconds"/>): step
        /// floor((seconds + phase) × fps) of <see cref="Steps"/>, wrapping. Negative time (seconds &lt; 0) → frame 0.
        /// </summary>
        public int FrameAt(double seconds, double phaseSeconds = 0)
        {
            if (seconds < 0 || double.IsNaN(seconds)) return 0;
            double t = seconds + phaseSeconds;
            if (t < 0 || double.IsNaN(t) || double.IsInfinity(t)) return 0;
            int fps = Fps > 0 ? Fps : DefaultFps;
            double cycle = _steps.Count / (double)fps;
            double pos = t % cycle;
            int step = (int)Math.Floor(pos * fps + 1e-6);
            if (step < 0) step = 0;
            if (step >= _steps.Count) step = _steps.Count - 1;
            return _steps[step];
        }
    }
}
