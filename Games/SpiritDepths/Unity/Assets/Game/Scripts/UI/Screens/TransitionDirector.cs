using System;
using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>P-20 floor card variants.</summary>
    public enum CardVariant
    {
        Normal,
        Boss,
        Region,
        Story,
        Continue,
    }

    /// <summary>
    /// The WP3 stages (IC-21i, 062): the P-20 floor card (+ P-21 arrival pan), the P-23 defeat timeline and the P-25 victory timeline.
    /// It is the EventPlayer's <see cref="IStageClipHost"/> (stage clips "floor", "defeat", "victory") and an IMGUI layer at Order 895
    /// (above the fader: the card, the warm victory cover and the P-27 "저장했어요" toast). Its clock is advanced by
    /// <see cref="Advance"/> in frame step 2 (after the fader, flash and banner); a stage that begins in step 4 of frame N is at
    /// k × dt on frame N + k — the same as the fader it starts. Its <see cref="IStageClipHost.Tick"/> does nothing.
    /// <para><b>Card</b> (time 0 = the fade-out start): fader FadeOut 0.30 → at black (the fader's callback, alpha 1): board sync to
    /// the new floor (entry cards: attach the run) and <c>Sound.Prewarm</c> of the floor's music; card in 0.20 (OutQuad), hold
    /// (0.50 / 1.00 / until "계속"), card out 0.20 (Linear) → fader FadeIn 0.50 + <c>CameraRig.ArrivalPan</c>; the stage is done at the
    /// fade-in start. Sounds: a Descend card <c>sfx_stairs</c> at 0, boss / region / story cards <c>sfx_descend_deep</c> at 0.30
    /// (continue: none). Music (P-26): the schedule is cancelled at 0; region / story / boss / continue cards stop the old track over
    /// 0.60 at 0; region / story cards fade the region music in over 1.00 at the card-out start, continue cards the floor's music.
    /// The story card takes Enter / Space / a left click from 1.60 s (<see cref="HandleInput"/>), records the region
    /// (<c>GameHost.MarkRegionStorySeen</c>) and starts the card out on that frame.</para>
    /// <para><b>Defeat</b> (time 0 = the hero's faint clip start in the run-ending step): music FadeOut 1.50 at 0.30, curtain and HUD
    /// alpha (<c>AppServices.HudAlpha</c>) 0.40–1.90 InOutSine, <c>sfx_run_lost</c> at 0.60, result screen at 2.70 (no fade),
    /// <c>bgm_title</c> FadeIn 2.0 at 3.30; done when the buttons reach alpha 0.9 (4.14). <see cref="ResultScreen"/> draws it.</para>
    /// <para><b>Victory</b> (time 0 = the stage begin, after the boss defeat clip): the stage banner (bellcrab defeat, 2.30 s), warm cover
    /// 1.60–2.40 InQuad, at 2.40 the victory screen (no fade) + <c>bgm_victory</c> FadeIn 1.0 and the cover (1 − t)² over 1.20; done at
    /// 6.68 (buttons alpha 0.9). <see cref="VictoryScreen"/> draws the scene.</para>
    /// </summary>
    public sealed class TransitionDirector : IStageClipHost, IUiLayer
    {
        public const int LayerOrder = 895;

        /// <summary>P-20 times (s).</summary>
        public const float FadeOutSeconds = 0.30f, CardInSeconds = 0.20f, CardOutSeconds = 0.20f, FadeInSeconds = 0.50f,
                           ShortHold = 0.50f, LongHold = 1.00f, StoryBoxAt = 0.80f, StoryBoxSeconds = 0.30f, StoryHintAt = 1.60f,
                           StoryHintSeconds = 0.30f, DotSeconds = 0.25f, CardMusicStop = 0.60f, CardMusicIn = 1.00f;

        /// <summary>P-23 times (s).</summary>
        public const float DefeatMusicAt = 0.30f, DefeatMusicOut = 1.50f, CurtainAt = 0.40f, CurtainSeconds = 1.50f, CurtainAlpha = 0.60f,
                           BigLineAt = 0.60f, BigLineSeconds = 1.20f, CauseAt = 1.40f, EncourageAt = 1.90f, SmallLineSeconds = 0.60f,
                           ResultAt = 2.70f, ResultCardSeconds = 0.20f, ResultTitleAt = 2.90f, ResultLinesAt = 2.98f, ResultLineStep = 0.08f,
                           ResultLineSeconds = 0.30f, TitleMusicAt = 3.30f, TitleMusicIn = 2.0f, ResultButtonsAt = 3.76f, ButtonsSeconds = 0.40f;

        /// <summary>P-25 times (s, from the victory stage begin).</summary>
        public const float CoverAt = 1.60f, CoverInSeconds = 0.80f, VictoryAt = 2.40f, CoverOutSeconds = 1.20f, VictoryMusicIn = 1.0f,
                           VictoryButtonsAt = 6.30f;

        /// <summary>P-27: the save toast's in and out.</summary>
        public const float ToastInSeconds = 0.15f, ToastOutSeconds = 0.20f;

        /// <summary>Buttons take input from alpha 0.9 (P-23 4.14 s, P-25 6.68 s): start + 0.40 × √0.9.</summary>
        public static readonly float ButtonsReadyAfter = ButtonsSeconds * Mathf.Sqrt(0.9f);

        /// <summary>CONTENT §16.3 texts.</summary>
        public const string NewRunProgress = "빛샘을 찾아 내려가는 중", DescendProgress = "{0}층으로 내려가는 중",
                            ContinueProgress = "{0}층으로 돌아가는 중", HintText = "Enter · Space · 클릭: 계속", SaveToastText = "저장했어요";

        /// <summary>CONTENT §16.5 defeat texts.</summary>
        public const string DefeatTitle = "작은 빛이 잠들었어요";

        public const string CardIllust = "card-illust", CardIllustBoss = "card-illust-boss", CardSoul = "card-soul-", CardTitleName = "card-title",
                            CardProgressName = "card-progress", CardSubName = "card-sub", CardStoryBox = "card-story-box", CardStoryLine = "card-story-",
                            CardHintName = "card-hint", CoverName = "victory-cover", ToastName = "toast-saved";

        private static readonly Dictionary<string, string> SubLines = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["moss"] = "흙냄새 섞인 커다란 숨소리가 들려요.",
            ["kiln"] = "금 간 종소리가 바로 아래에서 울려요.",
        };

        private static readonly Dictionary<string, string[]> Stories = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["moss"] = new[]
            {
                "숲의 뿌리 아래, 이끼가 소복한 굴이 있어요.", "예전엔 빛샘의 빛이 이끼마다 맺혀 반짝였대요.", "지금은 물방울 소리만 똑, 똑 울려요.",
                "빛을 잃은 정령들이 날이 서 있으니 조심해요.",
            },
            ["kiln"] = new[]
            {
                "둔덕을 지나자 공기가 훈훈해졌어요.", "옛 대장간의 불씨가 바위 틈마다 깜박이고,", "어디선가 금 간 종이 데엥, 데엥 울려요.",
                "빛샘이 바로 아래예요. 조금만 더 힘내요!",
            },
        };

        /// <summary>P-20 placeholder palettes (top → bottom) per region.</summary>
        private static readonly Dictionary<string, Color32[]> Palettes = new Dictionary<string, Color32[]>(StringComparer.Ordinal)
        {
            ["moss"] = new[] { FxColors.Hex(0x2E4A36), FxColors.Hex(0x0E1A14) },
            ["kiln"] = new[] { FxColors.Hex(0x4A2A1E), FxColors.Hex(0x160C08) },
        };

        private static readonly Color32 TitleColor = FxColors.Hex(0xFFE9A8), TextColor = FxColors.Hex(0xF4F1E8), SubColor = FxColors.Hex(0xFFB8A0),
                                         HintColor = FxColors.Hex(0xA9A3B8), BossTint = FxColors.Hex(0xE0402E), SoulColor = FxColors.Hex(0xE8F4D8),
                                         WarmColor = FxColors.Hex(0xFFF4D6);

        private enum Mode
        {
            None,
            Card,
            Defeat,
            Victory,
        }

        private readonly AppServices _s;
        private readonly ScreenFlow _flow;
        private StepResult _step;
        private Mode _mode;

        // card
        private float _t, _holdEnd;
        private bool _black, _outStarted, _cardDone, _continued, _descend, _newRun, _deepPlayed;
        private string _region;
        private int _floor;
        private Action _atBlack;

        // defeat / victory
        private float _dt, _vt;
        private bool _defeatMusic, _lostPlayed, _resultShown, _titleMusic, _victoryShown;
        private string _cause, _encourage;

        // toast
        private float _toastT = -1f, _toastOutT = -1f;

        public TransitionDirector(AppServices services, ScreenFlow flow)
        {
            _s = services ?? throw new ArgumentNullException(nameof(services));
            _flow = flow;
            if (_s.Player != null)
            {
                _s.Player.StepStarted += r => _step = r;
                _s.Player.ClipStarted += OnClipStarted;
            }
            if (flow != null) flow.Changed += OnScreenChanged;
        }

        // ------------------------------------------------------------------ state (tests)

        public int Order => LayerOrder;

        public bool Visible => (_mode == Mode.Card && CardAlpha > 0f) || CoverAlpha > 0f || ToastAlpha > 0f;

        /// <summary>A floor card runs (until its fade-in has ended).</summary>
        public bool CardActive => _mode == Mode.Card;

        public CardVariant Variant { get; private set; }

        /// <summary>Seconds since the card's fade-out start.</summary>
        public float CardTime => _mode == Mode.Card ? _t : 0f;

        public string CardTitle { get; private set; }

        /// <summary>The progress line with its dots now.</summary>
        public string CardProgress => _cardProgress + Dots;

        /// <summary>The progress line without the dots.</summary>
        public string CardProgressText => _cardProgress;

        private string _cardProgress;

        public string CardSub { get; private set; }

        public IReadOnlyList<string> CardStory { get; private set; } = new string[0];

        /// <summary>"계속" is accepted now (story card, from 1.60 s, not yet continued).</summary>
        public bool AcceptsContinue => _mode == Mode.Card && Variant == CardVariant.Story && !_continued && _t + 1e-4f >= StoryHintAt;

        /// <summary>The card's own alpha (in / hold / out).</summary>
        public float CardAlpha
        {
            get
            {
                if (_mode != Mode.Card || _t < FadeOutSeconds) return 0f;
                if (_t < FadeOutSeconds + CardInSeconds) return Ease.Apply(EaseKind.OutQuad, (_t - FadeOutSeconds) / CardInSeconds);
                if (!_outStarted) return 1f;
                float u = (_t - _holdEnd) / CardOutSeconds;
                return u >= 1f ? 0f : 1f - Mathf.Clamp01(u);
            }
        }

        public string Dots
        {
            get
            {
                if (_mode != Mode.Card || _t < FadeOutSeconds) return ".";
                int n = (int)Mathf.Floor((_t - FadeOutSeconds) / DotSeconds + 1e-4f) % 3;
                return new string('.', n + 1);
            }
        }

        /// <summary>The defeat timeline runs or ran (until a screen change).</summary>
        public bool DefeatActive => _mode == Mode.Defeat;

        /// <summary>Seconds into the defeat timeline; not running → +∞ (the end state — an attached ended run).</summary>
        public float DefeatTime => _mode == Mode.Defeat ? _dt : float.PositiveInfinity;

        public bool VictoryActive => _mode == Mode.Victory;

        /// <summary>Seconds into the victory stage (0 = the bellcrab banner); not running → +∞.</summary>
        public float VictoryTime => _mode == Mode.Victory ? _vt : float.PositiveInfinity;

        /// <summary>The defeat banner's cause and encourage lines (CONTENT §16.5).</summary>
        public string CauseLine => _cause;

        public string EncourageLine => _encourage;

        /// <summary>P-25 warm cover alpha now.</summary>
        public float CoverAlpha
        {
            get
            {
                if (_mode != Mode.Victory || _vt < CoverAt) return 0f;
                if (_vt < VictoryAt) return Ease.Apply(EaseKind.InQuad, (_vt - CoverAt) / CoverInSeconds);
                float u = Mathf.Clamp01((_vt - VictoryAt) / CoverOutSeconds);
                return (1f - u) * (1f - u);
            }
        }

        /// <summary>P-27 toast alpha now.</summary>
        public float ToastAlpha
        {
            get
            {
                if (_toastT < 0f) return 0f;
                float a = Ease.Apply(EaseKind.OutQuad, _toastT / ToastInSeconds);
                if (_toastOutT >= 0f) a *= 1f - Mathf.Clamp01(_toastOutT / ToastOutSeconds);
                return a;
            }
        }

        // ------------------------------------------------------------------ IStageClipHost

        public bool Done
        {
            get
            {
                switch (_mode)
                {
                    case Mode.Card: return _cardDone;
                    case Mode.Defeat: return _dt + 1e-4f >= ResultButtonsAt + ButtonsReadyAfter;
                    case Mode.Victory: return _vt + 1e-4f >= VictoryButtonsAt + ButtonsReadyAfter;
                    default: return true;
                }
            }
        }

        public bool BlocksInput => !Done;

        public void Begin(Clip clip, StepResult step)
        {
            if (clip == null) return;
            switch (clip.Kind)
            {
                case "floor":
                    if (_mode == Mode.Card && _newRun && !_cardDone) return;   // the new-run card adopts its arrival step's stage clip
                    StartDescendCard(clip, step);
                    break;
                case "defeat":
                    if (_mode == Mode.Defeat) return;   // started at the hero's faint clip
                    StartDefeat(step);
                    break;
                case "victory":
                    StartVictory(step);
                    break;
            }
        }

        public bool HandleInput(InputFrame f)
        {
            if (!AcceptsContinue) return false;
            if (!(f.Pressed.Has(GameKey.Enter) || f.Pressed.Has(GameKey.Space) || f.LeftDown)) return false;
            _continued = true;
            _holdEnd = _t;
            _s.Host?.MarkRegionStorySeen(_region);
            BeginCardOut();
            return true;
        }

        /// <summary>The stage clock is <see cref="Advance"/> (frame step 2); the player's tick does nothing.</summary>
        public void Tick(float dt)
        {
        }

        /// <summary>A screen change's FinishAll: the end state now (a card's black work done, the HUD back); the story is not recorded.</summary>
        public void FinishNow()
        {
            if (_mode == Mode.Card && !_black)
            {
                _black = true;
                DoBlack();
            }
            Reset();
        }

        // ------------------------------------------------------------------ entry cards (ScreenFlow)

        /// <summary>
        /// "출발" (P-20 new-run card, region or story variant): the fade-out starts now and <paramref name="atBlack"/> (attach the run and
        /// queue its arrival step — whose "floor" stage clip this card then adopts) runs on the black frame. False when the fader is busy.
        /// </summary>
        public bool BeginNewRun(Action atBlack) => BeginEntry(true, atBlack);

        /// <summary>Title "이어하기" (P-20 continue card): like <see cref="BeginNewRun"/>; no story, no sound.</summary>
        public bool BeginContinue(Action atBlack) => BeginEntry(false, atBlack);

        private bool BeginEntry(bool newRun, Action atBlack)
        {
            if (_s.Fader == null || _s.Fader.Busy) return false;
            World w = _s.Host?.Session?.World;
            if (w?.Floor == null) return false;
            Reset();
            _newRun = newRun;
            _descend = false;
            _atBlack = atBlack;
            int floor = w.Floor.Number;
            string region = w.Floor.RegionId;
            CardVariant v = newRun ? Decide(true, floor, region, w.Floor.Kind == FloorKind.Boss) : CardVariant.Continue;
            StartCard(v, floor, region, newRun ? NewRunProgress : string.Format(CultureInfo.InvariantCulture, ContinueProgress, floor));
            return true;
        }

        // ------------------------------------------------------------------ P-27 toast

        /// <summary>P-27: the "저장했어요" toast (above the fader, 0.15 s in) — Esc menu "저장하고 타이틀로" / "저장하고 끄기".</summary>
        public void ShowSaveToast()
        {
            _toastT = 0f;
            _toastOutT = -1f;
        }

        /// <summary>P-27: the title fades in → the toast goes over 0.20 s.</summary>
        public void HideSaveToast()
        {
            if (_toastT >= 0f && _toastOutT < 0f) _toastOutT = 0f;
        }

        // ------------------------------------------------------------------ frame step 2

        /// <summary>Frame step 2 (GameApp, after the banner): the stage clocks.</summary>
        public void Advance(float dt)
        {
            if (dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) dt = 0f;
            if (_toastT >= 0f)
            {
                _toastT += dt;
                if (_toastOutT >= 0f)
                {
                    _toastOutT += dt;
                    if (_toastOutT >= ToastOutSeconds) _toastT = _toastOutT = -1f;
                }
            }
            switch (_mode)
            {
                case Mode.Card:
                    _t += dt;
                    CardStep();
                    break;
                case Mode.Defeat:
                    _dt += dt;
                    DefeatStep();
                    break;
                case Mode.Victory:
                    _vt += dt;
                    VictoryStep();
                    break;
            }
        }

        // ------------------------------------------------------------------ card

        private void StartDescendCard(Clip clip, StepResult step)
        {
            FloorEnteredEvent fe = null;
            bool newRun = false;
            foreach (GameEvent e in clip.Events)
            {
                if (e is FloorEnteredEvent f) fe = f;
            }
            if (step != null)
            {
                foreach (GameEvent e in step.Events)
                {
                    if (e is RunStartedEvent) newRun = true;
                }
            }
            if (fe == null)
            {
                _mode = Mode.None;
                return;
            }
            Reset();
            _newRun = newRun;
            _descend = !newRun;
            CardVariant v = Decide(newRun, fe.Floor, fe.RegionId, fe.IsBoss);
            StartCard(v, fe.Floor, fe.RegionId, newRun ? NewRunProgress : string.Format(CultureInfo.InvariantCulture, DescendProgress, fe.Floor));
        }

        private CardVariant Decide(bool newRun, int floor, string region, bool boss)
        {
            if (boss) return CardVariant.Boss;
            bool entry = newRun || RegionStarts(floor, region);
            if (!entry) return CardVariant.Normal;
            Profile p = _s.Host?.Profile;
            bool seen = false;
            if (p != null)
            {
                foreach (string id in p.RegionStoriesSeen)
                {
                    if (string.Equals(id, region, StringComparison.Ordinal)) seen = true;
                }
            }
            return seen || !Stories.ContainsKey(region ?? string.Empty) ? CardVariant.Region : CardVariant.Story;
        }

        private bool RegionStarts(int floor, string region)
        {
            ContentDb db = _s.Content;
            return db != null && region != null && db.TryGetRegion(region, out RegionDef r) && r.Floors.Count > 0 && r.Floors[0] == floor;
        }

        private void StartCard(CardVariant v, int floor, string region, string progress)
        {
            _mode = Mode.Card;
            Variant = v;
            _t = 0f;
            _floor = floor;
            _region = region;
            _black = _outStarted = _cardDone = _continued = _deepPlayed = false;
            float hold = v == CardVariant.Normal || v == CardVariant.Continue ? ShortHold : LongHold;
            _holdEnd = v == CardVariant.Story ? float.PositiveInfinity : FadeOutSeconds + CardInSeconds + hold;
            ContentDb db = _s.Content;
            CardTitle = db != null && region != null && db.TryGetRegion(region, out RegionDef r) ? r.Name : region ?? string.Empty;
            _cardProgress = progress;
            CardSub = v == CardVariant.Boss && region != null && SubLines.TryGetValue(region, out string sub) ? sub : null;
            CardStory = v == CardVariant.Story && region != null && Stories.TryGetValue(region, out string[] story) ? story : new string[0];

            MusicDirector music = _s.Sound?.Music;
            music?.CancelScheduled();
            if (v != CardVariant.Normal) music?.Stop(CardMusicStop);
            if (_descend) PlaySfx("sfx_stairs");
            if (_s.Fader == null || !_s.Fader.FadeOut(FadeOutSeconds, OnFaderBlack)) { /* busy fader: the black work runs on our clock */ }
        }

        private void OnFaderBlack()
        {
            if (_mode != Mode.Card || _black) return;
            _black = true;
            DoBlack();
        }

        private void DoBlack()
        {
            Action entry = _atBlack;
            _atBlack = null;
            _s.Banner?.Clear();   // the floor changes (IC-21 §1.5): banners and small notifies go (review 062 R-4)
            if (entry != null) entry();
            else _s.Board?.SyncFromWorld(_s.Host?.Session?.World);
            Prewarm();
        }

        /// <summary>IC-21f ②③: the arrival floor's music — its region's playlist, the boss track on a boss floor, finale + victory on
        /// the last floor.</summary>
        private void Prewarm()
        {
            SoundBoard sound = _s.Sound;
            World w = _s.Host?.Session?.World;
            if (sound == null || w?.Floor == null) return;
            var ids = new List<string>();
            string region = MusicDirector.RegionRequest(w, _s.Content, false, false);
            ContentDb db = _s.Content;
            if (region == null && db != null && w.Floor.RegionId != null && db.TryGetRegion(w.Floor.RegionId, out RegionDef r)) region = r.MusicId;
            if (region != null) ids.Add(region);
            if (w.Floor.Kind == FloorKind.Boss) ids.Add(db?.BossMusicId ?? "bgm_boss");
            if (BossMoments.IsFinalFloor(w))
            {
                ids.Add(MusicDirector.FinaleTrack);
                ids.Add(MusicDirector.VictoryTrack);
            }
            sound.Prewarm(ids);
        }

        private void CardStep()
        {
            if (!_black && _t + 1e-4f >= FadeOutSeconds)
            {
                _black = true;   // the fader was busy (no callback): our own clock
                DoBlack();
            }
            if (!_deepPlayed && _t + 1e-4f >= FadeOutSeconds)
            {
                _deepPlayed = true;
                if (Variant != CardVariant.Normal && Variant != CardVariant.Continue) PlaySfx(SoundBoard.DuckSfx);
            }
            if (!_outStarted && _t + 1e-4f >= _holdEnd) BeginCardOut();
            float end = _holdEnd + CardOutSeconds;
            if (_outStarted && !_cardDone && _t + 1e-4f >= end)
            {
                _cardDone = true;
                float over = _t - end;
                if (_s.Fader != null)
                {
                    _s.Fader.FadeIn(FadeInSeconds);
                    if (over > 0f) _s.Fader.Tick(over);
                }
                _s.Camera?.ArrivalPan();
            }
            if (_cardDone && _t + 1e-4f >= end + FadeInSeconds) _mode = Mode.None;
        }

        private void BeginCardOut()
        {
            if (_outStarted) return;
            _outStarted = true;
            MusicDirector music = _s.Sound?.Music;
            World w = _s.Host?.Session?.World;
            if (music == null || w == null) return;
            switch (Variant)
            {
                case CardVariant.Region:
                case CardVariant.Story:
                {
                    string id = MusicDirector.RegionRequest(w, _s.Content, false, false);
                    if (id != null) music.Request(id, MusicCue.FadeIn(CardMusicIn));
                    break;
                }
                case CardVariant.Continue:
                {
                    Creature boss = BossBarLayer.Boss(w);
                    bool engaged = boss != null;
                    bool finale = engaged && boss.BossPhase >= 2 && BossMoments.IsFinalFloor(w);
                    string id = MusicDirector.RegionRequest(w, _s.Content, engaged, finale);
                    if (id != null) music.Request(id, MusicCue.FadeIn(CardMusicIn));
                    break;
                }
            }
        }

        private void PlaySfx(string id) => _s.Sound?.Play(new SfxCue(id, SfxGrade.Always), 0);

        // ------------------------------------------------------------------ defeat

        private void OnClipStarted(Clip c)
        {
            if (c == null || c.Kind != "faint" || _mode == Mode.Defeat || !EndsIn(_step, RunResult.Defeat)) return;
            foreach (GameEvent e in c.Events)
            {
                if (e is CreatureFaintedEvent f && f.Side == Side.Hero)
                {
                    StartDefeat(_step);
                    return;
                }
            }
        }

        private void StartDefeat(StepResult step)
        {
            Reset();
            _mode = Mode.Defeat;
            _dt = 0f;
            _s.Sound?.Music.CancelScheduled();   // the run is over: no region music (a boss defeat earlier — review 062 R-2)
            // Review 062 W-9 (073): a boss banner of an earlier step that still runs (e.g. 둔덕어미 격파, 3.30 s) would draw above the
            // curtain (Banner order 600) over the P-23 big line from 0.60 s. It ends here without a fade; small notifies stay until
            // the result screen's change clears them, and a stage banner cannot be up (a run-ending step shows no boss banner, R-3).
            _s.Banner?.EndNow();
            World w = _s.Host?.Session?.World;
            _cause = CauseText(step, w);
            _encourage = EncourageText(w);
        }

        private void DefeatStep()
        {
            MusicDirector music = _s.Sound?.Music;
            if (!_defeatMusic && _dt + 1e-4f >= DefeatMusicAt)
            {
                _defeatMusic = true;
                music?.Stop(DefeatMusicOut);
            }
            _s.HudAlpha = 1f - Ease.Apply(EaseKind.InOutSine, (_dt - CurtainAt) / CurtainSeconds);
            if (!_lostPlayed && _dt + 1e-4f >= BigLineAt)
            {
                _lostPlayed = true;
                PlaySfx("sfx_run_lost");
            }
            if (!_resultShown && _dt + 1e-4f >= ResultAt)
            {
                _resultShown = true;
                _flow?.ShowStageScreen(ScreenId.Result);
            }
            if (!_titleMusic && _dt + 1e-4f >= TitleMusicAt)
            {
                _titleMusic = true;
                music?.Request(MusicDirector.TitleTrack, MusicCue.FadeIn(TitleMusicIn));
            }
        }

        /// <summary>CONTENT §16.5 cause line: from the hero's faint in the run-ending step (its HP cause), else from the cause text.</summary>
        public static string CauseText(StepResult step, World w)
        {
            string cause = w?.Run?.DeathCause;
            HpCause? kind = null;
            if (step != null)
            {
                foreach (GameEvent e in step.Events)
                {
                    if (e is CreatureFaintedEvent f && f.Side == Side.Hero) kind = f.Cause;
                }
            }
            if (!kind.HasValue && cause != null)
            {
                if (cause == Texts.LightOut) kind = HpCause.Light;
                else if (w != null && w.Content.TryGetStatus("burn", out StatusDef burn) && cause == burn.Name) kind = HpCause.Burn;
                else if (cause.Contains(" · ")) kind = HpCause.Attack;
            }
            switch (kind)
            {
                case HpCause.Attack:
                case HpCause.Drain:
                    return cause != null && cause != Texts.Unknown ? cause + "에 쓰러졌어요." : "어둠 속에서 쓰러졌어요.";
                case HpCause.Trap:
                    return cause != null && cause != Texts.Unknown ? cause + "에 걸려 쓰러졌어요." : "어둠 속에서 쓰러졌어요.";
                case HpCause.Burn:
                    return "그을음에 기운이 다했어요.";
                case HpCause.Light:
                    return "빛이 모두 꺼져 버렸어요.";
                default:
                    return "어둠 속에서 쓰러졌어요.";
            }
        }

        /// <summary>CONTENT §16.5 encourage line by the floor reached.</summary>
        public static string EncourageText(World w)
        {
            int floor = w == null ? 1 : Math.Max(w.Run.MaxFloorReached, w.Floor != null ? w.Floor.Number : 0);
            if (floor >= 10) return "빛샘이 바로 앞이었어요. 한 번만 더!";
            if (floor >= 5) return "빛샘이 조금 가까워졌어요. 다음엔 더 깊이!";
            return "굴은 기다려 줄 거예요. 다른 친구와도 가 봐요.";
        }

        // ------------------------------------------------------------------ victory

        private void StartVictory(StepResult step)
        {
            Reset();
            _mode = Mode.Victory;
            _vt = 0f;
            _s.Sound?.Music.CancelScheduled();
            string boss = null;
            if (step != null)
            {
                foreach (GameEvent e in step.Events)
                {
                    if (e is BossDefeatedEvent d) boss = d.SpeciesId;
                }
            }
            _s.Banner?.Show(BossBanners.FinalDefeat(_s.Content, boss));
        }

        private void VictoryStep()
        {
            if (_victoryShown || _vt + 1e-4f < VictoryAt) return;
            _victoryShown = true;
            _flow?.ShowStageScreen(ScreenId.Victory);
            _s.Sound?.Music.Request(MusicDirector.VictoryTrack, MusicCue.FadeIn(VictoryMusicIn));
        }

        // ------------------------------------------------------------------ helpers

        private static bool EndsIn(StepResult r, RunResult result)
        {
            if (r == null) return false;
            foreach (GameEvent e in r.Events)
            {
                if (e is RunEndedEvent re && re.Result == result) return true;
            }
            return false;
        }

        private void OnScreenChanged(ScreenId id)
        {
            if (id == ScreenId.Title || id == ScreenId.Starter) Reset();
        }

        /// <summary>No stage; the HUD back to alpha 1.</summary>
        public void Reset()
        {
            _mode = Mode.None;
            _atBlack = null;
            _newRun = _descend = false;
            _defeatMusic = _lostPlayed = _resultShown = _titleMusic = _victoryShown = false;
            _s.HudAlpha = 1f;
        }

        // ------------------------------------------------------------------ drawing

        public void Build(int screenWidth, int screenHeight, IList<UiItem> into)
        {
            int u = UiZoom.U(screenWidth, screenHeight);
            Vector2Int o = UiZoom.FrameOrigin(screenWidth, screenHeight);
            if (_mode == Mode.Card) BuildCard(into, u, o);
            float cover = CoverAlpha;
            if (cover > 0f)
            {
                into.Add(new UiItem
                {
                    Name = CoverName,
                    Kind = UiItemKind.Icon,
                    Rect = new Rect(0f, 0f, screenWidth, screenHeight),
                    Sprite = _s.Swatches.Solid(WarmColor),
                    Alpha = cover,
                    ClickThrough = true,
                });
            }
            float toast = ToastAlpha;
            if (toast > 0f)
            {
                UiItem t = UiItems.Panel(ToastName, FrameRect(u, o, 190, 16, 100, 20), SaveToastText, UiStyles.Modal);
                t.Alpha = toast;
                t.ClickThrough = true;
                into.Add(t);
            }
        }

        /// <summary>A rect given in 480 × 360 frame up → GUI pixels.</summary>
        public static Rect FrameRect(int u, Vector2Int o, float x, float y, float w, float h) =>
            new Rect((o.x + x) * u, (o.y + y) * u, w * u, h * u);

        private void BuildCard(IList<UiItem> into, int u, Vector2Int o)
        {
            float a = CardAlpha;
            if (a <= 0f) return;
            bool story = Variant == CardVariant.Story;
            float top = story ? 8f : 32f;
            Rect illus = FrameRect(u, o, 48f, top, 384f, 216f);
            string key = _region != null ? "illust_" + _region : null;
            Sprite art = key != null && _s.Sprites != null && _s.Sprites.Has(key) ? _s.Sprites.Get(key) : null;
            if (art != null) into.Add(Icon(CardIllust, illus, art, a));
            else
            {
                Color32[] pal = _region != null && Palettes.TryGetValue(_region, out Color32[] p) ? p : Palettes["moss"];
                into.Add(Icon(CardIllust, illus, _s.Swatches.Gradient(pal[0], pal[1]), a));
                for (int i = 0; i < 12; i++)
                {
                    float x = 48f + 16f + (i * 61 % 352);
                    float span = 216f - 8f;
                    float y = top + 212f - ((_t * 12f + i * 37f) % span);
                    into.Add(Icon(CardSoul + i, FrameRect(u, o, x, y, 2f, 2f), _s.Swatches.Solid(SoulColor), a * 0.7f));
                }
            }
            if (Variant == CardVariant.Boss) into.Add(Icon(CardIllustBoss, illus, _s.Swatches.Solid(BossTint), a * 0.20f));

            int titlePx = UiZoom.FontPx(UiFont.Title, u), bodyPx = UiZoom.FontPx(UiFont.Body, u), smallPx = UiZoom.FontPx(UiFont.Small, u);
            into.Add(Text(CardTitleName, Centre(u, o, story ? 236f : 264f, titlePx), CardTitle, titlePx, TitleColor, a, UiStyles.Centered));

            // the progress line: its width counts three dots, so the text never moves while the dots change (P-20 AC-04)
            Font font = _s.Ui != null ? _s.Ui.Font : null;
            int width = TextMeasure.Width(_cardProgress + "...", bodyPx, font);
            float cy = (o.y + (story ? 252f : 282f)) * u;
            float cx = (o.x + 240f) * u;
            var progress = new Rect(Mathf.Round(cx - width / 2f), cy - bodyPx, width + 2 * u, 2f * bodyPx);
            into.Add(Text(CardProgressName, progress, CardProgress, bodyPx, TextColor, a, UiStyles.Default));

            if (CardSub != null) into.Add(Text(CardSubName, Centre(u, o, 300f, bodyPx), CardSub, bodyPx, SubColor, a, UiStyles.Centered));
            if (!story) return;
            float box = a * Mathf.Clamp01((_t - StoryBoxAt) / StoryBoxSeconds);
            if (box > 0f)
            {
                UiItem panel = UiItems.Panel(CardStoryBox, FrameRect(u, o, 80f, 262f, 320f, 60f), null, UiStyles.Modal);
                panel.Alpha = 0.92f * box;
                panel.ClickThrough = true;
                into.Add(panel);
                for (int i = 0; i < CardStory.Count; i++)
                    into.Add(Text(CardStoryLine + i, Centre(u, o, 274f + 12f * i, bodyPx), CardStory[i], bodyPx, TextColor, box, UiStyles.Centered));
            }
            float hint = a * Mathf.Clamp01((_t - StoryHintAt) / StoryHintSeconds);
            if (hint > 0f) into.Add(Text(CardHintName, Centre(u, o, 336f, smallPx), HintText, smallPx, HintColor, hint, UiStyles.Centered));
        }

        /// <summary>A full-frame-width rect whose centre is frame y <paramref name="centreY"/> (2 × font px high).</summary>
        public static Rect Centre(int u, Vector2Int o, float centreY, int px) =>
            new Rect(o.x * u, (o.y + centreY) * u - px, UiZoom.FrameW * u, 2f * px);

        private static UiItem Icon(string name, Rect r, Sprite s, float alpha) => new UiItem
        {
            Name = name,
            Kind = UiItemKind.Icon,
            Rect = r,
            Sprite = s,
            Alpha = alpha,
            ClickThrough = true,
        };

        private static UiItem Text(string name, Rect r, string text, int px, Color32 color, float alpha, int style) => new UiItem
        {
            Name = name,
            Kind = UiItemKind.Label,
            Rect = r,
            Text = text,
            Style = style,
            FontPx = px,
            TextColor = color,
            Alpha = alpha,
            ClickThrough = true,
        };
    }
}
