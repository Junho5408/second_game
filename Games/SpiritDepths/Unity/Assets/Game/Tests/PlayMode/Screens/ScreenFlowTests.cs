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

        /// <summary>Clicks a button and settles the screen fade it starts (P-01 — the screen changes at black, SPIRITDEPTHS-058).</summary>
        private static bool Click(GameApp app, string name) => AppRig.ClickAndSettle(app, name);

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

        /// <summary>F-001 "이름·속성·능력치·첫 기술" on the P-64 screen (068): three pick buttons; the info panel shows the selected
        /// starter — selected with 1 / 2 / 3 here. Lv 1 values from FEATURE_SPECS "자주 쓰는 값".</summary>
        [Test]
        public void F001_NewRunOpensTheStarterSelectionWithTheThreeStarters()
        {
            GameApp app = AppRig.Boot();
            ContentDb db = AppRig.Db(app);
            Assert.IsTrue(Click(app, "btn-new-run"));
            Assert.IsNotNull(Find(app, "screen-starter"));
            Assert.IsNull(Find(app, "screen-title"));
            for (int i = 0; i < 3; i++) Assert.IsNotNull(Find(app, "btn-starter-" + i));
            Assert.IsNull(Find(app, "btn-starter-3"));
            Assert.AreEqual("불씨톨", Find(app, "btn-starter-0").Tooltip);
            Assert.AreEqual("퐁당이", Find(app, "btn-starter-1").Tooltip);
            Assert.AreEqual("서리토", Find(app, "btn-starter-2").Tooltip);
            AssertInfo(app, GameKey.Alpha1, "불씨톨", "불", new[] { "HP 24", "ATK 7", "DEF 5", "AGI 6" }, db.Move("spark_flick").Name);
            AssertInfo(app, GameKey.Alpha2, "퐁당이", "물", new[] { "HP 23", "ATK 6", "DEF 5", "AGI 5" }, db.Move("splash_shot").Name);
            AssertInfo(app, GameKey.Alpha3, "서리토", "얼음", new[] { "HP 25", "ATK 5", "DEF 5", "AGI 4" }, db.Move("frost_flick").Name);
        }

        private static void AssertInfo(GameApp app, GameKey key, string name, string element, string[] stats, string move)
        {
            app.ProcessFrame(InputFrame.Key(key), 0f);
            Assert.AreEqual(name, Find(app, StarterScreen.InfoNameLabel).Text);
            Assert.AreEqual(element, Find(app, StarterScreen.ElementIconName).Tooltip);
            for (int i = 0; i < stats.Length; i++) Assert.AreEqual(stats[i], Find(app, StarterScreen.StatName + i).Text);
            StringAssert.Contains(move, Find(app, StarterScreen.MoveName).Text);
        }

        [Test]
        public void F001_PickingAStarterStartsTheRunOnFloor1()
        {
            var store = new MemorySaveStore();
            GameApp app = AppRig.Boot(store);
            Click(app, "btn-new-run");
            Assert.IsTrue(AppRig.PickAndDepart(app, 1), "068: pick, then 출발");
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
        //
        // Save states come from a fake IRunPersistence put into an attached host: P10's codec is not installed yet, so the IC-18
        // rule "MemorySaveStore.WriteRun + Boot" cannot make a resumable save here (review 016 W-2). The fake hands back the very
        // World it saved, so these tests check the title flow, not the save codec (P10 / P15 test that).

        /// <summary>A run in progress on a host with <paramref name="fake"/> persistence, one step taken, then the title
        /// ("저장하고 타이틀로" — P15's menu calls the same ShowTitle).</summary>
        private static GameHost SavedRunThenTitle(GameApp app, FakePersistence fake, MemorySaveStore store, out GameSession session)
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
            session = s;
            app.Services.Screens.ShowTitle();
            AppRig.Settle(app);   // P-01: the title is shown at black
            app.ProcessFrame(InputFrame.Empty, 0f);
            return host;
        }

        [Test]
        public void F019_ContinueAppearsForAResumableSaveAndRestoresTheRun()
        {
            GameApp app = AppRig.Boot();
            var fake = new FakePersistence();
            var store = new MemorySaveStore();
            GameHost host = SavedRunThenTitle(app, fake, store, out GameSession left);
            Assert.AreEqual(new Pos(3, 2), left.World.Hero.Pos);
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
            Assert.AreNotSame(left, host.Session, "a new session from the decoded save (GameHost.ContinueRun)");
            Assert.AreEqual(fake.SavedFingerprint, host.Session.Fingerprint(), "the state as it was saved");
            Assert.AreSame(host.Session.World, app.Services.Board.World);
        }

        [Test]
        public void R2_TheArrivalStepOfANewRunIsPlayed()
        {
            GameApp app = AppRig.Boot();
            var played = new List<StepResult>();
            app.Services.StepPlayed += played.Add;
            Click(app, "btn-new-run");
            Assert.IsTrue(AppRig.PickAndDepart(app, 0), "068: pick, then 출발");
            app.Services.Player.FinishAll();
            app.ProcessFrame(InputFrame.Empty, 0f);
            Assert.AreEqual(1, played.Count, "the NewRun step was played (StepPlayed, sounds, guide events)");
            bool arrived = false;
            foreach (var e in played[0].Events) arrived |= e.Kind == EventKind.FloorEntered;
            Assert.IsTrue(arrived, "it is the arrival step");
        }

        [Test]
        public void R2_TheContinueStepIsPlayed()
        {
            GameApp app = AppRig.Boot();
            var fake = new FakePersistence();
            GameHost host = SavedRunThenTitle(app, fake, new MemorySaveStore(), out _);
            var played = new List<StepResult>();
            app.Services.StepPlayed += played.Add;
            Assert.IsTrue(Click(app, "btn-continue"));
            app.Services.Player.FinishAll();
            app.ProcessFrame(InputFrame.Empty, 0f);
            Assert.AreEqual(1, played.Count);
            Assert.AreSame(host.Session.LastResult, played[0], "the step of Session.Start after loading");
        }

        /// <summary>
        /// _Part (review 016 R-1): P14's side of F-019 AC-06 — "새 런" opens the starter screen; with a resumable save, picking a
        /// starter asks first; cancel / back keep the save; "ok" records the old run as 포기 and deletes its save at that moment
        /// (R-028, AC-09). Missing here, owned by P15 (ARCHITECTURE §14.2): the Esc-menu "저장하고 타이틀로" path and real
        /// persistence from a pre-filled MemorySaveStore + Boot.
        /// </summary>
        [Test]
        public void F019_AC06_Part_NewRunWithASaveAsksWhenAStarterIsPickedAndDeletesOnConfirm()
        {
            GameApp app = AppRig.Boot();
            var fake = new FakePersistence();
            var store = new MemorySaveStore();
            SavedRunThenTitle(app, fake, store, out _);

            Assert.IsTrue(Click(app, "btn-new-run"));
            Assert.IsNotNull(Find(app, "screen-starter"), "새 런 always opens the starter screen");
            Assert.IsNull(Find(app, "modal-new-run"));
            Assert.IsTrue(Click(app, "btn-starter-back"), "back out");
            Assert.IsTrue(store.HasRun, "backing out keeps the save");
            Assert.IsNotNull(Find(app, "btn-continue"));

            Click(app, "btn-new-run");
            Assert.IsTrue(AppRig.PickAndDepart(app, 0), "068: pick, then 출발");
            UiItem modal = Find(app, "modal-new-run");
            Assert.IsNotNull(modal, "confirm first (F-019 AC-06)");
            StringAssert.Contains("포기", modal.Text);
            Assert.IsNull(app.Services.Host.Session, "nothing started yet");
            Assert.IsFalse(Find(app, "btn-starter-1").Enabled, "buttons under the modal are disabled");
            Assert.IsFalse(Click(app, "btn-starter-back"));
            Assert.IsFalse(Find(app, StarterScreen.GoName).Enabled, "068 (review R-7): 출발 is disabled under the confirm");
            Assert.IsFalse(Click(app, StarterScreen.GoName));
            Assert.IsNull(app.Services.Host.Session, "still nothing started");

            Assert.IsTrue(Click(app, "btn-new-run-cancel"));
            Assert.IsNull(Find(app, "modal-new-run"));
            Assert.IsNotNull(Find(app, "screen-starter"));
            Assert.IsTrue(Find(app, "btn-starter-1").Enabled);
            Assert.IsTrue(Find(app, StarterScreen.GoName).Enabled, "출발 is enabled again");
            Assert.IsTrue(store.HasRun, "cancel keeps the save");
            Assert.AreEqual(0, fake.Abandons);

            AppRig.PickAndDepart(app, 1);
            fake.SaveNewRuns = false;   // so the deletion is visible: the new run's own arrival save is not written
            Assert.IsTrue(Click(app, "btn-new-run-ok"));
            Assert.IsFalse(store.HasRun, "confirm deletes the save (확인 시 저장 삭제)");
            Assert.AreEqual(1, fake.Abandons, "and records the old run as 포기 (R-028)");
            Assert.IsNotNull(Find(app, "screen-game"));
            Assert.AreEqual("puddlit", app.Services.Host.Session.World.Run.StarterId, "the starter picked before the confirm");
        }

        [Test]
        public void F001_WithoutASaveAStarterStartsAtOnce()
        {
            GameApp app = AppRig.Boot();
            Click(app, "btn-new-run");
            AppRig.PickAndDepart(app, 2);
            Assert.IsNull(Find(app, "modal-new-run"));
            Assert.AreEqual("frostbun", app.Services.Host.Session.World.Run.StarterId);
        }

        /// <summary>_Part: P14's title side of F-019 AC-07 (notice + delete instead of continue). Missing here, owned by P15: an
        /// incompatible run.json pre-filled in a MemorySaveStore + Boot with real persistence (P10).</summary>
        [Test]
        public void F019_AC07_Part_AnIncompatibleSaveOffersDeleteInsteadOfContinue()
        {
            GameApp app = AppRig.Boot();
            var fake = new FakePersistence { ProbeResult = SaveSlotStatus.Incompatible };
            var store = new MemorySaveStore();
            GameHost host = SavedRunThenTitle(app, fake, store, out _);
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
            GameHost host = SavedRunThenTitle(app, fake, store, out _);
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

        /// <summary>
        /// AD-55 (review 012 W-1) with real persistence. Two saves that probe Resumable but do not continue: a v1 save that is
        /// valid JSON but fails WorldDecoder (an unknown species id), and (AD-57) a save that decodes but is refused by
        /// <c>GameHost.TryResume</c> (an edited finished run — the shape of EditedSaveHardeningTests.W9). The title shows
        /// 이어하기; continuing fails. Backing out of the starter screen keeps the failure (review 017 R-3: no 이어하기 again, the
        /// delete button stays); picking a starter then starts the run at once — <c>StartRun</c> returns true, no abandon
        /// confirm (there is no run to abandon), game screen, <c>Profile.TotalRuns</c> unchanged.
        /// </summary>
        [TestCase("decoder")]
        [TestCase("finished")]
        public void AD55_AfterAFailedContinueAStarterStartsWithoutTheAbandonConfirm(string broken)
        {
            GameApp probe = AppRig.Boot();
            ContentDb db = AppRig.Db(probe);
            var store = new MemorySaveStore();
            new GameHost(db, store).NewRun(7, "sparknut");
            string json = store.ReadRun();
            Assert.IsNotNull(json, "premise: the new run saved itself");
            if (broken == "decoder")
            {
                Assert.IsTrue(json.Contains("\"sparknut\""));
                json = json.Replace("\"sparknut\"", "\"no_such_species\"");
            }
            else
            {
                var result = new System.Text.RegularExpressions.Regex("\"result\"\\s*:\\s*\"none\"");
                Assert.AreEqual(1, result.Matches(json).Count, "premise: one run result in the save");
                json = result.Replace(json, "\"result\":\"victory\"");
            }
            store.WriteRun(json);
            GameApp.Shutdown();

            GameApp app = AppRig.Boot(store);
            GameHost host = app.Services.Host;
            var flow = (ScreenFlow)app.Services.Screens;
            Assert.AreEqual(SaveSlotStatus.Resumable, host.SaveStatus, "premise: Probe does not decode (AD-54 ④)");
            int runs = host.Profile.TotalRuns;
            Assert.IsNotNull(Find(app, "btn-continue"));
            Assert.IsTrue(Click(app, "btn-continue"));
            Assert.IsNull(host.Session, "the continue failed");
            Assert.IsTrue(flow.ContinueFailed);
            Assert.IsNotNull(Find(app, "screen-title"));
            Assert.IsNull(Find(app, "btn-continue"));

            // Back path (R-3): 새 런 → 뒤로 → still failed, no 이어하기, the delete button stays.
            Assert.IsTrue(Click(app, "btn-new-run"));
            Assert.IsTrue(Click(app, "btn-starter-back"));
            Assert.IsNotNull(Find(app, "screen-title"));
            Assert.IsTrue(flow.ContinueFailed, "ShowTitle keeps the failure");
            Assert.IsNull(Find(app, "btn-continue"), "no 이어하기 again");
            Assert.IsNotNull(Find(app, "btn-delete-save"));

            Assert.IsTrue(Click(app, "btn-new-run"));
            Assert.IsNotNull(Find(app, "screen-starter"));
            Assert.IsTrue(flow.StartRun("sparknut"), "AD-55: starts at once and returns true");
            AppRig.Settle(app);   // P-01: the game screen is shown at black
            app.Services.Ui.Refresh();
            Assert.IsNull(Find(app, "modal-new-run"), "no abandon confirm after a failed continue");
            Assert.IsFalse(flow.ConfirmingNewRun);
            Assert.IsNotNull(Find(app, "screen-game"));
            Assert.IsNotNull(host.Session);
            Assert.AreEqual("sparknut", host.Session.World.Run.StarterId);
            Assert.AreEqual(runs, host.Profile.TotalRuns, "nothing recorded");
            Assert.IsFalse(flow.ContinueFailed, "a started run clears it");
        }

        [Test]
        public void AD55_WithoutAFailedContinueTheConfirmStillOpens()
        {
            var store = new MemorySaveStore();
            GameApp app = AppRig.Boot(store);
            Click(app, "btn-new-run");
            AppRig.PickAndDepart(app, 0);
            app.Services.Screens.ShowTitle();
            AppRig.Settle(app);
            app.Services.Ui.Refresh();
            Assert.AreEqual(SaveSlotStatus.Resumable, app.Services.Host.SaveStatus);
            Assert.IsFalse(((ScreenFlow)app.Services.Screens).ContinueFailed);
            Assert.IsTrue(Click(app, "btn-new-run"));
            Assert.IsTrue(AppRig.PickAndDepart(app, 2), "068: pick, then 출발");
            Assert.IsNotNull(Find(app, "modal-new-run"), "the confirm first (AD-45 ①)");
            Assert.IsNull(app.Services.Host.Session);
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
                AppRig.Settle(app);   // as ShotTour.Prepare does: the screen change fades first (P-01, SPIRITDEPTHS-058)
                app.ProcessFrame(InputFrame.Empty, 0f);
                app.Services.Player.FinishAll();
                app.Services.Ui.Refresh();
                Assert.IsNotNull(Find(app, expected[pose.Name]), pose.Name + ": " + app.DescribeState());
            }
            Assert.AreEqual("패배", Find(app, "result-outcome").Text, "the result scene is the F-001 AC-11 defeat");
        }

        private static ShotPose Pose(GameApp app, string name)
        {
            foreach (ShotPose p in app.Services.ShotPoses)
            {
                if (p.Name == name) return p;
            }
            Assert.Fail("the " + name + " scene is registered");
            return null;
        }

        /// <summary>
        /// Review 067 F-10 (IC-21j / PRESENTATION §0.4 "game": floor 1, 1.0 s after the card, one guide notice), through the tour's own
        /// steps (<see cref="ShotTour.PreparePose"/>): the floor-1 story card is over, the HUD is fully visible, exactly one guide notice
        /// shows (the first step's guide), and the run is floor 1 of the scene's new run after that one Wait.
        /// </summary>
        [Test]
        public void F10_TheGameSceneIsTheHudWithOneGuideAfterTheCard()
        {
            GameApp app = AppRig.Boot();
            ShotPose pose = Pose(app, "game");
            Assert.IsFalse(pose.KeepsStage);
            Assert.IsFalse(pose.HoldsClips);
            ShotTour.PreparePose(app, pose);
            AppServices s = app.Services;
            Assert.AreEqual(ScreenId.Game, ((ScreenFlow)s.Screens).Current, app.DescribeState());
            Assert.IsFalse(s.Transitions.CardActive, "the floor-1 card has ended");
            Assert.AreEqual(1, s.Host.Profile.RegionStoriesSeen.Count, "the scene continued the floor-1 region story card (seen on Enter)");
            Assert.AreEqual(1f, s.HudAlpha, 1e-4f, "the HUD is fully visible");
            Assert.IsNotNull(Find(app, "hud-party"));
            int toasts = 0;
            foreach (UiItem it in s.Ui.Items)
            {
                if (it != null && it.Visible && it.Name == GuideToastLayer.Name) toasts++;
            }
            Assert.AreEqual(1, toasts, "one guide notice");
            Assert.AreEqual(1f, SpiritDepths.Tests.PlayMode.Windows.WinRig.Ctx(app).Toast.Alpha, 1e-4f, "fully faded in");
            Assert.AreEqual(1, SpiritDepths.Tests.PlayMode.Windows.WinRig.Ctx(app).Toast.Queue.Count, "one guide queued, so one notice in the shot");
            Assert.AreEqual(1, s.Host.Session.World.Floor.Number);
            Assert.AreEqual(CommandKind.Wait, s.Router.LastIssued.Kind, "the one step that raised the guide");
            Assert.AreEqual(1, s.Router.CommandsIssued);
            // CODING_CONVENTION §4: the scene's run equals a bare new run (the scene's seed 3, first starter) given that one Wait.
            ContentDb db = AppRig.Db(app);
            GameSession bare = ScenarioBuilder.FromNewRun(db, 3u, db.Starters[0].Id).Build();
            bare.Submit(Command.Wait());
            Assert.AreEqual(bare.Fingerprint(), s.Host.Session.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>Saves the world it is given and hands it back (no JSON): enough for the title's save states.</summary>
        internal sealed class FakePersistence : IRunPersistence
        {
            public SaveSlotStatus ProbeResult = SaveSlotStatus.Resumable;
            public bool DecodeOk = true;
            /// <summary>false → EncodeRun returns null (GameHost then writes nothing).</summary>
            public bool SaveNewRuns = true;
            public int Encodes, Abandons;
            /// <summary>WorldJson of the last saved world, taken when it was saved.</summary>
            public string SavedFingerprint;
            private World _saved;

            public SaveSlotStatus Probe(string runJson) => runJson == null ? SaveSlotStatus.None : ProbeResult;

            public string EncodeRun(World w)
            {
                if (!SaveNewRuns) return null;
                Encodes++;
                _saved = w;
                SavedFingerprint = WorldJson.Encode(w);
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
