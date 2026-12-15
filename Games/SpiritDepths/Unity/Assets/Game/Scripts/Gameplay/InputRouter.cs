using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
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
    /// <para><b>Execute</b> (step 3i, step 5 and <see cref="SubmitRaw"/>): skills → <c>CursorWindow.TrySkill(slot, Target.Id)</c>, focus →
    /// <c>Focus(Target.Id)</c> at once (F-009 AC-15, F-028 "조준·집중과 같은 대상"); with no attack target F4 sends nothing and shows
    /// <c>Texts.Reject(NoTarget)</c> with one <c>sfx_reject</c> (068, F-028 AC-21 g — Runtime only, the resume slot stays), resume (R) → the
    /// <see cref="Resume"/> slot's command again (its rejection is never quiet), next target → <see cref="NextTargetNow"/>, otherwise
    /// <see cref="InputMapper.Resolve"/> (with the attack target for Q) → <c>Notices.Clear</c> · <c>Resume.OnIssued</c> →
    /// <c>GameHost.Submit</c> → <see cref="OnSubmitted"/> → the player. A quiet rejection (F-027 4) is not played (no reason line, no
    /// sound) and the hero bumps (P-04).</para>
    /// <para><b>Step 3h</b> (059): the NextTarget action is not a command and never buffered — <see cref="NextTargetNow"/> at once
    /// (<see cref="SubmitRaw"/> the same, review 057 N-2).</para>
    /// <para><b>Step 3g and the drag-look</b> (068, F-027 8 / P-65): on the game screen with no modal window, the wheel over the board
    /// (or not over a UI item), the 확대/축소 keys and keypad +/− step the zoom (<c>CameraRig.StepZoom</c>; a changed offset is saved
    /// with <c>GameHost.UpdateSettings</c>) — never a command, never buffered; the frame then goes on to h and i so the hold-walker
    /// sees its releases (a zoom key does not stop hold-walk, review 068 R-1). A left press over the board that step 3 left free arms a
    /// drag; once the mouse is more than 8 × <c>Zoom</c> screen pixels from the press the camera follows the hand
    /// (<c>CameraRig.Pan</c>, <c>cursor_grab</c>) and the release is no click. The next command returns the camera (P-65 돌아감).</para>
    /// <para><b>No session</b> (068, P-64): after the open windows, the screen flow gets the keys (<c>ScreenFlow.HandleInput</c> — the
    /// starter screen's ←/→, 1–3, Enter and Esc).</para>
    /// </summary>
    public sealed class InputRouter
    {
        /// <summary>P-13: the hero wait text.</summary>
        public const string WaitDots = "...";

        private readonly AppServices _s;
        private readonly Dictionary<StepResult, HashSet<int>> _before = new Dictionary<StepResult, HashSet<int>>();
        private HashSet<int> _wildsSnapshot;
        private GameSession _session;
        private StepResult _walkStep;
        private Pos _walkHeroBefore;
        private Pos? _heroPos;
        private bool _resumeSend;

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

        /// <summary>F-028 attack target (059): refreshed every frame (GameApp step 6) and before Q / skills / F4.</summary>
        public AttackTarget Target { get; } = new AttackTarget();

        /// <summary>F-028 resume slot (059): what R sends again.</summary>
        public ResumeSlot Resume { get; } = new ResumeSlot();

        /// <summary>The Travel / Approach / Rest whose automatic action runs now (null when none). StopAuto paths pass it to
        /// <see cref="OnSubmitted"/> as the issued command (review 057 N-8) — that is the stop of the running command, not a new one.</summary>
        public Command AutoCommand { get; private set; }

        /// <summary>A stage clip that blocks input, the stage banner (P-22 bellcrab defeat) or a floor card that is not a player stage yet
        /// (the entry card before its arrival step plays — 062).</summary>
        private bool StageBlocks
        {
            get
            {
                if (PlayerStageBlocks) return true;
                if (_s.Banner != null && _s.Banner.BlocksInput) return true;
                return _s.Transitions != null && _s.Transitions.CardActive && !_s.Transitions.Done;
            }
        }

        private bool PlayerStageBlocks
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
            if (UpdateDrag(frame)) frame = frame.WithoutLeftRelease();   // 068: the release that ends a drag-look is no click
            else if (release && _dragReleasePending)
            {
                _dragReleasePending = false;   // review 068 W-1 / W-5: the release of a drag-look that a block or a modal ended
                frame = frame.WithoutLeftRelease();
            }
            if (frame.LeftDown) _dragReleasePending = false;
            _clickToWindowsOnly = release && _leftPress == PressUse.Window;
            PressUse use = ProcessCore(frame, dt);
            if (frame.LeftDown)
            {
                _leftPress = frame.LeftUp ? PressUse.Free : use;
                if (!frame.LeftUp && use == PressUse.Free) ArmDrag(frame);
            }
            else if (frame.LeftUp) _leftPress = PressUse.Free;
            _clickToWindowsOnly = false;
        }

        // ------------------------------------------------------------------ 068: drag-look (P-65)

        private bool _dragArmed, _dragging, _dragReleasePending;
        private UnityEngine.Vector2 _dragFrom, _dragLast;

        /// <summary>068 (P-65): a drag-look moves the camera now (tests).</summary>
        public bool Dragging => _dragging;

        /// <summary>A free left press over the board (not over a UI item that takes clicks) on the game screen arms a drag.</summary>
        private void ArmDrag(InputFrame frame)
        {
            EndDrag();
            if (_s.Camera == null || !OnGameScreen || ModalOpen) return;
            if (!frame.HoverCell.HasValue && _s.Ui != null && _s.Ui.HitTest(frame.Mouse)) return;
            _dragArmed = true;
            _dragFrom = _dragLast = frame.Mouse;
        }

        /// <summary>
        /// Before step 3: an armed press that moved more than half a cell (8 × <c>Zoom</c> screen pixels — exactly half a cell is still a
        /// click, F-027 8) becomes a drag-look and the camera follows the full mouse delta. Returns true for the release that ends a
        /// drag-look (the caller strips it). A frame without the button held or released (lost release), leaving the game screen or a
        /// modal window ends it.
        /// </summary>
        private bool UpdateDrag(InputFrame frame)
        {
            if (!_dragArmed) return false;
            CameraRig cam = _s.Camera;
            if (!frame.LeftHeld && !frame.LeftUp)
            {
                EndDrag();   // the release was lost (focus change): nothing to strip
                return false;
            }
            if (cam == null || !OnGameScreen || ModalOpen || UiBlocked)
            {
                // review 068 W-1: blocked input (3a/3b) moves no camera (the P-21 arrival pan stays); a modal window, a screen change or a
                // block ends the drag-look, and its release is still no click (nor an outside click for the window).
                bool was = _dragging;
                EndDrag();
                if (!was) return false;
                if (frame.LeftUp) return true;
                _dragReleasePending = true;
                return false;
            }
            UnityEngine.Vector2 delta = frame.Mouse - (_dragging ? _dragLast : _dragFrom);
            if (!_dragging && (frame.Mouse - _dragFrom).magnitude > DragThreshold(cam.Zoom) + 1e-3f)
            {
                _dragging = true;
                if (_s.PixelCursor != null) _s.PixelCursor.Grabbing = true;
            }
            if (_dragging && delta != UnityEngine.Vector2.zero)
            {
                // grab style: the board follows the hand, so the camera moves the other way (GUI y is down, world y up)
                float k = cam.WorldPerPixel;
                cam.Pan(new UnityEngine.Vector2(-delta.x * k, delta.y * k));
            }
            _dragLast = frame.Mouse;
            if (!frame.LeftUp) return false;
            bool wasDragging = _dragging;
            EndDrag();
            return wasDragging;
        }

        private void EndDrag()
        {
            if (_dragging)
            {
                if (_s.PixelCursor != null) _s.PixelCursor.Grabbing = false;
                _s.Camera?.EndPan();
            }
            _dragArmed = false;
            _dragging = false;
        }

        /// <summary>F-027 8: half a cell in screen pixels at zoom step <paramref name="zoom"/> (a longer move is a drag).</summary>
        public static float DragThreshold(int zoom) => 8f * Math.Max(1, zoom);

        private bool ModalOpen => _s.Windows != null && _s.Windows.AnyModalOpen;

        // ------------------------------------------------------------------ 068: zoom (step 3g)

        /// <summary>Step 3g: the zoom input of this frame (+1 in, −1 out, 0 none). The wheel counts only over the board or off the UI.</summary>
        private int ZoomInput(InputFrame frame, KeyMap keys)
        {
            if (keys.Pressed(frame, KeyAction.ZoomIn) || frame.Pressed.Has(GameKey.NumPlus)) return 1;
            if (keys.Pressed(frame, KeyAction.ZoomOut) || frame.Pressed.Has(GameKey.NumMinus)) return -1;
            if (frame.WheelDelta == 0f) return 0;
            if (!frame.HoverCell.HasValue && _s.Ui != null && _s.Ui.HitTest(frame.Mouse)) return 0;
            return frame.WheelDelta > 0f ? 1 : -1;
        }

        /// <summary>068 (F-027 8): one zoom step; a changed offset is saved in the profile settings (F-027 AC-15). Presentation only.</summary>
        private void StepZoom(int delta)
        {
            CameraRig cam = _s.Camera;
            if (cam == null || !cam.StepZoom(delta)) return;
            GameHost host = _s.Host;
            if (host?.Profile?.Settings != null) host.UpdateSettings(host.Profile.Settings.WithZoomOffset(cam.ZoomOffset));
        }

        /// <summary>Step 3c with no session (068, P-64): the screen flow's own keys (starter select). No modal window may be open.</summary>
        private bool HandleScreen(InputFrame frame)
        {
            if (ModalOpen || !frame.AnyInput) return false;
            return _s.Screens is ScreenFlow flow && flow.HandleInput(frame, Keys);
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
                if (PlayerStageBlocks) _s.Player.Stage.HandleInput(frame);
                else if (_s.Transitions != null && _s.Transitions.CardActive) _s.Transitions.HandleInput(frame);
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
                // 068 (review 067 W-1): the bare release still reaches an open modal window after the run ended (it is no input).
                bool used = (session == null || BareReleaseToModal(frame)) && HandleWindows(frame);
                if (!used && session == null) used = HandleScreen(frame);   // 068 (P-64): the starter screen's keys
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

            // g. zoom (068): not a command, never buffered. The frame goes on (review 068 R-1): the hold-walker must still see this
            //    frame's direction releases, or a release that comes with a wheel delta would leave it walking.
            KeyMap keys = Keys;
            int zoom = OnGameScreen && !ModalOpen ? ZoomInput(frame, keys) : 0;
            if (zoom != 0) StepZoom(zoom);

            // h. next target (059): not a command, never buffered — at once.
            if (keys.Pressed(frame, KeyAction.NextTarget))
            {
                Walker.Stop();
                if (OnGameScreen && InputMapper.AcceptsGameInput(session.State)) NextTargetNow(session.World);
                return PressUse.Free;
            }

            // i. command input.
            if (!OnGameScreen || !InputMapper.AcceptsGameInput(session.State))
            {
                Walker.Stop();
                return PressUse.Consumed;
            }
            // 062 (P-22 AC-06 b, F-029 AC-07): a pending choice whose window a boss banner still holds shut — a game key is dropped
            // (not executed, not buffered); the window opens the frame after the banner (WindowContext.ChoiceAllowed).
            if (ChoiceHeldByBanner(session))
            {
                Walker.Stop();
                DropIfAny(BufferDrop.ChoiceWindow);
                return PressUse.Consumed;
            }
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
        /// dropped (false); ② automatic action phase → only stops it (false); ③ not accepting game input / not on the game screen / a
        /// choice a boss banner holds shut (062) → false; ④ the NextTarget action (danger tag) → <see cref="NextTargetNow"/> at once, never buffered (true — 3h, review 057 N-2);
        /// ⑤ input ready → executed (true), else buffered (false). It stops hold-walk (not a direction key).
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
            if (!OnGameScreen || !InputMapper.AcceptsGameInput(session.State) || ChoiceHeldByBanner(session)) return false;
            if (input.Kind == RawKind.Action && input.Action == KeyAction.NextTarget)
            {
                NextTargetNow(session.World);
                return true;
            }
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
        /// Every path that sent a command to Core calls this with the result (Execute, step 5 Continue, StopAuto, WindowContext.Submit).
        /// <paramref name="issued"/> = the command sent; null = Continue; <see cref="AutoCommand"/> = the stop of the running automatic
        /// command (StopAuto — not counted as a new command, review 057 N-8).
        /// <list type="number">
        /// <item>058: the drop rules get the wilds the party saw before the step; the automatic action phase starts here.</item>
        /// <item>059 notices (IC-21d "알림 줄 규칙"): the old line goes (<c>Notices.Clear</c> — so the window path clears stale lines too);
        /// a rejected result that is not quiet shows its reason line — for a <c>Move</c> Blocked by an icebound ally the CONTENT §16.7
        /// line instead (F-027 AC-10); a <c>Travel(…, descend)</c> that stopped as Arrived without FloorEntered, or an accepted
        /// <c>Move</c> that put the hero on the down stairs, shows the stairs hint (no sound).</item>
        /// <item>059: <see cref="Resume"/> stores / clears (F-028 "이어 가기"); the attack target follows the new world (forgotten on
        /// floor arrival and run end); the camera returns to the hero (P-57, P-65).</item>
        /// </list>
        /// </summary>
        public void OnSubmitted(Command issued, StepResult r)
        {
            if (r == null) return;
            bool stopOfRunning = issued != null && AutoCommand != null && ReferenceEquals(issued, AutoCommand);
            Command fresh = stopOfRunning ? null : issued;
            if (fresh != null)
            {
                CommandsIssued++;
                LastIssued = fresh;
            }
            World w = _s.Host?.Session?.World;
            HashSet<int> before = _wildsSnapshot ?? StepAlerts.VisibleWilds(w);
            _before[r] = before;
            if (_before.Count > 64) _before.Clear();
            _wildsSnapshot = StepAlerts.VisibleWilds(w);

            // 059: the automatic command this result belongs to, then notices, resume, target and camera.
            Command auto = fresh != null ? (StartsAutomation(fresh) ? fresh : null) : AutoCommand;
            Pos heroBefore = _heroPos ?? (w?.Hero != null ? w.Hero.Pos : default);
            bool floorOrEnd = HasEvent(r, EventKind.FloorEntered) || HasEvent(r, EventKind.RunEnded);
            _s.Notices.Clear();
            ShowNotice(fresh, auto, r, heroBefore, w);
            Resume.OnResult(auto, fresh, r, heroBefore, w);
            if (floorOrEnd) Target.Forget();
            Target.Refresh(w);
            _s.Camera?.ReturnToHero();

            if (r.State == SessionState.AutoActive)
            {
                AutoPhase = true;
                AutoCommand = auto;
            }
            else AutoCommand = null;
            _heroPos = w?.Hero != null ? w.Hero.Pos : (Pos?)null;
        }

        /// <summary>
        /// Step 3h / <see cref="SubmitRaw"/> / the danger tag (F-028 Tab): the next attack target at once; when its cell is not wholly
        /// inside the board safe area the camera looks at its picture (<c>CameraRig.LookAt</c>, P-57) until the next command goes to
        /// Core. No visible wild → nothing.
        /// </summary>
        public void NextTargetNow(World w)
        {
            if (w?.Hero == null) return;
            Target.Next(w);
            if (!Target.Id.HasValue) return;
            Creature c = w.Get(Target.Id.Value);
            CameraRig cam = _s.Camera;
            if (c == null || cam == null || cam.CellInSafeArea(c.Pos)) return;
            UnityEngine.Vector2 focus = _s.Board != null ? _s.Board.SpriteCenter(c.Id) : (UnityEngine.Vector2)BoardView.CellCenter(c.Pos);
            cam.LookAt(focus);
        }

        /// <summary>The CONTENT §16.7 line for a <c>Move</c> blocked by an icebound ally (F-027 AC-10).</summary>
        public const string IceboundAllyLine = "꽁꽁 언 동료와는 자리를 바꿀 수 없어요.";

        /// <summary>The CONTENT §16.7 stairs hint before <c>Keys.Format</c> (F-028 "계단 도착 안내").</summary>
        public const string StairsHintText = "계단이에요. {키:내려가기} 키로 내려가요.";

        private void ShowNotice(Command fresh, Command auto, StepResult r, Pos heroBefore, World w)
        {
            if (w?.Hero == null) return;
            if (!r.Accepted)
            {
                if (fresh != null && !_resumeSend && InputMapper.IsSilentReject(fresh, r.Reject, w)) return;
                string line = fresh != null && IceboundAllyBlocks(fresh, r, w) ? IceboundAllyLine : HudTexts.RejectLine(r);
                _s.Notices.Show(line, true);
                return;
            }
            // Review 059 W-2: a result that ended the run (the hero fainted during the arrival step) never shows the hint.
            bool ended = HasEvent(r, EventKind.RunEnded);
            bool arrivedAtStairs = auto != null && auto.Kind == CommandKind.Travel && auto.ThenDescend &&
                                   StoppedAs(r, AutoStopReason.Arrived) && !HasEvent(r, EventKind.FloorEntered) && !ended;
            bool steppedOnStairs = fresh != null && fresh.Kind == CommandKind.Move && w.Hero.Pos != heroBefore &&
                                   InputMapper.OnStairs(w, w.Hero.Pos) && !HasEvent(r, EventKind.FloorEntered) && !ended;
            if (arrivedAtStairs || steppedOnStairs) _s.Notices.Show(Keys.Format(StairsHintText), false);
        }

        /// <summary>A Move rejected as Blocked whose target cell holds an icebound ally.</summary>
        private static bool IceboundAllyBlocks(Command c, StepResult r, World w)
        {
            if (c.Kind != CommandKind.Move || r.Reject != RejectReason.Blocked) return false;
            Creature there = w.CreatureAt(w.Hero.Pos.Step(c.Dir));
            return there != null && there.Side == Side.Ally && MovementRules.IsIcebound(there);
        }

        private static bool StartsAutomation(Command c) =>
            c.Kind == CommandKind.Travel || c.Kind == CommandKind.Approach || c.Kind == CommandKind.Rest;

        private static bool HasEvent(StepResult r, EventKind kind)
        {
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i].Kind == kind) return true;
            }
            return false;
        }

        private static bool StoppedAs(StepResult r, AutoStopReason reason)
        {
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i] is AutoStoppedEvent a && a.Reason == reason) return true;
            }
            return false;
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
                if (r.Events[i].Kind == EventKind.FloorEntered)
                {
                    DropIfAny(BufferDrop.FloorArrival);
                    Target.Forget();
                    _s.Notices.Clear();
                }
                else if (r.Events[i].Kind == EventKind.RunEnded)
                {
                    DropIfAny(BufferDrop.RunEnded);
                    Target.Forget();
                    Resume.Clear();
                }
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

        /// <summary>Screen change (ScreenFlow, AttachHost): drop the buffer, stop hold-walk, finish the playback (IC-21d); 059: forget
        /// the attack target, empty the resume slot (title, continue) and clear the notice line.</summary>
        public void OnScreenChange()
        {
            Buffer.Drop(BufferDrop.ScreenChange);
            Walker.Stop();
            AutoPhase = false;
            AutoCommand = null;
            _s.Player?.FinishAll();
            // 060 (§1.5): a screen change ends every overlay effect and the screen flash.
            _s.Board?.ClearOverlays();
            _s.Flash?.Clear();
            // 062: the banners end and the scheduled music request is cancelled (P-24 AC-06 — "화면 전환이 시작").
            _s.Banner?.Clear();
            _s.Sound?.Music.CancelScheduled();
            Target.Forget();
            Resume.Clear();
            _s.Notices.Clear();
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
            AutoCommand = null;
            _heroPos = session?.World?.Hero != null ? session.World.Hero.Pos : (Pos?)null;
            Target.Forget();
            Resume.Clear();
            _s.Notices.Clear();
        }

        /// <summary>
        /// Step 3e: an open modal stops hold-walk; a window that used the input ends the frame's input handling.
        /// <para>068 (review 067 W-1, P-51 "창 바깥 클릭 = Esc"): a frame with no <c>AnyInput</c> is still handed to the windows when it
        /// carries a bare left release and a modal window is open — over the modal scrim that release has no board cell, so it is no
        /// input, yet <c>WindowBase</c> needs it to turn a press + release outside its frame into its Esc (a press inside and a release
        /// outside is no Esc — the window keeps where the press went down). Blocked frames (3a, 3b) never get here.</para>
        /// </summary>
        private bool HandleWindows(InputFrame frame)
        {
            WindowHost windows = _s.Windows;
            if (windows == null) return false;
            if (windows.AnyModalOpen) Walker.Stop();
            if (!frame.AnyInput && !BareReleaseToModal(frame)) return false;
            if (!windows.HandleInput(frame)) return false;
            Walker.Stop();
            return true;
        }

        /// <summary>068 (review 067 W-1): a left release with no other input while a modal window is open.</summary>
        private bool BareReleaseToModal(InputFrame frame) =>
            frame.LeftUp && !frame.AnyInput && _s.Windows != null && _s.Windows.AnyModalOpen;

        private void DropIfAny(BufferDrop reason)
        {
            if (Buffer.HasValue) Buffer.Drop(reason);
        }

        private void StopAutoIfActive()
        {
            GameSession session = _s.Host?.Session;
            if (session == null || session.State != SessionState.AutoActive) return;
            Command running = AutoCommand;
            _s.Host.StopAuto();
            StepResult r = session.LastResult;
            OnSubmitted(running, r);   // review 057 N-8: the running command, so an Interrupted stop is stored in Resume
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

        /// <summary>062: the run waits for a learn / item choice and a boss banner keeps its window shut (<c>Banner.HoldsChoice</c>).</summary>
        private bool ChoiceHeldByBanner(GameSession session) =>
            session != null && (session.State == SessionState.AwaitingLearnChoice || session.State == SessionState.AwaitingItemChoice) &&
            _s.Banner != null && _s.Banner.HoldsChoice;

        private void OpenWindowPath(WindowId id, object arg)
        {
            Buffer.Drop(BufferDrop.WindowKey);
            Walker.Stop();
            _s.Player?.FinishAll();
            _s.Banner?.EndNow();   // 062 (P-22): the window path removes a boss banner (no out) and a queued one never shows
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
                if (f.Pressed.Has(k) && !HoldWalker.IsDirectionKey(k, keys) && !IsZoomKey(k, keys)) return true;
            }
            return false;
        }

        /// <summary>068 (review R-1): a zoom key (확대/축소 or keypad +/−) is presentation only — it does not stop the hold-walker.</summary>
        private static bool IsZoomKey(GameKey k, KeyMap keys)
        {
            if (k == GameKey.NumPlus || k == GameKey.NumMinus) return true;
            for (int slot = 0; slot < KeyMap.Slots; slot++)
            {
                if (keys.Get(KeyAction.ZoomIn, slot) == k || keys.Get(KeyAction.ZoomOut, slot) == k) return true;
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
                        Target.Refresh(w);
                        if (cursor != null)
                        {
                            bool queued = _s.Player != null && _s.Player.Blocking;
                            cursor.TrySkill(slot, Target.Id);
                            // review 068 W-2: a skill the cursor sent at once (no aim) starts its step now, like Send — the boss bar
                            // and the board show the played state from this frame's Refresh (AD-86).
                            if (_s.Player != null && !queued && _s.Player.Blocking) _s.Player.Tick(0f);
                        }
                        else Send(Command.UseMove(slot), w, false);
                        return;
                    }
                    case KeyAction.Focus:
                    {
                        // F-024 table / F-009 AC-15: F4 outside the cursor focuses at once (the party window's 집중 button opens the
                        // focus cursor). The target is the attack target, else the hero's last target (F-028 "조준·집중과 같은 대상",
                        // Orchestrator ruling for 059).
                        // 068 (F-028 AC-21 g, 074 H-2): no attack target → always the NoTarget line and one sfx_reject; Runtime only
                        // (no command, no turn, nothing logged) — the resume slot is kept and the next command clears the line.
                        Target.Refresh(w);
                        if (Target.Id.HasValue)
                        {
                            Send(Command.Focus(Target.Id.Value), w, false);
                            return;
                        }
                        _s.Notices.Show(Texts.Reject(RejectReason.NoTarget), true);
                        _s.Sound?.Play(new SfxCue(SfxReject, SfxGrade.Ui), 0);
                        return;
                    }
                    case KeyAction.Resume:
                    {
                        // F-028 R: nothing pending → nothing (no sound, no line); else the same command again. R's own resend empties
                        // the slot (QA 059 §4: "R's own resend still empties the slot") — its rejection shows the reason line (never
                        // quiet) and the slot stays empty; a new stop stores it again. A *new* rejected Travel / Approach keeps the slot
                        // (BUG-059-1, ResumeSlot.OnResult).
                        Command pending = Resume.Pending;
                        if (pending == null) return;
                        Resume.Clear();
                        _resumeSend = true;
                        try
                        {
                            Send(pending, w, false);
                        }
                        finally
                        {
                            _resumeSend = false;
                        }
                        return;
                    }
                    case KeyAction.NextTarget:
                        NextTargetNow(w);
                        return;
                }
            }
            if (isAction && action == KeyAction.Approach) Target.Refresh(w);
            Command c = InputMapper.Resolve(raw, new MapContext { World = w, Keys = Keys, Target = Target });
            if (c == null) return;
            Send(c, w, walk);
        }

        /// <summary>P-34 수색 (064): an accepted <c>Search</c> (found or not) — the hero's cast pose 0.20 s, the pulse over the visible cells
        /// within balance.searchRadius and <c>sfx_search</c> (§9.2: not an event sound).</summary>
        public const float SearchCastSeconds = 0.20f;

        private void SearchPulse(Pos hero, World w)
        {
            BoardView board = _s.Board;
            if (board != null && w?.Hero != null)
            {
                int radius = w.Content.Balance.Get("searchRadius");
                board.BeginSearch(hero, radius, w.IsPartyVisible);
                board.PlayPose(w.Hero.Id, "cast", SearchCastSeconds);
            }
            _s.Sound?.Play(new SfxCue(SfxSearch, SfxGrade.Hero), 0);
        }

        public const string SfxSearch = "sfx_search";

        /// <summary>068 (F-028 AC-21 g): the F4-without-target sound (the same cue a played rejection gets).</summary>
        public const string SfxReject = "sfx_reject";

        private void Send(Command c, World w, bool walk)
        {
            Pos heroBefore = w.Hero.Pos;
            _heroPos = heroBefore;
            _s.Notices.Clear();
            Resume.OnIssued(c);
            StepResult r = _s.Host.Submit(c);
            OnSubmitted(c, r);
            if (r == null) return;
            if (!r.Accepted && !_resumeSend && InputMapper.IsSilentReject(c, r.Reject, w))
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
            // P-13: an accepted hero wait shows "..." over the hero (#F4F1E8, Normal).
            if (c.Kind == CommandKind.Wait && r.Accepted && w.Hero != null) _s.Board?.ShowText(w.Hero.Id, w.Hero.Pos, WaitDots, FxColors.WaitDots, FloatSize.Normal);
            if (c.Kind == CommandKind.Search && r.Accepted) SearchPulse(heroBefore, w);
            _s.Player.Enqueue(r);
            _s.Player.Tick(0f);
        }
    }
}
