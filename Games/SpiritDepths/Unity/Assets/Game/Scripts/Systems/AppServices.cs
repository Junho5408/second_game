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
