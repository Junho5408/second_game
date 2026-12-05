using System;

namespace SpiritDepths.Core.Session
{
    /// <summary>Player settings stored in the profile (DS-21 "settings"). Immutable; replace with <see cref="GameHost.UpdateSettings"/>.</summary>
    public sealed class Settings
    {
        /// <summary>Default volume of a new profile (DS-21 example).</summary>
        public const int DefaultVolume = 80;

        public const int MaxVolume = 100;

        /// <summary>Volumes must be 0..100 (otherwise <see cref="ArgumentOutOfRangeException"/>).</summary>
        public Settings(int bgmVolume, int sfxVolume, bool fastMoves, bool fullscreen)
        {
            if (bgmVolume < 0 || bgmVolume > MaxVolume) throw new ArgumentOutOfRangeException(nameof(bgmVolume));
            if (sfxVolume < 0 || sfxVolume > MaxVolume) throw new ArgumentOutOfRangeException(nameof(sfxVolume));
            BgmVolume = bgmVolume;
            SfxVolume = sfxVolume;
            FastMoves = fastMoves;
            Fullscreen = fullscreen;
        }

        /// <summary>80 / 80 / normal moves / windowed.</summary>
        public static Settings Default => new Settings(DefaultVolume, DefaultVolume, false, false);

        /// <summary>0..100.</summary>
        public int BgmVolume { get; }

        /// <summary>0..100.</summary>
        public int SfxVolume { get; }

        public bool FastMoves { get; }

        public bool Fullscreen { get; }
    }
}
