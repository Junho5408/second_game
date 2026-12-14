using System.Collections.Generic;
using System.Collections.ObjectModel;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Pure layout functions of the IMGUI screens (IC-18, AD-25, F-024 AC-02): name → screen rectangle (pixels, top-left origin)
    /// for a <c>width</c>×<c>height</c> screen. No frame, no <c>Screen</c>, no OnGUI — PlayMode tests call them at any size, and the
    /// layers draw exactly these rectangles (the HUD layer uses <see cref="Hud"/> as is; sub-items such as a member's HP bar are
    /// placed inside their named parent).
    /// <para>Scale (ARCHITECTURE §9): <see cref="Scale"/> = max(0.75, min(w/1280, h/720)) — the same formula as
    /// <c>UiRoot.Scale</c>. Every length is a 1280×720 reference length × scale, rounded to whole pixels; children are computed
    /// from their parent's rounded values, so a child is always inside its parent.</para>
    /// <para>HUD (F-024): top-left party panel (hero + 2 allies) with the light gauge and the experience bar under it, top-right
    /// floor/region and time, top-centre boss bar slot (P15), bottom-centre bar (moves 1–3, party mode, bottom-bar buttons), the
    /// 4-line log above the bar on the left. Anchored to the screen edges, so on 16:10 and 4:3 the bottom and right groups really
    /// move.</para>
    /// </summary>
    public static class UiLayout
    {
        public const int RefWidth = 1280, RefHeight = 720;
        public const float MinScale = 0.75f;

        /// <summary>Lines of the HUD log (F-024 "로그 최근 4줄").</summary>
        public const int HudLogLines = 4;

        /// <summary>Bottom-bar buttons, left to right (children of <c>hud-bar</c>).</summary>
        public static readonly IReadOnlyList<string> HudButtons = new ReadOnlyCollection<string>(new[]
        {
            UiNames.HudBtnWait, UiNames.HudBtnRest, UiNames.HudBtnSearch, UiNames.HudBtnBag, UiNames.HudBtnMenu,
        });

        /// <summary>Reference width of one bottom-bar button (<see cref="HudButtons"/>).</summary>
        public const int BarButtonWidth = 84;

        /// <summary>Reference gap between the HUD panels and <see cref="BoardSafeArea"/>.</summary>
        public const int SafeAreaGap = 8;

        /// <summary>max(0.75, min(w/1280, h/720)); a non-positive size → 0.75 (identical to UiRoot.Scale).</summary>
        public static float Scale(int width, int height)
        {
            if (width <= 0 || height <= 0) return MinScale;
            return Mathf.Max(MinScale, Mathf.Min(width / (float)RefWidth, height / (float)RefHeight));
        }

        /// <summary>
        /// Parent of a HUD item: <c>hud-member-*</c> → <c>hud-party</c>, <c>hud-move-*</c> → <c>hud-moves</c>,
        /// <c>hud-moves</c>·<c>hud-mode</c>·<c>hud-btn-*</c> → <c>hud-bar</c>; anything else (top level) → null.
        /// </summary>
        public static string ParentOf(string name)
        {
            if (name == null) return null;
            if (name.StartsWith(UiNames.HudMemberPrefix, System.StringComparison.Ordinal)) return UiNames.HudParty;
            if (name.StartsWith(UiNames.HudMovePrefix, System.StringComparison.Ordinal)) return UiNames.HudMoves;
            if (name == UiNames.HudMoves || name == UiNames.HudMode) return UiNames.HudBar;
            if (name.StartsWith(UiNames.HudButtonPrefix, System.StringComparison.Ordinal)) return UiNames.HudBar;
            return null;
        }

        /// <summary>HUD name → rectangle (the IC-18 <c>hud-*</c> names, incl. the P15 <c>hud-boss</c> slot and the bottom-bar
        /// buttons <see cref="HudButtons"/>).</summary>
        public static IReadOnlyDictionary<string, Rect> Hud(int width, int height)
        {
            var u = new Units(width, height);
            var d = new Dictionary<string, Rect>(System.StringComparer.Ordinal);
            int w = u.W, h = u.H;
            int m = u.P(8), pad = u.P(6), small = u.P(4);

            // Left column: party (3 member cards), light gauge, experience bar.
            int partyW = u.P(300), memberH = u.P(64);
            int partyH = 3 * memberH + 4 * pad;
            d[UiNames.HudParty] = new Rect(m, m, partyW, partyH);
            for (int i = 0; i < 3; i++)
                d[UiNames.HudMember(i)] = new Rect(m + pad, m + pad + i * (memberH + pad), partyW - 2 * pad, memberH);
            int lightY = m + partyH + pad, lightH = u.P(20);
            d[UiNames.HudLight] = new Rect(m, lightY, partyW, lightH);
            int expY = lightY + lightH + small, expH = u.P(14);
            d[UiNames.HudExp] = new Rect(m, expY, partyW, expH);

            // Right column: floor + region, time.
            int rightW = u.P(260), floorH = u.P(30), timeH = u.P(26);
            d[UiNames.HudFloor] = new Rect(w - m - rightW, m, rightW, floorH);
            d[UiNames.HudTime] = new Rect(w - m - rightW, m + floorH + small, rightW, timeH);

            // Top centre: boss bar slot (P15 draws it).
            int bossW = u.P(420), bossH = u.P(30);
            d[UiNames.HudBoss] = new Rect((w - bossW) / 2, m, bossW, bossH);

            // Bottom bar: [moves 1-3][mode][buttons].
            // 66: at 1024×720 (scale 0.8) a move slot is 37 px tall — room for its two text lines (review 016 W-5).
            int barH = u.P(66), inner = barH - 2 * pad;
            int moveW = u.P(150), movesW = 3 * moveW + 4 * small;
            int modeW = u.P(112);
            // 84 (was 76): "기다리기" (4 Hangul ≈ 4 em) + the BarButton padding fits on one line at 1024×720 (SPIRITDEPTHS-028).
            int btnW = u.P(BarButtonWidth), btnsW = HudButtons.Count * btnW + (HudButtons.Count - 1) * small;
            int barW = pad + movesW + pad + modeW + pad + btnsW + pad;
            int barX = (w - barW) / 2, barY = h - m - barH;
            d[UiNames.HudBar] = new Rect(barX, barY, barW, barH);
            int movesX = barX + pad, movesY = barY + pad;
            d[UiNames.HudMoves] = new Rect(movesX, movesY, movesW, inner);
            for (int s = 1; s <= 3; s++)
                d[UiNames.HudMove(s)] = new Rect(movesX + small + (s - 1) * (moveW + small), movesY + small, moveW, inner - 2 * small);
            int modeX = movesX + movesW + pad;
            d[UiNames.HudMode] = new Rect(modeX, movesY, modeW, inner);
            int btnX = modeX + modeW + pad;
            for (int i = 0; i < HudButtons.Count; i++)
                d[HudButtons[i]] = new Rect(btnX + i * (btnW + small), movesY, btnW, inner);

            // Log: bottom-left, above the bar.
            int logW = u.P(560), logH = HudLogLines * u.P(20) + 2 * pad;
            d[UiNames.HudLog] = new Rect(m, barY - pad - logH, logW, logH);
            return new ReadOnlyDictionary<string, Rect>(d);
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
            var u = new Units(width, height);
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
            var u = new Units(width, height);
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

        /// <summary>Full log window (L key, 100 lines): centred panel and its close button (P14 addition).</summary>
        public static IReadOnlyDictionary<string, Rect> LogFull(int width, int height)
        {
            var u = new Units(width, height);
            var d = new Dictionary<string, Rect>(System.StringComparer.Ordinal);
            int w = u.W, h = u.H;
            int pw = Mathf.Min(u.P(820), w - 2 * u.P(16)), ph = h - 2 * u.P(40);
            int px = (w - pw) / 2, py = (h - ph) / 2;
            d[UiNames.LogFull] = new Rect(px, py, pw, ph);
            int bw = u.P(160), bh = u.P(40), inset = u.P(14);
            d[UiNames.BtnLogClose] = new Rect(px + pw - inset - bw, py + ph - inset - bh, bw, bh);
            return new ReadOnlyDictionary<string, Rect>(d);
        }

        /// <summary>Vertical padding (pixels, top and bottom) of the full-log body style.</summary>
        public const int LogBodyPadding = 4;

        /// <summary>
        /// Conservative text line height of the full log window (its page = lines that fit in the body): 24 reference px = 1.5 ×
        /// the 16 px base font — above the ~1.34 em line height of Malgun Gothic (KoreanFont's first choice), so a full page never
        /// overflows (review 016 R-4). The real GUIStyle line height is only known inside OnGUI.
        /// </summary>
        public static int LogLineHeight(int width, int height) => new Units(width, height).P(24);

        /// <summary>A 1280×720 reference length in screen pixels at that size (rounded, ≥ 1) — for sub-items inside named rects.</summary>
        public static int Px(int reference, int width, int height) => new Units(width, height).P(reference);

        /// <summary>Reference-length → pixel conversion at one screen size.</summary>
        private readonly struct Units
        {
            private readonly float _k;

            public Units(int width, int height)
            {
                W = Mathf.Max(1, width);
                H = Mathf.Max(1, height);
                _k = Scale(width, height);
            }

            public int W { get; }

            public int H { get; }

            /// <summary>Reference pixels → screen pixels (rounded, at least 1).</summary>
            public int P(int reference) => Mathf.Max(1, Mathf.RoundToInt(reference * _k));
        }
    }
}
