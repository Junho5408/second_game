using System.Collections.Generic;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>
    /// P-22 banners (IC-21b, 062): Order 600 (above the toasts 500, below the screen flash 700 and the fader 890). AppServices.Banner;
    /// ticked in frame step 2.
    /// <para>One big banner at a time: a new one (another step) fades the previous one out over 0.20 s. <see cref="QueueBoss"/> (the
    /// step's playback ended — BossMoments) starts on the next <see cref="Tick"/> at 0 s (that frame's dt is not added);
    /// <see cref="Show"/> (stage banners — TransitionDirector) starts now. Small notify banners queue and start when the one before has
    /// gone. Alpha: in OutQuad with the colour going from the tint to its own colour on the same curve, small lines 0.10 s later; out
    /// Linear, all lines together.</para>
    /// <para><see cref="HoldsChoice"/> keeps a step's choice window shut while a boss banner is queued or shown — still true on the frame
    /// it ended, false from the next Tick (P-22 AC-05); <see cref="EndNow"/> (window-opening input, after FinishAll) drops boss banners
    /// (not stage banners or small notifies) at once and cancels a queued one.</para>
    /// <para>Drawing: IMGUI labels with the 1 up outline and a 1 up shadow (#000000, 0.5). IMGUI text has no gradient fill, so the big
    /// line's top → bottom gradient is drawn in two bands (review 062 W-2): the line in <see cref="BannerSpec.TitleTop"/>, and over
    /// its lower half (<see cref="UiItem.Clip"/>) the same line in <see cref="BannerSpec.TitleBottom"/> (<see cref="TitleBottomName"/>).
    /// A smooth gradient waits for 067's pixel text.</para>
    /// </summary>
    public sealed class Banner : IUiLayer
    {
        public const int LayerOrder = 600;

        /// <summary>P-22: a replaced big banner fades out over 0.20 s.</summary>
        public const float ReplaceOutSeconds = 0.20f;

        /// <summary>P-22: boss banner big line centre = 30 % of the screen height, small notify = 62 %.</summary>
        public const float BigCentre = 0.30f, NotifyCentre = 0.62f;

        /// <summary>P-22 sizes (up): big line 16, small lines 8 (first 18 below the big line's centre, then every 14), notify 10.</summary>
        public const int BigUp = 16, LineUp = 8, FirstLineUp = 18, LineGapUp = 14, NotifyUp = 10;

        public const string TitleName = "banner-title", LineName = "banner-line-", NotifyName = "banner-notify", ShadowSuffix = "-shadow";

        /// <summary>The big line's lower band (<see cref="BannerSpec.TitleBottom"/>, clipped to the lower half of the line).</summary>
        public const string TitleBottomName = "banner-title-bottom";

        private static readonly Color32 ShadowColor = new Color32(0, 0, 0, 255);

        private Inst _big, _old, _small;
        private BannerSpec _queued;
        private readonly Queue<BannerSpec> _smallQueue = new Queue<BannerSpec>();
        private bool _endedLatch;

        public int Order => LayerOrder;

        public bool Visible => _big != null || _old != null || _small != null;

        /// <summary>A big banner is up.</summary>
        public bool Showing => _big != null;

        /// <summary>The big banner's kind ("boss_wake", "boss_phase", "boss_defeat", "boss_final", …); none → null.</summary>
        public string Kind => _big?.Spec.Kind;

        /// <summary>Seconds into the big banner; none → 0.</summary>
        public float Elapsed => _big != null ? _big.Elapsed : 0f;

        /// <summary>The big banner is a stage banner (bellcrab defeat): no input (P-22, F-029 AC-09).</summary>
        public bool BlocksInput => _big != null && _big.Spec.Stage;

        /// <summary>A boss banner is queued or up, or ended on this frame (see class remarks).</summary>
        public bool HoldsChoice => _queued != null || (_big != null && !_big.Spec.Stage && !_big.Spec.Small) || _endedLatch;

        /// <summary>062 (tests): a boss banner waits for the next Tick.</summary>
        public bool Queued => _queued != null;

        /// <summary>The visible lines now (old fading banner, big banner, small notify), top first.</summary>
        public IReadOnlyList<BannerLine> Lines
        {
            get
            {
                var list = new List<BannerLine>();
                AddLines(list, _old);
                AddLines(list, _big);
                AddLines(list, _small);
                return list;
            }
        }

        /// <summary>The next Tick starts this boss banner at 0 s (a shown big banner then fades out over 0.20 s).</summary>
        public void QueueBoss(BannerSpec spec)
        {
            if (spec != null) _queued = spec;
        }

        /// <summary>Starts a big banner now (0 s; the next Tick adds its dt).</summary>
        public void Show(BannerSpec spec)
        {
            if (spec == null) return;
            if (spec.Small)
            {
                Notify(spec);
                return;
            }
            StartBig(spec);
        }

        /// <summary>A small notify banner: now when none is up, else after the queued ones.</summary>
        public void Notify(BannerSpec small)
        {
            if (small == null) return;
            if (_small == null) _small = new Inst(small);
            else _smallQueue.Enqueue(small);
        }

        /// <summary>Boss banners only: gone this frame (no fade) and a queued one cancelled; stage banners and notifies stay.</summary>
        public void EndNow()
        {
            if (_big != null && !_big.Spec.Stage) _big = null;
            if (_old != null && !_old.Spec.Stage) _old = null;
            _queued = null;
            _endedLatch = false;
        }

        /// <summary>Screen change: everything goes.</summary>
        public void Clear()
        {
            _big = null;
            _old = null;
            _small = null;
            _queued = null;
            _smallQueue.Clear();
            _endedLatch = false;
        }

        /// <summary>Frame step 2.</summary>
        public void Tick(float dt)
        {
            if (dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) dt = 0f;
            _endedLatch = false;
            if (_old != null)
            {
                _old.FadeT += dt;
                if (_old.FadeT + 1e-4f >= ReplaceOutSeconds) _old = null;
            }
            if (_queued != null)
            {
                BannerSpec spec = _queued;
                _queued = null;
                StartBig(spec);
            }
            else if (_big != null)
            {
                _big.Elapsed += dt;
                if (_big.Elapsed + 1e-4f >= _big.Spec.Total)
                {
                    if (!_big.Spec.Stage) _endedLatch = true;
                    _big = null;
                }
            }
            if (_small != null)
            {
                _small.Elapsed += dt;
                if (_small.Elapsed + 1e-4f >= _small.Spec.Total) _small = null;
            }
            if (_small == null && _smallQueue.Count > 0) _small = new Inst(_smallQueue.Dequeue());
        }

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            int u = UiZoom.U(screenWidth, screenHeight);
            BuildBig(_old, "-old", screenWidth, screenHeight, u, into);
            BuildBig(_big, string.Empty, screenWidth, screenHeight, u, into);
            if (_small != null)
            {
                float a = LineAlpha(_small, true);
                if (a > 0f)
                {
                    float cy = screenHeight * NotifyCentre;
                    AddText(into, NotifyName, _small.Spec.Lines != null && _small.Spec.Lines.Count > 0 ? _small.Spec.Lines[0] : string.Empty,
                        screenWidth, cy, NotifyUp * u, u, LineColor(_small, true), a);
                }
            }
        }

        // ------------------------------------------------------------------ model

        /// <summary>The big line's alpha at <paramref name="t"/> s of <paramref name="spec"/> (P-22).</summary>
        public static float TitleAlpha(BannerSpec spec, float t) => spec == null ? 0f : InAlpha(spec, t) * OutFactor(spec, t);

        /// <summary>A small line's alpha at <paramref name="t"/> s (starts 0.10 s later, goes out with the big line).</summary>
        public static float SmallAlpha(BannerSpec spec, float t) =>
            spec == null ? 0f : InAlpha(spec, spec.Small ? t : t - BannerSpec.SmallLineDelay) * OutFactor(spec, t);

        private static float InAlpha(BannerSpec spec, float t)
        {
            if (t < 0f) return 0f;
            if (spec.In <= 0f) return 1f;
            return Ease.Apply(EaseKind.OutQuad, t / spec.In);
        }

        private static float OutFactor(BannerSpec spec, float t)
        {
            float outStart = spec.In + spec.Hold;
            if (t < outStart) return 1f;
            if (spec.Out <= 0f || t >= spec.Total) return 0f;
            return 1f - (t - outStart) / spec.Out;
        }

        private void StartBig(BannerSpec spec)
        {
            if (_big != null)
            {
                _old = _big;
                _old.FadeFrom = TitleAlpha(_old.Spec, _old.Elapsed);
                _old.FadeT = 0f;
                _old.Fading = true;
            }
            _big = new Inst(spec);
        }

        private static float LineAlpha(Inst i, bool small)
        {
            if (i.Fading) return i.FadeFrom * Mathf.Clamp01(1f - i.FadeT / ReplaceOutSeconds);
            return small ? SmallAlpha(i.Spec, i.Elapsed) : TitleAlpha(i.Spec, i.Elapsed);
        }

        private static Color32 LineColor(Inst i, bool small, bool bottom = false)
        {
            Color32 own = small ? i.Spec.LineColor : bottom ? i.Spec.TitleBottom : i.Spec.TitleTop;
            if (i.Spec.Small || i.Fading) return own;
            float t = small ? i.Elapsed - BannerSpec.SmallLineDelay : i.Elapsed;
            float k = InAlpha(i.Spec, t);
            return Color32.Lerp(i.Spec.Tint, own, k);
        }

        private static void AddLines(List<BannerLine> list, Inst i)
        {
            if (i == null) return;
            if (i.Spec.Small)
            {
                float a = LineAlpha(i, true);
                if (a > 0f && i.Spec.Lines != null && i.Spec.Lines.Count > 0) list.Add(new BannerLine(i.Spec.Lines[0], a, LineColor(i, true), false, i.Spec.Kind));
                return;
            }
            float ta = LineAlpha(i, false);
            if (ta > 0f && !string.IsNullOrEmpty(i.Spec.Title)) list.Add(new BannerLine(i.Spec.Title, ta, LineColor(i, false), true, i.Spec.Kind));
            if (i.Spec.Lines == null) return;
            float sa = LineAlpha(i, true);
            if (sa <= 0f) return;
            foreach (string line in i.Spec.Lines) list.Add(new BannerLine(line, sa, LineColor(i, true), false, i.Spec.Kind));
        }

        private static void BuildBig(Inst i, string suffix, int w, int h, int u, IList<UiItem> into)
        {
            if (i == null) return;
            float cy = h * BigCentre;
            float ta = LineAlpha(i, false);
            if (ta > 0f && !string.IsNullOrEmpty(i.Spec.Title))
            {
                int px = BigUp * u;
                AddText(into, TitleName + suffix, i.Spec.Title, w, cy, px, u, LineColor(i, false), ta);
                into.Add(new UiItem
                {
                    Name = TitleBottomName + suffix,
                    Kind = UiItemKind.Label,
                    Rect = new Rect(0f, cy - px, w, 2f * px),
                    Clip = new Rect(0f, cy, w, px),
                    Text = i.Spec.Title,
                    Style = UiStylesCentered,
                    FontPx = px,
                    TextColor = LineColor(i, false, true),
                    Outline = true,
                    Alpha = ta,
                    ClickThrough = true,
                });
            }
            if (i.Spec.Lines == null) return;
            float sa = LineAlpha(i, true);
            if (sa <= 0f) return;
            for (int k = 0; k < i.Spec.Lines.Count; k++)
            {
                float y = cy + (FirstLineUp + LineGapUp * k) * u;
                AddText(into, LineName + k + suffix, i.Spec.Lines[k], w, y, LineUp * u, u, LineColor(i, true), sa);
            }
        }

        /// <summary>One P-22 line (shadow 1 up below at alpha 0.5 × alpha, outlined label) across the screen width, centred at
        /// <paramref name="centreY"/> (GUI px). Also the P-23 defeat lines and the P-25 title (062).</summary>
        internal static void AddText(IList<UiItem> into, string name, string text, int w, float centreY, int px, int u, Color32 color, float alpha)
        {
            into.Add(new UiItem
            {
                Name = name + ShadowSuffix,
                Kind = UiItemKind.Label,
                Rect = new Rect(0f, centreY - px + u, w, 2f * px),
                Text = text,
                Style = UiStylesCentered,
                FontPx = px,
                TextColor = ShadowColor,
                Alpha = 0.5f * alpha,
                ClickThrough = true,
            });
            into.Add(new UiItem
            {
                Name = name,
                Kind = UiItemKind.Label,
                Rect = new Rect(0f, centreY - px, w, 2f * px),
                Text = text,
                Style = UiStylesCentered,
                FontPx = px,
                TextColor = color,
                Outline = true,
                Alpha = alpha,
                ClickThrough = true,
            });
        }

        private const int UiStylesCentered = UiItem.CenteredLabelStyle;

        private sealed class Inst
        {
            public readonly BannerSpec Spec;
            public float Elapsed;
            public bool Fading;
            public float FadeFrom, FadeT;

            public Inst(BannerSpec spec)
            {
                Spec = spec;
            }
        }
    }
}
