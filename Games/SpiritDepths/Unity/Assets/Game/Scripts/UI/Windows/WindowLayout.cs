using System.Collections.Generic;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Pure layout of the P15 windows (pixels, top-left origin), in the style of P14's <see cref="UiLayout"/>: every length is a
    /// 1280×720 reference length × <see cref="UiLayout.Scale"/> (<see cref="UiLayout.Px"/>), panels are centred and clamped to
    /// the screen, children are computed from the parent's rounded values.
    /// </summary>
    public static class WindowLayout
    {
        /// <summary>A list window: panel, title, description, rows, hint line (bottom).</summary>
        public readonly struct ListRects
        {
            public ListRects(Rect panel, Rect title, Rect desc, IReadOnlyList<Rect> rows, Rect hint)
            {
                Panel = panel;
                Title = title;
                Desc = desc;
                Rows = rows;
                Hint = hint;
            }

            public Rect Panel { get; }

            public Rect Title { get; }

            /// <summary>Zero height when the window has no description.</summary>
            public Rect Desc { get; }

            public IReadOnlyList<Rect> Rows { get; }

            public Rect Hint { get; }
        }

        /// <summary>The bag (F-026): panel, title, 4×4 slots (index = row × 4 + column), detail lines, hint.</summary>
        public readonly struct BagRects
        {
            public BagRects(Rect panel, Rect title, IReadOnlyList<Rect> slots, Rect detail, Rect hint)
            {
                Panel = panel;
                Title = title;
                Slots = slots;
                Detail = detail;
                Hint = hint;
            }

            public Rect Panel { get; }

            public Rect Title { get; }

            public IReadOnlyList<Rect> Slots { get; }

            public Rect Detail { get; }

            public Rect Hint { get; }
        }

        public const int BagColumns = 4;

        /// <summary>
        /// A centred list window of <paramref name="rows"/> rows (reference row 40, gap 6) under a title (34) and an optional
        /// description of <paramref name="descLines"/> lines (22 each), with a hint line at the bottom. Width
        /// <paramref name="refWidth"/> (reference px), clamped to the screen.
        /// </summary>
        public static ListRects List(int width, int height, int rows, int descLines, int refWidth = 560)
        {
            int inset = Px(16, width, height), titleH = Px(34, width, height), rowH = Px(40, width, height), gap = Px(6, width, height);
            int descH = descLines > 0 ? descLines * Px(22, width, height) + gap : 0;
            int hintH = Px(26, width, height);
            int pw = Mathf.Min(Px(refWidth, width, height), Mathf.Max(1, width - 2 * inset));
            int ph = inset + titleH + gap + descH + Mathf.Max(0, rows) * (rowH + gap) + hintH + inset;
            ph = Mathf.Min(ph, Mathf.Max(1, height - 2 * inset));
            int px = (Mathf.Max(1, width) - pw) / 2, py = (Mathf.Max(1, height) - ph) / 2;
            var panel = new Rect(px, py, pw, ph);
            float x = px + inset, w = pw - 2 * inset;
            var title = new Rect(x, py + inset, w, titleH);
            float y = title.yMax + gap;
            var desc = new Rect(x, y, w, Mathf.Max(0, descH - gap));
            y += descH;
            var list = new List<Rect>(rows);
            for (int i = 0; i < rows; i++) list.Add(new Rect(x, y + i * (rowH + gap), w, rowH));
            var hint = new Rect(x, py + ph - inset - hintH, w, hintH);
            return new ListRects(panel, title, desc, list.AsReadOnly(), hint);
        }

        /// <summary>The bag: 4×4 slots of 120×72 (gap 8) under the title, then two detail lines and the hint.</summary>
        public static BagRects Bag(int width, int height)
        {
            int inset = Px(16, width, height), titleH = Px(34, width, height), gap = Px(8, width, height);
            int cw = Px(120, width, height), ch = Px(72, width, height);
            int detailH = Px(52, width, height), hintH = Px(26, width, height);
            int gridW = BagColumns * cw + (BagColumns - 1) * gap, gridH = BagColumns * ch + (BagColumns - 1) * gap;
            int pw = gridW + 2 * inset, ph = inset + titleH + gap + gridH + gap + detailH + hintH + inset;
            int px = (Mathf.Max(1, width) - pw) / 2, py = Mathf.Max(0, (Mathf.Max(1, height) - ph) / 2);
            var panel = new Rect(px, py, pw, ph);
            var title = new Rect(px + inset, py + inset, gridW, titleH);
            float gy = title.yMax + gap;
            var slots = new List<Rect>(BagColumns * BagColumns);
            for (int i = 0; i < BagColumns * BagColumns; i++)
            {
                int row = i / BagColumns, col = i % BagColumns;
                slots.Add(new Rect(px + inset + col * (cw + gap), gy + row * (ch + gap), cw, ch));
            }
            var detail = new Rect(px + inset, gy + gridH + gap, gridW, detailH);
            var hint = new Rect(px + inset, detail.yMax, gridW, hintH);
            return new BagRects(panel, title, slots.AsReadOnly(), detail, hint);
        }

        /// <summary>The info panel (F-020): right side under the floor/time boxes, above the bottom bar.</summary>
        public static Rect Info(int width, int height)
        {
            IReadOnlyDictionary<string, Rect> hud = UiLayout.Hud(width, height);
            int m = Px(8, width, height), pw = Px(380, width, height);
            Rect time = hud[UiNames.HudTime];
            Rect bar = hud[UiNames.HudBar];
            float top = time.yMax + m, bottom = bar.yMin - m;
            return new Rect(width - m - pw, top, pw, Mathf.Max(Px(120, width, height), bottom - top));
        }

        /// <summary>
        /// The free left column outside <see cref="UiLayout.BoardSafeArea"/> (review 017 R-8): under the experience bar, above
        /// the HUD log, as wide as the party panel. Panels placed here never cover the board area the camera keeps the hero in,
        /// so the guide toast and the cursor hint do not take board clicks or hover (F-021 "입력을 막지 않음").
        /// </summary>
        public static Rect SideColumn(int width, int height)
        {
            IReadOnlyDictionary<string, Rect> hud = UiLayout.Hud(width, height);
            int gap = Px(UiLayout.SafeAreaGap, width, height);
            Rect party = hud[UiNames.HudParty], exp = hud[UiNames.HudExp], log = hud[UiNames.HudLog];
            float top = exp.yMax + gap, bottom = log.yMin - gap;
            return new Rect(party.x, top, party.width, Mathf.Max(0f, bottom - top));
        }

        /// <summary>The guide toast (F-021): top of the side column (<see cref="SideColumn"/>).</summary>
        public static Rect Toast(int width, int height)
        {
            Rect col = SideColumn(width, height);
            float th = Mathf.Min(Px(150, width, height), col.height * 0.5f);
            return new Rect(col.x, col.y, col.width, th);
        }

        /// <summary>The cursor hint (F-022, F-026 throw): in the side column under the toast slot.</summary>
        public static Rect CursorHint(int width, int height)
        {
            Rect col = SideColumn(width, height);
            Rect toast = Toast(width, height);
            float gap = Px(8, width, height);
            float top = toast.yMax + gap;
            float hh = Mathf.Min(Px(130, width, height), Mathf.Max(0f, col.yMax - top));
            return new Rect(col.x, top, col.width, hh);
        }

        /// <summary>The boss phase flash line, under the boss bar slot (shown ≤ 1.5 s, F-018 AC-14).</summary>
        public static Rect BossPhase(int width, int height)
        {
            Rect boss = UiLayout.Hud(width, height)[UiNames.HudBoss];
            int h = Px(26, width, height);
            return new Rect(boss.x, boss.yMax + Px(2, width, height), boss.width, h);
        }

        /// <summary>Two buttons side by side inside <paramref name="row"/> (confirm dialogs).</summary>
        public static void SplitTwo(Rect row, int gapPx, out Rect left, out Rect right)
        {
            float w = Mathf.Max(1f, (row.width - gapPx) / 2f);
            left = new Rect(row.x, row.y, w, row.height);
            right = new Rect(row.x + w + gapPx, row.y, w, row.height);
        }

        public static int Px(int reference, int width, int height) => UiLayout.Px(reference, width, height);
    }
}
