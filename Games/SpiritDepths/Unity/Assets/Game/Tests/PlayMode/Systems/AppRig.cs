using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// PlayMode helpers (CODING_CONVENTION §4): apps come from <c>GameApp.Boot(AppOptions.ForTests(…))</c> (MemorySaveStore, no
    /// automatic Update) and the fixture TearDown calls <c>GameApp.Shutdown()</c>. Runs are built with ScenarioBuilder →
    /// GameHost.Attach → AttachHost. Tests do not assert install results (W3-03): what depends on P14/P15 installs is
    /// guarded with <see cref="ScreensInstalled"/>.
    /// </summary>
    internal static class AppRig
    {
        /// <summary>Boot with the test options (Seed 1, AutoUpdate off), then let the boot fade-in finish (P-01: the app starts black and
        /// the title fades in over 1.1 s; a screen change asked for during it is ignored — SPIRITDEPTHS-058). Tests of the boot fade
        /// itself use <see cref="BootRaw"/>.</summary>
        public static GameApp Boot(ISaveStore store = null)
        {
            GameApp app = BootRaw(store);
            Settle(app);
            return app;
        }

        /// <summary>Boot without settling the boot fade.</summary>
        public static GameApp BootRaw(ISaveStore store = null) => GameApp.Boot(AppOptions.ForTests(store));

        /// <summary>The content the app loaded from Resources (fails the test when it is missing).</summary>
        public static ContentDb Db(GameApp app)
        {
            ContentDb db = app.Services.Content;
            if (db == null) throw new InvalidOperationException("content not loaded: " + app.DescribeState());
            return db;
        }

        /// <summary>Build → GameHost.Attach (fresh MemorySaveStore) → AttachHost. Returns the session.</summary>
        public static GameSession Attach(GameApp app, ScenarioBuilder b)
        {
            GameSession s = b.Build();
            app.AttachHost(GameHost.Attach(s, new MemorySaveStore()));
            return s;
        }

        /// <summary>
        /// P-01 (058): screen changes fade. Runs <c>ProcessFrame(None, 1/60)</c> until the fader is idle and clear and no P-20 floor card
        /// runs (062; at most <paramref name="maxFrames"/>; the longest fade is 1.1 s, a card 2.2 s). A region-story card is moved on
        /// with Enter on the first frame it accepts "계속" (F-029 4). Returns the frames run.
        /// </summary>
        public static int Settle(GameApp app, int maxFrames = 400)
        {
            int n = 0;
            while (n < maxFrames && app.Services.Fader != null &&
                   (app.Services.Fader.Busy || app.Services.Fader.Alpha > 0f || (app.Services.Transitions != null && app.Services.Transitions.CardActive)))
            {
                bool story = app.Services.Transitions != null && app.Services.Transitions.AcceptsContinue;
                app.ProcessFrame(story ? InputFrame.Key(GameKey.Enter) : InputFrame.None, 1f / 60f);
                n++;
            }
            return n;
        }

        /// <summary>UiRoot.Click, then <see cref="Settle"/> (a screen button whose screen change fades).</summary>
        public static bool ClickAndSettle(GameApp app, string name)
        {
            bool ok = app.Services.Ui.Click(name);
            Settle(app);
            return ok;
        }

        /// <summary>
        /// 068 (P-64 two-step select): on the starter screen, clicks pick button <c>btn-starter-<paramref name="index"/></c> and then
        /// "출발" (<c>StarterScreen.GoName</c>), settling after each. Returns whether both buttons took the click.
        /// </summary>
        public static bool PickAndDepart(GameApp app, int index)
        {
            bool picked = ClickAndSettle(app, "btn-starter-" + index);
            bool went = ClickAndSettle(app, SpiritDepths.Runtime.UI.StarterScreen.GoName);
            return picked && went;
        }

        /// <summary>A board click in the real input order (review 058 R-1 / W-4): <c>InputFrame.LeftPress</c> on one frame,
        /// <c>InputFrame.LeftRelease</c> (the click cell) on the next, each <paramref name="dt"/> seconds.</summary>
        public static void ClickCell(GameApp app, Pos cell, float dt = 0f)
        {
            app.ProcessFrame(InputFrame.LeftPress(cell), dt);
            app.ProcessFrame(InputFrame.LeftRelease(cell), dt);
        }

        /// <summary>Core commands sent so far through the router and the windows (IC-21d <c>OnSubmitted</c>).</summary>
        public static int Commands(GameApp app) => app.Services.Router.CommandsIssued;

        public static bool ScreensInstalled(GameApp app) => Contains(app.Services.InstalledModules, "screens");

        public static bool Contains(IReadOnlyList<string> list, string value)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], value, StringComparison.Ordinal)) return true;
            }
            return false;
        }
    }
}
