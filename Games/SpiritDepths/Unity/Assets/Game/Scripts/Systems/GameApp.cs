using System;
using System.Globalization;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using UnityEngine;
using SessionSettings = SpiritDepths.Core.Session.Settings;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// The app (ARCHITECTURE §9, IC-18, AD-24): the only <c>Update</c> owner and the test entry point.
    /// <para><b>Boot</b> (<see cref="Boot"/>, the only way to create an app) replaces any current app — the old GameObject is
    /// deactivated at once and destroyed — then: "[GameApp]" (DontDestroyOnLoad) with GameApp + UiRoot → content from Resources
    /// (errors → <c>screen-error</c>) → GameHost(store) → SpriteBank, SoundBoard, WindowHost, BoardView, EventPlayer → ShotTour
    /// pose "board" → <see cref="AppWiring"/>.Install → screens installed ? Screens.ShowTitle() : temporary entry (a new run with
    /// the fixed starter + one warning) → ShotTour when asked → <see cref="UiRoot.Refresh"/> (W2-04).</para>
    /// <para><b>Frame</b> (<see cref="ProcessFrame"/>, also what Update calls — IC-21d, SPIRITDEPTHS-058): presentation clock
    /// (<c>FxTime</c>) → 1. the pending OnGUI press (dropped while <c>Router.UiBlocked</c>, P-01 AC-04) → 2. <c>Fader.Tick</c> →
    /// 3. <c>Router.Process</c> (stage, fader, run-end gate, automatic action, windows, window keys, commands / buffer) → 4.
    /// <c>Player.Tick</c> (StepFinished → the router's buffer and hold-walk rules) → 5. at the input-ready moment
    /// <c>Router.AfterPlayback</c> (Continue, buffered input, hold-walk repeat) → 6. <c>Board.Tick</c> → camera (screen size, snap
    /// on a new floor, else follow the hero's sprite centre, Tick) → <c>Sound.Tick</c> → <see cref="UiRoot.Refresh"/>.
    /// <c>Time.deltaTime</c> is read only in Update; every presentation time is the dt given here.</para>
    /// <para><b>Static state</b>: <see cref="Current"/> is the only mutable static of Runtime. OnDestroy clears it only when it
    /// still points to this app (W2-03: Destroy is deferred to the end of the frame).</para>
    /// </summary>
    public sealed class GameApp : MonoBehaviour
    {
        public const string ObjectName = "[GameApp]";
        public const string TemporaryEntryWarning = "[GameApp] screens not installed — temporary entry";
        public const string BoardPose = "board";

        private static GameApp s_current;

        private TemporaryEntryLayer _temporary;
        private ClipSounds _clipSounds;
        private BossMoments _bossMoments;
        private readonly UiSounds _uiSounds = new UiSounds();
        private bool _restLatch;
        private bool _quitHooked;
        private object _cameraFloor;

        /// <summary>The last booted app; null after <see cref="Shutdown"/> or when it was destroyed.</summary>
        public static GameApp Current => s_current != null ? s_current : null;

        public AppServices Services { get; private set; }

        /// <summary>Event playback in progress (a blocking clip runs or a step waits — <c>!Player.InputReady</c>).</summary>
        public bool IsPlaying => Services != null && Services.Player != null && Services.Player.Blocking;

        public CameraRig CameraRig { get; private set; }

        /// <summary>InputReader: the left button went down over the board (not over UI) at <see cref="LeftDownAt"/> (GUI pixels).</summary>
        internal bool LeftDownOverBoard { get; set; }

        internal Vector2 LeftDownAt { get; set; }

        /// <summary>Frames processed (Update or tests).</summary>
        public int FramesProcessed { get; private set; }

        /// <summary>
        /// The only way to create an app (see class remarks). options null → ArgumentNullException. A current app (also the
        /// one Bootstrap made) is deactivated immediately and destroyed; <see cref="Current"/> is the new app right away.
        /// </summary>
        public static GameApp Boot(AppOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            GameApp old = Current;
            if (old != null) old.gameObject.SetActive(false);
            var go = new GameObject(ObjectName);
            DontDestroyOnLoad(go);
            UiRoot ui = go.AddComponent<UiRoot>();
            GameApp app = go.AddComponent<GameApp>();
            s_current = app;
            if (old != null) Destroy(old.gameObject);
            app.Init(options, ui);
            return app;
        }

        /// <summary>Test TearDown (W2-03): deactivates and destroys the current app and clears <see cref="Current"/>. None → nothing.</summary>
        public static void Shutdown()
        {
            GameApp app = Current;
            if (app == null) return;
            app.gameObject.SetActive(false);
            s_current = null;
            UnityEngine.Object.Destroy(app.gameObject);
        }

        /// <summary>062: the longest dt of the frame after a music Prewarm stall (s).</summary>
        public const float StallFrameSeconds = 1f / 30f;

        /// <summary>One frame: the same path as Update (see class remarks). The input and time entry point of tests.</summary>
        public void ProcessFrame(InputFrame frame, float dt)
        {
            AppServices s = Services;
            if (s == null) return;
            if (dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) dt = 0f;
            // 062 (review R-6, AD-84): the frame after a Prewarm that synthesised music does not carry the stall into presentation
            // time (the card-in, the title fade-in) — at most one normal frame.
            if (s.Sound != null && s.Sound.TakePrewarmStall() && dt > StallFrameSeconds) dt = StallFrameSeconds;
            FramesProcessed++;
            s.FxTime += dt * s.Fx.TimeScale;
            s.Frame = frame;   // 067: the HUD reads the mouse and the pressed keys while it builds
            s.Ui.Now = s.FxTime;   // 067 P-51: the pressed look's clock

            // 1. the pending OnGUI press — dropped while the input is blocked (P-01 AC-04).
            if (s.Router.UiBlocked) s.Ui.Press(null);
            else s.Ui.RunPendingPress();
            // 2. fader, screen flash, banner and stage (062 TransitionDirector) time.
            s.Fader.Tick(dt);
            s.Flash?.Tick(dt);
            s.Banner?.Tick(dt);
            // the stage clock follows the playback's time scale (IC-21c: EventPlayer's Stage.Tick is dt × TimeScale — review 062
            // contract-12); fader, flash and banner keep the frame dt as before
            s.Transitions?.Advance(s.Fx.TimeScale > 0f ? dt * s.Fx.TimeScale : 0f);
            // 3. this frame's input.
            s.Router.Process(frame, dt);
            // 067 (P-51 "창 바깥 클릭 = Esc"): the router hands the windows only frames with AnyInput, so the release of a click — over
            // the modal scrim it carries no board cell — never reached them. The open modal window gets that bare release here (not
            // while the input is blocked); WindowBase turns a press + release outside its frame into its Esc.
            if (frame.LeftUp && !frame.AnyInput && !s.Router.UiBlocked && s.Windows != null && s.Windows.AnyModalOpen) s.Windows.HandleInput(frame);
            // 4. playback (StepFinished → OnStepFinished).
            s.Player.Tick(dt);
            // 5. the input-ready moment: Continue, the buffered input or a hold-walk repeat.
            s.Router.AfterPlayback(frame);
            // 6. board (+ particles, floating texts, shake — 060), attack target + its marker (059) and the marked HP bars (060),
            //    camera, sound, UI.
            if (CameraRig != null) s.Board.Text.Zoom = CameraRig.Zoom;
            UpdateResting(s);
            s.Board.Tick(dt);
            UpdateTargetMarker();
            UpdateCamera(dt, false);
            s.Sound.Tick(dt);
            s.Ui.Refresh();
            _uiSounds.PollWindows(s.Windows, s.Sound);   // 064 P-62: window open / close
            s.PixelCursor?.Update(s, frame);   // 067 P-59: the pixel cursor follows the mode / the hovered cell
        }

        /// <summary>
        /// 064 P-30 AC-04: the hero rests while the router's automatic command is a Rest — and until the playback of its last step has
        /// finished (the input-ready moment), so the "z" stop with the rest's last step, not with its submission.
        /// </summary>
        private void UpdateResting(AppServices s)
        {
            Command auto = s.Router?.AutoCommand;
            if (auto != null && auto.Kind == CommandKind.Rest) _restLatch = true;
            else if (s.Player == null || s.Player.InputReady) _restLatch = false;
            s.Board?.SetResting(_restLatch);
        }

        /// <summary>
        /// Tests / ShotTour: switch to a host made with GameHost.Attach (ScenarioBuilder session). Clears the playback queue,
        /// syncs the board, then Screens?.OnHostAttached(host) and Ui.Refresh(). host null → ArgumentNullException.
        /// </summary>
        public void AttachHost(GameHost host)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            AppServices s = Services;
            s.Host = host;
            s.Player.Clear();
            // A test / ShotTour attach shows the run at once; inside a screen change (ScreenFlow, at black) the fade goes on.
            if (!s.Fader.InAtBlack) s.Fader.Clear();
            s.Router.OnScreenChange();
            ApplySettings();
            ShowWorld(host.Session?.World);
            s.Screens?.OnHostAttached(host);
            UpdateCamera(0f, true);
            s.Ui.Refresh();
        }

        /// <summary>
        /// The temporary entry (no screens installed) and the "board" pose: a new run with <see cref="AppOptions.Seed"/> (or a
        /// clock seed) and <see cref="AppOptions.TemporaryStarterId"/> (not a starter → the first starter, one warning). No
        /// content → null.
        /// </summary>
        public StepResult StartTemporaryRun()
        {
            AppServices s = Services;
            if (s?.Host == null) return null;
            ContentDb db = s.Content;
            string starter = s.Options.TemporaryStarterId;
            if (starter == null || !db.TryGetSpecies(starter, out SpeciesDef def) || !def.IsStarter)
            {
                string fallback = db.Starters.Count > 0 ? db.Starters[0].Id : null;
                Debug.LogWarning("[GameApp] temporary starter '" + starter + "' is not a starter — using '" + fallback + "'");
                starter = fallback;
            }
            uint seed = s.Options.Seed ?? unchecked((uint)DateTime.Now.Ticks);
            StepResult r = s.Host.NewRun(seed, starter);
            s.Player.Clear();
            ShowWorld(s.Host.Session.World);
            return r;
        }

        /// <summary>A one-line state summary (ShotTour report, test messages).</summary>
        public string DescribeState()
        {
            AppServices s = Services;
            if (s == null) return "no services";
            if (s.ContentErrors.Count > 0) return "content errors: " + s.ContentErrors.Count.ToString(CultureInfo.InvariantCulture);
            World w = s.Host?.Session?.World;
            if (w == null) return "no run (screens " + (s.Screens != null ? "installed" : "missing") + ")";
            Creature hero = w.Hero;
            return "floor " + (w.Floor != null ? w.Floor.Number : 0).ToString(CultureInfo.InvariantCulture) + " t=" + w.Now +
                   " hero=" + (hero != null ? hero.SpeciesId + "@" + hero.Pos : "-") +
                   " creatures=" + s.Board.ShownCreatureCount.ToString(CultureInfo.InvariantCulture) +
                   " items=" + s.Board.ShownItemCount.ToString(CultureInfo.InvariantCulture) +
                   " art=" + s.Sprites.Library.Sprites.Count.ToString(CultureInfo.InvariantCulture) +
                   " ui=" + s.Ui.Items.Count.ToString(CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------------ boot

        private void Init(AppOptions options, UiRoot ui)
        {
            var s = new AppServices(options, ui);
            Services = s;
            ui.Register(new ErrorScreenLayer(s));

            ContentDb db = ContentBoot.Load(options.Content ?? ContentBoot.FromResources(), out var errors);
            s.Content = db;
            s.ContentErrors = errors;
            if (db == null) Debug.LogWarning("[GameApp] content failed to load (" + errors.Count + " errors) — error screen");

            s.Store = options.Store ?? FileSaveStore.Default();
            if (db != null) s.Host = new GameHost(db, s.Store);

            s.Sprites = options.Art != null ? new SpriteBank(options.Art) : SpriteBank.FromResources();
            ui.IconSource = key => s.Sprites.Get(key);
            ui.PixelText = s.PixelText;
            ui.PressSound = it => UiSounds.PlayPress(Services?.Sound, it);   // 064 P-62
            s.Sound = options.Audio != null ? new SoundBoard(gameObject, options.Audio) : SoundBoard.FromResources(gameObject);
            s.Sound.SynthesizeMusic = options.MusicSynthesis;
            s.Fader = new ScreenFader();
            s.Fader.SetBlack();   // P-01: the app starts black; ShowTitle fades in (no screens → cleared below)
            ui.Register(s.Fader);
            s.Windows = new WindowHost(ui);
            s.Board = new BoardView(transform, s.Sprites, s.FxRandom);
            s.Player = new EventPlayer(s.Board, s.Fx) { WorldSource = () => s.Host?.Session?.World };
            s.InstallBoardEffects();
            _clipSounds = new ClipSounds(s.Player, () => Services?.Sound, () => Services?.Host?.Session?.World);
            _bossMoments = new BossMoments(s);
            s.Player.StepStarted += OnStepStarted;
            s.Player.StepFinished += OnStepFinished;
            s.Router = new InputRouter(s);
            CameraRig = new CameraRig(EnsureCamera()) { Shake = s.Board.Shake };
            s.Camera = CameraRig;
            s.Board.ViewCamera = CameraRig.Camera;

            _temporary = new TemporaryEntryLayer(s);
            ui.Register(_temporary);
            s.ShotPoses.Add(new ShotPose(BoardPose, PrepareBoardPose));
            BoardPoses.Register(s);

            AppWiring.Install(s);

            if (s.Host != null)
            {
                ApplySettings();
                if (s.Screens != null)
                {
                    s.Screens.ShowTitle();
                }
                else
                {
                    Debug.LogWarning(TemporaryEntryWarning);
                    s.Fader.Clear();
                    StartTemporaryRun();
                }
            }
            else
            {
                s.Fader.Clear();   // the error screen has no fade (P-01 table)
            }

            Application.wantsToQuit += OnWantsToQuit;
            _quitHooked = true;

            // IC-21f ①: the title track is synthesized at boot (the only music synthesis outside a card's black frames).
            s.Sound.Prewarm(new[] { MusicDirector.TitleTrack });
            if (options.ShotDirectory != null) ShotTour.Begin(this, options.ShotDirectory, !Application.isEditor);
            UpdateCamera(0f, true);
            ui.Refresh();
        }

        private Camera EnsureCamera()
        {
            Camera main = Camera.main;
            if (main != null) return main;
            var go = new GameObject("Board Camera");
            go.transform.SetParent(transform, false);
            go.tag = "MainCamera";
            return go.AddComponent<Camera>();
        }

        private static void PrepareBoardPose(GameApp app)
        {
            AppServices s = app.Services;
            if (s.Host == null) return;
            if (s.Host.Session == null) app.StartTemporaryRun();
            s.Screens?.OnHostAttached(s.Host);
            s.Player.FinishAll();
            app.ShowWorld(s.Host.Session?.World);
        }

        // ------------------------------------------------------------------ playback hooks

        private void OnStepStarted(StepResult r) => Services.RaiseStepPlayed(r);

        private void OnStepFinished(StepResult r)
        {
            Services.Board.SyncFromWorld(Services.Host?.Session?.World);
            Services.Router.OnStepFinished(r);
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i].Kind != EventKind.RunEnded) continue;
                Services.Screens?.OnRunEnded(r);
                break;
            }
        }

        /// <summary>Board sync + camera snap. Music is not touched (062: P-26 requests come from the flow, the cards and the boss
        /// moments — <see cref="MusicDirector"/>).</summary>
        private void ShowWorld(World w)
        {
            AppServices s = Services;
            s.Board.SyncFromWorld(w);
            UpdateCamera(0f, true);
        }

        private void ApplySettings()
        {
            AppServices s = Services;
            SessionSettings settings = s.Host?.Profile?.Settings;
            if (settings != null) AppSettings.Apply(s, settings);
        }

        /// <summary>
        /// Frame step 6 (059, F-028 "보드 표시"): the attack target follows the world of now and the board marker follows its picture.
        /// Hidden while an aim / examine cursor or another modal window is open, a stage (cards, defeat, victory) plays, the fader
        /// covers the screen, the run ended or the game screen is not shown.
        /// </summary>
        private void UpdateTargetMarker()
        {
            AppServices s = Services;
            GameSession session = s.Host?.Session;
            World w = session?.World;
            s.Router.Target.Refresh(w);
            bool onGame = session != null && (!(s.Screens is SpiritDepths.Runtime.UI.ScreenFlow flow) || flow.Current == SpiritDepths.Runtime.UI.ScreenId.Game);
            bool hidden = !onGame || session.State == SessionState.RunEnded ||
                          (s.Windows != null && s.Windows.AnyModalOpen) ||
                          (s.Player != null && s.Player.StageActive) ||
                          (s.Fader != null && s.Fader.Alpha >= 0.5f);
            s.Board.SetTargetMarker(s.Router.Target.Id, hidden);
            // P-14 AC-03 / AC-06: the attack target and the aimed creature get the 14×2 bar, even at full HP.
            s.Board.SetMarkedIds(session != null && session.State != SessionState.RunEnded ? s.Router.Target.Id : null, AimTarget(w));
        }

        /// <summary>
        /// P-14 "조준 대상(커서 조준·마우스를 올린 생물)": the shown creature under the aim cursor (CursorMode.Aim); else, while no
        /// modal window is open, the shown, not fainting creature the party sees under the mouse — the hover cell of
        /// <see cref="SpiritDepths.Runtime.UI.InfoTooltipLayer.HoverCell"/>, the tooltip's own source (review 060 M-2); none → null.
        /// </summary>
        private int? AimTarget(World w)
        {
            if (w?.Floor == null) return null;
            var cursor = Services.Windows?.Get(WindowId.Cursor) as SpiritDepths.Runtime.UI.CursorWindow;
            if (cursor != null && cursor.Mode == SpiritDepths.Runtime.UI.CursorMode.Aim)
            {
                Creature aimed = w.CreatureAt(cursor.Cell);
                if (aimed != null && Services.Board.IsCreatureShown(aimed.Id)) return aimed.Id;
            }
            if (Services.Windows != null && Services.Windows.AnyModalOpen) return null;
            SpiritDepths.Core.Util.Pos? hover = cursor?.Context?.Tooltip?.HoverCell;
            if (!hover.HasValue || !w.Floor.Grid.InBounds(hover.Value) || !w.IsPartyVisible(hover.Value)) return null;
            Creature c = w.CreatureAt(hover.Value);
            return c != null && Services.Board.IsCreatureShown(c.Id) && !Services.Board.IsFainting(c.Id) ? c.Id : (int?)null;
        }

        /// <summary>Frame step 6 camera: screen size → snap on a new floor (or when asked), else follow the hero's sprite centre → Tick.</summary>
        private void UpdateCamera(float dt, bool snap)
        {
            AppServices s = Services;
            if (CameraRig == null || s?.Board == null) return;
            Vector2Int size = s.Ui.ScreenSize;
            CameraRig.SetScreen(size.x, size.y);
            World w = s.Board.World;
            if (w?.Hero == null || w.Floor == null)
            {
                _cameraFloor = null;
                return;
            }
            Vector2 focus = s.Board.FocusPoint();
            if (snap || !ReferenceEquals(_cameraFloor, w.Floor)) CameraRig.Snap(focus);
            else CameraRig.Follow(focus);
            _cameraFloor = w.Floor;
            CameraRig.Tick(dt);
        }

        // ------------------------------------------------------------------ Unity

        private void Update()
        {
            if (Services == null || !Services.Options.AutoUpdate || !ReferenceEquals(s_current, this)) return;
            ProcessFrame(InputReader.Read(this), Time.deltaTime);
        }

        /// <summary>Window close / quit: save the run in progress (ARCHITECTURE §9). Never blocks quitting.</summary>
        private bool OnWantsToQuit()
        {
            try
            {
                if (ReferenceEquals(s_current, this)) Services?.Host?.SaveNow();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[GameApp] save on quit failed: " + e.Message);
            }
            return true;
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(s_current, this)) s_current = null;
            if (_quitHooked) Application.wantsToQuit -= OnWantsToQuit;
            _quitHooked = false;
            AppServices s = Services;
            if (s == null) return;
            if (s.Player != null)
            {
                _clipSounds?.Detach();
                _bossMoments?.Detach();
                s.Player.StepStarted -= OnStepStarted;
                s.Player.StepFinished -= OnStepFinished;
                s.Player.Clear();
            }
            s.Board?.Destroy();
            s.Fader?.Release();
            s.Swatches.Release();
            s.PixelText.Release();
            s.PixelCursor?.Release();
            s.Sprites?.Destroy();
            s.Sound?.Destroy();
        }
    }
}
