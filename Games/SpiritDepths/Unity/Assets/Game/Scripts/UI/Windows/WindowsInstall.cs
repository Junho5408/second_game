using SpiritDepths.Runtime.UI;

namespace SpiritDepths.Runtime.Systems
{
    // Install file (CODING_CONVENTION §1.3 — the only namespace exception: the partial lives in AppWiring's namespace).
    public static partial class AppWiring
    {
        /// <summary>
        /// P15 windows install (IC-18, AD-32): marker "windows"; the shared <see cref="WindowContext"/>; the windows bag, item
        /// menu, party, release confirm, item choice, learn choice, Esc menu, settings, key settings (067), info panel, skill info panel (067) and cursor (registered with
        /// <see cref="AppServices.Windows"/> — the full log <see cref="WindowId.Log"/> is P14's); the layers hover tooltip, guide
        /// notices and boss bar; every screen change closes the windows and drops the
        /// queued guides; ShotTour scenes "bag" and "info"; the saved fullscreen choice once (when the app updates by itself).
        /// </summary>
        static partial void InstallWindows(AppServices s)
        {
            s.MarkInstalled("windows");
            var ctx = new WindowContext(s);
            ctx.Bag = AddWindow(s, ctx, new BagWindow(ctx));
            ctx.ItemMenu = AddWindow(s, ctx, new ItemMenuWindow(ctx));
            ctx.Party = AddWindow(s, ctx, new PartyWindow(ctx));
            ctx.Release = AddWindow(s, ctx, new ReleaseConfirmWindow(ctx));
            ctx.ItemChoice = AddWindow(s, ctx, new ItemChoiceWindow(ctx));
            ctx.LearnChoice = AddWindow(s, ctx, new LearnChoiceWindow(ctx));
            ctx.EscMenu = AddWindow(s, ctx, new EscMenuWindow(ctx));
            ctx.Settings = AddWindow(s, ctx, new SettingsWindow(ctx));
            AddWindow(s, ctx, new KeyBindWindow(ctx));   // 067 P-67
            ctx.Info = AddWindow(s, ctx, new InfoPanel(ctx));
            AddWindow(s, ctx, new SkillInfoWindow(ctx));   // 067 F-027 6 (review F-3)
            ctx.Cursor = AddWindow(s, ctx, new CursorWindow(ctx));
            ctx.Tooltip = new InfoTooltipLayer(ctx);
            ctx.Toast = new GuideToastLayer(ctx);
            ctx.BossBar = new BossBarLayer(ctx);
            s.Ui.Register(ctx.Tooltip);
            s.Ui.Register(ctx.Toast);
            s.Ui.Register(ctx.BossBar);
            ScreenFlow flow = ctx.Flow;
            if (flow != null)
            {
                flow.Changed += screen =>
                {
                    ctx.CloseAll();
                    ctx.Toast.Clear();
                };
            }
            WindowPoses.Register(s, ctx);
            if (s.Options.AutoUpdate) ctx.Settings.ApplySavedFullscreen();   // the real app only (tests drive their own frames)
        }

        private static T AddWindow<T>(AppServices s, WindowContext ctx, T window) where T : class, IWindow
        {
            ctx.Add(window);
            s.Windows.Register(window);
            return window;
        }
    }
}
