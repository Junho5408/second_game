using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// Screens install and flow (IC-18, AD-23, F-001 title → starter → game → result, F-019 title part). Apps come from
    /// <c>AppOptions.ForTests</c> (MemorySaveStore, Seed 1, no automatic Update); runs from ScenarioBuilder → GameHost.Attach →
    /// AttachHost. Save states are made with a fake <see cref="IRunPersistence"/> put into the attached host (so the tests do not
    /// depend on whether P10's persistence is installed — W3-03/AD-33). Screen state is asserted through the item model.
    /// </summary>
    public class ScreenFlowTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static UiItem Find(GameApp app, string name) => app.Services.Ui.Find(name);

        private static bool Click(GameApp app, string name) => app.Services.Ui.Click(name);

        // ------------------------------------------------------------------ install and title

        [Test]
        public void AD23_ScreensInstallMarksItselfAndWiresTheFlow()
        {
            GameApp app = AppRig.Boot();
            AppServices s = app.Services;
            Assert.IsTrue(AppRig.ScreensInstalled(app), "InstalledModules contains \"screens\"");
            Assert.IsInstanceOf<ScreenFlow>(s.Screens);
            Assert.IsInstanceOf<UiSkin>(s.Ui.Skin);
            Assert.IsTrue(s.Windows.IsRegistered(WindowId.Log), "the full log window (F-024 L)");
            var names = new List<string>();
            foreach (ShotPose p in s.ShotPoses) names.Add(p.Name);
            Assert.AreEqual(GameApp.BoardPose, names[0], "P12's board stays first");
            int title = names.IndexOf("title"), starter = names.IndexOf("starter"), game = names.IndexOf("game"), result = names.IndexOf("result");
            Assert.IsTrue(title > 0 && starter > title && game > starter && result > game, string.Join(",", names));
        }

        [Test]
        public void P14_BootShowsTheTitleInsteadOfTheTemporaryEntry()
        {
            GameApp app = AppRig.Boot();
            AppServices s = app.Services;
            Assert.AreEqual(ScreenId.Title, ((ScreenFlow)s.Screens).Current);
            Assert.IsNotNull(Find(app, "screen-title"));
            Assert.IsNull(s.Host.Session, "no temporary run");
            Assert.IsNull(Find(app, "screen-game"));
            Assert.IsNull(Find(app, "hud-party"));
            StringAssert.Contains("스피릿 뎁스", Find(app, "title-logo").Text);
            Assert.IsNotNull(Find(app, "btn-new-run"));
            Assert.IsNotNull(Find(app, "btn-records"));
            Assert.IsNull(Find(app, "btn-continue"), "no save → no continue");
            Assert.IsNull(Find(app, "btn-delete-save"));
            Assert.IsNull(Find(app, "title-message"));
            UiItem settings = Find(app, "btn-settings");
            Assert.IsNotNull(settings, "settings slot");
            Assert.AreEqual(s.Windows.IsRegistered(WindowId.Settings), settings.Enabled, "enabled once a settings window exists (P15)");

            // Game keys reach nothing on the title.
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0.1f);
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0.1f);
            Assert.IsNull(s.Host.Session);
            Assert.IsNotNull(Find(app, "screen-title"));
        }

        [Test]
        public void P14_RecordsPanelToggles()
        {
            GameApp app = AppRig.Boot();
            Assert.IsNull(Find(app, "title-records"));
            Assert.IsTrue(Click(app, "btn-records"));
            UiItem records = Find(app, "title-records");
            Assert.IsNotNull(records);
            StringAssert.Contains("총 런 0", records.Text);
            StringAssert.Contains("최근 런", records.Text);
            foreach (SpeciesDef st in AppRig.Db(app).Starters) StringAssert.Contains(st.Name, records.Text, "wins per starter");
            Assert.AreEqual(TitleScreen.RecordsCloseText, Find(app, "btn-records").Text);
            Assert.IsTrue(Click(app, "btn-records"));
            Assert.IsNull(Find(app, "title-records"));
        }

        // ------------------------------------------------------------------ starter selection (F-001)

        [Test]
        public void F001_NewRunOpensTheStarterSelectionWithTheThreeStarters()
        {
            GameApp app = AppRig.Boot();
            ContentDb db = AppRig.Db(app);
            Assert.IsTrue(Click(app, "btn-new-run"));
            Assert.IsNotNull(Find(app, "screen-starter"));
            Assert.IsNull(Find(app, "screen-title"));
            Assert.AreEqual("불씨톨", Find(app, "starter-name-0").Text);
            Assert.AreEqual("퐁당이", Find(app, "starter-name-1").Text);
            Assert.AreEqual("서리토", Find(app, "starter-name-2").Text);
            Assert.IsNull(Find(app, "btn-starter-3"));
            // F-001 "이름·속성·능력치·첫 기술"; Lv 1 values from FEATURE_SPECS "자주 쓰는 값".
            string fire = Find(app, "starter-info-0").Text;
            StringAssert.Contains("속성: 불", fire);
            StringAssert.Contains("HP 20 · 공격 7 · 방어 4 · 민첩 6", fire);
            StringAssert.Contains(db.Move("spark_flick").Name, fire);
            string water = Find(app, "starter-info-1").Text;
            StringAssert.Contains("속성: 물", water);
            StringAssert.Contains("HP 23 · 공격 6 · 방어 5 · 민첩 5", water);
            StringAssert.Contains(db.Move("splash_shot").Name, water);
            string ice = Find(app, "starter-info-2").Text;
            StringAssert.Contains("속성: 얼음", ice);
            StringAssert.Contains("HP 25 · 공격 5 · 방어 6 · 민첩 4", ice);
            StringAssert.Contains(db.Move("frost_flick").Name, ice);
        }

        [Test]
        public void F001_PickingAStarterStartsTheRunOnFloor1()
        {
            var store = new MemorySaveStore();
            GameApp app = AppRig.Boot(store);
            Click(app, "btn-new-run");
            Assert.IsTrue(Click(app, "btn-starter-1"));
            GameSession s = app.Services.Host.Session;
            Assert.IsNotNull(s, "NewRun");
            Assert.AreEqual("puddlit", s.World.Run.StarterId);
            Assert.AreEqual(1u, s.World.Run.Seed, "AppOptions.ForTests seed");
            Assert.AreEqual(1, s.World.Floor.Number);
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            Assert.IsNotNull(Find(app, "screen-game"));
            Assert.IsNull(Find(app, "screen-starter"));
            StringAssert.Contains("퐁당이", Find(app, "hud-member-0").Text);
            Assert.AreSame(s.World, app.Services.Board.World, "the board shows the new run");

            // Game keys now reach the run.
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            app.Services.Player.FinishAll();
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
        }

        [Test]
        public void F001_StarterBackReturnsToTheTitle()
        {
            GameApp app = AppRig.Boot();
            Click(app, "btn-new-run");
            Assert.IsTrue(Click(app, "btn-starter-back"));
            Assert.IsNotNull(Find(app, "screen-title"));
            Assert.IsNull(app.Services.Host.Session);
        }

        // ------------------------------------------------------------------ result (F-001 AC-11)

        /// <summary>F-001 AC-11 set-up (C-03: burn on a non-fire hero): 퐁당이 HP 1 with burn 3 → Wait → the burn tick at time 1 ends
        /// the run.</summary>
        private static ScenarioBuilder BurnDefeat(ContentDb db, uint seed)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(7, 5);
            b.Seed(seed);
            b.Hero("puddlit", 1, 3, 3).Hp(1).Status("burn", 3);
            return b;
        }

        [Test]
        public void F001_AC11_ResultShowsTheSevenItemsAndRetryOpensTheStarterSelection()
        {
            GameApp app = AppRig.Boot();
            GameSession s = BurnDefeat(AppRig.Db(app), 77).Build();
            s.Submit(Command.Wait());
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result, "the burn tick ended the run");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            app.AttachHost(GameHost.Attach(s, new MemorySaveStore()));

            Assert.IsNotNull(Find(app, "screen-result"));
            Assert.IsNull(Find(app, "screen-game"));
            Assert.IsNull(Find(app, "hud-party"), "no HUD over the result");
            string[] seven = { "result-outcome", "result-floor", "result-hero", "result-time", "result-ally", "result-cause", "result-seed" };
            foreach (string n in seven)
            {
                UiItem it = Find(app, n);
                Assert.IsNotNull(it, n);
                Assert.IsTrue(it.Visible && !string.IsNullOrEmpty(it.Text), n + " is shown");
            }
            Assert.AreEqual("패배", Find(app, "result-outcome").Text);
            StringAssert.Contains("1층", Find(app, "result-floor").Text);
            StringAssert.Contains("퐁당이 Lv 1", Find(app, "result-hero").Text);
            Assert.AreEqual("총 시각   1", Find(app, "result-time").Text);
            StringAssert.Contains("없음", Find(app, "result-ally").Text);
            StringAssert.Contains("그을음", Find(app, "result-cause").Text);
            StringAssert.Contains("77", Find(app, "result-seed").Text);

            Assert.IsTrue(Click(app, "btn-retry"), "다시 하기");
            Assert.IsNotNull(Find(app, "screen-starter"));
            Assert.IsNull(Find(app, "screen-result"));
            Assert.IsNull(app.Services.Host.Session, "the ended run is closed");
        }

        [Test]
        public void F001_AC11_ALiveDefeatShowsTheResultAfterItsPlayback()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, BurnDefeat(AppRig.Db(app), 5));
            Assert.IsNotNull(Find(app, "screen-game"));
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            app.Services.Player.FinishAll();
            app.ProcessFrame(InputFrame.Empty, 0f);
            Assert.AreEqual(SessionState.RunEnded, s.State);
            Assert.IsNotNull(Find(app, "screen-result"), "OnRunEnded after the RunEnded playback");
            Assert.IsNull(Find(app, "hud-party"));

            StepResult last = s.LastResult;
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            app.ProcessFrame(InputFrame.Key(GameKey.L), 0f);
            Assert.AreSame(last, s.LastResult, "no game input on the result screen");
            Assert.IsNotNull(Find(app, "screen-result"));

            Assert.IsTrue(Click(app, "btn-title"));
            Assert.IsNotNull(Find(app, "screen-title"));
            Assert.IsNull(app.Services.Host.Session);
            Assert.IsNull(app.Services.Board.World, "the board is cleared");
        }

        [Test]
        public void IC18_AttachingAHostWithoutARunShowsTheTitle()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, BurnDefeat(AppRig.Db(app), 1));
            Assert.IsNotNull(Find(app, "screen-game"));
            app.AttachHost(new GameHost(AppRig.Db(app), new MemorySaveStore()));
            Assert.IsNotNull(Find(app, "screen-title"));
            Assert.IsNull(app.Services.Host.Session);
            Assert.IsNotNull(s);
        }

        // ------------------------------------------------------------------ save on the title (F-019 title part)

        /// <summary>A run in progress on a host with <paramref name="fake"/> persistence, one step taken, then the title
        /// ("저장하고 타이틀로" — P15's menu calls the same ShowTitle).</summary>
        private static GameHost SavedRunThenTitle(GameApp app, FakePersistence fake, MemorySaveStore store, out Pos heroPos, out GameTime time)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 4);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = b.Build();
            GameHost host = GameHost.Attach(s, store);
            host.Persistence = fake;
            app.AttachHost(host);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            app.Services.Player.FinishAll();
            heroPos = s.World.Hero.Pos;
            time = s.World.Now;
            app.Services.Screens.ShowTitle();
            app.ProcessFrame(InputFrame.Empty, 0f);
            return host;
        }

        [Test]
        public void F019_ContinueAppearsForAResumableSaveAndRestoresTheRun()
        {
            GameApp app = AppRig.Boot();
            var fake = new FakePersistence();
            var store = new MemorySaveStore();
            GameHost host = SavedRunThenTitle(app, fake, store, out Pos pos, out GameTime time);
            Assert.AreEqual(new Pos(3, 2), pos);
            Assert.Greater(fake.Encodes, 0, "leaving for the title saved the run in progress");
            Assert.IsTrue(store.HasRun);
            Assert.AreEqual(SaveSlotStatus.Resumable, host.SaveStatus);
            Assert.IsNull(host.Session, "closed");
            Assert.IsNull(app.Services.Board.World);
            Assert.IsNotNull(Find(app, "screen-title"));
            Assert.IsNotNull(Find(app, "btn-continue"));
            Assert.IsNull(Find(app, "btn-delete-save"));
            Assert.IsNull(Find(app, "title-message"));

            Assert.IsTrue(Click(app, "btn-continue"));
            Assert.IsNotNull(Find(app, "screen-game"));
            Assert.IsNotNull(host.Session);
            Assert.AreEqual(pos, host.Session.World.Hero.Pos, "same floor position");
            Assert.AreEqual(time, host.Session.World.Now);
            Assert.AreSame(host.Session.World, app.Services.Board.World);
        }

        [Test]
        public void F019_AC06_NewRunWithASaveAsksFirstAndAbandonsOnlyWhenAStarterIsPicked()
        {
            GameApp app = AppRig.Boot();
            var fake = new FakePersistence();
            var store = new MemorySaveStore();
            SavedRunThenTitle(app, fake, store, out _, out _);

            Assert.IsTrue(Click(app, "btn-new-run"));
            UiItem modal = Find(app, "modal-new-run");
            Assert.IsNotNull(modal, "confirm first (F-019 AC-06)");
            StringAssert.Contains("포기", modal.Text);
            Assert.IsFalse(Find(app, "btn-continue").Enabled, "buttons under the modal are disabled");
            Assert.IsFalse(Click(app, "btn-records"));

            Assert.IsTrue(Click(app, "btn-new-run-cancel"));
            Assert.IsNull(Find(app, "modal-new-run"));
            Assert.IsTrue(Find(app, "btn-continue").Enabled);
            Assert.IsTrue(store.HasRun, "cancel keeps the save");

            Click(app, "btn-new-run");
            Assert.IsTrue(Click(app, "btn-new-run-ok"));
            Assert.IsNotNull(Find(app, "screen-starter"));
            Assert.AreEqual(0, fake.Abandons, "nothing is recorded before a starter is picked");
            Assert.IsTrue(Click(app, "btn-starter-0"));
            Assert.AreEqual(1, fake.Abandons, "GameHost.NewRun recorded the old run as abandoned (R-028)");
            Assert.IsNotNull(Find(app, "screen-game"));
            Assert.AreEqual("sparknut", app.Services.Host.Session.World.Run.StarterId);
        }

        [Test]
        public void F019_AC07_AnIncompatibleSaveOffersDeleteInsteadOfContinue()
        {
            GameApp app = AppRig.Boot();
            var fake = new FakePersistence { ProbeResult = SaveSlotStatus.Incompatible };
            var store = new MemorySaveStore();
            GameHost host = SavedRunThenTitle(app, fake, store, out _, out _);
            Assert.AreEqual(SaveSlotStatus.Incompatible, host.SaveStatus);
            Assert.IsNull(Find(app, "btn-continue"));
            UiItem msg = Find(app, "title-message");
            Assert.IsNotNull(msg);
            StringAssert.Contains("이어할 수 없는", msg.Text);
            Assert.IsTrue(Click(app, "btn-delete-save"));
            Assert.IsFalse(store.HasRun);
            Assert.AreEqual(SaveSlotStatus.None, host.SaveStatus);
            Assert.AreEqual(0, fake.Abandons, "deleting records nothing (F-019 AC-10)");
            Assert.IsNull(Find(app, "btn-delete-save"));
            Assert.IsNull(Find(app, "title-message"));
            Assert.IsNull(Find(app, "btn-continue"));
        }

        [Test]
        public void F019_AFailedContinueKeepsTheTitleWithANoticeAndDelete()
        {
            GameApp app = AppRig.Boot();
            var fake = new FakePersistence();
            var store = new MemorySaveStore();
            GameHost host = SavedRunThenTitle(app, fake, store, out _, out _);
            fake.DecodeOk = false;
            Assert.IsTrue(Click(app, "btn-continue"));
            Assert.IsNull(host.Session);
            Assert.IsNotNull(Find(app, "screen-title"));
            StringAssert.Contains("불러오지 못했", Find(app, "title-message").Text);
            Assert.IsNull(Find(app, "btn-continue"));
            Assert.IsTrue(Click(app, "btn-delete-save"));
            Assert.IsFalse(store.HasRun);
            Assert.IsNull(Find(app, "title-message"));
        }

        // ------------------------------------------------------------------ ShotTour scenes

        [Test]
        public void AD25_ScreenShotPosesShowTheirScreens()
        {
            GameApp app = AppRig.Boot();
            var expected = new Dictionary<string, string>
            {
                { "title", "screen-title" }, { "starter", "screen-starter" }, { "game", "hud-party" }, { "result", "result-outcome" },
            };
            foreach (ShotPose pose in new List<ShotPose>(app.Services.ShotPoses))
            {
                if (!expected.ContainsKey(pose.Name)) continue;
                pose.Prepare(app);
                app.ProcessFrame(InputFrame.Empty, 0f);
                app.Services.Player.FinishAll();
                app.Services.Ui.Refresh();
                Assert.IsNotNull(Find(app, expected[pose.Name]), pose.Name + ": " + app.DescribeState());
            }
            Assert.AreEqual("패배", Find(app, "result-outcome").Text, "the result scene is the F-001 AC-11 defeat");
        }

        /// <summary>Saves the world it is given and hands it back (no JSON): enough for the title's save states.</summary>
        internal sealed class FakePersistence : IRunPersistence
        {
            public SaveSlotStatus ProbeResult = SaveSlotStatus.Resumable;
            public bool DecodeOk = true;
            public int Encodes, Abandons;
            private World _saved;

            public SaveSlotStatus Probe(string runJson) => runJson == null ? SaveSlotStatus.None : ProbeResult;

            public string EncodeRun(World w)
            {
                Encodes++;
                _saved = w;
                return "fake-run";
            }

            public LoadResult DecodeRun(string runJson, ContentDb db, RuleSet rules) =>
                DecodeOk && _saved != null ? LoadResult.Success(_saved, 1) : LoadResult.Failure(LoadError.Corrupt, 0, "fake");

            public Profile DecodeProfile(string json) => new Profile();

            public string EncodeProfile(Profile p) => "{}";

            public void RecordRunEnd(Profile p, World w)
            {
            }

            public void RecordAbandon(Profile p, World savedWorld) => Abandons++;
        }
    }
}
