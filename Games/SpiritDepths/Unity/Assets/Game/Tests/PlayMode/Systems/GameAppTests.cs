using System;
using System.Collections;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using UnityEngine;
using UnityEngine.TestTools;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// App boot, replacement and test seams (IC-18, AD-24, W2-03, W2-04). Install results are not asserted (W3-03): the
    /// temporary entry is checked only while no "screens" module is installed.
    /// </summary>
    public class GameAppTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        [Test]
        public void IC18_OptionsForTestsAndDefault()
        {
            AppOptions t = AppOptions.ForTests();
            Assert.IsInstanceOf<MemorySaveStore>(t.Store);
            Assert.IsFalse(t.AutoUpdate);
            Assert.AreEqual(1u, t.Seed);
            Assert.IsNull(t.ShotDirectory);
            var mine = new MemorySaveStore();
            Assert.AreSame(mine, AppOptions.ForTests(mine).Store);

            AppOptions d = AppOptions.Default();
            Assert.IsNull(d.Store, "null → FileSaveStore.Default() at Boot");
            Assert.IsNull(d.Content);
            Assert.IsTrue(d.AutoUpdate);
            Assert.IsNull(d.Seed);
            Assert.AreEqual("sparknut", d.TemporaryStarterId);
            Assert.AreEqual(ShotTour.ParseArgument(Environment.GetCommandLineArgs()), d.ShotDirectory);
        }

        [Test]
        public void IC18_BootNullThrows()
        {
            Assert.Throws<ArgumentNullException>(() => GameApp.Boot(null));
        }

        [Test]
        public void IC18_BootLoadsContentCreatesHostAndRefreshes()
        {
            var store = new MemorySaveStore();
            GameApp app = AppRig.Boot(store);
            Assert.AreSame(app, GameApp.Current);
            AppServices s = app.Services;
            Assert.IsNotNull(s.Content, app.DescribeState());
            Assert.AreEqual(0, s.ContentErrors.Count);
            Assert.IsNotNull(s.Host);
            Assert.AreSame(store, s.Host.Store);
            Assert.AreSame(store, s.Store);
            Assert.IsNotNull(s.Sprites);
            Assert.IsNotNull(s.Sound);
            Assert.IsNotNull(s.Windows);
            Assert.IsNotNull(s.Player);
            Assert.IsNotNull(s.Board);
            Assert.IsNotNull(s.Ui);
            Assert.IsTrue(s.Ui.Items.Count > 0, "Boot ends with Ui.Refresh (W2-04)");
            Assert.IsNull(s.Ui.Find("screen-error"));
            Assert.IsTrue(AppRig.Contains(NamesOf(s), GameApp.BoardPose), "P12 registers the board pose");
        }

        [Test]
        public void P12_TemporaryEntryStartsARunWhenNoScreens()
        {
            GameApp probe = AppRig.Boot();
            if (AppRig.ScreensInstalled(probe)) Assert.Ignore("screens installed (P14): the title replaces the temporary entry");
            // AC "경고 한 줄" (review L7a): the next Boot logs exactly this warning.
            LogAssert.Expect(LogType.Warning, GameApp.TemporaryEntryWarning);
            GameApp app = AppRig.Boot();
            AppServices s = app.Services;
            Assert.IsNull(s.Screens);
            Assert.IsNotNull(s.Host.Session, "temporary entry = a new run");
            Assert.AreEqual(1u, s.Host.Session.World.Run.Seed, "ForTests seed");
            Assert.AreEqual("sparknut", s.Host.Session.World.Run.StarterId);
            Assert.AreEqual(1, s.Host.Session.World.Floor.Number);
            UiItem game = s.Ui.Find("screen-game");
            Assert.IsNotNull(game, "temporary game screen item");
            StringAssert.Contains("1층", game.Text);
            Assert.AreSame(s.Host.Session.World, s.Board.World, "the board shows the run");
        }

        [Test]
        public void P12_InvalidTemporaryStarterFallsBackToTheFirstStarter()
        {
            AppOptions o = AppOptions.ForTests();
            o.TemporaryStarterId = "clodpup";   // not a starter
            GameApp app = GameApp.Boot(o);
            if (AppRig.ScreensInstalled(app)) Assert.Ignore("screens installed (P14)");
            Assert.AreEqual(app.Services.Content.Starters[0].Id, app.Services.Host.Session.World.Run.StarterId);
        }

        [UnityTest]
        public IEnumerator W2_03_BootTwiceKeepsTheNewAppCurrent()
        {
            GameApp first = AppRig.Boot();
            GameObject firstGo = first.gameObject;
            GameApp second = AppRig.Boot();
            Assert.AreSame(second, GameApp.Current);
            Assert.IsFalse(firstGo.activeSelf, "the old app is deactivated at once");
            yield return null;   // the deferred Destroy and the old OnDestroy run now
            Assert.AreSame(second, GameApp.Current, "the old app's late OnDestroy does not clear the new Current");
            Assert.IsTrue(first == null, "old app destroyed");
            Assert.IsTrue(second != null);
        }

        [UnityTest]
        public IEnumerator W2_03_ShutdownClearsCurrentAndDestroys()
        {
            GameApp app = AppRig.Boot();
            GameApp.Shutdown();
            Assert.IsNull(GameApp.Current);
            Assert.IsFalse(app.gameObject.activeSelf);
            yield return null;
            Assert.IsTrue(app == null);
            Assert.DoesNotThrow(GameApp.Shutdown, "no app → nothing");
        }

        [Test]
        public void IC18_ContentErrorsShowTheErrorScreen()
        {
            AppOptions o = AppOptions.ForTests();
            o.Content = new BrokenSource();
            GameApp app = GameApp.Boot(o);
            AppServices s = app.Services;
            Assert.IsNull(s.Content);
            Assert.IsTrue(s.ContentErrors.Count > 0);
            Assert.IsNull(s.Host);
            UiItem error = s.Ui.Find("screen-error");
            Assert.IsNotNull(error, "error screen item (W2-04: findable right after Boot)");
            StringAssert.Contains("species", error.Text);
            Assert.IsNull(s.Ui.Find("screen-game"));
            Assert.DoesNotThrow(() => app.ProcessFrame(InputFrame.Key(GameKey.D), 0.1f));
        }

        [Test]
        public void IC18_AttachHostShowsTheGivenRunAndRefreshes()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 2, 2);
            GameSession session = b.Build();
            GameHost host = GameHost.Attach(session, new MemorySaveStore());
            app.AttachHost(host);
            Assert.AreSame(host, app.Services.Host);
            Assert.AreSame(session.World, app.Services.Board.World);
            Assert.IsTrue(app.Services.Board.IsCreatureShown(session.World.Hero.Id));
            Assert.IsFalse(app.IsPlaying);
            if (!AppRig.ScreensInstalled(app))
            {
                UiItem game = app.Services.Ui.Find("screen-game");
                Assert.IsNotNull(game);
                StringAssert.Contains("HP " + session.World.Hero.Hp, game.Text, "AttachHost ends with Ui.Refresh (W2-04)");
            }
            Assert.Throws<ArgumentNullException>(() => app.AttachHost(null));
        }

        [Test]
        public void IC18_EmptyFramesDoNotChangeTheRun()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 2, 2);
            GameSession session = AppRig.Attach(app, b);
            string before = session.Fingerprint();
            int frames = app.FramesProcessed;   // AppRig.Boot already ran the boot fade's frames (P-01, SPIRITDEPTHS-058)
            for (int i = 0; i < 5; i++) app.ProcessFrame(InputFrame.Empty, 0.1f);
            Assert.AreEqual(before, session.Fingerprint());
            Assert.AreEqual(frames + 5, app.FramesProcessed);
        }

        [Test]
        public void AD23_MarkInstalledRejectsDuplicates()
        {
            GameApp app = AppRig.Boot();
            AppServices s = app.Services;
            s.MarkInstalled("p12-test");
            Assert.IsTrue(AppRig.Contains(s.InstalledModules, "p12-test"));
            Assert.Throws<InvalidOperationException>(() => s.MarkInstalled("p12-test"));
            Assert.Throws<ArgumentNullException>(() => s.MarkInstalled(null));
        }

        [Test]
        public void IC18_StepPlayedIsRaisedWhenPlaybackStarts()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 2, 2);
            AppRig.Attach(app, b);
            int played = 0;
            app.Services.StepPlayed += r => played++;
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            Assert.AreEqual(1, played);
        }

        private static System.Collections.Generic.List<string> NamesOf(AppServices s)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (ShotPose p in s.ShotPoses) names.Add(p.Name);
            return names;
        }

        /// <summary>species.json is not JSON: the loader reports it (no exception reaches Boot).</summary>
        private sealed class BrokenSource : IContentSource
        {
            private readonly IContentSource _real = ContentBoot.FromResources();

            public string Read(string fileName) => fileName == "species" ? "{ not json" : _real.Read(fileName);
        }
    }
}
