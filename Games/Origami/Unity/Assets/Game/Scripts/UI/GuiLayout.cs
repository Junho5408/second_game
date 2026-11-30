using System;
using System.Collections.Generic;
using UnityEngine;

namespace Origami.Runtime.UI
{
    /// <summary>
    /// The one scale/layout rule of the IMGUI layer (ORIGAMI-034, review ORIGAMI-029 W-7). Pure functions — no OnGUI, no
    /// <c>Screen</c> — so PlayMode tests can check every anchor at any resolution.
    /// <para>
    /// <b>Scale</b>: GUI units are 1/720 of the screen height (<see cref="Scale"/> = height / 720), so the text size follows the
    /// screen height; only when the screen is narrower than <see cref="MinWidth"/> units (taller than 4:3) the scale follows the
    /// width instead. The GUI space (<see cref="Space"/>) is the whole screen in GUI units: height 720 (more on a tall screen),
    /// width 960 or more. Every rect is anchored to an edge of that space — the bottom-left money, the bottom-centre hint, the
    /// top-right seated info and buttons, the left 45 % seated book — so nothing floats at 76 % of the height on 1024×720 any more
    /// (the old rule was min(w/1280, h/720) over a fixed 1280×720 box).
    /// </para>
    /// <para>
    /// <b>Text</b>: panels never clip. <see cref="Wrap"/> breaks a text into lines no wider than the panel's inner width (at the
    /// spaces, or between characters for a word that is too long) using a width function; the GUI passes
    /// <see cref="MeasureWith"/> = max(GUIStyle.CalcSize, <see cref="EstimateWidth"/>), the tests the deterministic estimate.
    /// Box heights follow the number of wrapped lines.
    /// </para>
    /// </summary>
    internal static class GuiLayout
    {
        /// <summary>GUI units per screen height (the reference height) and the narrowest GUI width (4:3).</summary>
        public const float RefHeight = 720f, MinWidth = 960f;

        public const float Margin = 16f, LineHeight = 26f, LineGap = 2f, BoxPadX = 10f, BoxPadY = 6f;
        public const float ButtonHeight = 38f, ButtonGap = 6f, SideButtonWidth = 200f;
        public const float CornerMinWidth = SideButtonWidth, CornerMaxWidth = 260f;

        /// <summary>
        /// Walking hint: at least 640 wide. Seated hint: never narrower than 220 — by construction (960 × 0.55 − 3 margins − 260),
        /// so it never reaches under the book or the right column.
        /// </summary>
        public const float HintWidth = 640f, SeatedHintMinWidth = 220f;
        public const float ToastWidth = 680f, ToastMinHeight = 44f, ToastBottomGap = 116f, ToastPadX = 16f;
        public const float PanelWidth = 640f, PanelMinHeight = 220f, PanelPadX = 24f;
        public const float BookFraction = 0.45f;

        /// <summary>HUD coin, the money label height, the gap coin → number, and the width kept free for the number (5 digits at 30 px).</summary>
        public const float CoinSize = 34f, MoneyHeight = 44f, MoneyGap = 10f, MoneyNumberWidth = 90f;

        /// <summary>Width the bottom-left money block takes (the bottom-centre hint never reaches into it).</summary>
        public const float MoneyBlockWidth = CoinSize + MoneyGap + MoneyNumberWidth;

        /// <summary>
        /// GUI scale (screen pixels per GUI unit) of a <paramref name="screenWidth"/>×<paramref name="screenHeight"/> screen:
        /// height / 720, or width / 960 when that is smaller. Non-positive / NaN / infinite sizes → 1.
        /// </summary>
        public static float Scale(float screenWidth, float screenHeight)
        {
            if (!Valid(screenWidth) || !Valid(screenHeight)) return 1f;
            float s = Mathf.Min(screenHeight / RefHeight, screenWidth / MinWidth);
            return Valid(s) ? s : 1f;
        }

        /// <summary>The whole screen in GUI units (width ≥ 960, height ≥ 720).</summary>
        public static Vector2 Space(float screenWidth, float screenHeight)
        {
            if (!Valid(screenWidth) || !Valid(screenHeight)) return new Vector2(MinWidth, RefHeight);
            float s = Scale(screenWidth, screenHeight);
            return new Vector2(screenWidth / s, screenHeight / s);
        }

        private static bool Valid(float v) => v > 0f && !float.IsNaN(v) && !float.IsInfinity(v);

        /// <summary>Whole-screen rect (backdrops, fades).</summary>
        public static Rect Full(Vector2 space) => new Rect(0f, 0f, space.x, space.y);

        /// <summary>Width of the seated book on the left (45 % of the screen).</summary>
        public static float BookWidth(Vector2 space) => space.x * BookFraction;

