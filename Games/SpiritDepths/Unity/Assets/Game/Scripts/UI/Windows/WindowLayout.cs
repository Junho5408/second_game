using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Pure layout of the P15 windows (pixels, top-left origin), in the style of P14's <see cref="UiLayout"/>. 067 (P-50): every
    /// length is whole UI pixels (up) × U, so every rectangle is a multiple of U; panels are centred on the virtual screen and clamped
    /// to it.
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
        /// A centred list window of <paramref name="rows"/> rows (20 up, gap 3) under a title (14 up) and an optional description of
        /// <paramref name="descLines"/> lines (11 up each), with a hint line (13 up) at the bottom, 8 up inside the frame. Width
        /// <paramref name="refWidth"/> / 2 up (old reference px), clamped to the virtual screen. 067 (P-50): all whole up × U.
        /// </summary>
        public static ListRects List(int width, int height, int rows, int descLines, int refWidth = 560)
        {
            int u = UiZoom.U(width, height);
            Vector2Int v = UiZoom.Virtual(width, height);
            const int inset = 8, titleH = 14, rowH = 20, gap = 3, hintH = 13;
            int descH = descLines > 0 ? descLines * 11 + gap : 0;
            int pw = Mathf.Min(Mathf.Max(1, refWidth / 2), Mathf.Max(1, v.x - 2 * inset));
            int ph = inset + titleH + gap + descH + Mathf.Max(0, rows) * (rowH + gap) + hintH + inset;
            ph = Mathf.Min(ph, Mathf.Max(1, v.y - 2 * inset));
            int px = (v.x - pw) / 2, py = (v.y - ph) / 2;
            Rect panel = UiLayout.Up(px, py, pw, ph, u);
            int x = px + inset, w = pw - 2 * inset;
            Rect title = UiLayout.Up(x, py + inset, w, titleH, u);
            int y = py + inset + titleH + gap;
            Rect desc = UiLayout.Up(x, y, w, Mathf.Max(0, descH - gap), u);
            y += descH;
            var list = new List<Rect>(rows);
            for (int i = 0; i < rows; i++) list.Add(UiLayout.Up(x, y + i * (rowH + gap), w, rowH, u));
            Rect hint = UiLayout.Up(x, py + ph - inset - hintH, w, hintH, u);
            return new ListRects(panel, title, desc, list.AsReadOnly(), hint);
        }

        /// <summary>P-56: bag slot size and gap (up).</summary>
        public const int BagSlotUp = 24, BagGapUp = 1, BagInfoUp = 140;

        /// <summary>
        /// The bag (P-56): 4×4 slots of 24×24 up, 1 up apart, under the title; the 140 up description panel on the right of the grid;
        /// the hint line under both. 8 up inside the window frame.
        /// </summary>
        public static BagRects Bag(int width, int height)
        {
            int u = UiZoom.U(width, height);
            Vector2Int v = UiZoom.Virtual(width, height);
            const int inset = 8, titleH = 14, gap = 4, hintH = 11, side = 6;
            int grid = BagColumns * BagSlotUp + (BagColumns - 1) * BagGapUp;
            int pw = inset + grid + side + BagInfoUp + inset;
            int ph = inset + titleH + gap + grid + gap + hintH + inset;
            int px = (v.x - pw) / 2, py = Mathf.Max(0, (v.y - ph) / 2);
            Rect panel = UiLayout.Up(px, py, pw, ph, u);
            Rect title = UiLayout.Up(px + inset, py + inset, pw - 2 * inset, titleH, u);
            int gy = py + inset + titleH + gap;
            var slots = new List<Rect>(BagColumns * BagColumns);
            for (int i = 0; i < BagColumns * BagColumns; i++)
            {
                int row = i / BagColumns, col = i % BagColumns;
                slots.Add(UiLayout.Up(px + inset + col * (BagSlotUp + BagGapUp), gy + row * (BagSlotUp + BagGapUp), BagSlotUp, BagSlotUp, u));
            }
            Rect detail = UiLayout.Up(px + inset + grid + side, gy, BagInfoUp, grid, u);
            Rect hint = UiLayout.Up(px + inset, gy + grid + gap, pw - 2 * inset, hintH, u);
            return new BagRects(panel, title, slots.AsReadOnly(), detail, hint);
        }

        /// <summary>The info panel (F-020): right side, left of the P-57 tag column, under the floor / time marks, above the toolbar
        /// (190 up wide).</summary>
        public static Rect Info(int width, int height)
        {
            int u = UiZoom.U(width, height);
            Vector2Int v = UiZoom.Virtual(width, height);
            const int pw = 190;
            int top = 34, bottom = v.y - 32;
            return UiLayout.Up(Mathf.Max(0, v.x - 34 - pw), top, pw, Mathf.Max(60, bottom - top), u);
        }

        /// <summary>
        /// The P-60 guide toast / cursor hint column (4, 28, 200, H − 134 − 9n) up — click-through (F-021 AC-07): panels here take no
        /// board click, hover or wheel.
        /// </summary>
        public static Rect SideColumn(int width, int height) => UiLayout.Hud(width, height)[UiNames.HudGuide];

        /// <summary>The guide toast (F-021): top of the side column, at most 60 up (4 lines × 9 + padding fit in 42).</summary>
        public static Rect Toast(int width, int height)
        {
            int u = UiZoom.U(width, height);
            RectInt col = UiLayout.HudUp(width, height)[UiNames.HudGuide];
            return UiLayout.Up(col.x, col.y, col.width, Mathf.Min(60, col.height / 2), u);
        }

        /// <summary>The cursor hint (F-022, F-026 throw): in the side column under the toast slot.</summary>
        public static Rect CursorHint(int width, int height)
        {
            int u = UiZoom.U(width, height);
            RectInt col = UiLayout.HudUp(width, height)[UiNames.HudGuide];
            int top = col.y + Mathf.Min(60, col.height / 2) + 4;
            int hh = Mathf.Min(60, Mathf.Max(0, col.y + col.height - top));
            return UiLayout.Up(col.x, top, col.width, hh, u);
        }

        /// <summary>The boss phase flash line, under the boss bar row (shown ≤ 1.5 s, F-018 AC-14).</summary>
        public static Rect BossPhase(int width, int height)
        {
            int u = UiZoom.U(width, height);
            RectInt boss = UiLayout.HudUp(width, height)[UiNames.HudBoss];
            return UiLayout.Up(boss.x, boss.y + boss.height + 1, boss.width, 12, u);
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
