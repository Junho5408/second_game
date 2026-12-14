using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// App configuration (IC-18, review 002 M-12). Bootstrap uses <see cref="Default"/>, PlayMode tests <see cref="ForTests"/>.
    /// </summary>
    public sealed class AppOptions
    {
        /// <summary>null → <see cref="FileSaveStore.Default"/> (created by Boot).</summary>
        public ISaveStore Store;

        /// <summary>null → Resources "Content/&lt;name&gt;" (<see cref="ContentBoot.FromResources"/>).</summary>
        public IContentSource Content;

        /// <summary>Sound data; null → Resources "Audio/sfx" and "Audio/music" (SoundBoard.FromResources). Tests put inline
        /// DS-32 recipes here so a clip is really synthesised and played (F-024 AC-06).</summary>
        public AudioLibrary Audio;

        /// <summary>Pixel art; null → Resources "Art/…" (<see cref="SpriteBank.FromResources"/>). Tests put a library here when they must
        /// not depend on which optional pictures (DS-33 sets such as the creature clips) the shipped art has (062).</summary>
        public PixelArtLibrary Art;

        /// <summary>062: synthesise music AudioClips (SoundBoard.SynthesizeMusic). Full tracks take 0.1–0.4 s each, so
        /// <see cref="ForTests"/> turns it off (the logical music — §1.10 — is the same); tests of synthesis turn it on.</summary>
        public bool MusicSynthesis = true;

        /// <summary>false → Update() does nothing; the test drives frames with <see cref="GameApp.ProcessFrame"/>.</summary>
        public bool AutoUpdate = true;

        /// <summary>Seed of new runs; null → Runtime makes one from the clock (Core determinism is unaffected).</summary>
        public uint? Seed;

        /// <summary>Starter of the temporary entry used while no screens are installed (P14 replaces it with the title).</summary>
        public string TemporaryStarterId = "sparknut";

        /// <summary>Not null → ShotTour starts after Boot (Default() fills it from the command line -origami-shots).</summary>
        public string ShotDirectory;

        /// <summary>The player / Bootstrap configuration.</summary>
        public static AppOptions Default() => new AppOptions
        {
            ShotDirectory = ShotTour.ParseArgument(Environment.GetCommandLineArgs()),
        };

        /// <summary>store null → new MemorySaveStore(); AutoUpdate = false; Seed = 1; ShotDirectory = null; MusicSynthesis = false (062).</summary>
        public static AppOptions ForTests(ISaveStore store = null) => new AppOptions
        {
            Store = store ?? new MemorySaveStore(),
            AutoUpdate = false,
            Seed = 1,
            ShotDirectory = null,
            MusicSynthesis = false,
        };
    }
}
