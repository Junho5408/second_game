using System.Collections.Generic;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Result screen (F-001 AC-11, P-23 — 062), order 100: the curtain #070A12 over the board, the defeat banner (big line, cause line,
    /// encourage line, CONTENT §16.5), the result card (<see cref="UiNames.ResultHeading"/> "모험 기록" and the seven items
    /// <c>result-outcome</c> … <c>result-seed</c>, <see cref="ScreenTexts.ResultLines"/>), then <c>btn-retry</c> ("다시 하기" → starter
    /// selection) and <c>btn-title</c>. Rectangles: <see cref="UiLayout.Result"/>.
    /// <para>P-23 timeline: drawn from the defeat stage's start (<see cref="TransitionDirector.DefeatTime"/>; the card from 2.70 s, the
    /// screen state changes then). An ended run attached directly (continue / tests) shows the end state. The buttons take clicks only
    /// at alpha ≥ 0.9 (4.14 s); before that they are drawn disabled. Game keys do not reach the ended run (InputMapper.AcceptsGameInput).</para>
    /// </summary>
    public sealed class ResultScreen : IUiLayer
    {
        public const string RetryText = "다시 하기";
        public const string TitleText = "타이틀로";
        public const string HeadingText = "모험 기록";

        /// <summary>The curtain keeps the IC-18 backdrop name <c>screen-result</c>.</summary>
        public const string CurtainName = UiNames.ScreenResult, BigName = "defeat-title", CauseName = "defeat-cause", EncourageName = "defeat-encourage";

        private static readonly Color32 CurtainColor = FxColors.Hex(0x070A12), BigColor = FxColors.Hex(0xC8D0E0), BigTint = FxColors.Hex(0x000000),
                                         CauseColor = FxColors.Hex(0xF4F1E8), EncourageColor = FxColors.Hex(0xFFE9A8), HeadingColor = FxColors.Hex(0xFFE9A8);

        private static readonly string[] LineNames =
        {
            UiNames.ResultOutcome, UiNames.ResultFloor, UiNames.ResultHero, UiNames.ResultTime, UiNames.ResultAlly, UiNames.ResultCause, UiNames.ResultSeed,
        };

        private readonly AppServices _s;
        private readonly ScreenFlow _flow;

        public ResultScreen(AppServices services, ScreenFlow flow)
        {
            _s = services;
            _flow = flow;
        }

        public int Order => 100;

        public bool Visible => (_flow.Current == ScreenId.Result || (_s.Transitions != null && _s.Transitions.DefeatActive)) &&
                               _s.Host?.Session != null && _s.ContentErrors.Count == 0;

        /// <summary>Seconds into the P-23 timeline (+∞ = the end state).</summary>
        public float Time => _s.Transitions != null ? _s.Transitions.DefeatTime : float.PositiveInfinity;

        /// <summary>P-23 curtain alpha at <paramref name="t"/>: 0 → 0.60 over 0.40–1.90 s (InOutSine).</summary>
        public static float CurtainAlpha(float t) =>
            TransitionDirector.CurtainAlpha * Ease.Apply(EaseKind.InOutSine, (t - TransitionDirector.CurtainAt) / TransitionDirector.CurtainSeconds);

        /// <summary>Alpha = progress² over <paramref name="seconds"/> from <paramref name="start"/>.</summary>
        public static float Squared(float t, float start, float seconds)
        {
            float p = Mathf.Clamp01((t - start) / seconds);
            return p * p;
        }

        /// <summary>The buttons' alpha at <paramref name="t"/> (P-23: 3.76 s, 0.40 s, progress²).</summary>
        public static float ButtonAlpha(float t) => Squared(t, TransitionDirector.ResultButtonsAt, TransitionDirector.ButtonsSeconds);

        /// <summary>Result line i's alpha at <paramref name="t"/> (2.98 + 0.08 i s, 0.30 s, progress²).</summary>
        public static float LineAlpha(float t, int i) =>
            Squared(t, TransitionDirector.ResultLinesAt + TransitionDirector.ResultLineStep * i, TransitionDirector.ResultLineSeconds);

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            World w = _s.Host.Session.World;
            float t = Time;
            int u = UiZoom.U(screenWidth, screenHeight);
            Vector2Int o = UiZoom.FrameOrigin(screenWidth, screenHeight);
            float curtain = CurtainAlpha(t);
            if (curtain > 0f)
            {
                into.Add(new UiItem
                {
                    Name = CurtainName,
                    Kind = UiItemKind.Icon,
                    Rect = new Rect(0f, 0f, screenWidth, screenHeight),
                    Sprite = _s.Swatches.Solid(CurtainColor),
                    Alpha = curtain,
                    ClickThrough = true,
                });
            }

            // the defeat banner (P-22 defeat colours, tint #000000 → colour with the alpha curve)
            TransitionDirector d = _s.Transitions;
            string cause = d != null && d.CauseLine != null ? d.CauseLine : TransitionDirector.CauseText(null, w);
            string encourage = d != null && d.EncourageLine != null ? d.EncourageLine : TransitionDirector.EncourageText(w);
            float big = Ease.Apply(EaseKind.OutQuad, (t - TransitionDirector.BigLineAt) / TransitionDirector.BigLineSeconds);
            if (big > 0f)
                Banner.AddText(into, BigName, TransitionDirector.DefeatTitle, screenWidth, (o.y + 84f) * u, Banner.BigUp * u, u,
                    Color32.Lerp(BigTint, BigColor, big), big);
            float ca = Ease.Apply(EaseKind.OutQuad, (t - TransitionDirector.CauseAt) / TransitionDirector.SmallLineSeconds);
            if (ca > 0f) Banner.AddText(into, CauseName, cause, screenWidth, (o.y + 102f) * u, Banner.LineUp * u, u, CauseColor, ca);
            float ea = Ease.Apply(EaseKind.OutQuad, (t - TransitionDirector.EncourageAt) / TransitionDirector.SmallLineSeconds);
            if (ea > 0f) Banner.AddText(into, EncourageName, encourage, screenWidth, (o.y + 116f) * u, Banner.LineUp * u, u, EncourageColor, ea);

            if (t + 1e-4f < TransitionDirector.ResultAt) return;
            IReadOnlyDictionary<string, Rect> r = UiLayout.Result(screenWidth, screenHeight);
            string[] lines = ScreenTexts.ResultLines(w);
            UiItem panel = UiItems.Panel(UiNames.ResultPanel, r[UiNames.ResultPanel], null, UiStyles.Modal);
            panel.Alpha = Ease.Apply(EaseKind.OutQuad, (t - TransitionDirector.ResultAt) / TransitionDirector.ResultCardSeconds);
            into.Add(panel);
            int body = UiZoom.FontPx(UiFont.Body, u), title = UiZoom.FontPx(UiFont.Title, u);
            float ha = Squared(t, TransitionDirector.ResultTitleAt, 0.30f);
            if (ha > 0f) into.Add(Label(UiNames.ResultHeading, r[UiNames.ResultHeading], HeadingText, title, HeadingColor, ha));
            for (int i = 0; i < LineNames.Length; i++)
            {
                float a = LineAlpha(t, i);
                if (a <= 0f) continue;
                into.Add(Label(LineNames[i], r[LineNames[i]], lines[i], body, null, a));
            }
            float ba = ButtonAlpha(t);
            if (ba <= 0f) return;
            bool ready = ba + 1e-4f >= 0.9f;
            UiItem retry = UiItems.Button(UiNames.BtnRetry, r[UiNames.BtnRetry], RetryText, UiStyles.Primary, _flow.ShowStarter);
            UiItem toTitle = UiItems.Button(UiNames.BtnTitle, r[UiNames.BtnTitle], TitleText, UiStyles.Default, _flow.ShowTitle);
            retry.Alpha = toTitle.Alpha = ba;
            retry.Enabled = toTitle.Enabled = ready;
            into.Add(retry);
            into.Add(toTitle);
        }

        private static UiItem Label(string name, Rect r, string text, int px, Color32? color, float alpha) => new UiItem
        {
            Name = name,
            Kind = UiItemKind.Label,
            Rect = r,
            Text = text,
            Style = UiStyles.Centered,
            FontPx = px,
            TextColor = color,
            Alpha = alpha,
        };
    }
}
