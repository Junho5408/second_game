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
    /// <item>Colours (review 067 F-16 b/c): the text is drawn as one Label per run on top of the panel (the panel keeps the plain text as
    /// data, drawn transparent). A key name in parentheses is #FFE9A8 (<see cref="KeyName"/> runs, P-53); a line that starts with the
    /// <see cref="HudTexts.TipColour"/> marker "[#RRGGBB]" is drawn in that colour (P-55 status names) and the marker is not shown;
    /// other runs are #F4F1E8 (<see cref="TextName"/>). The runs are laid out once per text / anchor / screen size and only their
    /// alpha changes while fading.</item>
    /// </list>
    /// The mouse is <c>AppServices.Frame.Mouse</c> (GUI pixels); (0, 0) counts as "no mouse" (test frames).
    /// <para>No per-frame strings (review 067 W-8): the target is compared by name (an unnamed item by its rectangle and text) without
    /// building a key, and <see cref="Shown"/> (<see cref="Plain"/>) is made only when the tooltip text changes.</para>
    /// </summary>
    public sealed class TooltipLayer : IUiLayer
    {
        public const float Delay = 0.50f, Fade = 0.10f, Reentry = 0.25f;
        public const int MaxWidthUp = 180, PadUp = 3, LineUp = 9;

        /// <summary>The text runs over the tooltip panel: plain runs and highlighted key names.</summary>
        public const string TextName = "ui-tooltip-text", KeyName = "ui-tooltip-key";

        private readonly List<UiItem> _built = new List<UiItem>();
        private string _builtText;
        private Rect _builtAnchor;
        private int _builtW, _builtH;

        private readonly AppServices _s;
        private bool _hasTarget;
        private string _targetName;
        private Rect _targetRect;
        private string _text;
        private string _plainOf, _plain;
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
            float now = Now;
            if (string.IsNullOrEmpty(text))
            {
                if (_wasShown) _closedAt = now;
                _wasShown = false;
                _hasTarget = false;
                _targetName = null;
                _text = null;
                return;
            }
            // the same target: the same name; an unnamed item: the same rectangle and text (no key string per frame — review 067 W-8)
            bool sameTarget = _hasTarget && string.Equals(hit.Name, _targetName, System.StringComparison.Ordinal) &&
                              (hit.Name != null || (hit.Rect == _targetRect && string.Equals(text, _text, System.StringComparison.Ordinal)));
            if (!sameTarget || !string.Equals(text, _text, System.StringComparison.Ordinal))
            {
                bool quick = _wasShown || now - _closedAt <= Reentry;
                if (_wasShown && !sameTarget) _closedAt = now;
                _hasTarget = true;
                _targetName = hit.Name;
                _targetRect = hit.Rect;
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
            if (_plain == null || !string.Equals(text, _plainOf, System.StringComparison.Ordinal))
            {
                _plainOf = text;
                _plain = Plain(text);   // only when the text changes (review 067 W-8)
            }
            Shown = _plain;
            Alpha = alpha;
            if (!string.Equals(text, _builtText, System.StringComparison.Ordinal) || hit.Rect != _builtAnchor || screenWidth != _builtW ||
                screenHeight != _builtH)
            {
                _builtText = text;
                _builtAnchor = hit.Rect;
                _builtW = screenWidth;
                _builtH = screenHeight;
                _built.Clear();
                Make(_built, hit.Rect, text, _plain, screenWidth, screenHeight);
            }
            for (int i = 0; i < _built.Count; i++)
            {
                _built[i].Alpha = alpha;
                into.Add(_built[i]);
            }
        }

        /// <summary>The tooltip text without the line-colour markers (what the player reads).</summary>
        public static string Plain(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf("[#", System.StringComparison.Ordinal) < 0) return text;
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++) lines[i] = StripMarker(lines[i], out Color32? _);
            return string.Join("\n", lines);
        }

        /// <summary>A line without its leading "[#RRGGBB]" marker; <paramref name="colour"/> = the marker's colour (none → null).</summary>
        public static string StripMarker(string line, out Color32? colour)
        {
            colour = null;
            if (line == null || line.Length < 9 || line[0] != '[' || line[1] != '#' || line[8] != ']') return line;
            if (!uint.TryParse(line.Substring(2, 6), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture,
                    out uint rgb)) return line;
            colour = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            return line.Substring(9);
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

        private void Make(List<UiItem> into, Rect anchor, string text, string plain, int w, int h)
        {
            int u = UiZoom.U(w, h);
            int px = UiZoom.FontPx(UiFont.Small, u);
            Font font = _s.Ui != null ? _s.Ui.Font : null;
            int maxText = (MaxWidthUp - 2 * PadUp) * u;
            var rows = new List<string>();
            var rowColours = new List<Color32>();
            int widest = 0;
            foreach (string raw in text.Split('\n'))
            {
                string para = StripMarker(raw, out Color32? marked);
                Color32 colour = marked ?? UiPalette.BodyText;
                foreach (string line in LogLayout.Wrap(para, t => TextMeasure.Width(t, px, font), maxText))
                {
                    widest = Mathf.Max(widest, TextMeasure.Width(line, px, font));
                    rows.Add(line);
                    rowColours.Add(colour);
                }
            }
            int wUp = Mathf.Min(MaxWidthUp, Mathf.CeilToInt(widest / (float)u) + 2 * PadUp + 1);
            int hUp = rows.Count * LineUp + 2 * PadUp;
            Vector2Int v = UiZoom.Virtual(w, h);
            int x = Mathf.FloorToInt(anchor.x / u), y = Mathf.FloorToInt(anchor.y / u) - 2 - hUp;
            if (y < 2) y = Mathf.CeilToInt(anchor.yMax / u) + 2;
            x = Mathf.Clamp(x, 2, Mathf.Max(2, v.x - 2 - wUp));
            y = Mathf.Clamp(y, 2, Mathf.Max(2, v.y - 2 - hUp));
            UiItem tip = UiItems.Panel(UiNames.Tooltip, new Rect(x * u, y * u, wUp * u, hUp * u), plain, UiStyles.Toast);
            tip.TextColor = HudLayer.Transparent;   // the runs below draw the text
            tip.ClickThrough = true;
            into.Add(tip);

            bool inKey = false;
            for (int r = 0; r < rows.Count; r++)
            {
                string line = rows[r];
                float ry = (y + PadUp + r * LineUp) * u, rx = (x + PadUp) * u;
                int start = 0;
                for (int i = 0; i <= line.Length; i++)
                {
                    bool cut = i == line.Length || (!inKey && line[i] == '(') || (inKey && line[i] == ')');
                    if (!cut) continue;
                    int end = i == line.Length ? i : inKey ? i : i + 1;   // "(" stays with the plain run before it, ")" starts the next one
                    if (end > start)
                    {
                        string run = line.Substring(start, end - start);
                        int rw = TextMeasure.Width(run, px, font);
                        UiItem it = UiItems.Label(inKey ? KeyName : TextName, new Rect(rx, ry, rw + u, LineUp * u), run, UiStyles.Small);
                        it.TextColor = inKey ? UiPalette.TitleText : rowColours[r];
                        it.ClickThrough = true;
                        into.Add(it);
                        rx += rw;
                    }
                    start = end;
                    if (i < line.Length) inKey = !inKey;
                }
            }
        }
    }
}
