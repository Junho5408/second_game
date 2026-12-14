using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>
    /// 062: small generated sprites for the WP3 UI (cards, curtain, warm cover, victory scene): solid colours, vertical gradients,
    /// discs and 1-pixel rings, each made once and cached (no texture per frame — IC-21l ③). AppServices owns one; GameApp releases
    /// it. Colour and alpha are in the pixels; the item's Alpha multiplies them.
    /// </summary>
    public sealed class ColorSprites
    {
        private readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();
        private readonly List<Object> _owned = new List<Object>();

        /// <summary>Textures made so far (tests).</summary>
        public int TextureCount => _cache.Count;

        /// <summary>A 1×1 sprite of <paramref name="c"/>.</summary>
        public Sprite Solid(Color32 c)
        {
            string key = "s" + SpriteBank.Pack(c);
            if (_cache.TryGetValue(key, out Sprite s) && s != null) return s;
            return Make(key, 1, 1, new[] { c });
        }

        /// <summary>A 1×<paramref name="steps"/> sprite from <paramref name="top"/> (top row) to <paramref name="bottom"/>.</summary>
        public Sprite Gradient(Color32 top, Color32 bottom, int steps = 32)
        {
            if (steps < 2) steps = 2;
            string key = "g" + SpriteBank.Pack(top) + "_" + SpriteBank.Pack(bottom) + "_" + steps;
            if (_cache.TryGetValue(key, out Sprite s) && s != null) return s;
            var px = new Color32[steps];
            for (int y = 0; y < steps; y++)
            {
                // texture row 0 is the bottom
                float k = y / (float)(steps - 1);
                px[y] = Color32.Lerp(bottom, top, k);
            }
            return Make(key, 1, steps, px);
        }

        /// <summary>A disc (filled) or a 1 px ring of <paramref name="radius"/> pixels, (2r + 1)² texture, colour <paramref name="c"/>.</summary>
        public Sprite Circle(int radius, Color32 c, bool ring)
        {
            if (radius < 1) radius = 1;
            string key = (ring ? "r" : "d") + radius + "_" + SpriteBank.Pack(c);
            if (_cache.TryGetValue(key, out Sprite s) && s != null) return s;
            int n = 2 * radius + 1;
            var px = new Color32[n * n];
            var clear = new Color32(c.r, c.g, c.b, 0);
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = x - radius, dy = y - radius;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    bool on = ring ? Mathf.Abs(d - radius) < 0.5f : d <= radius + 0.01f;
                    px[y * n + x] = on ? c : clear;
                }
            }
            return Make(key, n, n, px);
        }

        public void Release()
        {
            foreach (Object o in _owned)
            {
                if (o != null) Object.Destroy(o);
            }
            _owned.Clear();
            _cache.Clear();
        }

        private Sprite Make(string key, int w, int h, Color32[] px)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "ColorSprites " + key,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            tex.SetPixels32(px);
            tex.Apply(false);
            Sprite s = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 1f);
            s.hideFlags = HideFlags.HideAndDontSave;
            _owned.Add(tex);
            _owned.Add(s);
            _cache[key] = s;
            return s;
        }
    }
}
