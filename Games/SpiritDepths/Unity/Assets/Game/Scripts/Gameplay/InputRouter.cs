using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// The one place that decides what a frame's input does (IC-21d, ARCHITECTURE §15.3): drop it (fader, stage, run end), use it
    /// only to stop an automatic action, open a window, run it now or keep it in the one-slot buffer. GameApp calls
    /// <see cref="Process"/> in frame step 3, <see cref="OnStepFinished"/> from the player's StepFinished (step 4) and
    /// <see cref="AfterPlayback"/> in step 5. HUD command buttons use <see cref="SubmitRaw"/>, HUD window buttons
    /// <see cref="RequestWindow"/> (review 057 R-4r).
    /// <para><b>Step 3 order</b> (first match wins): a. a stage that blocks input (062) gets only its own input; b. fader alpha ≥ 0.5
    /// → drop everything (P-01); c. run-end gate: no session or the run ended → window-opening and game input ignored — with no
    /// session at all the open windows (title settings) still get their keys first (review 057 N-1)
    /// (no FinishAll, no window, no buffer); d. automatic action phase: a press only stops it (a window-opening press then also opens
    /// its window); e. open windows and the cursor (keys through <c>Services.Keys</c>; the idle cursor takes skill keys only at the
    /// input-ready moment); f. window-opening input (window actions, Esc, right click): drop the buffer → stop hold-walk → FinishAll →
    /// (062: Banner.EndNow) → a pending choice gets only its choice window, else the pressed key's window; g. zoom (068) and h. next
    /// target (059) are not commands; i. command input (key actions, board clicks, the walker's first direction): run now when
    /// <c>Player.InputReady</c>, else buffer (last wins); a non-direction press stops hold-walk.</para>
    /// <para><b>Execute</b> (step 3i, step 5 and <see cref="SubmitRaw"/>): skills → <c>CursorWindow.TrySkill</c>, focus →
    /// <c>Focus(LastHeroTargetId)</c> at once (058; 059 swaps in the attack target), otherwise <see cref="InputMapper.Resolve"/> → <c>GameHost.Submit</c> → <see cref="OnSubmitted"/> → the
    /// player. A quiet rejection (F-027 4) is not played (no reason line, no sound) and the hero bumps (P-04).</para>
    /// </summary>
    public sealed class InputRouter
    {
        private readonly AppServices _s;
        private readonly Dictionary<StepResult, HashSet<int>> _before = new Dictionary<StepResult, HashSet<int>>();
        private HashSet<int> _wildsSnapshot;
        private GameSession _session;
        private StepResult _walkStep;
        private Pos _walkHeroBefore;

        public InputRouter(AppServices services)
        {
            _s = services ?? throw new ArgumentNullException(nameof(services));
        }

        public InputBuffer Buffer { get; } = new InputBuffer();

        public HoldWalker Walker { get; } = new HoldWalker();

        /// <summary>Settings.HoldToWalk (AppSettings.Apply): repeat while a direction key is held.</summary>
        public bool HoldToWalk { get; set; } = true;

        /// <summary>F-027 2 "자동 행동 중": from the moment an automatic command made the session AutoActive until the playback of the
        /// step that ended it is over.</summary>
        public bool AutoPhase { get; private set; }

        /// <summary>The one input-blocking test (review 057 R-12): fader alpha ≥ 0.5 or a stage clip that blocks input (062 adds the
        /// stage banner). Frame step 1 (pending OnGUI press) and step 3 read it.</summary>
        public bool UiBlocked
        {
            get
            {
                if (_s.Fader != null && _s.Fader.Alpha >= 0.5f) return true;
                return StageBlocks;
            }
        }

        /// <summary>No session, or the session's run ended (from the moment the run-ending step came in — §1.5).</summary>
        public bool RunEndLocked
        {
            get
            {
                GameSession session = _s.Host?.Session;
                return session == null || session.State == SessionState.RunEnded;
            }
        }

        /// <summary>The last quietly rejected step (F-027 4): not played and its reason line is not shown (HudTexts).</summary>
        public StepResult LastSilentReject { get; private set; }

        /// <summary>Core commands sent through <see cref="OnSubmitted"/> with a command (tests: "명령 0개").</summary>
        public int CommandsIssued { get; private set; }

        /// <summary>The last command sent to Core through <see cref="OnSubmitted"/> (tests: which command went out); none → null.</summary>
        public Command LastIssued { get; private set; }

        private bool StageBlocks
        {
            get
            {
                EventPlayer p = _s.Player;
                return p != null && p.StageActive && p.Stage != null && p.Stage.BlocksInput;
            }
        }

        // ------------------------------------------------------------------ step 3

        /// <summary>
        /// GameApp frame step 3 (see class remarks).
        /// <para>Left clicks (review 058 R-1): the click cell comes on the frame the button goes <b>up</b>, but "the press" of
        /// 3a–3f is the frame it went <b>down</b>. A press consumed there (dropped by 3a/3b/3c, used to stop an automatic action in
        /// 3d, opening a window in 3f) makes its release no input at all; a press a window used (3e) still gives the window its
        /// release, but that release never becomes a command (3i).</para>
        /// </summary>
        public void Process(InputFrame frame, float dt)
        {
            bool release = frame.LeftUp && !frame.LeftDown;
            if (release && _leftPress == PressUse.Consumed) frame = frame.WithoutLeftRelease();
            _clickToWindowsOnly = release && _leftPress == PressUse.Window;
            PressUse use = ProcessCore(frame, dt);
            if (frame.LeftDown) _leftPress = frame.LeftUp ? PressUse.Free : use;
            else if (frame.LeftUp) _leftPress = PressUse.Free;
            _clickToWindowsOnly = false;
        }

        /// <summary>What a frame's left press was used for (R-1).</summary>
        private enum PressUse
        {
            Free,
            Window,
            Consumed,
        }

        private PressUse _leftPress;
        private bool _clickToWindowsOnly;

        private PressUse ProcessCore(InputFrame frame, float dt)
        {
            GameSession session = _s.Host?.Session;
            TrackSession(session);

            // a. a stage that blocks input: only its own input.
            if (StageBlocks)
            {
                _s.Player.Stage.HandleInput(frame);
                DropIfAny(BufferDrop.ScreenChange);
                Walker.Stop();
                return PressUse.Consumed;
            }
            // b. the fader.
            if (_s.Fader != null && _s.Fader.Alpha >= 0.5f) return PressUse.Consumed;

            // c. run-end gate. With no session at all (title, starter) the open windows still get their keys first — the title's
            //    settings window closes with Esc and moves with the arrows (review 057 N-1); a session whose run ended drops all.
            if (RunEndLocked)
            {
                bool used = session == null && HandleWindows(frame);
                DropIfAny(BufferDrop.RunEnded);
                Walker.Stop();
                return used ? PressUse.Window : PressUse.Consumed;
            }

            bool windowInput = TryWindowInput(frame, out WindowId id, out object arg);

            // d. automatic action phase: a press only stops it (a window-opening press goes on to f).
            if (AutoPhase && frame.AnyPress)
            {
                Walker.Stop();
                StopAutoIfActive();
                if (!windowInput) return PressUse.Consumed;
            }
            else
            {
                // e. open windows and the cursor (the idle cursor takes skill keys only at the input-ready moment).
                if (HandleWindows(frame)) return PressUse.Window;
            }

            // f. window-opening input.
            if (windowInput)
            {
                if (OnGameScreen && InputMapper.AcceptsGameInput(session.State)) OpenWindowPath(id, arg);
                return PressUse.Consumed;
            }

            // g. zoom (068), h. next target (059): not commands, never buffered.

            // i. command input.
            if (!OnGameScreen || !InputMapper.AcceptsGameInput(session.State))
            {
                Walker.Stop();
                return PressUse.Consumed;
            }
            KeyMap keys = Keys;
            if (NonDirectionPress(frame, keys)) Walker.Stop();
            Walker.Update(frame, keys, HoldToWalk, dt);
            RawInput? raw = CommandInput(_clickToWindowsOnly ? frame.WithoutLeftRelease() : frame, keys);
            if (raw.HasValue)
            {
                Submit(raw.Value, false);
                return PressUse.Free;
            }
            if (Walker.TryTakeFirst(out Dir first)) Submit(RawInput.OfAction(HoldWalker.ActionOf(first)), true);
            return PressUse.Free;
        }

        /// <summary>
        /// HUD command buttons, tags and tests (IC-21d): the same checks in the same order as step 3 — ① UiBlocked or RunEndLocked →
        /// dropped (false); ② automatic action phase → only stops it (false); ③ not accepting game input / not on the game screen →
        /// false; ④ input ready → executed (true), else buffered (false). It stops hold-walk (not a direction key).
        /// </summary>
        public bool SubmitRaw(RawInput input)
        {
            if (UiBlocked || RunEndLocked) return false;
            GameSession session = _s.Host.Session;
            Walker.Stop();
            if (AutoPhase)
            {
                StopAutoIfActive();
                return false;
            }
            if (!OnGameScreen || !InputMapper.AcceptsGameInput(session.State)) return false;
            return Submit(input, false);
        }

        /// <summary>
        /// HUD window buttons (bag, menu, log click, party portrait — review 057 R-4r): the window path of step 3 — dropped while
        /// <see cref="UiBlocked"/> or <see cref="RunEndLocked"/> (3a–3c); during an automatic action it stops it first (3d); then 3f
        /// (drop the buffer, stop hold-walk, FinishAll, a pending choice gets only its window). Returns whether the window path ran.
        /// </summary>
        public bool RequestWindow(WindowId id, object arg = null)
        {
            if (UiBlocked || RunEndLocked || !OnGameScreen) return false;
            if (_s.Windows == null || _s.Windows.AnyModalOpen) return false;
            if (AutoPhase)
            {
                Walker.Stop();
                StopAutoIfActive();
            }
            OpenWindowPath(id, arg);
            return true;
        }

        /// <summary>
        /// Every path that sent a command to Core calls this with the result (Execute, step 5 Continue, WindowContext.Submit). 058:
        /// the automatic action phase starts here; the drop rules get the wilds the party saw before the step. <paramref name="issued"/>
        /// null = Continue / StopAuto.
        /// </summary>
        public void OnSubmitted(Command issued, StepResult r)
        {
            if (r == null) return;
            if (issued != null)
            {
                CommandsIssued++;
                LastIssued = issued;
            }
            World w = _s.Host?.Session?.World;
            HashSet<int> before = _wildsSnapshot ?? StepAlerts.VisibleWilds(w);
            _before[r] = before;
            if (_before.Count > 64) _before.Clear();
            _wildsSnapshot = StepAlerts.VisibleWilds(w);
            if (r.State == SessionState.AutoActive) AutoPhase = true;
        }

        // ------------------------------------------------------------------ steps 4 and 5

        /// <summary>Frame step 4 (the player's StepFinished): buffer drop rules and hold-walk stops (F-027 2·3).</summary>
        public void OnStepFinished(StepResult r)
        {
            if (r == null) return;
            GameSession session = _s.Host?.Session;
            World w = session?.World;
            _before.TryGetValue(r, out HashSet<int> before);
            _before.Remove(r);
            if (StepAlerts.DiscardsBuffer(r, before, w)) DropIfAny(BufferDrop.StopEvent);
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i].Kind == EventKind.FloorEntered) DropIfAny(BufferDrop.FloorArrival);
                else if (r.Events[i].Kind == EventKind.RunEnded) DropIfAny(BufferDrop.RunEnded);
            }
            if (session != null && (session.State == SessionState.AwaitingLearnChoice || session.State == SessionState.AwaitingItemChoice))
                DropIfAny(BufferDrop.ChoiceWindow);
            if (ReferenceEquals(r, _walkStep))
            {
                _walkStep = null;
                if (StepAlerts.StopsHoldWalk(r, before, w, _walkHeroBefore)) Walker.Stop();
            }
        }

        /// <summary>
        /// Frame step 5, at the input-ready moment (and when steps 1–4 did not block): ① an automatic action with no press this frame →
        /// <c>GameHost.Continue</c>; ② else the buffered input; ③ else a hold-walk repeat — stopped instead when a wild the party
        /// sees stands on the next cell (F-027 3, AC-08).
        /// </summary>
        public void AfterPlayback(InputFrame frame)
        {
            EventPlayer player = _s.Player;
            if (player == null || !player.InputReady) return;
            GameSession session = _s.Host?.Session;
            if (AutoPhase && (session == null || session.State != SessionState.AutoActive)) AutoPhase = false;
            if (session == null || UiBlocked || RunEndLocked || !OnGameScreen) return;
            if (_s.Windows != null && _s.Windows.AnyModalOpen) return;
            if (session.State == SessionState.AutoActive)
            {
                if (frame.AnyPress) return;
                StepResult r = _s.Host.Continue();
                OnSubmitted(null, r);
                player.Enqueue(r);
                player.Tick(0f);
                return;
            }
            if (!InputMapper.AcceptsGameInput(session.State)) return;
            if (Buffer.TryTake(out RawInput raw))
            {
                Execute(raw, raw.Kind == RawKind.Action && HoldWalker.TryDirOf(raw.Action, out _));
                return;
            }
            if (Walker.TryRepeat(out Dir d))
            {
                if (StepAlerts.WildAhead(session.World, d))
                {
                    Walker.Stop();
                    return;
                }
                Execute(RawInput.OfAction(HoldWalker.ActionOf(d)), true);
            }
        }

        /// <summary>Screen change (ScreenFlow): drop the buffer, stop hold-walk, finish the playback (IC-21d).</summary>
        public void OnScreenChange()
        {
            Buffer.Drop(BufferDrop.ScreenChange);
            Walker.Stop();
            AutoPhase = false;
            _s.Player?.FinishAll();
        }

        // ------------------------------------------------------------------ helpers

        private KeyMap Keys => _s.Keys ?? KeyMap.Default();

        /// <summary>A run is shown on the game screen (no screens installed → any session).</summary>
        private bool OnGameScreen
        {
            get
            {
                if (_s.Host?.Session == null) return false;
                return !(_s.Screens is ScreenFlow flow) || flow.Current == ScreenId.Game;
            }
        }

        private void TrackSession(GameSession session)
        {
            if (ReferenceEquals(session, _session)) return;
            _session = session;
            Buffer.Drop(BufferDrop.ScreenChange);
            Walker.Stop();
            AutoPhase = false;
            _before.Clear();
            _walkStep = null;
            _wildsSnapshot = StepAlerts.VisibleWilds(session?.World);
        }

        /// <summary>Step 3e: an open modal stops hold-walk; a window that used the input ends the frame's input handling.</summary>
        private bool HandleWindows(InputFrame frame)
        {
            WindowHost windows = _s.Windows;
            if (windows == null) return false;
            if (windows.AnyModalOpen) Walker.Stop();
            if (!frame.AnyInput || !windows.HandleInput(frame)) return false;
            Walker.Stop();
            return true;
        }

        private void DropIfAny(BufferDrop reason)
        {
            if (Buffer.HasValue) Buffer.Drop(reason);
        }

        private void StopAutoIfActive()
        {
            GameSession session = _s.Host?.Session;
            if (session == null || session.State != SessionState.AutoActive) return;
            _s.Host.StopAuto();
            StepResult r = session.LastResult;
            OnSubmitted(null, r);
            _s.Player.Enqueue(r);
        }

        /// <summary>Bag / party / log / examine actions, Esc (menu), a right click on a board cell (info panel).</summary>
        private bool TryWindowInput(InputFrame f, out WindowId id, out object arg)
        {
            id = WindowId.Bag;
            arg = null;
            KeyMap keys = Keys;
            if (f.Pressed.Has(GameKey.Escape))
            {
                id = WindowId.EscMenu;
                return true;
            }
            for (int i = 0; i < KeyMap.ActionCount; i++)
            {
                var a = (KeyAction)i;
                if (!InputMapper.IsWindowAction(a) || !keys.Pressed(f, a)) continue;
                id = InputMapper.WindowOf(a);
                return true;
            }
            if (f.RightClick && f.RightClickCell.HasValue)
            {
                id = WindowId.Info;
                arg = f.RightClickCell.Value;
                return true;
            }
            return false;
        }

        private void OpenWindowPath(WindowId id, object arg)
        {
            Buffer.Drop(BufferDrop.WindowKey);
            Walker.Stop();
            _s.Player?.FinishAll();
            // 062: Banner.EndNow() here.
            GameSession session = _s.Host?.Session;
            if (session != null && (session.State == SessionState.AwaitingLearnChoice || session.State == SessionState.AwaitingItemChoice))
                return;   // only the choice window opens (ChoiceAllowed is true now — it opens at this frame's Refresh)
            _s.Windows?.Open(id, arg);
        }

        private static bool NonDirectionPress(InputFrame f, KeyMap keys)
        {
            if (f.LeftDown || f.RightClick) return true;
            if (f.Pressed.IsEmpty) return false;
            for (int i = 1; i < KeySet.Capacity; i++)
            {
                var k = (GameKey)i;
                if (f.Pressed.Has(k) && !HoldWalker.IsDirectionKey(k, keys)) return true;
            }
            return false;
        }

        /// <summary>The command input of this frame (not the walker's direction): the first pressed key action in table order (move
        /// actions excluded — the walker has them), keypad 5, then a board click.</summary>
        private static RawInput? CommandInput(InputFrame f, KeyMap keys)
        {
            for (int i = 0; i < KeyMap.ActionCount; i++)
            {
                var a = (KeyAction)i;
                if (HoldWalker.TryDirOf(a, out _) || InputMapper.IsWindowAction(a)) continue;
                if (a == KeyAction.ZoomIn || a == KeyAction.ZoomOut || a == KeyAction.NextTarget) continue;
                if (keys.Pressed(f, a)) return RawInput.OfAction(a);
            }
            if (f.Pressed.Has(GameKey.Num5)) return RawInput.OfAction(KeyAction.WaitOrPickUp);
            if (f.ClickCell.HasValue) return RawInput.OfClick(f.ClickCell.Value);
            return null;
        }

        /// <summary>Runs now at the input-ready moment, else buffers (last wins). Returns whether it ran.</summary>
        private bool Submit(RawInput raw, bool walk)
        {
            if (_s.Player.InputReady)
            {
                Execute(raw, walk);
                return true;
            }
            Buffer.Put(raw);
            return false;
        }

        private void Execute(RawInput raw, bool walk)
        {
            GameSession session = _s.Host?.Session;
            World w = session?.World;
            if (w?.Hero == null) return;
            KeyAction action = raw.Kind == RawKind.Action ? raw.Action : default;
            bool isAction = raw.Kind == RawKind.Action || (raw.Kind == RawKind.Button && InputMapper.TryButtonAction(raw.ButtonName, out action));
            CursorWindow cursor = _s.Windows?.Get(WindowId.Cursor) as CursorWindow;
            if (isAction)
            {
                switch (action)
                {
                    case KeyAction.Skill1:
                    case KeyAction.Skill2:
                    case KeyAction.Skill3:
                    {
                        int slot = action - KeyAction.Skill1 + 1;
                        if (cursor != null) cursor.TrySkill(slot, null);
                        else Send(Command.UseMove(slot), w, false);
                        return;
                    }
                    case KeyAction.Focus:
                        // F-024 table / F-009 AC-15: F4 outside the cursor focuses at once. Until 059 adds the attack target
                        // (F-028 "조준·집중과 같은 대상", BeginFocus(Target.Id)) the target is the hero's last target (IC-18) —
                        // opening the focus cursor here would drop the one-key focus the party window's 집중 button does not have.
                        if (w.LastHeroTargetId.HasValue) Send(Command.Focus(w.LastHeroTargetId.Value), w, false);
                        return;
                    case KeyAction.Resume:
                    case KeyAction.NextTarget:
                    case KeyAction.Approach:
                        return;   // 059
                }
            }
            Command c = InputMapper.Resolve(raw, new MapContext { World = w, Keys = Keys });
            if (c == null) return;
            Send(c, w, walk);
        }

        private void Send(Command c, World w, bool walk)
        {
            Pos heroBefore = w.Hero.Pos;
            StepResult r = _s.Host.Submit(c);
            OnSubmitted(c, r);
            if (r == null) return;
            if (!r.Accepted && InputMapper.IsSilentReject(c, r.Reject, w))
            {
                // F-027 4: no reason line, no sound — the P-04 bump only (a rejected step changes nothing).
                LastSilentReject = r;
                Walker.Stop();
                if (c.Kind == CommandKind.Move) _s.Board?.Bump(w.Hero.Id, c.Dir);
                return;
            }
            if (walk)
            {
                _walkStep = r;
                _walkHeroBefore = heroBefore;
            }
            _s.Player.Enqueue(r);
            _s.Player.Tick(0f);
        }
    }
}
