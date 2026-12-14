using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// What the P15 windows share (ARCHITECTURE §2.2 P15 row, IC-18): the app services, the P14 screen flow, the window
    /// instances (so a window can open another one) and the one command path of every window button and key.
    /// <para><b>Commands</b> (<see cref="Submit"/>) take the HUD's path: finish the playback, stop an active Travel/Rest
    /// instead (F-023 AC-09), else <c>GameHost.Submit</c> → EventPlayer. Nothing is sent off the game screen or after the run
    /// ended (AD-41). Core state changes only through GameHost's public methods (CODING_CONVENTION §3).</para>
    /// <para><b>Clock</b> (<see cref="Clock"/>): the guide toast (6 s), the boss phase flash (≤ 1.5 s) and the hover tooltip
    /// (0.5 s) read this clock — by default the presentation clock <c>AppServices.FxTime</c> (IC-21b, 058: the sum of the frame
    /// times given to <c>GameApp.ProcessFrame</c>; display only, never a rule input); PlayMode tests may still set a fake clock.</para>
    /// </summary>
    public sealed class WindowContext
    {
        private readonly List<IWindow> _windows = new List<IWindow>();

        public WindowContext(AppServices services)
        {
            S = services ?? throw new ArgumentNullException(nameof(services));
            Clock = () => (float)S.FxTime;
        }

        public AppServices S { get; }

        /// <summary>The P14 flow; null when the screens are not installed (then a session counts as the game screen).</summary>
        public ScreenFlow Flow => S.Screens as ScreenFlow;

        /// <summary>Seconds for UI timers (see class remarks). Never null.</summary>
        public Func<float> Clock { get; set; }

        public float Now => Clock != null ? Clock() : 0f;

        public GameHost Host => S.Host;

        public GameSession Session => S.Host?.Session;

        public World World => Session?.World;

        /// <summary>A run is shown on the game screen (content loaded, session, flow on Game).</summary>
        public bool OnGameScreen
        {
            get
            {
                if (S.ContentErrors.Count > 0 || Session == null) return false;
                ScreenFlow flow = Flow;
                return flow == null || flow.Current == ScreenId.Game;
            }
        }

        /// <summary>
        /// The learn / item choice windows may open (IC-21a, P-22): <c>!Player.Blocking</c> — the choice window opens on the frame after
        /// the playback of its step (growth effects included) ended. 062 adds <c>&amp;&amp; !Banner.HoldsChoice</c>.
        /// </summary>
        public bool ChoiceAllowed => (S.Player == null || !S.Player.Blocking) && !(S.Banner != null && S.Banner.HoldsChoice);

        /// <summary>Commands may be sent: game screen and the run has not ended (AD-41).</summary>
        public bool CanCommand => OnGameScreen && InputMapper.AcceptsGameInput(Session.State);

        /// <summary>The run waits for a plain command (no learn / item choice, no Travel/Rest).</summary>
        public bool AwaitingCommand => CanCommand && Session.State == SessionState.AwaitingCommand;

        public BagWindow Bag { get; internal set; }

        public ItemMenuWindow ItemMenu { get; internal set; }

        public PartyWindow Party { get; internal set; }

        public ReleaseConfirmWindow Release { get; internal set; }

        public EscMenuWindow EscMenu { get; internal set; }

        public SettingsWindow Settings { get; internal set; }

        public InfoPanel Info { get; internal set; }

        public CursorWindow Cursor { get; internal set; }

        public ItemChoiceWindow ItemChoice { get; internal set; }

        public LearnChoiceWindow LearnChoice { get; internal set; }

        /// <summary>The hover tooltip layer (not a window).</summary>
        public InfoTooltipLayer Tooltip { get; internal set; }

        /// <summary>The guide notice layer (not a window).</summary>
        public GuideToastLayer Toast { get; internal set; }

        /// <summary>The boss bar layer (not a window).</summary>
        public BossBarLayer BossBar { get; internal set; }

        /// <summary>The P15 windows in registration order.</summary>
        public IReadOnlyList<IWindow> Windows => _windows;

        internal void Add(IWindow w) => _windows.Add(w);

        /// <summary>
        /// Same path as a key (see class remarks). Returns the step (also a rejected one), or null when nothing was sent (off
        /// the game screen, run ended, or the input only stopped Travel/Rest).
        /// </summary>
        public StepResult Submit(Command c)
        {
            GameHost host = Host;
            GameSession session = host?.Session;
            if (c == null || session == null || !CanCommand) return null;
            S.Player.FinishAll();
            if (session.State == SessionState.AutoActive)
            {
                Command running = S.Router?.AutoCommand;   // review 057 N-8: the stop of the running command → Resume stores it
                host.StopAuto();
                S.Router?.OnSubmitted(running, session.LastResult);
                S.Player.Enqueue(session.LastResult);
                return null;
            }
            S.Router?.Resume.OnIssued(c);
            StepResult r = host.Submit(c);
            S.Router?.OnSubmitted(c, r);   // IC-21d: every path that sends a command reports its result
            S.Player.Enqueue(r);
            return r;
        }

        /// <summary>
        /// Another open window (P15 or P14's log) draws above <paramref name="me"/>: its buttons must be disabled (IMGUI gives a
        /// click to the first button drawn under the mouse, review 016 R-3).
        /// </summary>
        public bool CoveredAbove(IWindow me)
        {
            WindowHost host = S.Windows;
            if (host == null || me == null) return false;
            for (int i = 0; i < _windows.Count; i++)
            {
                IWindow w = _windows[i];
                if (!ReferenceEquals(w, me) && w.IsOpen && w.Visible && w.Order > me.Order) return true;
            }
            IWindow log = host.Get(WindowId.Log);
            return log != null && log.IsOpen && log.Order > me.Order;
        }

        /// <summary>Closes every P15 window (screen change, "저장하고 타이틀로"). The choice windows follow the run's state.</summary>
        public void CloseAll()
        {
            for (int i = 0; i < _windows.Count; i++) _windows[i].Close();
            Cursor?.Cancel();   // already ended by its Close() (any choice — W2-1); kept so CloseAll never depends on that
        }
    }
}
