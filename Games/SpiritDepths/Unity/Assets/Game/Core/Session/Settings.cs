using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// PRESENTATION §1.8 "화면 효과" (IC-19d, AD-81): stored only — Core never interprets it (the shake / flash multipliers are
    /// Runtime's <c>FxSettings</c>).
    /// </summary>
    public enum ScreenFxLevel
    {
        Normal,
        Weak,
        Off,
    }

    /// <summary>
    /// Player settings stored in the profile (DS-21 "settings", IC-19d). Immutable; replace with <see cref="GameHost.UpdateSettings"/>.
    /// <para>The values added by contract sync 12 (<see cref="HoldToWalk"/>, <see cref="ZoomOffset"/>, <see cref="ScreenFx"/>,
    /// <see cref="Grid"/>, <see cref="Keys"/>) have defaults, so the old four-value constructor still makes a valid object — but a
    /// settings screen must build its new object with <see cref="WithBasics"/> / <c>With…</c> from the current one, otherwise the
    /// new values fall back to their defaults (IC-19d).</para>
    /// </summary>
    public sealed class Settings
    {
        /// <summary>Default volume of a new profile (DS-21 example).</summary>
        public const int DefaultVolume = 80;

        public const int MaxVolume = 100;

        /// <summary>Board zoom adjustment range (P-65, F-027 8).</summary>
        public const int MinZoomOffset = -1, MaxZoomOffset = 1;

        /// <summary>Slots per key action (F-027 5: 칸 1·칸 2).</summary>
        public const int KeySlots = 2;

        /// <summary>Volumes must be 0..100 (otherwise <see cref="ArgumentOutOfRangeException"/>). The new values take their defaults.</summary>
        public Settings(int bgmVolume, int sfxVolume, bool fastMoves, bool fullscreen)
            : this(bgmVolume, sfxVolume, fastMoves, fullscreen, true, 0, ScreenFxLevel.Normal, false, null)
        {
        }

        private Settings(int bgmVolume, int sfxVolume, bool fastMoves, bool fullscreen, bool holdToWalk, int zoomOffset,
            ScreenFxLevel screenFx, bool grid, IReadOnlyDictionary<string, IReadOnlyList<string>> keys)
        {
            if (bgmVolume < 0 || bgmVolume > MaxVolume) throw new ArgumentOutOfRangeException(nameof(bgmVolume));
            if (sfxVolume < 0 || sfxVolume > MaxVolume) throw new ArgumentOutOfRangeException(nameof(sfxVolume));
            if (zoomOffset < MinZoomOffset || zoomOffset > MaxZoomOffset) throw new ArgumentOutOfRangeException(nameof(zoomOffset));
            if (!Enum.IsDefined(typeof(ScreenFxLevel), screenFx)) throw new ArgumentOutOfRangeException(nameof(screenFx));
            BgmVolume = bgmVolume;
            SfxVolume = sfxVolume;
            FastMoves = fastMoves;
            Fullscreen = fullscreen;
            HoldToWalk = holdToWalk;
            ZoomOffset = zoomOffset;
            ScreenFx = screenFx;
            Grid = grid;
            Keys = keys;
        }

        /// <summary>80 / 80 / normal moves / windowed; hold-to-walk on, zoom 0, screen effects normal, no grid, default keys.</summary>
        public static Settings Default => new Settings(DefaultVolume, DefaultVolume, false, false);

        /// <summary>0..100.</summary>
        public int BgmVolume { get; }

        /// <summary>0..100.</summary>
        public int SfxVolume { get; }

        public bool FastMoves { get; }

        public bool Fullscreen { get; }

        /// <summary>"누르고 있으면 계속 걷기" (F-027 3), default true.</summary>
        public bool HoldToWalk { get; }

        /// <summary>Board zoom adjustment −1..+1 (P-65, F-027 8), default 0.</summary>
        public int ZoomOffset { get; }

        /// <summary>Screen effects (P-11·P-12 multipliers are Runtime's), default <see cref="ScreenFxLevel.Normal"/>.</summary>
        public ScreenFxLevel ScreenFx { get; }

        /// <summary>Grid overlay "희미" = true (P-40), default false.</summary>
        public bool Grid { get; }

        /// <summary>
        /// Action id → the key names of its two slots (null = empty slot); null = the default key table. Core checks only the shape
        /// (every list has <see cref="KeySlots"/> entries); meaning and conflicts are Runtime's <c>KeyMap</c> (IC-21e, F-027 5).
        /// Read-only copy.
        /// </summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> Keys { get; }

        public Settings WithHoldToWalk(bool on) =>
            new Settings(BgmVolume, SfxVolume, FastMoves, Fullscreen, on, ZoomOffset, ScreenFx, Grid, Keys);

        /// <summary>−1..1, otherwise <see cref="ArgumentOutOfRangeException"/>.</summary>
        public Settings WithZoomOffset(int offset) =>
            new Settings(BgmVolume, SfxVolume, FastMoves, Fullscreen, HoldToWalk, offset, ScreenFx, Grid, Keys);

        /// <summary>An undefined level → <see cref="ArgumentOutOfRangeException"/>.</summary>
        public Settings WithScreenFx(ScreenFxLevel level) =>
            new Settings(BgmVolume, SfxVolume, FastMoves, Fullscreen, HoldToWalk, ZoomOffset, level, Grid, Keys);

        public Settings WithGrid(bool on) =>
            new Settings(BgmVolume, SfxVolume, FastMoves, Fullscreen, HoldToWalk, ZoomOffset, ScreenFx, on, Keys);

        /// <summary>
        /// The key table (copied). null = the default key table. A null action id or a value list whose length is not
        /// <see cref="KeySlots"/> (or null) → <see cref="ArgumentException"/>.
        /// </summary>
        public Settings WithKeys(IReadOnlyDictionary<string, IReadOnlyList<string>> keys) =>
            new Settings(BgmVolume, SfxVolume, FastMoves, Fullscreen, HoldToWalk, ZoomOffset, ScreenFx, Grid, CopyKeys(keys));

        /// <summary>The settings window's change of the four original values; the newer values are kept.</summary>
        public Settings WithBasics(int bgmVolume, int sfxVolume, bool fastMoves, bool fullscreen) =>
            new Settings(bgmVolume, sfxVolume, fastMoves, fullscreen, HoldToWalk, ZoomOffset, ScreenFx, Grid, Keys);

        private static IReadOnlyDictionary<string, IReadOnlyList<string>> CopyKeys(IReadOnlyDictionary<string, IReadOnlyList<string>> keys)
        {
            if (keys == null) return null;
            var copy = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, IReadOnlyList<string>> kv in keys)
            {
                if (kv.Key == null) throw new ArgumentException("a key action id is null", nameof(keys));
                IReadOnlyList<string> v = kv.Value;
                if (v == null || v.Count != KeySlots)
                    throw new ArgumentException("action '" + kv.Key + "' needs " + KeySlots + " key slots", nameof(keys));
                copy[kv.Key] = Array.AsReadOnly(new[] { v[0], v[1] });
            }
            return new ReadOnlyDictionary<string, IReadOnlyList<string>>(copy);
        }
    }
}
