using UnityEngine;

namespace Origami.Runtime.Systems
{
    /// <summary>
    /// Generated textures of the night sky behind the window (CONTENT §6.6, ORIGAMI-028; no asset): <see cref="CreateSky"/> =
    /// vertical gradient top <see cref="Top"/> #070B16 → horizon <see cref="Horizon"/> #1C2A4A, <see cref="StarCount"/> small stars at
    /// fixed (seeded) places and the moon disc <see cref="MoonColor"/> #DDE6F5 in the upper right; <see cref="CreateDuskBand"/> = the
    /// #3A2A3F evening band at the horizon (alpha 1 at the bottom, fading out at <see cref="DuskHeight"/>), whose card opacity the
    /// workshop sets from the sheets used today. Both are sRGB RGBA32, clamped, bilinear, no mipmaps; the caller owns them.
    /// </summary>
    public static class NightSky
    {
        public const int Width = 256, Height = 192, StarCount = 40, Seed = 28;

        /// <summary>Default moon centre (u, v in 0..1, upper right) and the moon radius as a fraction of the texture height.</summary>
        public static readonly Vector2 MoonUv = new Vector2(0.76f, 0.74f);
        public const float MoonRadius = 0.04f;

        /// <summary>Fraction of the sky height covered by the dusk band (alpha 1 → 0).</summary>
        public const float DuskHeight = 0.45f;

        public static readonly Color Top = Hex(0x07, 0x0B, 0x16), Horizon = Hex(0x1C, 0x2A, 0x4A), MoonColor = Hex(0xDD, 0xE6, 0xF5),
            Dusk = Hex(0x3A, 0x2A, 0x3F);

        /// <summary>The night sky texture (gradient, stars, moon at <paramref name="moonUv"/>; default <see cref="MoonUv"/>).</summary>
        public static Texture2D CreateSky(Vector2? moonUv = null)
        {
            var moon = moonUv ?? MoonUv;
            var px = new Color32[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                float v = (y + 0.5f) / Height;
                var c = (Color32)Color.Lerp(Horizon, Top, Mathf.SmoothStep(0f, 1f, v));
                for (int x = 0; x < Width; x++) px[y * Width + x] = c;
            }

            uint s = unchecked((uint)Seed * 747796405u + 2891336453u);
            for (int i = 0; i < StarCount; i++)
            {
                int x = (int)(Next(ref s) * Width);
                int y = (int)(Height * (0.25f + 0.73f * Next(ref s)));   // above the horizon haze
                float b = 0.45f + 0.55f * Next(ref s);
                var star = Color.Lerp(Top, new Color(0.92f, 0.94f, 1f), b);
                Put(px, x, y, star);
                if (b > 0.85f)
                {
                    var dim = Color.Lerp(Top, star, 0.45f);
                    Put(px, x + 1, y, dim);
                    Put(px, x - 1, y, dim);
                    Put(px, x, y + 1, dim);
                    Put(px, x, y - 1, dim);
                }
            }

            // Moon disc with a soft 1.5 px edge and a faint halo.
            float cx = moon.x * Width, cy = moon.y * Height, r = MoonRadius * Height;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float disc = Mathf.Clamp01((r - d) / 1.5f + 0.5f);
                    float halo = Mathf.Clamp01(1f - (d - r) / (r * 1.6f)) * 0.18f;
                    if (disc <= 0f && halo <= 0f) continue;
                    var baseC = (Color)px[y * Width + x];
                    var c = Color.Lerp(baseC, MoonColor, Mathf.Max(disc, halo));
                    px[y * Width + x] = c;
                }

            return Make("NightSky", Width, Height, px);
        }

        /// <summary>The evening band: <see cref="Dusk"/>, alpha 1 at the bottom row → 0 at <see cref="DuskHeight"/> (8 × 64 texels).</summary>
        public static Texture2D CreateDuskBand()
        {
            const int w = 8, h = 64;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float a = 1f - Mathf.SmoothStep(0f, 1f, v / DuskHeight);
                var c = new Color(Dusk.r, Dusk.g, Dusk.b, Mathf.Clamp01(a));
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            return Make("DuskBand", w, h, px);
        }

        private static void Put(Color32[] px, int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            px[y * Width + x] = c;
        }

        private static Texture2D Make(string name, int w, int h, Color32[] px)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
            };
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static float Next(ref uint s)
        {
            s ^= s << 13;
            s ^= s >> 17;
            s ^= s << 5;
            return (s & 0xFFFFFF) / (float)0x1000000;
        }

        private static Color Hex(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    }
}
