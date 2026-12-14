using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// ShotTour scenes of the windows (AD-25, IC-18 "bag·info"), registered after P14's scenes. Fixed set-ups on a memory store
    /// (CODING_CONVENTION §1.2: Runtime may use Core <c>Testing</c> only in ShotPose.Prepare — hence internal with private Prepare
    /// methods, like <see cref="ScreenPoses"/>):
    /// <list type="bullet">
    /// <item>"bag": a known 9×7 room, 불씨톨 Lv 5 at (4,3), the bag holding 회복 이슬 ×2 (unidentified), 지도 부적 (unidentified),
    /// 빛열매, 단단 매듭 and 인연 리본; the bag window open on slot 0.</item>
    /// <item>"info": the same room with a hunting 흙강아지 Lv 3 at (6,3); the info panel open on it.</item>
    /// <item>"keybind" (067, P-67 AC-05): the same room, the settings window and over it the key settings screen with the `쉬기` key 1 cell
    /// capturing.</item>
    /// </list>
    /// The real save store is never touched.
    /// </summary>
    internal static class WindowPoses
    {
        public const string Bag = "bag";
        public const string Info = "info";
        public const string KeyBind = "keybind";

        /// <summary>Seed of the fixed scenes.</summary>
        public const uint Seed = 1;

        public static void Register(AppServices s, WindowContext ctx)
        {
            // Each scene closes the windows first: attaching a new host on the same game screen fires no ScreenFlow.Changed,
            // so the bag of the previous scene would stay open in the next one (review 017 W-3).
            s.ShotPoses.Add(new ShotPose(Bag, app => PrepareBag(app, ctx)));
            s.ShotPoses.Add(new ShotPose(Info, app => PrepareInfo(app, ctx)));
            s.ShotPoses.Add(new ShotPose(KeyBind, app => PrepareKeyBind(app, ctx)));
        }

        private static void PrepareBag(GameApp app, WindowContext ctx)
        {
            ctx.CloseAll();
            ContentDb db = app.Services.Content;
            if (db == null) return;
            var b = Room(db);
            b.Bag("dew_heal", 2);
            b.Bag("charm_map", 1);
            b.Bag("glow_fruit", 1);
            b.Bag("sturdy_knot", 1);
            b.Bag("bond_ribbon", 1);
            app.AttachHost(GameHost.Attach(b.Build(), new MemorySaveStore()));
            app.Services.Windows.Open(WindowId.Bag);
            app.Services.Ui.Refresh();
        }

        private static void PrepareInfo(GameApp app, WindowContext ctx)
        {
            ctx.CloseAll();
            ContentDb db = app.Services.Content;
            if (db == null) return;
            var b = Room(db);
            b.Put("clodpup", 3, Side.Wild, 6, 3).Ai(WildAiState.Hunting);
            app.AttachHost(GameHost.Attach(b.Build(), new MemorySaveStore()));
            app.Services.Windows.Open(WindowId.Info, new SpiritDepths.Core.Util.Pos(6, 3));
            app.Services.Ui.Refresh();
        }

        private static void PrepareKeyBind(GameApp app, WindowContext ctx)
        {
            ctx.CloseAll();
            ContentDb db = app.Services.Content;
            if (db == null) return;
            app.AttachHost(GameHost.Attach(Room(db).Build(), new MemorySaveStore()));
            app.Services.Windows.Open(WindowId.Settings);
            app.Services.Windows.Open(WindowId.KeyBind);
            if (app.Services.Windows.Get(WindowId.KeyBind) is KeyBindWindow k) k.BeginCapture(KeyAction.Rest, 0);
            app.Services.Ui.Refresh();
        }

        private static ScenarioBuilder Room(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 7);
            b.Seed(Seed);
            b.Hero("sparknut", 5, 4, 3);
            return b;
        }
    }
}
