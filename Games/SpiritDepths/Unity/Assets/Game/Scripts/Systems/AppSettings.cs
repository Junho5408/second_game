using SpiritDepths.Runtime.Gameplay;
using SessionSettings = SpiritDepths.Core.Session.Settings;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// The one path that applies the profile settings to the app (IC-21k, replaces IC-18 "설정 적용"): GameApp (Boot, AttachHost)
    /// and the settings window call it. Order: volumes → <c>Fx.Fast</c> → <c>Fx.ScreenFx</c> → <c>Keys</c> → hold-to-walk on the
    /// router → <c>Board.ShowGrid</c> (064 stores it, 066 draws it) → zoom offset (058 stores it on the camera rig, 068 uses it). The full screen is not
    /// applied here — the settings window applies it only when it changed (<c>SettingsWindow.FullscreenApplier</c>).
    /// </summary>
    public static class AppSettings
    {
        /// <summary>Applies <paramref name="x"/>; null services or settings → nothing. Parts that are not created yet are skipped.</summary>
        public static void Apply(AppServices s, SessionSettings x)
        {
            if (s == null || x == null) return;
            s.Sound?.SetVolumes(x.BgmVolume, x.SfxVolume);
            s.Fx.Fast = x.FastMoves;
            s.Fx.ScreenFx = x.ScreenFx;
            s.Keys = KeyMap.FromSettings(x.Keys);
            if (s.Router != null) s.Router.HoldToWalk = x.HoldToWalk;
            if (s.Board != null) s.Board.ShowGrid = x.Grid;   // 064 (IC-21k): the P-40 grid switch; 066 draws it
            if (s.Camera != null) s.Camera.ZoomOffset = x.ZoomOffset;
        }
    }
}
