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
        /// title / starter / game / result. 062: the <see cref="TransitionDirector"/> (<see cref="AppServices.Transitions"/>, the
        /// player's stage host, layer 895) and the <see cref="VictoryScreen"/>. 067: the P-53 <see cref="TooltipLayer"/> (950) and the P-59
        /// pixel cursor (<see cref="AppServices.PixelCursor"/>).
        /// </summary>
        static partial void InstallScreens(AppServices s)
        {
            s.MarkInstalled("screens");
            s.Ui.Skin = new UiSkin { Art = s.Sprites };   // 067 F-13: chrome art first (070), code fallback otherwise
            var flow = new ScreenFlow(s);
            s.Screens = flow;
            s.Ui.Register(new TitleScreen(s, flow));
            s.Ui.Register(new StarterScreen(s, flow));
            s.Ui.Register(new GameScreen(s, flow));
            s.Ui.Register(new ResultScreen(s, flow));
            s.Ui.Register(new VictoryScreen(s, flow));
            var director = new TransitionDirector(s, flow);
            s.Transitions = director;
            if (s.Player != null) s.Player.Stage = director;
            s.Ui.Register(director);
            s.Ui.Register(new HudLayer(s, flow));
            s.Ui.Register(new TooltipLayer(s));   // 067 P-53
            s.PixelCursor = new CursorSprites();   // 067 P-59
            s.Windows.Register(new LogWindow(s));
            if (s.Sprites != null) s.Ui.IconSource = new IconResolver(s.Sprites, () => s.Content).Resolve;
            ScreenPoses.Register(s, flow);
        }
    }
}
