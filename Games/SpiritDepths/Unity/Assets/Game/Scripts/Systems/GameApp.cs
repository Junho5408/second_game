using System;
using System.Globalization;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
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
    /// <para><b>Frame</b> (<see cref="ProcessFrame"/>, also what Update calls): pending OnGUI press → any input during Travel/Rest
    /// only stops it (F-023 AC-09) → any input during playback first finishes the playback (F-024 AC-04) → windows → game-screen
    /// keys/mouse → GameHost.Submit → EventPlayer → EventPlayer.Tick(dt) → with no input this frame, an active Travel/Rest asks
    /// for its next step as soon as the playback is idle (GameHost.Continue) → BoardView/SoundBoard Tick → camera →
    /// UiRoot.Refresh. <c>Time.deltaTime</c> is read only in Update.</para>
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
        private bool _quitHooked;

        /// <summary>The last booted app; null after <see cref="Shutdown"/> or when it was destroyed.</summary>
        public static GameApp Current => s_current != null ? s_current : null;

        public AppServices Services { get; private set; }

        /// <summary>Event playback in progress.</summary>
        public bool IsPlaying => Services != null && Services.Player != null && Services.Player.Busy;

        public CameraRig CameraRig { get; private set; }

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

        /// <summary>One frame: the same path as Update (see class remarks). The input and time entry point of tests.</summary>
        public void ProcessFrame(InputFrame frame, float dt)
        {
            AppServices s = Services;
            if (s == null) return;
            FramesProcessed++;
            s.Ui.RunPendingPress();

            GameHost host = s.Host;
            GameSession session = host?.Session;
            bool input = frame.AnyInput;
            bool consumed = false;
            if (input && session != null && session.State == SessionState.AutoActive)
            {
                // F-023 AC-09: any key or click stops Travel/Rest before the next step — and does nothing else.
                s.Player.FinishAll();
                host.StopAuto();
                s.Player.Enqueue(session.LastResult);
                consumed = true;
            }
            if (input && !consumed)
            {
                if (s.Player.Busy) s.Player.FinishAll();   // F-024 AC-04: finish the playback, then handle the input
                consumed = s.Windows.HandleInput(frame);
            }
            if (input && !consumed && session != null && InputMapper.AcceptsGameInput(session.State))
            {
                if (InputMapper.TryWindow(frame, out WindowId id, out object arg))
                {
                    s.Windows.Open(id, arg);
                }
                else
                {
                    Command c = InputMapper.Map(frame, session.World);
                    if (c != null) s.Player.Enqueue(host.Submit(c));
                }
            }

            s.Player.Tick(dt);
            // Travel/Rest: the next step is asked for only when no input came this frame and the previous step's playback is
            // over (so an input always lands before the next step — F-023 AC-09).
            GameSession auto = s.Host?.Session;
            if (!input && auto != null && auto.State == SessionState.AutoActive && !s.Player.Busy)
            {
                s.Player.Enqueue(s.Host.Continue());
                s.Player.Tick(0f);
            }
            s.Board.Tick(dt);
            s.Sound.Tick(dt);
            FollowCamera();
            s.Ui.Refresh();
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
            ApplySettings();
            ShowWorld(host.Session?.World);
            s.Screens?.OnHostAttached(host);
            FollowCamera();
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

            s.Sprites = SpriteBank.FromResources();
            ui.IconSource = key => s.Sprites.Get(key);
            s.Sound = options.Audio != null ? new SoundBoard(gameObject, options.Audio) : SoundBoard.FromResources(gameObject);
            s.Windows = new WindowHost(ui);
            s.Board = new BoardView(transform, s.Sprites);
            s.Player = new EventPlayer(s.Board) { WorldSource = () => s.Host?.Session?.World };
            s.Player.StepStarted += OnStepStarted;
            s.Player.EventStarted += OnEventStarted;
            s.Player.StepFinished += OnStepFinished;
            CameraRig = new CameraRig(EnsureCamera());
            s.Board.ViewCamera = CameraRig.Camera;

            _temporary = new TemporaryEntryLayer(s);
            ui.Register(_temporary);
            s.ShotPoses.Add(new ShotPose(BoardPose, PrepareBoardPose));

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
                    StartTemporaryRun();
                }
            }

            Application.wantsToQuit += OnWantsToQuit;
            _quitHooked = true;

            if (options.ShotDirectory != null) ShotTour.Begin(this, options.ShotDirectory, !Application.isEditor);
            FollowCamera();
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

        private void OnStepStarted(StepResult r)
        {
            Services.Sound.BeginStep();
            Services.RaiseStepPlayed(r);
        }

        private void OnEventStarted(GameEvent e) => Services.Sound.OnEvent(e, Services.Host?.Session?.World);

        private void OnStepFinished(StepResult r)
        {
            Services.Board.SyncFromWorld(Services.Host?.Session?.World);
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i].Kind != EventKind.RunEnded) continue;
                Services.Screens?.OnRunEnded(r);
                break;
            }
        }

        private void ShowWorld(World w)
        {
            AppServices s = Services;
            s.Board.SyncFromWorld(w);
            string music = w?.Floor != null ? SoundBoard.MusicFor(w, w.Floor.Kind == FloorKind.Boss, w.Floor.RegionId) : null;
            if (music != null) s.Sound.PlayMusic(music);   // no music id → keep what plays (review L3)
            FollowCamera();
        }

        private void ApplySettings()
        {
            AppServices s = Services;
            SessionSettings settings = s.Host?.Profile?.Settings;
            if (settings == null) return;
            s.Sound.SetVolumes(settings.BgmVolume, settings.SfxVolume);
            s.Player.MoveSeconds = settings.FastMoves ? EventPlayer.FastMoveSeconds : EventPlayer.NormalMoveSeconds;
        }

        private void FollowCamera()
        {
            AppServices s = Services;
            if (CameraRig == null || s?.Board == null || s.Board.World == null) return;
            Vector2Int size = s.Ui.ScreenSize;
            CameraRig.Follow(s.Board.FocusPoint(), s.Board.MapWidth, s.Board.MapHeight, size.x, size.y);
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
                s.Player.StepStarted -= OnStepStarted;
                s.Player.EventStarted -= OnEventStarted;
                s.Player.StepFinished -= OnStepFinished;
                s.Player.Clear();
            }
            s.Board?.Destroy();
            s.Sprites?.Destroy();
            s.Sound?.Destroy();
        }
    }
}