        /// <summary>The book: <paramref name="full"/> (bookshelf) = the screen inside the margins under the close button; else the left 45 %.</summary>
        public static Rect BookArea(Vector2 space, bool full)
        {
            if (!full) return new Rect(0f, 0f, BookWidth(space), space.y);
            float top = Margin + ButtonHeight + ButtonGap;
            return new Rect(Margin, top, space.x - Margin * 2f, space.y - Margin - top);
        }

        /// <summary>Left edge of the bottom-left HUD and the seated top-left hint (right of the seated book when it is open).</summary>
        public static float LeftEdge(Vector2 space, bool bookLeft) => bookLeft ? BookWidth(space) + Margin : Margin;

        /// <summary>The money block (coin + number) at the bottom left: bottom edge = screen bottom − margin.</summary>
        public static Rect MoneyRect(Vector2 space, bool bookLeft) =>
            new Rect(LeftEdge(space, bookLeft), space.y - Margin - MoneyHeight, MoneyBlockWidth, MoneyHeight);

        /// <summary>Height of a box with <paramref name="lines"/> text lines.</summary>
        public static float BoxHeight(int lines) => BoxPadY * 2f + Mathf.Max(0, lines) * (LineHeight + LineGap);

        /// <summary>Width of the top-right seated info box for its widest line (content width in GUI units): 200..260 (longer lines wrap).</summary>
        public static float CornerWidth(float widestLine) => Mathf.Clamp(widestLine + BoxPadX * 2f, CornerMinWidth, CornerMaxWidth);

        /// <summary>The top-right seated info box (right edge = screen right − margin).</summary>
        public static Rect CornerRect(Vector2 space, float width, int lines) =>
            new Rect(space.x - Margin - width, Margin, width, BoxHeight(lines));

        /// <summary>Button <paramref name="index"/> of the right column (seated: under the info box; bookshelf: the close button at the top right).</summary>
        public static Rect SideButton(Vector2 space, bool seated, int cornerLines, int index)
        {
            float top = seated ? Margin + (LineHeight + LineGap) * Mathf.Max(0, cornerLines) + 30f : Margin;
            return new Rect(space.x - Margin - SideButtonWidth, top + index * (ButtonHeight + ButtonGap), SideButtonWidth, ButtonHeight);
        }

        /// <summary>Widest walking hint box: the bottom width between the two money-block reserves (centred, so both sides).</summary>
        public static float WalkHintMaxWidth(Vector2 space) => space.x - 2f * (Margin + MoneyBlockWidth + Margin);

        /// <summary>
        /// Width of the hint box. Walking: sized to the widest line (<paramref name="widestLine"/>, content units) — 640 at
        /// least, at most <see cref="WalkHintMaxWidth"/> so it stays clear of the money block. Seated: from the left edge (right
        /// of the book) to the right column (info box / buttons) — at least <see cref="SeatedHintMinWidth"/> on any screen.
        /// </summary>
        public static float HintBoxWidth(Vector2 space, bool seated, bool bookLeft, float cornerWidth, float widestLine)
        {
            if (seated)
            {
                float right = space.x - Margin - Mathf.Max(cornerWidth, SideButtonWidth) - Margin;
                return Mathf.Max(1f, right - LeftEdge(space, bookLeft));
            }
            return Mathf.Min(WalkHintMaxWidth(space), Mathf.Max(HintWidth, widestLine + BoxPadX * 2f));
        }

        /// <summary>Inner text width of a box of width <paramref name="boxWidth"/>.</summary>
        public static float BoxInnerWidth(float boxWidth) => Mathf.Max(1f, boxWidth - BoxPadX * 2f);

        /// <summary>
        /// The hint box with <paramref name="lines"/> wrapped lines. Walking: centred, bottom edge = screen bottom − margin. Seated:
        /// top left (right of the book).
        /// </summary>
        public static Rect HintRect(Vector2 space, bool seated, bool bookLeft, float cornerWidth, float widestLine, int lines)
        {
            float w = HintBoxWidth(space, seated, bookLeft, cornerWidth, widestLine), h = BoxHeight(lines);
            if (seated) return new Rect(LeftEdge(space, bookLeft), Margin, w, h);
            return new Rect((space.x - w) * 0.5f, space.y - Margin - h, w, h);
        }

        /// <summary>Toast box width (centred).</summary>
        public static float ToastBoxWidth(Vector2 space) => Mathf.Min(ToastWidth, space.x - Margin * 2f);

        /// <summary>
        /// The toast with <paramref name="lines"/> wrapped lines: centred, bottom edge 116 above the screen bottom, or above
        /// <paramref name="avoidTop"/> (the walking hint's top) when that is higher.
        /// </summary>
        public static Rect ToastRect(Vector2 space, int lines, float avoidTop)
        {
            float w = ToastBoxWidth(space);
            float h = Mathf.Max(ToastMinHeight, BoxHeight(lines) + 6f);
            float bottom = Mathf.Min(space.y - ToastBottomGap, avoidTop - 8f);
            return new Rect((space.x - w) * 0.5f, bottom - h, w, h);
        }

