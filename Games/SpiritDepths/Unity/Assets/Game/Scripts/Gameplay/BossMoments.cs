using System;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// P-24 / P-26 boss moments that are not board work (IC-21i, 062). On a boss clip's <c>ClipStarted</c> (also a clip FinishAll skips
    /// — that frame is its 0 s, P-22 "건너뛴 클립"): wake → <c>bgm_boss</c> FadeIn 0.50; phase 2 → a screen white flash (peak 0.40, fade
    /// 0.50) and on the final boss's floor a crossfade to <c>bgm_boss_finale</c>; defeat → a screen white flash (0.50 / 0.60), music
    /// FadeOut 3.0 and — when the step does not end the run — the region music scheduled FadeIn 2.0 at +4.30 (P-24 AC-03). On <c>StepFinished</c> the
    /// step's boss banner is queued (<see cref="BossBanners.For"/>, P-22 AC-01).
    /// </summary>
    public sealed class BossMoments
    {
        public const float WakeFadeIn = 0.50f, DefeatFadeOut = 3.0f, RegionFadeIn = 2.0f;
        public const double RegionDelay = 4.30;
        public const float PhaseFlash = 0.40f, PhaseFlashFade = 0.50f, DefeatFlash = 0.50f, DefeatFlashFade = 0.60f;

        private readonly AppServices _s;
        private StepResult _step;

        public BossMoments(AppServices services)
        {
            _s = services ?? throw new ArgumentNullException(nameof(services));
            if (_s.Player == null) return;
            _s.Player.StepStarted += OnStepStarted;
            _s.Player.ClipStarted += OnClipStarted;
            _s.Player.StepFinished += OnStepFinished;
        }

        public void Detach()
        {
            if (_s.Player == null) return;
            _s.Player.StepStarted -= OnStepStarted;
            _s.Player.ClipStarted -= OnClipStarted;
            _s.Player.StepFinished -= OnStepFinished;
        }

        private World World => _s.Host?.Session?.World;

        private void OnStepStarted(StepResult r) => _step = r;

        private void OnClipStarted(Clip c)
        {
            MusicDirector music = _s.Sound?.Music;
            World w = World;
            switch (c.Kind)
            {
                case "boss_wake":
                    music?.Request(_s.Content?.BossMusicId ?? "bgm_boss", MusicCue.FadeIn(WakeFadeIn));
                    break;
                case "boss_phase":
                    _s.Flash?.Flash(FxColors.White, PhaseFlash, PhaseFlashFade);
                    if (IsFinalFloor(w)) music?.Request(MusicDirector.FinaleTrack, MusicCue.Crossfade());
                    break;
                case "boss_defeat":
                    _s.Flash?.Flash(FxColors.White, DefeatFlash, DefeatFlashFade);
                    if (music == null) break;
                    music.Stop(DefeatFadeOut);
                    if (!EndsRun(_step))
                    {
                        string region = MusicDirector.RegionRequest(w, _s.Content, false, false);
                        if (region != null) music.Schedule(region, MusicCue.FadeIn(RegionFadeIn), RegionDelay);
                    }
                    break;
            }
        }

        private void OnStepFinished(StepResult r)
        {
            BannerSpec spec = BossBanners.For(r, World, _s.Content);
            if (spec != null) _s.Banner?.QueueBoss(spec);
        }

        /// <summary>The last floor of the content (floor 10 — the final boss, P-24 "10층").</summary>
        public static bool IsFinalFloor(World w)
        {
            if (w?.Floor == null) return false;
            int max = 0;
            foreach (var region in w.Content.Regions)
            {
                foreach (int f in region.Floors) max = Math.Max(max, f);
            }
            return w.Floor.Number >= max && max > 0;
        }

        /// <summary>The step ends the run (victory or defeat): no region music is scheduled (review 062 R-2).</summary>
        private static bool EndsRun(StepResult r)
        {
            if (r == null) return false;
            foreach (GameEvent e in r.Events)
            {
                if (e is RunEndedEvent) return true;
            }
            return false;
        }
    }
}
