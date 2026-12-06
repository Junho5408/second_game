using SpiritDepths.Runtime.UI;

namespace SpiritDepths.Runtime.Systems
{
    // Install file (CODING_CONVENTION §1.3 — the only namespace exception: the partial lives in AppWiring's namespace).
    public static partial class AppWiring
    {
        /// <summary>
        /// P14 screens install (IC-18, AD-23, AD-32): marker "screens", the code-built skin, the screen flow
        /// (<see cref="AppServices.Screens"/> — Boot then shows the title instead of the temporary entry), the screen and HUD
        /// layers, the full log window (<see cref="WindowId.Log"/>), placeholder-aware icons, ShotTour scenes
        /// title / starter / game / result.
        /// </summary>
        static partial void InstallScreens(AppServices s)
        {
            s.MarkInstalled("screens");
            s.Ui.Skin = new UiSkin();
            var flow = new ScreenFlow(s);
            s.Screens = flow;
            s.Ui.Register(new TitleScreen(s, flow));
            s.Ui.Register(new StarterScreen(s, flow));
            s.Ui.Register(new GameScreen(s, flow));
            s.Ui.Register(new ResultScreen(s, flow));
            s.Ui.Register(new HudLayer(s, flow));
            s.Windows.Register(new LogWindow(s));
            if (s.Sprites != null) s.Ui.IconSource = new IconResolver(s.Sprites, () => s.Content).Resolve;
            ScreenPoses.Register(s, flow);
        }
    }
}
