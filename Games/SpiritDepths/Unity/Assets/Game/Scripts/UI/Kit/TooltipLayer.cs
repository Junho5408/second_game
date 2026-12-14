using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The P-53 tooltip (SPIRITDEPTHS-067): one at a time, for the item under the mouse that has a <see cref="UiItem.Tooltip"/>. Order 950
    /// — above the HUD, the windows and the toasts; it reads the items the layers below already built this frame (the <c>into</c> list).
    /// <list type="bullet">
    /// <item>Target: from the top, the first visible item under the mouse that takes clicks (not ClickThrough) and is not a bare
    /// Label / Icon without a tooltip — e.g. a modal scrim hides the HUD's tooltips. Its tooltip, if any, is shown.</item>
    /// <item>Timing: hidden for 0.50 s of hovering, then alpha 0 → 1 over 0.10 s (Linear). Within 0.25 s after another tooltip closed it
    /// shows at once at alpha 1.</item>
    /// <item>Look: toast chrome (P-51), 3 up padding, at most 180 up wide (wrapped), 7 up text; 2 up above the item, pushed inside the
    /// screen with a 2 up margin. Click-through.</item>
    /// </list>
    /// The mouse is <c>AppServices.Frame.Mouse</c> (GUI pixels); (0, 0) counts as "no mouse" (test frames).
    /// </summary>
    public sealed class TooltipLayer : IUiLayer
    {
        public const float Delay = 0.50f, Fade = 0.10f, Reentry = 0.25f;
        public const int MaxWidthUp = 180, PadUp = 3, LineUp = 9;

        private readonly AppServices _s;
        private object _target;
        private string _text;
        private float _since;
        private bool _instant;
        private float _closedAt = -9f;
        private bool _wasShown;

        public TooltipLayer(AppServices services)
        {
            _s = services;
        }

        public int Order => 950;

        public bool Visible => true;

        /// <summary>The tooltip text shown this frame (null = none).</summary>
        public string Shown { get; private set; }

        /// <summary>Its alpha this frame (0 when none).</summary>
        public float Alpha { get; private set; }

        private float Now => (float)_s.FxTime;

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            Shown = null;
            Alpha = 0f;
            Vector2 mouse = _s.Frame.Mouse;
            UiItem hit = mouse == Vector2.zero ? null : TargetAt(into, mouse);
            string text = hit?.Tooltip;
            object key = hit == null ? null : (object)(hit.Name ?? (hit.Rect.ToString() + "|" + text));
            float now = Now;
            if (string.IsNullOrEmpty(text))
            {
                if (_wasShown) _closedAt = now;
                _wasShown = false;
                _target = null;
                _text = null;
                return;
            }
            if (!Equals(key, _target) || !string.Equals(text, _text, System.StringComparison.Ordinal))
            {
                bool quick = _wasShown || now - _closedAt <= Reentry;
                if (_wasShown && !Equals(key, _target)) _closedAt = now;
                _target = key;
                _text = text;
                _since = now;
                _instant = quick;
                _wasShown = false;
            }
            float alpha;
            if (_instant) alpha = 1f;
            else
            {
                float t = now - _since;
                if (t < Delay) return;
                alpha = Mathf.Clamp01((t - Delay) / Fade);
            }
            _wasShown = true;
            Shown = text;
            Alpha = alpha;
            into.Add(Make(hit.Rect, text, alpha, screenWidth, screenHeight));
        }

        /// <summary>The item that decides the tooltip at <paramref name="p"/> (see the class remarks).</summary>
        public static UiItem TargetAt(IList<UiItem> items, Vector2 p)
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                UiItem it = items[i];
                if (it == null || !it.Visible || !it.Rect.Contains(p)) continue;
                if (it.Tooltip != null) return it;
                if (it.ClickThrough || it.Kind == UiItemKind.Label || it.Kind == UiItemKind.Icon) continue;
                return it;
            }
            return null;
        }

        private UiItem Make(Rect anchor, string text, float alpha, int w, int h)
        {
            int u = UiZoom.U(w, h);
            int px = UiZoom.FontPx(UiFont.Small, u);
            Font font = _s.Ui != null ? _s.Ui.Font : null;
            int maxText = (MaxWidthUp - 2 * PadUp) * u;
            int widest = 0, lines = 0;
            foreach (string para in text.Split('\n'))
            {
                foreach (string line in LogLayout.Wrap(para, t => TextMeasure.Width(t, px, font), maxText))
                {
                    widest = Mathf.Max(widest, TextMeasure.Width(line, px, font));
                    lines++;
                }
            }
            int wUp = Mathf.Min(MaxWidthUp, Mathf.CeilToInt(widest / (float)u) + 2 * PadUp + 1);
            int hUp = lines * LineUp + 2 * PadUp;
            Vector2Int v = UiZoom.Virtual(w, h);
            int x = Mathf.FloorToInt(anchor.x / u), y = Mathf.FloorToInt(anchor.y / u) - 2 - hUp;
            if (y < 2) y = Mathf.CeilToInt(anchor.yMax / u) + 2;
            x = Mathf.Clamp(x, 2, Mathf.Max(2, v.x - 2 - wUp));
            y = Mathf.Clamp(y, 2, Mathf.Max(2, v.y - 2 - hUp));
            UiItem tip = UiItems.Panel(UiNames.Tooltip, new Rect(x * u, y * u, wUp * u, hUp * u), text, UiStyles.Toast);
            tip.Alpha = alpha;
            tip.ClickThrough = true;
            return tip;
        }
    }
}
