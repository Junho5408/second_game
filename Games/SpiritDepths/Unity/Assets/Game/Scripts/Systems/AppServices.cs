using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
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
