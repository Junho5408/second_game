using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Windows
{
    /// <summary>
    /// F-026 Esc menu (AC-07), F-019 AC-06 / AC-07 with real persistence (P10 codec, a MemorySaveStore + Boot), the settings
    /// window (applies volumes, move speed and fullscreen itself — IC-18 note: GameApp.ApplySettings is private).
    /// </summary>
    public class MenuTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static UiItem Find(GameApp app, string name) => WinRig.Find(app, name);

        private static bool Click(GameApp app, string name) => WinRig.Click(app, name);

        [Test]
        public void F026_AC07_EscMenuShowsFourItemsInOrderAndSaveToTitleOffersContinue()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 1, 2, 2);
            AppRig.Attach(app, b);
            WinRig.Key(app, GameKey.Escape);
            Assert.IsNotNull(Find(app, EscMenuWindow.PanelName));
            string[] names = { EscMenuWindow.BtnContinue, EscMenuWindow.BtnSettings, EscMenuWindow.BtnTitle, EscMenuWindow.BtnQuit };
            string[] labels = { "계속하기", "설정", "저장하고 타이틀로", "저장하고 끄기" };
            float lastY = -1f;
            for (int i = 0; i < 4; i++)
            {
                UiItem it = Find(app, names[i]);
                Assert.IsNotNull(it, names[i]);
                StringAssert.Contains(labels[i], it.Text);
                Assert.Greater(it.Rect.y, lastY, "top to bottom in spec order");
                lastY = it.Rect.y;
            }
            Assert.IsFalse(Find(app, "hud-btn-wait").Enabled, "the HUD is disabled under the menu");

            WinRig.Key(app, GameKey.Escape);
            Assert.IsNull(Find(app, EscMenuWindow.PanelName), "Esc closes (= 계속하기)");
            Assert.IsTrue(Click(app, "hud-btn-menu"));
            Assert.IsTrue(Click(app, EscMenuWindow.BtnContinue));
            Assert.IsNull(Find(app, EscMenuWindow.PanelName));

            WinRig.Key(app, GameKey.Escape);
            Assert.IsTrue(Click(app, EscMenuWindow.BtnTitle));
            Assert.IsNotNull(Find(app, "screen-title"));
            Assert.IsNotNull(Find(app, "btn-continue"), "saved → 이어하기 on the title");
            Assert.IsNull(Find(app, EscMenuWindow.PanelName));
        }

        [Test]
        public void F026_SaveAndQuitSavesThenQuits()
        {
            var store = new MemorySaveStore();
            GameApp app = AppRig.Boot(store);
            Click(app, "btn-new-run");
            Click(app, "btn-starter-0");
            int quits = 0;
            WinRig.Ctx(app).EscMenu.QuitAction = () => quits++;
            WinRig.Key(app, GameKey.Escape);
            WinRig.Key(app, GameKey.Alpha4);
            Assert.AreEqual(1, quits);
            Assert.IsTrue(store.HasRun);
            Assert.AreEqual(SaveSlotStatus.Resumable, app.Services.Host.SaveStatus);
        }

        [Test]
        public void F026_EscMenuDoesNotOpenDuringAChoice()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            PutSpec hero = b.Hero("hearthtail", 8, 2, 2).Moves("spark_flick", "cinder_nip", "hearth_glow");
            GameSession s = AppRig.Attach(app, b);
            s.Testing.GiveExp(hero.Id, 45);
            WinRig.Idle(app);
            WinRig.Ctx(app).EscMenu.Open(null);
            Assert.IsFalse(WinRig.Ctx(app).EscMenu.IsOpen);
            Assert.IsFalse(Find(app, "hud-btn-menu").Enabled);
        }

        // ------------------------------------------------------------------ F-019 with real persistence

        [Test]
        public void F019_AC06_SaveToTitleContinueNewRunConfirmCancelAndOk()
        {
            var store = new MemorySaveStore();
            GameApp app = AppRig.Boot(store);
            AppServices s = app.Services;
            Assert.IsTrue(Click(app, "btn-new-run"));
            Assert.IsTrue(Click(app, "btn-starter-0"));
            Assert.IsNull(Find(app, "modal-new-run"), "no save → no confirm");
            WinRig.Key(app, GameKey.Space);
            GameSession first = s.Host.Session;
            int floor = first.World.Floor.Number;
            Pos pos = first.World.Hero.Pos;
            GameTime time = first.World.Now;

            // 메뉴 "저장하고 타이틀로" → 이어하기 → the same floor and position.
            WinRig.Key(app, GameKey.Escape);
            Assert.IsTrue(Click(app, EscMenuWindow.BtnTitle));
            Assert.IsNotNull(Find(app, "btn-continue"));
            Assert.IsTrue(Click(app, "btn-continue"));
            Assert.IsNotNull(Find(app, "hud-party"));
            Assert.AreEqual(floor, s.Host.Session.World.Floor.Number);
            Assert.AreEqual(pos, s.Host.Session.World.Hero.Pos);
            Assert.AreEqual(time, s.Host.Session.World.Now);

            WinRig.Key(app, GameKey.Escape);
            Assert.IsTrue(Click(app, EscMenuWindow.BtnTitle));
            Profile p = s.Host.Profile;
            int runs = p.TotalRuns;

            // 새 런 → the starter screen, no confirm yet; back → the save stays.
            Assert.IsTrue(Click(app, "btn-new-run"));
            Assert.IsNotNull(Find(app, "screen-starter"));
            Assert.IsNull(Find(app, "modal-new-run"));
            Assert.IsTrue(Click(app, "btn-starter-back"));
            Assert.IsNotNull(Find(app, "btn-continue"), "back → 이어하기 still there");
            Assert.IsTrue(store.HasRun);

            // Picking a starter asks; cancel keeps everything.
            Assert.IsTrue(Click(app, "btn-new-run"));
            Assert.IsTrue(Click(app, "btn-starter-1"));
            Assert.IsNotNull(Find(app, "modal-new-run"), "the confirm opens when the starter is picked (R-028)");
            Assert.IsTrue(Click(app, "btn-new-run-cancel"));
            Assert.IsNotNull(Find(app, "screen-starter"));
            Assert.IsTrue(store.HasRun, "cancel keeps the save");
            Assert.AreEqual(runs, s.Host.Profile.TotalRuns, "no abandon record");

            // Confirm → abandon record (AC-09), save replaced, floor 1 with the picked starter.
            Assert.IsTrue(Click(app, "btn-starter-1"));
            Assert.IsTrue(Click(app, "btn-new-run-ok"));
            Assert.AreEqual(runs + 1, s.Host.Profile.TotalRuns, "abandon recorded");
            Assert.AreEqual(RunResult.Abandon, s.Host.Profile.Recent[0].Result);
            Assert.IsNotNull(Find(app, "hud-party"));
            Assert.AreEqual("puddlit", s.Host.Session.World.Run.StarterId);
            Assert.AreEqual(1, s.Host.Session.World.Floor.Number);
        }

        [TestCase("{\"saveVersion\": 999, \"world\": {}}")]
        [TestCase("{\"saveVersion\": 1, \"world\": ")]
        [TestCase("not json at all")]
        public void F019_AC07_AnIncompatibleSaveShowsTheNoticeAndDelete(string runJson)
        {
            var store = new MemorySaveStore();
            store.WriteRun(runJson);
            GameApp app = AppRig.Boot(store);
            Assert.AreEqual(SaveSlotStatus.Incompatible, app.Services.Host.SaveStatus);
            Assert.IsNotNull(Find(app, "screen-title"));
            Assert.IsNull(Find(app, "btn-continue"), "no 이어하기");
            StringAssert.Contains("이어할 수 없는", Find(app, "title-message").Text);
            Assert.IsTrue(Click(app, "btn-delete-save"));
            Assert.IsFalse(store.HasRun);
            Assert.IsNull(Find(app, "btn-delete-save"));
            Assert.IsTrue(Click(app, "btn-new-run"));
            Assert.IsTrue(Click(app, "btn-starter-0"));
            Assert.IsNull(Find(app, "modal-new-run"));
            Assert.IsNotNull(Find(app, "hud-party"));
        }

        /// <summary>
        /// F-019 AC-11 [Core] (R-028 "포기", AD-57, review 048 W-2) — the full assertion set. A run saved on floor 3 whose result is
        /// edited to victory (a finished run): continue fails, the records (total runs, wins, recent runs) are unchanged and the
        /// save stays; "new run" from the same save → records unchanged (a finished run is no abandon), the save replaced, the new
        /// run on floor 1. Core only (GameHost + the installed persistence on a MemorySaveStore); it lives here because the
        /// Core Session/Save test folders are outside SPIRITDEPTHS-047's scope — it can move to <c>Tests/EditMode/Core/Save/</c>.
        /// </summary>
        [Test]
        public void F019_AC11_AFloorThreeRunEditedToVictoryIsNeitherResumedNorRecorded()
        {
            GameApp app = AppRig.Boot();
            ContentDb db = AppRig.Db(app);
            var store = new MemorySaveStore();
            var first = new GameHost(db, store);
            first.NewRun(11, "sparknut");
            first.NewRun(12, "puddlit");   // the first run becomes an abandon record: the records are not empty
            Profile p0 = first.Profile;
            Assert.AreEqual(1, p0.TotalRuns, "premise: one record");
            int wins = p0.Wins, recent = p0.Recent.Count;
            RunResult recent0 = p0.Recent[0].Result;

            GameSession floor3 = ScenarioBuilder.FromNewRun(db, 21, "frostbun", 3).Build();
            Assert.AreEqual(3, floor3.World.Floor.Number, "premise: floor 3");
            string json = first.Persistence.EncodeRun(floor3.World);
            var result = new Regex("\"result\"\\s*:\\s*\"none\"");
            Assert.AreEqual(1, result.Matches(json).Count, "premise: one run result in the save");
            string edited = result.Replace(json, "\"result\": \"victory\"");
            first.CloseRun();
            store.WriteRun(edited);

            // Continue → fails; nothing recorded; the save stays.
            var host = new GameHost(db, store);
            string profileBefore = store.ReadProfile();
            LoadResult r = host.ContinueRun();
            Assert.IsFalse(r.Ok, "a finished run is not resumed");
            Assert.IsNull(host.Session);
            Assert.AreEqual(1, host.Profile.TotalRuns, "total runs unchanged");
            Assert.AreEqual(wins, host.Profile.Wins, "wins unchanged (no victory record)");
            Assert.AreEqual(recent, host.Profile.Recent.Count, "recent runs unchanged");
            Assert.AreEqual(recent0, host.Profile.Recent[0].Result);
            Assert.AreEqual(profileBefore, store.ReadProfile(), "the profile file is not rewritten");
            Assert.IsTrue(store.HasRun, "the save stays");
            Assert.AreEqual(edited, store.ReadRun());

            // New run from the same save → no record, the save replaced by the new run on floor 1.
            host.NewRun(31, "sparknut");
            Assert.AreEqual(1, host.Profile.TotalRuns, "a finished run is not recorded as an abandon");
            Assert.AreEqual(wins, host.Profile.Wins);
            Assert.AreEqual(recent, host.Profile.Recent.Count);
            Assert.AreEqual(recent0, host.Profile.Recent[0].Result);
            Assert.AreEqual(1, host.Session.World.Floor.Number, "the new run starts on floor 1");
            Assert.AreEqual("sparknut", host.Session.World.Run.StarterId);
            Assert.IsTrue(store.HasRun);
            Assert.AreNotEqual(edited, store.ReadRun(), "the save was replaced");
            LoadResult saved = host.Persistence.DecodeRun(store.ReadRun(), db, host.Rules);
            Assert.IsTrue(saved.Ok, saved.Message);
            Assert.AreEqual(1, saved.World.Floor.Number, "the new save is the floor-1 run");
        }

        // ------------------------------------------------------------------ AD-65 modal gating of the title and starter screens

        private static readonly string[] TitleButtons = { "btn-continue", "btn-delete-save", "btn-new-run", "btn-records", "btn-settings" };

        /// <summary>The title's buttons that are shown now.</summary>
        private static List<UiItem> ShownTitleButtons(GameApp app)
        {
            var list = new List<UiItem>();
            foreach (string name in TitleButtons)
            {
                UiItem it = Find(app, name);
                if (it != null) list.Add(it);
            }
            return list;
        }

        /// <summary>AD-65 ①: under the settings window every title button is disabled and a click on it does nothing (fails with
        /// the pre-047 title, whose buttons stayed enabled under a modal).</summary>
        [Test]
        public void AD65_TitleButtonsAreDisabledUnderTheSettingsWindow()
        {
            var store = new MemorySaveStore();
            store.WriteRun("not json at all");   // incompatible → 저장 삭제 is shown
            GameApp app = AppRig.Boot(store);
            Assert.IsNotNull(Find(app, "btn-delete-save"), "premise");
            Assert.IsTrue(Click(app, "btn-settings"));
            Assert.IsNotNull(Find(app, SettingsWindow.PanelName));

            List<UiItem> buttons = ShownTitleButtons(app);
            Assert.AreEqual(4, buttons.Count, "delete, new run, records, settings");
            foreach (UiItem b in buttons) Assert.IsFalse(b.Enabled, b.Name + " under the modal");
            Assert.IsFalse(Click(app, "btn-new-run"));
            Assert.IsFalse(Click(app, "btn-delete-save"));
            Assert.IsFalse(Click(app, "btn-records"));
            Assert.IsNotNull(Find(app, "screen-title"), "still the title");
            Assert.IsNull(Find(app, "screen-starter"));
            Assert.IsTrue(store.HasRun, "the save was not deleted");
            Assert.IsNull(Find(app, "title-records"), "the records did not open");

            Assert.IsTrue(Click(app, SettingsWindow.BtnClose));
            foreach (UiItem b in ShownTitleButtons(app)) Assert.IsTrue(b.Enabled, b.Name + " after closing");
            Assert.IsTrue(Click(app, "btn-delete-save"));
            Assert.IsFalse(store.HasRun);
        }

        /// <summary>AD-65 ①: 이어하기 too (a resumable save).</summary>
        [Test]
        public void AD65_TheContinueButtonIsDisabledUnderAModal()
        {
            var store = new MemorySaveStore();
            GameApp app = AppRig.Boot(store);
            Click(app, "btn-new-run");
            Click(app, "btn-starter-0");
            WinRig.Key(app, GameKey.Escape);
            Assert.IsTrue(Click(app, EscMenuWindow.BtnTitle));
            Assert.IsNotNull(Find(app, "btn-continue"), "premise: resumable");

            app.Services.Windows.Open(WindowId.Settings);
            WinRig.Idle(app);
            Assert.IsFalse(Find(app, "btn-continue").Enabled);
            Assert.IsFalse(Click(app, "btn-continue"));
            Assert.IsNull(app.Services.Host.Session, "not continued");
            Assert.IsNotNull(Find(app, "screen-title"));

            app.Services.Windows.Close(WindowId.Settings);
            WinRig.Idle(app);
            Assert.IsTrue(Find(app, "btn-continue").Enabled);
        }

        /// <summary>AD-65 ②: the starter screen's buttons are disabled under a modal window, and enabled again when it closes.</summary>
        [Test]
        public void AD65_StarterButtonsAreDisabledUnderAModal()
        {
            GameApp app = AppRig.Boot();
            Assert.IsTrue(Click(app, "btn-new-run"));
            Assert.IsNotNull(Find(app, "screen-starter"));

            app.Services.Windows.Open(WindowId.Settings);
            WinRig.Idle(app);
            Assert.IsNotNull(Find(app, SettingsWindow.PanelName), "premise: the settings opened over the starter screen");
            Assert.IsFalse(Find(app, "btn-starter-0").Enabled);
            Assert.IsFalse(Find(app, "btn-starter-back").Enabled);
            Assert.IsFalse(Click(app, "btn-starter-0"));
            Assert.IsFalse(Click(app, "btn-starter-back"));
            Assert.IsNotNull(Find(app, "screen-starter"), "still choosing");
            Assert.IsNull(app.Services.Host.Session, "no run started");

            Assert.IsTrue(Click(app, SettingsWindow.BtnClose));
            Assert.IsTrue(Find(app, "btn-starter-0").Enabled);
            Assert.IsTrue(Find(app, "btn-starter-back").Enabled);
        }

        /// <summary>AD-65 ② (review 047 W-1): the new-run confirm's 확인 / 취소 are disabled under a modal window too — a click
        /// neither abandons the saved run nor closes the confirm — and enabled again when the window closes.</summary>
        [Test]
        public void AD65_TheNewRunConfirmButtonsAreDisabledUnderAModal()
        {
            var store = new MemorySaveStore();
            GameApp app = AppRig.Boot(store);
            Click(app, "btn-new-run");
            Click(app, "btn-starter-0");
            WinRig.Key(app, GameKey.Escape);
            Assert.IsTrue(Click(app, EscMenuWindow.BtnTitle));
            string saved = store.ReadRun();
            int runs = app.Services.Host.Profile.TotalRuns;
            Assert.IsTrue(Click(app, "btn-new-run"));
            Assert.IsTrue(Click(app, "btn-starter-1"));
            Assert.IsNotNull(Find(app, "modal-new-run"), "premise: the confirm is up");

            app.Services.Windows.Open(WindowId.Settings);
            WinRig.Idle(app);
            Assert.IsNotNull(Find(app, SettingsWindow.PanelName), "premise: the settings opened over the confirm");
            Assert.IsFalse(Find(app, "btn-new-run-ok").Enabled);
            Assert.IsFalse(Find(app, "btn-new-run-cancel").Enabled);
            Assert.IsFalse(Click(app, "btn-new-run-ok"));
            Assert.IsFalse(Click(app, "btn-new-run-cancel"));
            Assert.IsNotNull(Find(app, "modal-new-run"), "the confirm stays");
            Assert.AreEqual(saved, store.ReadRun(), "the saved run is untouched");
            Assert.AreEqual(runs, app.Services.Host.Profile.TotalRuns, "no abandon record");
            Assert.IsNull(app.Services.Host.Session, "no run started");

            Assert.IsTrue(Click(app, SettingsWindow.BtnClose));
            Assert.IsTrue(Find(app, "btn-new-run-ok").Enabled);
            Assert.IsTrue(Find(app, "btn-new-run-cancel").Enabled);
            Assert.IsTrue(Click(app, "btn-new-run-cancel"));
            Assert.IsNull(Find(app, "modal-new-run"));
            Assert.AreEqual(saved, store.ReadRun());
        }

        // ------------------------------------------------------------------ settings

        [Test]
        public void IC18_SettingsWindowAppliesVolumesSpeedFullscreenAndGuides()
        {
            var store = new MemorySaveStore();
            GameApp app = AppRig.Boot(store);
            AppServices s = app.Services;
            SettingsWindow settings = WinRig.Ctx(app).Settings;
            var fullscreen = new List<bool>();
            settings.FullscreenApplier = fullscreen.Add;
            Assert.IsTrue(Find(app, "btn-settings").Enabled, "the title's 설정 is live");
            Assert.IsTrue(Click(app, "btn-settings"));
            Assert.IsNotNull(Find(app, SettingsWindow.PanelName), "opens on the title");
            Settings before = s.Host.Profile.Settings ?? Settings.Default;

            Assert.IsTrue(Click(app, SettingsWindow.BtnBgmDown));
            Assert.AreEqual(before.BgmVolume - 10, s.Host.Profile.Settings.BgmVolume);
            Assert.AreEqual(s.Host.Profile.Settings.BgmVolume, s.Sound.BgmVolume, "AD-67: the music volume is applied, not only saved");
            Assert.IsTrue(Click(app, SettingsWindow.BtnSfxDown));
            Assert.AreEqual(before.SfxVolume - 10, s.Host.Profile.Settings.SfxVolume);
            Assert.AreEqual(s.Host.Profile.Settings.SfxVolume, s.Sound.SfxVolume, "AD-67: the effect volume is applied");
            for (int i = 0; i < 12; i++) Click(app, SettingsWindow.BtnSfxUp);
            Assert.AreEqual(Settings.MaxVolume, s.Host.Profile.Settings.SfxVolume, "clamped at 100");
            Assert.AreEqual(Settings.MaxVolume, s.Sound.SfxVolume);
            StringAssert.Contains("100", Find(app, SettingsWindow.BtnSfxUp).Text + AllText(app));

            bool fast = s.Host.Profile.Settings.FastMoves;
            Assert.IsTrue(Click(app, SettingsWindow.BtnSpeed));
            Assert.AreEqual(!fast, s.Host.Profile.Settings.FastMoves);
            Assert.AreEqual(!fast ? EventPlayer.FastMoveSeconds : EventPlayer.NormalMoveSeconds, s.Player.MoveSeconds, "applied to the player");

            bool full = s.Host.Profile.Settings.Fullscreen;
            Assert.IsTrue(Click(app, SettingsWindow.BtnFullscreen));
            Assert.AreEqual(!full, s.Host.Profile.Settings.Fullscreen);
            CollectionAssert.AreEqual(new[] { !full }, fullscreen, "Screen.fullScreen applied once");

            bool guides = s.Host.Profile.GuidesEnabled;
            Assert.IsTrue(Click(app, SettingsWindow.BtnGuides));
            Assert.AreEqual(!guides, s.Host.Profile.GuidesEnabled);
            Assert.IsTrue(Click(app, SettingsWindow.BtnGuidesReset));
            StringAssert.Contains(WindowTexts.GuidesWereReset, Find(app, SettingsWindow.HintName).Text);
            Assert.IsNotNull(store.ReadProfile(), "the profile is written");

            Assert.IsTrue(Click(app, SettingsWindow.BtnClose));
            Assert.IsNull(Find(app, SettingsWindow.PanelName));

            // From the game: Esc → 설정; Esc closes the settings first, then the menu.
            Click(app, "btn-new-run");
            Click(app, "btn-starter-0");
            WinRig.Key(app, GameKey.Escape);
            Assert.IsTrue(Click(app, EscMenuWindow.BtnSettings));
            Assert.IsNotNull(Find(app, SettingsWindow.PanelName));
            Assert.IsFalse(Find(app, EscMenuWindow.BtnTitle).Enabled, "the menu under the settings is disabled");
            WinRig.Key(app, GameKey.Down);
            Assert.AreEqual(1, settings.Selected);
            WinRig.Key(app, GameKey.Left);
            Assert.AreEqual(Settings.MaxVolume - 10, s.Host.Profile.Settings.SfxVolume, "←/→ change the selected row");
            WinRig.Key(app, GameKey.Escape);
            Assert.IsNull(Find(app, SettingsWindow.PanelName));
            Assert.IsNotNull(Find(app, EscMenuWindow.PanelName));
            WinRig.Key(app, GameKey.Escape);
            Assert.IsNull(Find(app, EscMenuWindow.PanelName));
        }

        /// <summary>Inline DS-32 recipe for the step effect (like SoundBoardTests — no P13 data needed).</summary>
        private const string MoveSfx =
            "{\"version\": 1, \"sounds\": [" +
            "{\"id\": \"sfx_move\", \"volume\": 0.4, \"layers\": [{\"wave\": \"noise\", \"start\": 0, \"length\": 0.04, \"attack\": 0.002, \"release\": 0.03, \"gain\": 0.5}]}" +
            "]}";

        /// <summary>R-5: the settings window's effect volume reaches the SoundBoard (SFX 0 → requested but not played; raised →
        /// played). Removing <c>Sound.SetVolumes</c> from <c>SettingsWindow.Apply</c> fails this.</summary>
        [Test]
        public void IC18_SettingsEffectVolumeIsAppliedToTheSoundBoard()
        {
            AppOptions o = AppOptions.ForTests(new MemorySaveStore());
            o.Audio = AudioLibrary.Parse(MoveSfx, null);
            GameApp app = GameApp.Boot(o);
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(10, 3);
            b.Hero("sparknut", 1, 1, 1);
            AppRig.Attach(app, b);
            SoundBoard sound = app.Services.Sound;
            SettingsWindow settings = WinRig.Ctx(app).Settings;

            settings.Open(null);
            WinRig.Idle(app);
            for (int i = 0; i < 10; i++) Click(app, SettingsWindow.BtnSfxDown);
            Assert.AreEqual(0, app.Services.Host.Profile.Settings.SfxVolume);
            Assert.IsTrue(Click(app, SettingsWindow.BtnClose));
            int requests = sound.PlayCount("sfx_move"), shots = sound.OneShots;
            WinRig.Key(app, GameKey.D);
            Assert.AreEqual(requests + 1, sound.PlayCount("sfx_move"), "the step asked for its effect");
            Assert.AreEqual(shots, sound.OneShots, "effects at volume 0 are silent");

            settings.Open(null);
            WinRig.Idle(app);
            Assert.IsTrue(Click(app, SettingsWindow.BtnSfxUp));
            Assert.IsTrue(Click(app, SettingsWindow.BtnClose));
            WinRig.Key(app, GameKey.D);
            Assert.AreEqual(shots + 1, sound.OneShots, "raised → the effect plays");
        }

        [Test]
        public void W1_LeftRightOnTheButtonRowsDoNothing()
        {
            GameApp app = AppRig.Boot();
            SettingsWindow settings = WinRig.Ctx(app).Settings;
            settings.Open(null);
            WinRig.Idle(app);
            int guidesSeen = app.Services.Host.Profile.GuidesSeen.Count;
            for (int i = 0; i < 5; i++) WinRig.Key(app, GameKey.Down);
            Assert.AreEqual(5, settings.Selected, "가이드 다시 보기");
            WinRig.Keys(app, GameKey.Left, GameKey.Right);
            Assert.AreNotEqual(WindowTexts.GuidesWereReset, Find(app, SettingsWindow.HintName).Text, "←/→ do not reset the guides");
            WinRig.Key(app, GameKey.Down);
            Assert.AreEqual(6, settings.Selected, "닫기");
            WinRig.Keys(app, GameKey.Left, GameKey.Right);
            Assert.IsTrue(settings.IsOpen, "←/→ on 닫기 do not close");
            Assert.AreEqual(guidesSeen, app.Services.Host.Profile.GuidesSeen.Count);
        }

        [Test]
        public void W4_TheSavedFullscreenChoiceIsApplied()
        {
            GameApp app = AppRig.Boot();
            SettingsWindow settings = WinRig.Ctx(app).Settings;
            var applied = new List<bool>();
            settings.FullscreenApplier = applied.Add;
            Assert.IsFalse(settings.ApplySavedFullscreen(), "no saved settings → Unity's own value stays");
            app.Services.Host.UpdateSettings(new Settings(80, 80, false, true));
            Assert.IsTrue(settings.ApplySavedFullscreen());
            CollectionAssert.AreEqual(new[] { true }, applied);
        }

        private static string AllText(GameApp app)
        {
            var sb = new System.Text.StringBuilder();
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it != null && it.Visible && it.Text != null) sb.Append(it.Text).Append('\n');
            }
            return sb.ToString();
        }
    }
}
