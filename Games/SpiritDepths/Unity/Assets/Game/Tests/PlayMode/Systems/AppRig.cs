using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Testing;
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
        /// <summary>Boot with the test options (Seed 1, AutoUpdate off).</summary>
        public static GameApp Boot(ISaveStore store = null) => GameApp.Boot(AppOptions.ForTests(store));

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