        /// <summary>Overlay panel width (centred).</summary>
        public static float PanelBoxWidth(Vector2 space) => Mathf.Min(PanelWidth, space.x - Margin * 2f);

        /// <summary>The overlay panel: centred, 220 high at least, never taller than the screen inside the margins.</summary>
        public static Rect PanelRect(Vector2 space, bool hasTitle, int lines)
        {
            float w = PanelBoxWidth(space);
            float titleH = hasTitle ? 40f : 0f;
            float h = Mathf.Max(PanelMinHeight, 32f + titleH + Mathf.Max(0, lines) * LineHeight + 16f + ButtonHeight + 24f);
            h = Mathf.Min(h, space.y - Margin * 2f);
            return new Rect((space.x - w) * 0.5f, (space.y - h) * 0.5f, w, h);
        }

        // ------------------------------------------------------------------ text

        /// <summary>
        /// Deterministic text width (GUI units) at <paramref name="fontSize"/>: Hangul, CJK and symbols (— × ★ ☆ …) 1.0 em, space
        /// 0.3 em, other ASCII 0.62 em — at least as wide as Malgun Gothic / the default font draw them (a safe upper bound).
        /// </summary>
        public static float EstimateWidth(string text, int fontSize)
        {
            if (string.IsNullOrEmpty(text) || fontSize <= 0) return 0f;
            float em = 0f;
            foreach (char c in text)
            {
                if (c == ' ') em += 0.3f;
                else if (c < 0x80) em += 0.62f;
                else em += 1f;
            }
            return em * fontSize;
        }

        /// <summary>Width function of a style: max(<c>style.CalcSize</c>, <see cref="EstimateWidth"/>) (null style → the estimate at 20 px).</summary>
        public static Func<string, float> MeasureWith(GUIStyle style)
        {
            if (style == null) return s => EstimateWidth(s, WorkshopSkin.FontSize);
            int size = style.fontSize > 0 ? style.fontSize : WorkshopSkin.FontSize;
            var content = new GUIContent();   // reused: one allocation per style, not per call (review 034 W-2)
            return s =>
            {
                content.text = s;
                return Mathf.Max(style.CalcSize(content).x, EstimateWidth(s, size));
            };
        }

        /// <summary>
        /// Breaks <paramref name="text"/> into lines no wider than <paramref name="maxWidth"/> (by <paramref name="measure"/>):
        /// "\n" always breaks; lines break at spaces (the space is dropped); a word wider than the line breaks between characters.
        /// null/empty → no lines. Every character except the dropped break spaces is kept, in order. The lines are
        /// <b>balanced</b>: the narrowest width that still gives the same number of lines is used, so a wrapped hint does not leave a
        /// lone last word ("… 책장에서" / "E"). Balancing never goes narrower than the widest word that fits
        /// <paramref name="maxWidth"/> (review 034 W-1): a word is broken between characters only when it alone is wider than
        /// <paramref name="maxWidth"/>.
        /// </summary>
        public static List<string> Wrap(string text, float maxWidth, Func<string, float> measure)
        {
            if (measure == null) throw new ArgumentNullException(nameof(measure));
            var best = Greedy(text, maxWidth, measure);
            if (best.Count < 2 || !(maxWidth > 0f) || float.IsInfinity(maxWidth)) return best;
            float lo = Mathf.Max(maxWidth / best.Count * 0.5f, WidestFittingWord(text, maxWidth, measure)), hi = maxWidth;
            for (int i = 0; i < 10 && lo < hi; i++)
            {
                float mid = (lo + hi) * 0.5f;
                var lines = Greedy(text, mid, measure);
                if (lines.Count <= best.Count)
                {
                    hi = mid;
                    best = lines;
                }
                else lo = mid;
            }
            return best;
        }

        /// <summary>Width of the widest space/newline-separated word of <paramref name="text"/> that is not wider than <paramref name="maxWidth"/>.</summary>
        internal static float WidestFittingWord(string text, float maxWidth, Func<string, float> measure)
        {
            float widest = 0f;
            if (string.IsNullOrEmpty(text)) return widest;
            foreach (var paragraph in text.Split('\n'))
            foreach (var word in paragraph.Split(' '))
            {
                if (word.Length == 0) continue;
                float w = measure(word);
                if (w <= maxWidth && w > widest) widest = w;
            }
            return widest;
        }

