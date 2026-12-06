using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// The screen flow (IC-18 <see cref="IScreenFlow"/>, F-001, F-019 title part): title → (confirm when a resumable save exists) →
    /// starter selection → game → result → retry (starter selection) or title. The layers (<see cref="TitleScreen"/>,
    /// <see cref="StarterScreen"/>, <see cref="GameScreen"/>, <see cref="ResultScreen"/>, HUD) read <see cref="Current"/>; every
    /// change bumps <see cref="Version"/> so they rebuild their strings only then.
    /// <para>Core state changes only through GameHost's public methods (CODING_CONVENTION §3): <c>NewRun</c>, <c>ContinueRun</c>,
    /// <c>DeleteSave</c>, <c>SaveNow</c>, <c>CloseRun</c>. A started or continued run is shown with <c>GameApp.AttachHost(host)</c>
    /// on the same host (board sync, music, settings, then <see cref="OnHostAttached"/> → game screen).</para>
    /// <para>Leaving a run for the title or the starter screen saves a run in progress first (<c>SaveNow</c>; nothing when it
    /// ended) and closes it (<c>CloseRun</c>), so no game key reaches a hidden run. The new-run confirm only opens the starter
    /// screen: the old save is recorded as abandoned and deleted by <c>GameHost.NewRun</c> when a starter is picked (R-028) —
    /// backing out of the starter screen keeps it.</para>
    /// </summary>
    public sealed class ScreenFlow : IScreenFlow
    {
        public const string IncompatibleNotice = "이어할 수 없는 저장이 있어요 (다른 버전이거나 손상된 저장). 지우고 새로 시작할 수 있어요.";
        public const string ContinueFailedNotice = "저장된 런을 불러오지 못했어요. 지우고 새로 시작할 수 있어요.";

        private readonly AppServices _s;

        public ScreenFlow(AppServices services)
        {
            _s = services ?? throw new ArgumentNullException(nameof(services));
        }

        public ScreenId Current { get; private set; }

        /// <summary>Incremented on every flow change (screen, modal, records panel, notice).</summary>
        public int Version { get; private set; }

        /// <summary>The new-run confirm modal is open (title, resumable save).</summary>
        public bool ConfirmingNewRun { get; private set; }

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

        /// <summary>Saves and closes a run in progress, clears the board, stops the music, shows the title.</summary>
        public void ShowTitle()
        {
            LeaveRun();
            _s.Sound?.PlayMusic(null);
            ConfirmingNewRun = false;
            ContinueFailed = false;
            Set(ScreenId.Title);
        }

        /// <summary>No run → title; an ended run → result; otherwise the game screen.</summary>
        public void OnHostAttached(GameHost host)
        {
            ConfirmingNewRun = false;
            ContinueFailed = false;
            GameSession session = host?.Session;
            if (session == null) ShowTitle();
            else Set(session.World.Run.Ended ? ScreenId.Result : ScreenId.Game);
        }

        /// <summary>The RunEnded playback finished → result screen.</summary>
        public void OnRunEnded(StepResult r) => ShowResult();

        // ------------------------------------------------------------------ actions (buttons)

        /// <summary>Title "새 런": with a resumable save first the confirm modal (F-019 AC-06), otherwise the starter screen.</summary>
        public void RequestNewRun()
        {
            if (_s.Host != null && _s.Host.SaveStatus == SaveSlotStatus.Resumable)
            {
                ConfirmingNewRun = true;
                Bump();
                return;
            }
            ShowStarter();
        }

        /// <summary>Confirm modal: ok → starter screen, cancel → stay on the title.</summary>
        public void ConfirmNewRun(bool ok)
        {
            ConfirmingNewRun = false;
            if (ok) ShowStarter();
            else Bump();
        }

        /// <summary>Starter selection (from the title or the result's "다시 하기"). Leaves a run like <see cref="ShowTitle"/>.</summary>
        public void ShowStarter()
        {
            LeaveRun();
            ConfirmingNewRun = false;
            Set(ScreenId.Starter);
        }

        /// <summary>Result screen of the attached run (nothing without a run).</summary>
        public void ShowResult()
        {
            if (_s.Host?.Session == null) return;
            Set(ScreenId.Result);
        }

        /// <summary>
        /// Starts a new run with that starter: seed = <c>AppOptions.Seed</c> or a clock seed, <c>GameHost.NewRun</c> (abandons and
        /// deletes an old save, R-028), then the game screen. Not a starter / no host → false, nothing changes.
        /// </summary>
        public bool StartRun(string starterId)
        {
            GameHost host = _s.Host;
            ContentDb db = _s.Content;
            if (host == null || db == null || starterId == null) return false;
            if (!db.TryGetSpecies(starterId, out SpeciesDef def) || !def.IsStarter) return false;
            uint seed = _s.Options.Seed ?? unchecked((uint)DateTime.Now.Ticks);
            host.NewRun(seed, starterId);
            ShowHostRun(host);
            return true;
        }

        /// <summary>Title "이어하기" (F-019): ContinueRun → game screen; a failed load keeps the title with a notice and the delete
        /// button. Returns whether the run was loaded.</summary>
        public bool ContinueRun()
        {
            GameHost host = _s.Host;
            if (host == null) return false;
            LoadResult r = host.ContinueRun();
            if (r == null || !r.Ok)
            {
                ContinueFailed = true;
                Bump();
                return false;
            }
            ContinueFailed = false;
            ShowHostRun(host);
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
