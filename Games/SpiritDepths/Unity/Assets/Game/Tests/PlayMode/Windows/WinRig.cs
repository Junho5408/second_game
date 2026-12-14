using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Windows
{
    /// <summary>
    /// P15 PlayMode helpers on top of <c>AppRig</c>: input goes through <c>GameApp.ProcessFrame</c> (the real input order —
    /// windows first, then the mapper), the playback is finished after each frame, and the item model is refreshed. Window
    /// state is read through the shared <see cref="WindowContext"/>.
    /// </summary>
    internal static class WinRig
    {
        public static WindowContext Ctx(GameApp app) => ((WindowBase)app.Services.Windows.Get(WindowId.Bag)).Context;

        public static UiItem Find(GameApp app, string name) => app.Services.Ui.Find(name);

        /// <summary>Clicks a button; a screen change it starts fades (P-01), so the fade is settled (<c>AppRig.Settle</c>).</summary>
        public static bool Click(GameApp app, string name) => AppRig.ClickAndSettle(app, name);

        /// <summary>One frame with <paramref name="f"/>, the playback finished, the items rebuilt.</summary>
        public static void Frame(GameApp app, InputFrame f)
        {
            app.ProcessFrame(f, 0f);
            app.Services.Player.FinishAll();
            app.Services.Ui.Refresh();
        }

        public static void Key(GameApp app, GameKey k) => Frame(app, InputFrame.Key(k));

        public static void Keys(GameApp app, params GameKey[] keys)
        {
            foreach (GameKey k in keys) Key(app, k);
        }

        /// <summary>No input: lets the UI rebuild (clock-driven layers).</summary>
        public static void Idle(GameApp app) => Frame(app, InputFrame.Empty);

        public static GameTime T(double t) => GameTime.FromDouble(t);

        /// <summary>The bag slot holding <paramref name="itemId"/>, or −1.</summary>
        public static int SlotOf(World w, string itemId)
        {
            for (int i = 0; i < Bag.Slots; i++)
            {
                if (w.Bag[i] != null && w.Bag[i].ItemId == itemId) return i;
            }
            return -1;
        }

        /// <summary>Opens the bag (I), moves the selection to <paramref name="slot"/> with the arrow keys and opens its menu (Enter).</summary>
        public static void OpenItemMenu(GameApp app, int slot)
        {
            Key(app, GameKey.I);
            int row = slot / 4, col = slot % 4;
            for (int i = 0; i < row; i++) Key(app, GameKey.Down);
            for (int i = 0; i < col; i++) Key(app, GameKey.Right);
            Key(app, GameKey.Enter);
        }

        /// <summary>The number of events of <paramref name="kind"/> in the session's last step.</summary>
        public static int Count(GameSession s, EventKind kind)
        {
            int n = 0;
            foreach (GameEvent e in s.LastResult.Events)
            {
                if (e.Kind == kind) n++;
            }
            return n;
        }

        /// <summary>The command kind rejected in the last step, or null.</summary>
        public static Core.Commands.CommandKind? RejectedKind(GameSession s)
        {
            foreach (GameEvent e in s.LastResult.Events)
            {
                if (e is CommandRejectedEvent r) return r.Command.Kind;
            }
            return null;
        }

        public static Pos P(int x, int y) => new Pos(x, y);
    }
}