        /// <summary>First-fit line breaking (see <see cref="Wrap"/>).</summary>
        private static List<string> Greedy(string text, float maxWidth, Func<string, float> measure)
        {
            var result = new List<string>();
            if (string.IsNullOrEmpty(text)) return result;
            foreach (var paragraph in text.Split('\n'))
            {
                int start = result.Count;
                string line = "";
                foreach (var word in paragraph.Split(' '))
                {
                    string candidate = line.Length == 0 ? word : line + " " + word;
                    if (measure(candidate) <= maxWidth)
                    {
                        line = candidate;
                        continue;
                    }
                    if (line.Length > 0) result.Add(line);
                    line = "";
                    // The word alone: break it between characters while it does not fit.
                    string rest = word;
                    while (rest.Length > 0 && measure(rest) > maxWidth)
                    {
                        int n = 1;
                        while (n < rest.Length && measure(rest.Substring(0, n + 1)) <= maxWidth) n++;
                        result.Add(rest.Substring(0, n));
                        rest = rest.Substring(n);
                    }
                    line = rest;
                }
                if (line.Length > 0 || result.Count == start) result.Add(line);
            }
            return result;
        }

        /// <summary><see cref="Wrap"/> of every text in order, into one list.</summary>
        public static List<string> WrapAll(IEnumerable<string> texts, float maxWidth, Func<string, float> measure)
        {
            var result = new List<string>();
            if (texts == null) return result;
            foreach (var t in texts) result.AddRange(Wrap(t, maxWidth, measure));
            return result;
        }
    }

    /// <summary>
    /// Cache of one box's wrapped text (review 034 W-2): the measured widest text and the wrapped lines are recomputed only when
    /// the texts, the measuring style (style-key identity) or the wrap width change — so the per-event OnGUI passes (Layout,
    /// Repaint, mouse) of unchanged text measure nothing and allocate nothing.
    /// </summary>
    internal sealed class WrappedText
    {
        private readonly List<string> _texts = new List<string>();
        private readonly List<string> _lines = new List<string>();
        private readonly List<int> _sources = new List<int>();
        private readonly string[] _single = new string[1];
        private object _styleKey;
        private Func<string, float> _measure;
        private float _width = float.NaN;
        private bool _measured, _wrapped;

        /// <summary>Widest unwrapped text of the last <see cref="SetTexts"/> (measure units).</summary>
        public float Widest { get; private set; }

        /// <summary>Wrapped lines of the last <see cref="Wrap"/>.</summary>
        public IReadOnlyList<string> Lines => _lines;

        /// <summary>For each wrapped line of <see cref="Lines"/>: the index of the text it came from (ORIGAMI-052: emphasised panel lines).</summary>
        public IReadOnlyList<int> LineSources => _sources;

        /// <summary>Wraps actually computed (tests: cache hits do not count).</summary>
        public int WrapCount { get; private set; }

        /// <summary>Measurements actually computed (tests: cache hits do not count).</summary>
        public int MeasureCount { get; private set; }

        /// <summary>Sets the texts and the measure (style identity <paramref name="styleKey"/>); re-measures only on a change.</summary>
        public void SetTexts(IReadOnlyList<string> texts, object styleKey, Func<string, float> measure)
        {
            if (measure == null) throw new ArgumentNullException(nameof(measure));
            if (_measured && ReferenceEquals(styleKey, _styleKey) && Same(texts)) return;
            _texts.Clear();
            if (texts != null) _texts.AddRange(texts);
            _styleKey = styleKey;
            _measure = measure;
            float widest = 0f;
            foreach (var t in _texts) widest = Mathf.Max(widest, string.IsNullOrEmpty(t) ? 0f : measure(t));
            Widest = widest;
            _measured = true;
            _wrapped = false;
            MeasureCount++;
        }

        /// <summary>One text (toast, title).</summary>
        public void SetText(string text, object styleKey, Func<string, float> measure)
        {
            _single[0] = text ?? "";
            SetTexts(_single, styleKey, measure);
        }

        /// <summary>Wraps the texts to <paramref name="maxWidth"/> (<see cref="GuiLayout.Wrap"/> of each); re-wraps only on a change.</summary>
        public IReadOnlyList<string> Wrap(float maxWidth)
        {
            if (!_measured) return _lines;
            if (_wrapped && maxWidth == _width) return _lines;
            _lines.Clear();
            _sources.Clear();
            for (int i = 0; i < _texts.Count; i++)
            {
                var wrapped = GuiLayout.Wrap(_texts[i], maxWidth, _measure);
                _lines.AddRange(wrapped);
                for (int k = 0; k < wrapped.Count; k++) _sources.Add(i);
            }
            _width = maxWidth;
            _wrapped = true;
            WrapCount++;
            return _lines;
        }

        private bool Same(IReadOnlyList<string> texts)
        {
            int n = texts != null ? texts.Count : 0;
            if (n != _texts.Count) return false;
            for (int i = 0; i < n; i++)
                if (!string.Equals(texts[i], _texts[i], StringComparison.Ordinal)) return false;
            return true;
        }
    }
}
