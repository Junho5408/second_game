using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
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
    /// <para>New run with a resumable save (R-028, F-019 AC-06 "확인 시 저장 삭제", review 016 R-1): "새 런" always opens the starter
    /// screen; picking a starter then opens the confirm modal, and its "ok" calls <c>GameHost.NewRun</c>, which records the old
    /// run as 포기 and deletes the save at that moment. Cancelling the modal or backing out of the starter screen keeps the save.</para>
    /// <para>The first step of a run started or continued here (arrival / continue step) is played like any other step
    /// (review 016 R-2): StepPlayed, sounds and guide events of the arrival are not lost.</para>
    /// <para><b>Fades (P-01, SPIRITDEPTHS-058)</b>: every screen change goes through <c>Fader.Transition</c> and the screen state changes
    /// only on the black frame (the <c>atBlack</c> callback). Times (out / hold / in): boot → title 0 (starts black) / 0.10 / 1.00;
    /// title ↔ starter 0.20 / 0 / 0.30; result or game → title 0.30 / 0.10 / 0.80; result → starter 0.30 / 0 / 0.40; starter or title
    /// → game 0.30 / 0 / 0.50 (placeholder until 062's P-20 floor card). A request while the fader is busy is ignored (P-01 AC-06).
    /// A new or continued run is made by Core at the click (so a failed continue stays on the title with its notice, and the
    /// return values keep their meaning) and shown at black. The game → result change stays immediate until 062's P-23/P-25 stage.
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

        /// <summary>Starter / title → game: placeholder until 062 plays the P-20 floor card (its "어두워짐 0.30 … 밝아짐 0.50").</summary>
        public const float ToGameOut = 0.30f, ToGameIn = 0.50f;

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
            switch (Current)
            {
                case ScreenId.None:
                    Change(0f, BootHold, BootIn, DoShowTitle);
                    break;
                case ScreenId.Starter:
                    Change(TitleStarterOut, 0f, TitleStarterIn, DoShowTitle);
                    break;
                case ScreenId.Title:
                    Change(0f, 0f, 0f, DoShowTitle);
                    break;
                default:
                    Change(ToTitleOut, ToTitleHold, ToTitleIn, DoShowTitle);
                    break;
            }
        }

        private void DoShowTitle()
        {
            LeaveRun();
            _s.Sound?.PlayMusic(null);
            ClearConfirm();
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
            else Set(session.World.Run.Ended ? ScreenId.Result : ScreenId.Game);
        }

        /// <summary>The RunEnded playback finished → result screen.</summary>
        public void OnRunEnded(StepResult r) => ShowResult();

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
            Set(ScreenId.Starter);
        }

        /// <summary>Result screen of the attached run (nothing without a run). Immediate until 062 (P-23/P-25 stage).</summary>
        public void ShowResult()
        {
            if (_s.Host?.Session == null) return;
            Set(ScreenId.Result);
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
            Change(ToGameOut, 0f, ToGameIn, () =>
            {
                ShowHostRun(host);
                Play(arrival);
            });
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
            Change(ToGameOut, 0f, ToGameIn, () =>
            {
                ShowHostRun(host);
                Play(start);
            });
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

        /// <summary>One screen change (P-01): the cleanup now and at black, <paramref name="atBlack"/> on the black frame. No fader →
        /// at once. A busy fader → ignored (false).</summary>
        private bool Change(float outSeconds, float holdSeconds, float inSeconds, Action atBlack)
        {
            ScreenFader fader = _s.Fader;
            if (fader == null || (outSeconds <= 0f && holdSeconds <= 0f && inSeconds <= 0f && fader.Alpha <= 0f))
            {
                if (fader != null && fader.Busy) return false;
                _s.Router?.OnScreenChange();
                atBlack();
                return true;
            }
            if (fader.Busy) return false;
            _s.Router?.OnScreenChange();
            return fader.Transition(outSeconds, () =>
            {
                _s.Router?.OnScreenChange();
                atBlack();
            }, inSeconds, holdSeconds);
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
