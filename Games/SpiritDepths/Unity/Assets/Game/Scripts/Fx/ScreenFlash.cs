using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>
    /// P-12 full-screen flash (IC-21b, 060): one overlay, Order 700 (above banners 600, below the fader 890). The newest
    /// <see cref="Flash"/> replaces the current one when its peak is at least the current alpha ("더 큰 쪽"); the alpha falls linearly
    /// to 0 over the flash's fade seconds. Time = <see cref="Tick"/> (frame step 2), so a flash raised during playback (step 4) shows
    /// its peak that frame and starts fading with the next frame's dt.
    /// </summary>
    public sealed class ScreenFlash : IUiLayer
    {
        public const string ItemName = "screen-flash";
        public const int LayerOrder = 700;

        /// <summary>P-12: s is capped at 0.35 and below 0.05 nothing happens; the hurt flash fades over 0.8 s.</summary>
        public const float MaxSeverity = 0.35f, MinSeverity = 0.05f, HurtFadeSeconds = 0.8f;

        private readonly FxSettings _fx;
        private readonly Dictionary<uint, Sprite> _sprites = new Dictionary<uint, Sprite>();
        private readonly List<Object> _owned = new List<Object>();
        private float _peak, _fade, _time;

        public ScreenFlash(FxSettings fx)
        {
            _fx = fx ?? new FxSettings();
        }

        /// <summary>The overlay alpha now (P-12 AC-01/04).</summary>
        public float Alpha { get; private set; }

        /// <summary>The overlay colour now (alpha channel 255 — the alpha is <see cref="Alpha"/>).</summary>
        public Color32 Color { get; private set; } = FxColors.HurtRed;

        /// <summary>Flashes started (tests).</summary>
        public int Flashes { get; private set; }

        public int Order => LayerOrder;

        public bool Visible => Alpha > 0f;

        /// <summary>
        /// Peak = <paramref name="peak"/> × <see cref="FxSettings.FlashScale"/>; ≤ 0 → ignored. A peak below the current alpha is
        /// ignored ("the stronger one"), else colour, alpha and fade are replaced.
        /// </summary>
        public void Flash(Color32 color, float peak, float fadeSeconds)
        {
            float p = peak * _fx.FlashScale;
            if (!(p > 0f) || p < Alpha) return;
            Color = new Color32(color.r, color.g, color.b, 0xFF);
            _peak = Mathf.Min(1f, p);
            _fade = fadeSeconds > 0f ? fadeSeconds : 0f;
            _time = 0f;
            Alpha = _fade > 0f ? _peak : 0f;
            Flashes++;
        }

        /// <summary>P-12 severity (one formula, kept in <see cref="SfxTable.HurtSeverity"/> so the sound table needs no Fx reference).</summary>
        public static float HurtSeverity(int lost, int remaining, int maxHp) => SfxTable.HurtSeverity(lost, remaining, maxHp);

        /// <summary>Frame step 2.</summary>
        public void Tick(float dt)
        {
            if (Alpha <= 0f || !(dt > 0f)) return;
            _time += dt;
            Alpha = _time >= _fade ? 0f : _peak * (1f - _time / _fade);
        }

        /// <summary>Screen change: off at once.</summary>
        public void Clear()
        {
            Alpha = 0f;
            _time = 0f;
        }

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            if (Alpha <= 0f) return;
            into.Add(new UiItem
            {
                Name = ItemName,
                Kind = UiItemKind.Icon,
                Rect = new Rect(0f, 0f, screenWidth, screenHeight),
                Sprite = SpriteOf(Color),
                Alpha = Alpha,
                ClickThrough = true,
            });
        }

        /// <summary>Destroys the colour sprites (app shutdown).</summary>
        public void Release()
        {
            foreach (Object o in _owned)
            {
                if (o != null) Object.Destroy(o);
            }
            _owned.Clear();
            _sprites.Clear();
        }

        private Sprite SpriteOf(Color32 c)
        {
            uint key = SpriteBank.Pack(c);
            if (_sprites.TryGetValue(key, out Sprite s) && s != null) return s;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "ScreenFlash",
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.HideAndDontSave,
            };
            tex.SetPixels32(new[] { c });
            tex.Apply(false);
            s = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            s.hideFlags = HideFlags.HideAndDontSave;
            _owned.Add(tex);
            _owned.Add(s);
            _sprites[key] = s;
            return s;
        }
    }
}
