using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// What one app owns (IC-18). Named AppServices, not AppContext (System.AppContext → CS0104, AD-20). Created by
    /// <see cref="GameApp.Boot"/>; installs (P14, P15) add screens, windows, layers and ShotTour poses.
    /// </summary>
    public sealed class AppServices
    {
        private readonly List<string> _installed = new List<string>();

        internal AppServices(AppOptions options, UiRoot ui)
        {
            Options = options ?? throw new ArgumentNullException(nameof(options));
            Ui = ui;
            InstalledModules = _installed.AsReadOnly();
            ContentErrors = Array.AsReadOnly(new ContentError[0]);
            ShotPoses = new List<ShotPose>();
            Fx = new FxSettings();
            FxRandom = new FxRandom(1UL);
            Keys = KeyMap.Default();
        }

        public AppOptions Options { get; }

        /// <summary>null when loading failed.</summary>
        public ContentDb Content { get; internal set; }

        /// <summary>Empty = content is valid.</summary>
        public IReadOnlyList<ContentError> ContentErrors { get; internal set; }

        /// <summary>null only when the content failed to load. <see cref="GameApp.AttachHost"/> replaces it.</summary>
        public GameHost Host { get; internal set; }

        /// <summary>The save store in use (options.Store or the default FileSaveStore).</summary>
        public ISaveStore Store { get; internal set; }

        public SpriteBank Sprites { get; internal set; }

        public SoundBoard Sound { get; internal set; }

        public WindowHost Windows { get; internal set; }

        public EventPlayer Player { get; internal set; }

        public BoardView Board { get; internal set; }

        public UiRoot Ui { get; }

        /// <summary>The presentation settings (IC-21b): move speed, screen effects, test time scale. Never null.</summary>
        public FxSettings Fx { get; }

        /// <summary>Presentation randomness (IC-21b), seed 1 at boot — never a Core roll.</summary>
        public FxRandom FxRandom { get; }

        /// <summary>The screen fader (P-01, IC-21b): every screen change goes through <c>Fader.Transition</c>.</summary>
        public ScreenFader Fader { get; internal set; }

        /// <summary>060 (P-12, IC-21b): the screen flash overlay (Order 700). Created at boot before the installs.</summary>
        public ScreenFlash Flash { get; internal set; }

        /// <summary>062 (P-22, IC-21b): the banner layer (Order 600). Created at boot before the installs.</summary>
        public Banner Banner { get; internal set; }

        /// <summary>062 (IC-21h "무대 동안의 HUD"): every HUD layer multiplies its items' alpha by this and draws nothing at 0. The
        /// defeat stage takes it 1 → 0 (P-23); leaving the result screen sets it back to 1.</summary>
        public float HudAlpha { get; set; } = 1f;

        /// <summary>062: generated colour / gradient / circle sprites of the WP3 screens (released by GameApp).</summary>
        public ColorSprites Swatches { get; } = new ColorSprites();

        /// <summary>062 (IC-21i): the floor cards, defeat and victory stages (the player's Stage host); null before the screens
        /// install.</summary>
        public SpiritDepths.Runtime.UI.TransitionDirector Transitions { get; set; }

        /// <summary>060: the board's particles (owned by <see cref="Board"/>); no board → null.</summary>
        public ParticlePool Particles => Board?.Particles;

        /// <summary>060: the board's floating texts (owned by <see cref="Board"/>); no board → null.</summary>
        public FloatingTextLayer FloatingText => Board?.Text;

        /// <summary>060: the board's shake (owned by <see cref="Board"/>); no board → null.</summary>
        public ShakeState Shake => Board?.Shake;

        /// <summary>060: the IMGUI layer drawing the P-13 words (Order 150).</summary>
        public FloatingWordLayer Words { get; private set; }

        /// <summary>
        /// Boot (060, the assembly point — ARCHITECTURE §15.2): the screen flash and the word layer are registered with the UI, the board
        /// reads <see cref="Fx"/> and the player sends hurt flashes to <see cref="Flash"/>. Needs <see cref="Board"/> and <see cref="Player"/>.
        /// </summary>
        internal void InstallBoardEffects()
        {
            Flash = new ScreenFlash(Fx);
            Banner = new Banner();
            if (Ui != null)
            {
                Ui.Register(Flash);
                Ui.Register(Banner);
            }
            if (Board != null)
            {
                Board.FxOptions = Fx;
                Words = new FloatingWordLayer(Board.Text, Board.WorldToGui);
                if (Ui != null)
                {
                    UiRoot ui = Ui;
                    Words.FontSource = () => ui.Font;
                    ui.Register(Words);
                }
            }
            if (Player != null)
            {
                Player.Flash = Flash;
                Player.Banner = Banner;   // 064 P-22 small notifies (new ally, evolve)
            }
            if (Sound != null) Sound.Random = FxRandom;
        }

        /// <summary>067 (P-52): the pixel-font number sprites of the HUD (released by GameApp). Never null.</summary>
        public PixelTextCache PixelText { get; } = new PixelTextCache();

        /// <summary>
        /// 067: this frame's input as <see cref="GameApp.ProcessFrame"/> got it (set first thing in the frame) — the HUD reads the mouse
        /// (tooltips P-53, long presses, hover outlines P-54) and the pressed keys (key-press look P-53) from it while it builds. A frame
        /// from a test factory without a mouse position has <c>Mouse</c> (0, 0): nothing of the HUD is there.
        /// </summary>
        public InputFrame Frame { get; internal set; }

        /// <summary>068: the number of the frame being processed (GameApp.FramesProcessed, set first thing in the frame) — layers that
        /// act "on the next frame" (the boss bar cut after the defeat clip, P-28 AC-05) compare against it.</summary>
        public int FrameNumber { get; internal set; }

        /// <summary>067 (P-59): the pixel hardware cursor (GameApp frame step 6); null before the screens install.</summary>
        public SpiritDepths.Runtime.UI.CursorSprites PixelCursor { get; set; }

        /// <summary>The key table in use (IC-21e). AppSettings.Apply sets it from the profile; tests may replace it. Never null after boot.</summary>
        public KeyMap Keys { get; set; }

        /// <summary>The Runtime line in the log's place (IC-21d, 059): reject reasons, the icebound-ally line, the stairs hint.
        /// Never null.</summary>
        public NoticeBoard Notices { get; } = new NoticeBoard();

        /// <summary>The input router (IC-21d).</summary>
        public InputRouter Router { get; internal set; }

        /// <summary>The board camera rig (also <c>GameApp.CameraRig</c>) — AppSettings stores the zoom offset on it.</summary>
        public CameraRig Camera { get; internal set; }

        /// <summary>The presentation clock (IC-21b): seconds = Σ dt × Fx.TimeScale over ProcessFrame since boot.</summary>
        public double FxTime { get; internal set; }

        /// <summary>P14 install sets it. null = no screens (temporary entry).</summary>
        public IScreenFlow Screens { get; set; }

        /// <summary>ShotTour scenes; P12 adds "board", the installs add theirs.</summary>
        public IList<ShotPose> ShotPoses { get; }

        /// <summary>AD-23 install markers in install order.</summary>
        public IReadOnlyList<string> InstalledModules { get; }

        /// <summary>Same name twice → InvalidOperationException; null → ArgumentNullException.</summary>
        public void MarkInstalled(string module)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            for (int i = 0; i < _installed.Count; i++)
            {
                if (string.Equals(_installed[i], module, StringComparison.Ordinal))
                    throw new InvalidOperationException("app module '" + module + "' is already installed");
            }
            _installed.Add(module);
        }

        /// <summary>Raised when the playback of a step starts (HUD refresh).</summary>
        public event Action<StepResult> StepPlayed;

        internal void RaiseStepPlayed(StepResult r) => StepPlayed?.Invoke(r);
    }
}
