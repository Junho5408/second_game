using System.Collections.Generic;
using System.Collections.ObjectModel;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Pure layout functions of the IMGUI screens (IC-18, AD-25, F-024 AC-02): name → screen rectangle (pixels, top-left origin)
    /// for a <c>width</c>×<c>height</c> screen. No frame, no <c>Screen</c>, no OnGUI — PlayMode tests call them at any size, and the
    /// layers draw exactly these rectangles.
    /// <para>067 (P-50): every HUD, window and log length is a whole number of UI pixels (up) × U (<see cref="UiZoom.U"/>), so every
    /// rectangle is a multiple of U in screen pixels. <see cref="Px"/> converts an old 1280×720 reference length: max(1,
    /// round(ref / 2)) up (the reference screen is 640 up wide). The title and starter screens (068 rebuilds them, P-63 / P-64)
    /// keep their old continuous layout for now.</para>
    /// <para>HUD (P-60, virtual screen W × H up, n = 5 log lines, 3 when H &lt; 300): boss row ((W − 200)/2, 4, 200, 20), floor
    /// (W − 48, 4, 44, 16), time (W − 48, 22, 44, 8), guide column (4, 28, 200, H − 134 − 9n), log (4, H − 102 − 9n, 220, 9n), party
    /// (4, H − 98, 112, 94) with three 112×26 cards 2 up apart and the light row (4, H − 14, 112, 10), busy indicator (120, H − 15,
    /// 80, 10), skills + toolbar (W − 194, H − 28, 190, 24), tag column (W − 30, H − 150, 26, 118).</para>
    /// </summary>
    public static class UiLayout
    {
        /// <summary>P-60: lines of the HUD log at a normal size (n).</summary>
        public const int HudLogLines = 5;

        /// <summary>P-60: n = 5, or 3 when the virtual height is below 300 up.</summary>
        public static int HudLogLinesFor(int width, int height) => UiZoom.Virtual(width, height).y < 300 ? 3 : HudLogLines;

        /// <summary>P-60 log line height (up).</summary>
        public const int LogLineUp = 9;

        /// <summary>Toolbar buttons, left to right (children of <c>hud-bar</c>, P-53 order).</summary>
        public static readonly IReadOnlyList<string> HudButtons = new ReadOnlyCollection<string>(new[]
        {
            UiNames.HudBtnWait, UiNames.HudBtnRest, UiNames.HudBtnSearch, UiNames.HudBtnBag, UiNames.HudBtnMenu,
        });

        /// <summary>P-57 tag names, bottom to top (fixed order): resume, stairs, loot, attack, danger.</summary>
        public static readonly IReadOnlyList<string> HudTagOrder = new ReadOnlyCollection<string>(new[]
        {
            UiNames.HudTagResume, UiNames.HudTagStairs, UiNames.HudTagLoot, UiNames.HudTagAttack, UiNames.HudTagDanger,
        });

        /// <summary>
        /// Parent of a HUD item: <c>hud-member-*</c>, <c>hud-light</c> → <c>hud-party</c>, <c>hud-exp</c> → <c>hud-member-0</c> (the hero card),
        /// <c>hud-mode</c> → <c>hud-light</c> (the right end of the light row),
        /// <c>hud-move-*</c> → <c>hud-moves</c>, <c>hud-moves</c>·<c>hud-btn-*</c> → <c>hud-bar</c>, <c>hud-tag-*</c> →
        /// <c>hud-tags</c>; anything else (top level) → null.
        /// </summary>
        public static string ParentOf(string name)
        {
            if (name == null) return null;
            if (name.StartsWith(UiNames.HudMemberPrefix, System.StringComparison.Ordinal)) return UiNames.HudParty;
            if (name == UiNames.HudLight) return UiNames.HudParty;
            if (name == UiNames.HudExp) return UiNames.HudMember(0);
            if (name == UiNames.HudMode) return UiNames.HudLight;
            if (name.StartsWith(UiNames.HudMovePrefix, System.StringComparison.Ordinal)) return UiNames.HudMoves;
            if (name == UiNames.HudMoves) return UiNames.HudBar;
            if (name.StartsWith(UiNames.HudButtonPrefix, System.StringComparison.Ordinal)) return UiNames.HudBar;
            if (name.StartsWith(UiNames.HudTagPrefix, System.StringComparison.Ordinal)) return UiNames.HudTags;
            return null;
        }

        /// <summary>The P-60 rectangles in up (virtual screen), name → (x, y, w, h); <see cref="Hud"/> = these × U.</summary>
        public static IReadOnlyDictionary<string, RectInt> HudUp(int width, int height)
        {
            Vector2Int v = UiZoom.Virtual(width, height);
            int W = v.x, H = v.y, n = HudLogLinesFor(width, height);
            var d = new Dictionary<string, RectInt>(System.StringComparer.Ordinal);
            d[UiNames.HudBoss] = new RectInt((W - 200) / 2, 4, 200, 20);
            d[UiNames.HudFloor] = new RectInt(W - 48, 4, 44, 16);
            d[UiNames.HudTime] = new RectInt(W - 48, 22, 44, 8);
            d[UiNames.HudGuide] = new RectInt(4, 28, 200, Mathf.Max(0, H - 134 - 9 * n));
            d[UiNames.HudLog] = new RectInt(4, H - 102 - 9 * n, 220, 9 * n);
            d[UiNames.HudParty] = new RectInt(4, H - 98, 112, 94);
            for (int i = 0; i < 3; i++) d[UiNames.HudMember(i)] = new RectInt(4, H - 98 + 28 * i, 112, 26);
            d[UiNames.HudLight] = new RectInt(4, H - 14, 112, 10);
            d[UiNames.HudMode] = new RectInt(4 + 102, H - 14, 10, 10);
            d[UiNames.HudExp] = new RectInt(4 + 26, H - 98 + 14, 64, 2);
            d[UiNames.HudBusy] = new RectInt(120, H - 15, 80, 10);
            d[UiNames.HudBar] = new RectInt(W - 194, H - 28, 190, 24);
            d[UiNames.HudMoves] = new RectInt(W - 194, H - 28, 76, 24);
            for (int s = 1; s <= 3; s++) d[UiNames.HudMove(s)] = new RectInt(W - 194 + 26 * (s - 1), H - 28, 24, 24);
            for (int i = 0; i < HudButtons.Count; i++) d[HudButtons[i]] = new RectInt(W - 112 + 22 * i, H - 26, 20, 20);
            d[UiNames.HudTags] = new RectInt(W - 30, H - 150, 26, 118);
            for (int k = 0; k < HudTagOrder.Count; k++) d[HudTagOrder[k]] = TagSlotUp(width, height, k);
            return new ReadOnlyDictionary<string, RectInt>(d);
        }

        /// <summary>P-57: the k-th visible tag from the bottom (k = 0..4) in up: (W − 30, H − 54 − 24k, 26, 22).</summary>
        public static RectInt TagSlotUp(int width, int height, int k)
        {
            Vector2Int v = UiZoom.Virtual(width, height);
            return new RectInt(v.x - 30, v.y - 54 - 24 * k, 26, 22);
        }

        /// <summary>HUD name → rectangle in screen pixels: <see cref="HudUp"/> × U (P-50 AC-02: every value a multiple of U).</summary>
        public static IReadOnlyDictionary<string, Rect> Hud(int width, int height)
        {
            int u = UiZoom.U(width, height);
            var d = new Dictionary<string, Rect>(System.StringComparer.Ordinal);
            foreach (KeyValuePair<string, RectInt> kv in HudUp(width, height)) d[kv.Key] = ToScreen(kv.Value, u);
            return new ReadOnlyDictionary<string, Rect>(d);
        }

        /// <summary>An up rectangle × U.</summary>
        public static Rect ToScreen(RectInt up, int u) => new Rect(up.x * u, up.y * u, up.width * u, up.height * u);

        /// <summary>(x, y, w, h) up × U.</summary>
        public static Rect Up(int x, int y, int w, int h, int u) => new Rect(x * u, y * u, w * u, h * u);

        /// <summary>P-60 footprint: the summed area (up²) of the opaque chrome rectangles — boss row, floor, time, party, skills + toolbar,
        /// tag column — over the virtual screen area.</summary>
        public static float HudFootprint(int width, int height)
        {
            IReadOnlyDictionary<string, RectInt> r = HudUp(width, height);
            string[] opaque = { UiNames.HudBoss, UiNames.HudFloor, UiNames.HudTime, UiNames.HudParty, UiNames.HudBar, UiNames.HudTags };
            long sum = 0;
            foreach (string n in opaque) sum += (long)r[n].width * r[n].height;
            Vector2Int v = UiZoom.Virtual(width, height);
            return sum / (float)Mathf.Max(1, v.x * v.y);
        }

        /// <summary>
        /// The P-60 board safe area (IC-21a, SPIRITDEPTHS-058): now <see cref="UiZoom.BoardSafeArea"/> — one rectangle (0, 28, W − 34,
        /// H − 60) up in screen pixels. Kept so the old callers (<c>InfoTooltipLayer</c>, tests) need no change; P-60 allows the log and
        /// party panels to overlap it.
        /// </summary>
        public static Rect BoardSafeArea(int width, int height) => SpiritDepths.Runtime.Systems.UiZoom.BoardSafeArea(width, height);

        /// <summary>Title screen: backdrop, logo, sub title, notice line, button column (continue and delete-save share the first
        /// slot — never shown together), records panel on the right, footer.</summary>
        public static IReadOnlyDictionary<string, Rect> Title(int width, int height)
        {
            var u = new LegacyUnits(width, height);
            var d = new Dictionary<string, Rect>(System.StringComparer.Ordinal);
            int w = u.W, h = u.H;
            int m = u.P(16);
            d[UiNames.ScreenTitle] = new Rect(0, 0, w, h);
            int logoW = u.P(640), logoH = u.P(80), logoY = Mathf.RoundToInt(h * 0.14f);
            d[UiNames.TitleLogo] = new Rect((w - logoW) / 2, logoY, logoW, logoH);
            int subH = u.P(30);
            d[UiNames.TitleSub] = new Rect((w - logoW) / 2, logoY + logoH, logoW, subH);

            int bw = u.P(300), bh = u.P(46), gap = u.P(10);
            int colX = (w - bw) / 2, top = Mathf.RoundToInt(h * 0.42f);
            int msgW = u.P(640), msgH = u.P(28);
            d[UiNames.TitleMessage] = new Rect((w - msgW) / 2, top - msgH - gap, msgW, msgH);
            d[UiNames.BtnContinue] = new Rect(colX, top, bw, bh);
            d[UiNames.BtnDeleteSave] = new Rect(colX, top, bw, bh);
            d[UiNames.BtnNewRun] = new Rect(colX, top + (bh + gap), bw, bh);
            d[UiNames.BtnRecords] = new Rect(colX, top + 2 * (bh + gap), bw, bh);
            d[UiNames.BtnSettings] = new Rect(colX, top + 3 * (bh + gap), bw, bh);

            int fh = u.P(26), footerY = h - m - fh;
            int rw = u.P(400);
            int rh = Mathf.Max(u.P(120), Mathf.Min(u.P(380), footerY - gap - top));
            d[UiNames.TitleRecords] = new Rect(w - m - rw, top, rw, rh);

            d[UiNames.TitleFooter] = new Rect(m, footerY, w - 2 * m, fh);
            return new ReadOnlyDictionary<string, Rect>(d);
        }

        /// <summary>Starter selection: backdrop, heading, three cards side by side (each with its choose button at the bottom),
        /// back button bottom-left, new-run confirm modal with its buttons (P14 addition to the IC-18 layout functions).</summary>
        public static IReadOnlyDictionary<string, Rect> Starter(int width, int height)
        {
            var u = new LegacyUnits(width, height);
            var d = new Dictionary<string, Rect>(System.StringComparer.Ordinal);
            int w = u.W, h = u.H;
            int m = u.P(16);
            d[UiNames.ScreenStarter] = new Rect(0, 0, w, h);
            int headW = u.P(760), headH = u.P(44), headY = u.P(40);
            d[UiNames.StarterHeading] = new Rect((w - headW) / 2, headY, headW, headH);
            int cw = u.P(340), ch = u.P(400), gap = u.P(24);
            int total = 3 * cw + 2 * gap;
            int x0 = (w - total) / 2, cy = headY + headH + u.P(30);
            int bh = u.P(46), inset = u.P(20);
            for (int i = 0; i < 3; i++)
            {
                int cx = x0 + i * (cw + gap);
                d[UiNames.StarterCard(i)] = new Rect(cx, cy, cw, ch);
                d[UiNames.BtnStarter(i)] = new Rect(cx + inset, cy + ch - inset - bh, cw - 2 * inset, bh);
            }
            int backW = u.P(200), backH = u.P(44);
            d[UiNames.BtnStarterBack] = new Rect(m, h - m - backH, backW, backH);

            // New-run confirm (a resumable save exists and a starter was picked, review 016 R-1).
            int mw = u.P(600), mh = u.P(220);
            int mx = (w - mw) / 2, my = (h - mh) / 2;
            d[UiNames.ModalNewRun] = new Rect(mx, my, mw, mh);
            int mbw = u.P(200), mbh = u.P(44), mbGap = u.P(24);
            int mby = my + mh - u.P(20) - mbh;
            int mbx = mx + (mw - 2 * mbw - mbGap) / 2;
            d[UiNames.BtnNewRunOk] = new Rect(mbx, mby, mbw, mbh);
            d[UiNames.BtnNewRunCancel] = new Rect(mbx + mbw + mbGap, mby, mbw, mbh);
            return new ReadOnlyDictionary<string, Rect>(d);
        }

        /// <summary>
        /// Result screen (P-23 layout, 062 — 480 × 360 up frame, <see cref="UiZoom"/>): backdrop = the whole screen, the card 280 × 184 up
        /// (x 100–380, y 140–324), its title "모험 기록" centred at y 152, the seven F-001 lines (outcome first) 12 up high centred at
        /// y 170 + 12i, two 96 × 20 up buttons 8 up apart at y 294–314.
        /// </summary>
        public static IReadOnlyDictionary<string, Rect> Result(int width, int height)
        {
            var d = new Dictionary<string, Rect>(System.StringComparer.Ordinal);
            int u = UiZoom.U(width, height);
            Vector2Int o = UiZoom.FrameOrigin(width, height);
            Rect F(float x, float y, float w, float h) => new Rect((o.x + x) * u, (o.y + y) * u, w * u, h * u);
            d[UiNames.ScreenResult] = new Rect(0, 0, width, height);
            d[UiNames.ResultPanel] = F(100f, 140f, 280f, 184f);
            d[UiNames.ResultHeading] = F(108f, 146f, 264f, 12f);
            string[] lines = { UiNames.ResultOutcome, UiNames.ResultFloor, UiNames.ResultHero, UiNames.ResultTime, UiNames.ResultAlly, UiNames.ResultCause, UiNames.ResultSeed };
            for (int i = 0; i < lines.Length; i++) d[lines[i]] = F(108f, 164f + 12f * i, 264f, 12f);
            d[UiNames.BtnRetry] = F(140f, 294f, 96f, 20f);
            d[UiNames.BtnTitle] = F(244f, 294f, 96f, 20f);
            return new ReadOnlyDictionary<string, Rect>(d);
        }

        /// <summary>
        /// Victory screen (P-25 layout, 062): the record board 300 × 96 up (x 90–390, y 214–310), its six lines (party, records 1–4, wins)
        /// centred at y 226 / 240 / 252 / 264 / 276 / 294, the two buttons at y 318–338 (names as on the result screen).
        /// </summary>
        public static IReadOnlyDictionary<string, Rect> Victory(int width, int height)
        {
            var d = new Dictionary<string, Rect>(System.StringComparer.Ordinal);
            int u = UiZoom.U(width, height);
            Vector2Int o = UiZoom.FrameOrigin(width, height);
            Rect F(float x, float y, float w, float h) => new Rect((o.x + x) * u, (o.y + y) * u, w * u, h * u);
            d[UiNames.ScreenVictory] = new Rect(0, 0, width, height);
            d[UiNames.VictoryBoard] = F(90f, 214f, 300f, 96f);
            float[] ys = { 226f, 240f, 252f, 264f, 276f, 294f };
            for (int i = 0; i < ys.Length; i++) d[UiNames.VictoryLine + i] = F(98f, ys[i] - 6f, 284f, 12f);
            d[UiNames.BtnRetry] = F(140f, 318f, 96f, 20f);
            d[UiNames.BtnTitle] = F(244f, 318f, 96f, 20f);
            return new ReadOnlyDictionary<string, Rect>(d);
        }

        /// <summary>Full log window (L key, 100 lines): centred panel and its close button (P14 addition; 067: whole up, 420 up wide at
        /// most, 20 up from the top and bottom).</summary>
        public static IReadOnlyDictionary<string, Rect> LogFull(int width, int height)
        {
            int u = UiZoom.U(width, height);
            Vector2Int v = UiZoom.Virtual(width, height);
            var d = new Dictionary<string, Rect>(System.StringComparer.Ordinal);
            int pw = Mathf.Min(420, v.x - 16), ph = Mathf.Max(60, v.y - 40);
            int px = (v.x - pw) / 2, py = (v.y - ph) / 2;
            d[UiNames.LogFull] = Up(px, py, pw, ph, u);
            int bw = 80, bh = 18, inset = 7;
            d[UiNames.BtnLogClose] = Up(px + pw - inset - bw, py + ph - inset - bh, bw, bh, u);
            return new ReadOnlyDictionary<string, Rect>(d);
        }

        /// <summary>Vertical padding (pixels, top and bottom) of the full-log body style.</summary>
        public const int LogBodyPadding = 4;

        /// <summary>
        /// Conservative text line height of the full log window (its page = lines that fit in the body): 24 reference px = 1.5 ×
        /// the 16 px base font — above the ~1.34 em line height of Malgun Gothic (KoreanFont's first choice), so a full page never
        /// overflows (review 016 R-4). The real GUIStyle line height is only known inside OnGUI.
        /// </summary>
        public static int LogLineHeight(int width, int height) => 12 * UiZoom.U(width, height);

        /// <summary>067: an old 1280×720 reference length as whole up × U: max(1, round(ref / 2)) × U (screen pixels, a multiple of U).</summary>
        public static int Px(int reference, int width, int height)
        {
            int up = Mathf.Max(1, Mathf.RoundToInt(reference / 2f));
            return up * UiZoom.U(width, height);
        }

        /// <summary>The old continuous scale max(0.75, min(w/1280, h/720)) — only the title and starter screens (068 replaces them).</summary>
        private readonly struct LegacyUnits
        {
            private readonly float _k;

            public LegacyUnits(int width, int height)
            {
                W = Mathf.Max(1, width);
                H = Mathf.Max(1, height);
                _k = width <= 0 || height <= 0 ? 0.75f : Mathf.Max(0.75f, Mathf.Min(width / 1280f, height / 720f));
            }

            public int W { get; }

            public int H { get; }

            /// <summary>Reference pixels → screen pixels (rounded, at least 1).</summary>
            public int P(int reference) => Mathf.Max(1, Mathf.RoundToInt(reference * _k));
        }
    }
}
