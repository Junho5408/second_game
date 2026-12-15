using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Events;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The screen flow (IC-18 <see cref="IScreenFlow"/>, F-001, F-019 title part): title → starter selection → (confirm when a
    /// resumable save exists) → game → result → retry (starter selection) or title. The layers (<see cref="TitleScreen"/>,
    /// <see cref="StarterScreen"/>, <see cref="GameScreen"/>, <see cref="ResultScreen"/>, HUD) read <see cref="Current"/>; every
    /// change bumps <see cref="Version"/> so they rebuild their strings only then.
    /// <para>Core state changes only through GameHost's public methods (CODING_CONVENTION §3): <c>NewRun</c>, <c>ContinueRun</c>,
    /// <c>DeleteSave</c>, <c>SaveNow</c>, <c>CloseRun</c>. A started or continued run is shown with <c>GameApp.AttachHost(host)</c>
    /// on the same host (board sync, music, settings, then <see cref="OnHostAttached"/> → game screen).</para>
    /// <para>Leaving a run for the title or the starter screen saves a run in progress first (<c>SaveNow</c>; nothing when it
    /// ended) and closes it (<c>CloseRun</c>), so no game key reaches a hidden run.</para>
    /// <para><b>Two-step starter select (068, F-029 2 / P-64)</b>: the starter screen always has one starter selected
    /// (<see cref="SelectedStarter"/> — the newest run's starter, else the first). <see cref="SelectStarter"/> (pick buttons,
    /// ←/→·A/D with wrap, 1·2·3 — <see cref="HandleInput"/>) only selects (<c>sfx_ui_select</c> when it changed); <see cref="Depart"/>
    /// ("출발", Enter, Space) starts: with a resumable save the confirm opens (<c>sfx_ui_open</c>, nothing else starts), otherwise the run
    /// begins with <c>sfx_ui_confirm</c> and the P-20 card. The confirm's "새로 시작" / "취소" sound through their buttons (Confirm /
    /// Close); Esc cancels an open confirm (Close), else goes back to the title.</para>
    /// <para>New run with a resumable save (R-028, F-019 AC-06 "확인 시 저장 삭제", review 016 R-1): "새 런" always opens the starter
    /// screen; picking a starter then opens the confirm modal, and its "ok" calls <c>GameHost.NewRun</c>, which records the old
    /// run as 포기 and deletes the save at that moment. Cancelling the modal or backing out of the starter screen keeps the save.</para>
    /// <para>The first step of a run started or continued here (arrival / continue step) is played like any other step
    /// (review 016 R-2): StepPlayed, sounds and guide events of the arrival are not lost.</para>
    /// <para><b>Fades (P-01, SPIRITDEPTHS-058)</b>: every screen change goes through <c>Fader.Transition</c> and the screen state changes
    /// only on the black frame (the <c>atBlack</c> callback). Times (out / hold / in): boot → title 0 (starts black) / 0.10 / 1.00;
    /// title ↔ starter 0.20 / 0 / 0.30; result or game → title 0.30 / 0.10 / 0.80; result → starter 0.30 / 0 / 0.40; starter or title
    /// → game: the P-20 floor card of <see cref="TransitionDirector"/> (no director → 0.30 / 0 / 0.50). A request while the fader is
    /// busy is ignored (P-01 AC-06). A new or continued run is made by Core at the click (so a failed continue stays on the title
    /// with its notice, and the return values keep their meaning) and shown at black. Game → result / victory: the director's P-23 /
    /// P-25 stage shows the screen (<see cref="ShowStageScreen"/>, no fade); without a director the change is immediate.</para>
    /// <para><b>Music (P-26, 062)</b>: the title's fade-in start requests <c>bgm_title</c> (fade-in 1.0 — the same id continues, so title ↔
    /// starter keeps its position); leaving the victory screen crossfades to <c>bgm_title</c> at the request. Every change cancels the
    /// scheduled music request (P-24 AC-06).
    /// Each change also drops the input buffer, stops hold-walk and finishes the playback (<c>InputRouter.OnScreenChange</c>, IC-21d)
    /// — at the request and again at black.</para>
    /// </summary>
    public sealed class ScreenFlow : IScreenFlow
    {
        public const string IncompatibleNotice = "이어할 수 없는 저장이 있어요 (다른 버전이거나 손상된 저장). 지우고 새로 시작할 수 있어요.";
        public const string ContinueFailedNotice = "저장된 런을 불러오지 못했어요. 지우고 새로 시작할 수 있어요.";

        /// <summary>P-01 times (seconds).</summary>
        public const float BootHold = 0.10f, BootIn = 1.00f;
        public const float TitleStarterOut = 0.20f, TitleStarterIn = 0.30f;
        public const float ToTitleOut = 0.30f, ToTitleHold = 0.10f, ToTitleIn = 0.80f;
        public const float ResultStarterOut = 0.30f, ResultStarterIn = 0.40f;

        /// <summary>Starter / title → game without a <see cref="TransitionDirector"/> (the P-20 card's "어두워짐 0.30 … 밝아짐 0.50").</summary>
        public const float ToGameOut = 0.30f, ToGameIn = 0.50f;

        /// <summary>P-26: the title music's fade-in (s) at the title's fade-in start.</summary>
        public const float TitleMusicIn = 1.0f;

        private readonly AppServices _s;

        public ScreenFlow(AppServices services)
        {
            _s = services ?? throw new ArgumentNullException(nameof(services));
        }

        public ScreenId Current { get; private set; }

        /// <summary>Incremented on every flow change (screen, modal, records panel, notice).</summary>
        public int Version { get; private set; }

        /// <summary>The new-run confirm modal is open (starter screen, a starter was picked while a resumable save exists).</summary>
        public bool ConfirmingNewRun { get; private set; }

        /// <summary>The starter waiting for the confirm; null when no confirm is open.</summary>
        public string PendingStarterId { get; private set; }

        /// <summary>068: <c>AppServices.FxTime</c> when the current title / starter screen was shown (its black frame).</summary>
        public double ShownAt { get; private set; }

        /// <summary>068 (P-63 / P-64): seconds since the current screen was shown (presentation clock — <c>FxTime</c>).</summary>
        public float ScreenTime => (float)(_s.FxTime - ShownAt);

        /// <summary>068 (P-64): the selected starter's index in <c>ContentDb.Starters</c> (always one is selected on the starter
        /// screen).</summary>
        public int SelectedStarter { get; private set; }

        /// <summary>068: the selected starter's species id; no content / no starters → null.</summary>
        public string SelectedStarterId
        {
            get
            {
                ContentDb db = _s.Content;
                return db != null && SelectedStarter >= 0 && SelectedStarter < db.Starters.Count ? db.Starters[SelectedStarter].Id : null;
            }
        }

        /// <summary>068 (P-64): the starter selected before the last change (the background crossfades from its colour).</summary>
        public int PreviousStarter { get; private set; }

        /// <summary>068 (P-64): <c>FxTime</c> of the last selection change (−∞ = none since the screen opened: no greeting, no crossfade).</summary>
        public double SelectedAt { get; private set; } = double.NegativeInfinity;

        /// <summary>068: seconds since the last selection change (+∞ when none).</summary>
        public float SinceSelected => double.IsNegativeInfinity(SelectedAt) ? float.PositiveInfinity : (float)(_s.FxTime - SelectedAt);

        /// <summary>The records panel is open (title).</summary>
        public bool RecordsOpen { get; private set; }

        /// <summary>The last continue attempt failed to load (the title then offers to delete the save).</summary>
        public bool ContinueFailed { get; private set; }

        /// <summary>Raised after <see cref="Current"/> changed.</summary>
        public event Action<ScreenId> Changed;

        /// <summary>Title notice line: incompatible save (F-019 AC-07) or a failed continue; none → null.</summary>
        public string Notice
        {
            get
            {
                if (ContinueFailed) return ContinueFailedNotice;
                return _s.Host != null && _s.Host.SaveStatus == SaveSlotStatus.Incompatible ? IncompatibleNotice : null;
            }
        }

        /// <summary>The title shows "이어하기" (resumable save, last continue did not fail).</summary>
        public bool CanContinue => _s.Host != null && _s.Host.SaveStatus == SaveSlotStatus.Resumable && !ContinueFailed;

        /// <summary>The title shows "저장 삭제" instead (incompatible save, or the continue failed).</summary>
        public bool CanDeleteSave => _s.Host != null && _s.Host.Store.HasRun &&
                                     (_s.Host.SaveStatus == SaveSlotStatus.Incompatible || ContinueFailed);

        // ------------------------------------------------------------------ IScreenFlow

        /// <summary>
        /// Saves and closes a run in progress, clears the board, stops the music, shows the title. <see cref="ContinueFailed"/>
        /// is kept (AD-55, review 017 R-3): backing out of the starter screen after a failed continue must not bring back
        /// 이어하기 or the abandon confirm. It is cleared by a run started or continued (<see cref="OnHostAttached"/>), a
        /// successful <see cref="ContinueRun"/> and <see cref="DeleteSave"/>.
        /// </summary>
        public void ShowTitle()
        {
            if (FaderBusy) return;
            bool victory = Current == ScreenId.Victory;
            Action atFadeIn = () => TitleFadeIn(!victory);
            bool started;
            switch (Current)
            {
                case ScreenId.None:
                    started = Change(0f, BootHold, BootIn, DoShowTitle, atFadeIn);
                    break;
                case ScreenId.Starter:
                    started = Change(TitleStarterOut, 0f, TitleStarterIn, DoShowTitle, atFadeIn);
                    break;
                case ScreenId.Title:
                    started = Change(0f, 0f, 0f, DoShowTitle, atFadeIn);
                    break;
                default:
                    started = Change(ToTitleOut, ToTitleHold, ToTitleIn, DoShowTitle, atFadeIn);
                    break;
            }
            if (started && victory) _s.Sound?.Music.Request(MusicDirector.TitleTrack, MusicCue.Crossfade());
        }

        /// <summary>The title's fade-in start (P-26 / P-27): <c>bgm_title</c> fade-in 1.0 (the same id continues) and the save toast goes.</summary>
        private void TitleFadeIn(bool music)
        {
            if (music) _s.Sound?.Music.Request(MusicDirector.TitleTrack, MusicCue.FadeIn(TitleMusicIn));
            _s.Transitions?.HideSaveToast();
        }

        private void DoShowTitle()
        {
            LeaveRun();
            ClearConfirm();
            ShownAt = _s.FxTime;
            Set(ScreenId.Title);
        }

        /// <summary>No run → title; an ended run → result; otherwise the game screen.</summary>
        public void OnHostAttached(GameHost host)
        {
            ClearConfirm();
            ContinueFailed = false;
            GameSession session = host?.Session;
            if (session == null)
            {
                _s.Router?.OnScreenChange();
                DoShowTitle();   // an attach shows its screen at once (GameApp.AttachHost; inside a fade it is already black)
            }
            else Set(session.World.Run.Ended ? EndScreen(session) : ScreenId.Game);
        }

        /// <summary>The RunEnded playback finished → result (defeat) or victory screen; already shown by the director's stage → nothing.</summary>
        public void OnRunEnded(StepResult r)
        {
            if (Current == ScreenId.Result || Current == ScreenId.Victory) return;
            ShowResult();
        }

        /// <summary>
        /// 062: the P-23 / P-25 stage's screen change — the result (2.70 s) or victory screen (2.40 s), no fade, no playback cleanup
        /// (the stage clip is still playing). No run → nothing.
        /// </summary>
        internal void ShowStageScreen(ScreenId id)
        {
            if (_s.Host?.Session == null || (id != ScreenId.Result && id != ScreenId.Victory)) return;
            ClearConfirm();
            // a screen change (P-26, IC-21 "화면 전환"): the schedule is cancelled and banners / notifies go; no FinishAll — the stage
            // clip is still playing (review 062 R-2)
            _s.Sound?.Music.CancelScheduled();
            _s.Banner?.Clear();
            Set(id);
        }

        private static ScreenId EndScreen(GameSession session) =>
            session.World.Run.Result == RunResult.Victory ? ScreenId.Victory : ScreenId.Result;

        // ------------------------------------------------------------------ actions (buttons)

        /// <summary>Title "새 런": always the starter screen (the confirm for a resumable save comes when a starter is picked).</summary>
        public void RequestNewRun() => ShowStarter();

        /// <summary>Confirm modal (starter screen): ok → the new run with the picked starter (old run recorded as 포기, save
        /// deleted — <c>GameHost.NewRun</c>); cancel → stay on the starter screen, the save is kept.</summary>
        public void ConfirmNewRun(bool ok)
        {
            string starter = PendingStarterId;
            ClearConfirm();
            if (ok && starter != null && BeginRun(starter)) return;
            Bump();
        }

        /// <summary>Starter selection (from the title or the result's "다시 하기"). Leaves a run like <see cref="ShowTitle"/>.</summary>
        public void ShowStarter()
        {
            if (FaderBusy) return;
            if (Current == ScreenId.Victory) _s.Sound?.Music.Request(MusicDirector.TitleTrack, MusicCue.Crossfade());
            switch (Current)
            {
                case ScreenId.Starter:
                    Change(0f, 0f, 0f, DoShowStarter);
                    break;
                case ScreenId.Title:
                case ScreenId.None:
                    Change(TitleStarterOut, 0f, TitleStarterIn, DoShowStarter);
                    break;
                default:
                    Change(ResultStarterOut, 0f, ResultStarterIn, DoShowStarter);
                    break;
            }
        }

        private void DoShowStarter()
        {
            LeaveRun();
            ClearConfirm();
            ShownAt = _s.FxTime;
            SelectedStarter = PreviousStarter = InitialStarter();
            SelectedAt = double.NegativeInfinity;
            Set(ScreenId.Starter);
        }

        /// <summary>F-029 2: the newest run's starter (<c>Profile.Recent[0]</c>) when it is still a starter, else the first one.</summary>
        private int InitialStarter()
        {
            ContentDb db = _s.Content;
            Profile p = _s.Host?.Profile;
            if (db == null || p == null || p.Recent.Count == 0) return 0;
            string id = p.Recent[0].StarterId;
            for (int i = 0; i < StarterCount; i++)
            {
                if (db.Starters[i].Id == id) return i;
            }
            return 0;
        }

        // ------------------------------------------------------------------ 068: two-step starter select (P-64)

        /// <summary>Number of starters on the screen (at most 3).</summary>
        public int StarterCount => _s.Content != null ? Math.Min(3, _s.Content.Starters.Count) : 0;

        /// <summary>
        /// Selects starter <paramref name="index"/> (P-64): a change plays <c>sfx_ui_select</c> and starts the greeting (the showcase's
        /// attack clip, brightness 1.4 → 1.0, hop) and the background crossfade; the same starter again → nothing (false). Out of range,
        /// a confirm open or not on the starter screen → false.
        /// </summary>
        public bool SelectStarter(int index)
        {
            if (Current != ScreenId.Starter || ConfirmingNewRun || index < 0 || index >= StarterCount) return false;
            if (index == SelectedStarter) return false;
            PreviousStarter = SelectedStarter;
            SelectedStarter = index;
            SelectedAt = _s.FxTime;
            _s.Sound?.Play(new SfxCue(UiSounds.Select, SfxGrade.Ui), 0);
            Bump();
            return true;
        }

        /// <summary>068 (ShotTour, PRESENTATION §0.4 "starter"): on the starter screen, starter <paramref name="index"/> becomes the selection
        /// as if the screen had opened with it — no greeting, no sound, no background crossfade. Out of range or another screen → nothing.</summary>
        internal void PresetStarter(int index)
        {
            if (Current != ScreenId.Starter || index < 0 || index >= StarterCount) return;
            SelectedStarter = PreviousStarter = index;
            SelectedAt = double.NegativeInfinity;
            Bump();
        }

        /// <summary>←/→ · A/D (F-029 2): the previous / next starter, from one end to the other.</summary>
        public bool SelectNext(int step)
        {
            int n = StarterCount;
            if (n == 0 || step == 0) return false;
            int next = ((SelectedStarter + step) % n + n) % n;
            return SelectStarter(next);
        }

        /// <summary>
        /// "출발" / Enter / Space (P-64): with a resumable save the confirm opens with <c>sfx_ui_open</c> (no confirm sound, no fade);
        /// otherwise the run begins with <c>sfx_ui_confirm</c> on that frame. A confirm already open or a busy fader → nothing (false).
        /// Returns whether the run began.
        /// </summary>
        public bool Depart()
        {
            if (Current != ScreenId.Starter || ConfirmingNewRun || FaderBusy) return false;
            string id = SelectedStarterId;
            if (!IsStarter(id)) return false;
            bool began = StartRun(id);
            if (ConfirmingNewRun) _s.Sound?.Play(new SfxCue(UiSounds.Open, SfxGrade.Ui), 0);
            else if (began) _s.Sound?.Play(new SfxCue(UiSounds.Confirm, SfxGrade.Ui), 0);
            return began;
        }

        /// <summary>
        /// The starter screen's keys (068, F-029 2 — the router's step 3c with no session and no modal window): ←/→ and A/D select with
        /// wrap, 1·2·3 select, Enter / Space depart, Esc cancels an open confirm (<c>sfx_ui_close</c>) or goes back to the title. While the
        /// confirm is open only Esc works. Other screens → false. Returns whether a key was used.
        /// </summary>
        public bool HandleInput(InputFrame frame, KeyMap keys)
        {
            if (Current != ScreenId.Starter) return false;
            KeySet p = frame.Pressed;
            if (p.IsEmpty) return false;
            if (p.Has(GameKey.Escape))
            {
                if (ConfirmingNewRun)
                {
                    ConfirmNewRun(false);
                    _s.Sound?.Play(new SfxCue(UiSounds.Close, SfxGrade.Ui), 0);
                }
                else ShowTitle();
                return true;
            }
            if (ConfirmingNewRun) return false;
            if (p.Has(GameKey.Left) || p.Has(GameKey.A))
            {
                SelectNext(-1);
                return true;
            }
            if (p.Has(GameKey.Right) || p.Has(GameKey.D))
            {
                SelectNext(1);
                return true;
            }
            for (int i = 0; i < 3; i++)
            {
                if (!p.Has(GameKey.Alpha1 + i) && !p.Has(GameKey.Num1 + i)) continue;
                SelectStarter(i);
                return true;
            }
            if (p.Has(GameKey.Enter) || p.Has(GameKey.NumEnter) || p.Has(GameKey.Space))
            {
                Depart();
                return true;
            }
            return false;
        }

        /// <summary>Result (or, for a won run, victory) screen of the attached run, at once (nothing without a run). The normal path is
        /// the director's stage (<see cref="ShowStageScreen"/>); this is the path without one.</summary>
        public void ShowResult()
        {
            GameSession session = _s.Host?.Session;
            if (session == null) return;
            Set(session.World.Run.Ended ? EndScreen(session) : ScreenId.Result);
        }

        /// <summary>
        /// Starter picked: with a resumable save the confirm modal opens first (returns false, nothing changed yet); otherwise the
        /// run starts at once (<see cref="BeginRun"/>). Not a starter / no host → false, nothing changes.
        /// <para>AD-55: after a failed continue (<see cref="ContinueFailed"/> — the save probed Resumable but did not load) there is
        /// no run to abandon, so no confirm modal: the run starts at once and <c>GameHost.NewRun</c> replaces the broken save
        /// without a 포기 record (<c>Profile.TotalRuns</c> unchanged).</para>
        /// </summary>
        public bool StartRun(string starterId)
        {
            if (!IsStarter(starterId) || FaderBusy) return false;
            if (_s.Host.SaveStatus == SaveSlotStatus.Resumable && !ContinueFailed)
            {
                PendingStarterId = starterId;
                ConfirmingNewRun = true;
                Bump();
                return false;
            }
            return BeginRun(starterId);
        }

        /// <summary>
        /// Seed = <c>AppOptions.Seed</c> or a clock seed, <c>GameHost.NewRun</c> (a resumable save is recorded as 포기 and deleted,
        /// R-028), the game screen, then the arrival step is played (review 016 R-2).
        /// </summary>
        private bool BeginRun(string starterId)
        {
            if (!IsStarter(starterId) || FaderBusy) return false;
            GameHost host = _s.Host;
            uint seed = _s.Options.Seed ?? unchecked((uint)DateTime.Now.Ticks);
            StepResult arrival = host.NewRun(seed, starterId);
            EnterRun(host, arrival, true);
            return true;
        }

        private bool IsStarter(string starterId)
        {
            ContentDb db = _s.Content;
            return _s.Host != null && db != null && starterId != null && db.TryGetSpecies(starterId, out SpeciesDef def) && def.IsStarter;
        }

        /// <summary>Title "이어하기" (F-019): ContinueRun → game screen; a failed load keeps the title with a notice and the delete
        /// button. Returns whether the run was loaded.</summary>
        public bool ContinueRun()
        {
            GameHost host = _s.Host;
            if (host == null || FaderBusy) return false;
            LoadResult r = host.ContinueRun();
            if (r == null || !r.Ok)
            {
                ContinueFailed = true;
                Bump();
                return false;
            }
            ContinueFailed = false;
            StepResult start = host.Session?.LastResult;   // the continue step (Session.Start), review 016 R-2
            EnterRun(host, start, false);
            return true;
        }

        /// <summary>Title "저장 삭제" (F-019 AC-07): deletes the save without a record.</summary>
        public void DeleteSave()
        {
            _s.Host?.DeleteSave();
            ContinueFailed = false;
            Bump();
        }

        /// <summary>Title "기록": shows / hides the records panel.</summary>
        public void ToggleRecords()
        {
            RecordsOpen = !RecordsOpen;
            Bump();
        }

        /// <summary>Title "설정": opens the settings window when one is registered (P15); otherwise nothing.</summary>
        public void OpenSettings()
        {
            if (_s.Windows != null && _s.Windows.IsRegistered(WindowId.Settings)) _s.Windows.Open(WindowId.Settings);
        }

        // ------------------------------------------------------------------ helpers

        private bool FaderBusy => _s.Fader != null && _s.Fader.Busy;

        /// <summary>Starter / title → game: the P-20 entry card (new run: region / story; continue) — the run is attached and its first
        /// step queued on the card's black frame. No director → a plain 0.30 / 0 / 0.50 fade.</summary>
        private void EnterRun(GameHost host, StepResult first, bool newRun)
        {
            void AtBlack()
            {
                _s.Router?.OnScreenChange();
                ShowHostRun(host);
                Play(first);
            }

            TransitionDirector director = _s.Transitions;
            if (director != null && _s.Fader != null && host.Session != null)
            {
                _s.Router?.OnScreenChange();
                if (newRun ? director.BeginNewRun(AtBlack) : director.BeginContinue(AtBlack)) return;
            }
            Change(ToGameOut, 0f, ToGameIn, () =>
            {
                ShowHostRun(host);
                Play(first);
            });
        }

        /// <summary>One screen change (P-01): the cleanup now and at black, <paramref name="atBlack"/> on the black frame. No fader →
        /// at once. A busy fader → ignored (false).</summary>
        private bool Change(float outSeconds, float holdSeconds, float inSeconds, Action atBlack, Action atFadeIn = null)
        {
            ScreenFader fader = _s.Fader;
            if (fader == null || (outSeconds <= 0f && holdSeconds <= 0f && inSeconds <= 0f && fader.Alpha <= 0f))
            {
                if (fader != null && fader.Busy) return false;
                _s.Router?.OnScreenChange();
                atBlack();
                atFadeIn?.Invoke();
                return true;
            }
            if (fader.Busy) return false;
            _s.Router?.OnScreenChange();
            return fader.Transition(outSeconds, () =>
            {
                _s.Router?.OnScreenChange();
                atBlack();
            }, inSeconds, holdSeconds, atFadeIn);
        }

        private void ShowHostRun(GameHost host)
        {
            GameApp app = _s.Ui != null ? _s.Ui.GetComponent<GameApp>() : null;
            if (app != null)
            {
                app.AttachHost(host);   // board, music, settings → OnHostAttached → game screen, Ui.Refresh
                return;
            }
            _s.Player?.Clear();
            _s.Board?.SyncFromWorld(host.Session?.World);
            OnHostAttached(host);
        }

        private void Play(StepResult r)
        {
            if (r != null && _s.Player != null) _s.Player.Enqueue(r);
        }

        private void ClearConfirm()
        {
            ConfirmingNewRun = false;
            PendingStarterId = null;
        }

        private void LeaveRun()
        {
            GameHost host = _s.Host;
            if (host != null)
            {
                host.SaveNow();   // a run in progress only (R-028); an ended run has no save
                host.CloseRun();
            }
            _s.Player?.Clear();
            _s.Board?.SyncFromWorld(null);
            if (_s.Windows != null && _s.Windows.IsRegistered(WindowId.Log)) _s.Windows.Close(WindowId.Log);
        }

        private void Set(ScreenId id)
        {
            bool changed = Current != id;
            Current = id;
            Bump();
            if (changed) Changed?.Invoke(id);
        }

        private void Bump() => Version++;
    }
}
