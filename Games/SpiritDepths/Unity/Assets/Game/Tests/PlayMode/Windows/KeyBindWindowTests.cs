using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Windows
{
    /// <summary>
    /// P-67 key settings window (SPIRITDEPTHS-067) and F-027 AC-25's screen part: opened from the settings window's "키 설정", 29 rows
    /// (15 visible), capture / swap / ignore / cancel / clear, the notice and the sounds. 1280×720.
    /// </summary>
    public class KeyBindWindowTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static UiItem Find(GameApp app, string name) => WinRig.Find(app, name);

        private static ScenarioBuilder Room(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 1, 1).Hp(20);
            return b;
        }

        private static GameApp Open(out KeyBindWindow kb, out GameSession s)
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(1280, 720);
            s = AppRig.Attach(app, Room(AppRig.Db(app)));
            app.Services.Windows.Open(WindowId.Settings);
            WinRig.Idle(app);
            Assert.IsTrue(WinRig.Click(app, SettingsWindow.BtnKeys), "settings → 키 설정");
            WinRig.Idle(app);
            kb = (KeyBindWindow)app.Services.Windows.Get(WindowId.KeyBind);
            Assert.IsTrue(kb.IsOpen);
            app.ProcessFrame(InputFrame.None, 0.2f);   // past the SoundBoard's same-id dedupe window of the opening clicks
            return app;
        }

        private static string Cell(KeyAction a, int slot) => KeyBindWindow.CellName(a, slot);

        /// <summary>P-67 AC-01: 29 rows, 15 visible; `쉬기` key 1 = "Z", key 2 = "—". The window is modal (scrim), 360×300 up, centred,
        /// and opens with <c>sfx_ui_open</c>.</summary>
        [Test]
        public void P67_AC01_TheTableShowsFifteenOfTwentyNineRows()
        {
            GameApp app = Open(out KeyBindWindow kb, out _);
            Assert.AreEqual(29, KeyBindWindow.Rows);
            int shown = 0;
            for (int r = 0; r < KeyBindWindow.Rows; r++)
            {
                if (Find(app, UiNames.KeyBindRow(r)) != null) shown++;
            }
            Assert.AreEqual(15, shown, "15 rows visible");
            Assert.AreEqual("Z", Find(app, Cell(KeyAction.Rest, 0)).Text);
            Assert.AreEqual(KeyBindWindow.Empty, Find(app, Cell(KeyAction.Rest, 1)).Text);
            Assert.AreEqual(KeyMap.DisplayName(KeyAction.Rest), Find(app, UiNames.KeyBindRow((int)KeyAction.Rest)).Text);
            UiItem panel = Find(app, UiNames.KeyBindPanel);
            Assert.AreEqual(new Rect((640 - 360) / 2 * 2, (360 - 300) / 2 * 2, 720, 600), panel.Rect, "360×300 up, centred");
            Assert.IsNotNull(Find(app, UiNames.WindowScrim), "modal");
            Assert.AreEqual(KeyBindWindow.Title, Find(app, UiNames.KeyBindTitle).Text);
            WinRig.Key(app, GameKey.Down);
            Assert.AreEqual(1, kb.Scroll, "↓ scrolls");
            WinRig.Frame(app, InputFrame.Wheel(-1f));
            Assert.AreEqual(4, kb.Scroll, "the wheel scrolls 3");
            for (int i = 0; i < 20; i++) kb.ScrollBy(1);
            Assert.AreEqual(KeyBindWindow.Rows - KeyBindWindow.VisibleRows, kb.Scroll, "clamped");
        }

        /// <summary>P-67 AC-02: a click on `쉬기` key 1 → "키를 누르세요", fill alpha 0.25, <c>sfx_ui_soft</c> once; at 0.40 s the border
        /// alpha is 1.0 (±0.02).</summary>
        [Test]
        public void P67_AC02_ACellClickStartsTheCapture()
        {
            GameApp app = Open(out KeyBindWindow kb, out _);
            int soft = app.Services.Sound.PlayCount(UiSounds.Soft);
            Assert.IsTrue(app.Services.Ui.Click(Cell(KeyAction.Rest, 0)));
            Assert.AreEqual(soft + 1, app.Services.Sound.PlayCount(UiSounds.Soft), "sfx_ui_soft once");
            Assert.IsTrue(kb.Capturing.HasValue);
            Assert.AreEqual(KeyBindWindow.CaptureText, Find(app, Cell(KeyAction.Rest, 0)).Text);
            Assert.AreEqual(0.25f, Find(app, Cell(KeyAction.Rest, 0) + "-fill").Alpha, 1e-4f);
            Assert.AreEqual(0.4f, Find(app, Cell(KeyAction.Rest, 0) + "-border").Alpha, 0.02f, "the pulse starts at 0.4");
            app.ProcessFrame(InputFrame.None, 0.2f);
            app.ProcessFrame(InputFrame.None, 0.2f);
            Assert.AreEqual(1f, Find(app, Cell(KeyAction.Rest, 0) + "-border").Alpha, 0.02f, "0.40 s: 1.0");
            Assert.AreEqual(1f, KeyBindWindow.CaptureBorderAlpha(0.4f), 1e-4f);
            Assert.AreEqual(0.4f, KeyBindWindow.CaptureBorderAlpha(0.8f), 1e-4f);
        }

        /// <summary>P-67 AC-03 / F-027 AC-25: capturing `쉬기` key 1, G → `쉬기` = G and `줍기` = Z (swap), both cells white in the same
        /// frame, the notice "줍기의 키와 맞바꿨어요." and <c>sfx_ui_select</c> once. The key table is saved in the profile.</summary>
        [Test]
        public void P67_AC03_AKeyInUseSwaps()
        {
            GameApp app = Open(out KeyBindWindow kb, out _);
            app.Services.Ui.Click(Cell(KeyAction.Rest, 0));
            int select = app.Services.Sound.PlayCount(UiSounds.Select);
            WinRig.Key(app, GameKey.G);
            Assert.IsFalse(kb.Capturing.HasValue);
            Assert.AreEqual(GameKey.G, app.Services.Keys.Get(KeyAction.Rest, 0));
            Assert.AreEqual(GameKey.Z, app.Services.Keys.Get(KeyAction.PickUp, 0), "swapped");
            Assert.AreEqual("G", Find(app, Cell(KeyAction.Rest, 0)).Text);
            Assert.AreEqual("Z", Find(app, Cell(KeyAction.PickUp, 0)).Text);
            Assert.IsNotNull(Find(app, Cell(KeyAction.Rest, 0) + "-flash"), "white");
            Assert.IsNotNull(Find(app, Cell(KeyAction.PickUp, 0) + "-flash"), "the other cell white in the same frame");
            Assert.AreEqual("줍기의 키와 맞바꿨어요.", kb.Notice);
            Assert.AreEqual(select + 1, app.Services.Sound.PlayCount(UiSounds.Select), "sfx_ui_select once");
            app.ProcessFrame(InputFrame.None, 0.2f);
            Assert.AreEqual(1f, kb.NoticeAlpha, "shown after its 0.15 s fade-in");
            Assert.AreEqual("줍기의 키와 맞바꿨어요.", Find(app, UiNames.KeyBindNotice).Text);
            Assert.IsNull(Find(app, Cell(KeyAction.Rest, 0) + "-flash"), "the flash lasts 0.15 s");
            Assert.AreEqual("G", app.Services.Host.Profile.Settings.Keys["rest"][0], "saved in the profile");
        }

        /// <summary>P-67 AC-04: while capturing, numpad 8 (a fixed key) and a press with no game key (Shift alone) leave the capture
        /// and request no sound; Esc → the cell shows its key again, <c>sfx_ui_close</c> once, the window stays open.</summary>
        [Test]
        public void P67_AC04_IgnoredKeysAndEscCancel()
        {
            GameApp app = Open(out KeyBindWindow kb, out _);
            app.Services.Ui.Click(Cell(KeyAction.Rest, 0));
            int total = TotalSounds(app);
            WinRig.Key(app, GameKey.Num8);
            WinRig.Frame(app, InputFrame.AnyKey());
            Assert.IsTrue(kb.Capturing.HasValue, "still capturing");
            Assert.AreEqual(KeyBindWindow.CaptureText, Find(app, Cell(KeyAction.Rest, 0)).Text);
            Assert.AreEqual(total, TotalSounds(app), "no sound");
            int close = app.Services.Sound.PlayCount(UiSounds.Close);
            WinRig.Key(app, GameKey.Escape);
            Assert.IsFalse(kb.Capturing.HasValue);
            Assert.AreEqual("Z", Find(app, Cell(KeyAction.Rest, 0)).Text, "the old key");
            Assert.AreEqual(close + 1, app.Services.Sound.PlayCount(UiSounds.Close), "sfx_ui_close once");
            Assert.IsTrue(kb.IsOpen, "the window stays");
            WinRig.Key(app, GameKey.Escape);
            Assert.IsFalse(kb.IsOpen, "Esc without a capture closes it");
        }

        private static int TotalSounds(GameApp app)
        {
            int n = 0;
            foreach (string id in new[] { UiSounds.Soft, UiSounds.Click, UiSounds.Select, UiSounds.Close, UiSounds.Open, "sfx_reject" })
                n += app.Services.Sound.PlayCount(id);
            return n;
        }

        /// <summary>
        /// F-027 AC-25: `쉬기` key 1 = V → back in the game V sends Rest, Z nothing; the rest button's tooltip reads "쉬기 (V)". A swap
        /// with an empty slot: `쉬기` key 2 → Q → `쉬기` 2 = Q, `다가가 공격` 1 empty. Backspace clears a captured cell. "기본값으로"
        /// restores the F-024 table.
        /// </summary>
        [Test]
        public void F027_AC25_RebindingReachesTheGame()
        {
            GameApp app = Open(out KeyBindWindow kb, out GameSession s);
            app.Services.Ui.Click(Cell(KeyAction.Rest, 1));
            WinRig.Key(app, GameKey.Q);
            Assert.AreEqual(GameKey.Q, app.Services.Keys.Get(KeyAction.Rest, 1));
            Assert.IsNull(app.Services.Keys.Get(KeyAction.Approach, 0), "the empty slot moved over");
            Assert.AreEqual(KeyBindWindow.Empty, Find(app, Cell(KeyAction.Approach, 0)).Text);
            app.Services.Ui.Click(Cell(KeyAction.Rest, 1));
            WinRig.Key(app, GameKey.Backspace);
            Assert.IsNull(app.Services.Keys.Get(KeyAction.Rest, 1), "Backspace clears it");
            int clicks = app.Services.Sound.PlayCount(UiSounds.Click);
            Assert.IsTrue(WinRig.Click(app, UiNames.BtnKeyBindDefaults));
            Assert.AreEqual(clicks + 1, app.Services.Sound.PlayCount(UiSounds.Click), "기본값으로: sfx_ui_click");
            Assert.AreEqual(GameKey.Q, app.Services.Keys.Get(KeyAction.Approach, 0), "defaults again");

            app.Services.Ui.Click(Cell(KeyAction.Rest, 0));
            WinRig.Key(app, GameKey.V);
            Assert.AreEqual(GameKey.V, app.Services.Keys.Get(KeyAction.Rest, 0));
            Assert.IsTrue(WinRig.Click(app, UiNames.BtnKeyBindBack));
            Assert.IsFalse(kb.IsOpen);
            WinRig.Key(app, GameKey.Escape);   // closes the settings window
            Assert.IsFalse(app.Services.Windows.AnyModalOpen, "premise: back in the game");
            Assert.AreEqual("쉬기 (V)", Find(app, UiNames.HudBtnRest).Tooltip, "the tooltip shows the key bound now");
            WinRig.Key(app, GameKey.Z);
            Assert.AreEqual(0, AppRig.Commands(app), "Z: nothing");
            WinRig.Key(app, GameKey.V);
            Assert.AreEqual(CommandKind.Rest, app.Services.Router.LastIssued.Kind, "V: Rest");
            for (int i = 0; i < 2000 && (app.IsPlaying || app.Services.Router.AutoPhase || s.State == SessionState.AutoActive); i++)
                app.ProcessFrame(InputFrame.None, 0.05f);
            GameSession bare = Room(AppRig.Db(app)).Build();
            bare.Submit(Command.Rest());
            if (bare.State == SessionState.AutoActive) bare.RunAuto();
            Assert.AreEqual(bare.Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }
    
        /// <summary>Settings → 키 설정 on a running app (no new boot).</summary>
        private static KeyBindWindow OpenKeys(GameApp app)
        {
            app.Services.Windows.Open(WindowId.Settings);
            WinRig.Idle(app);
            Assert.IsTrue(WinRig.Click(app, SettingsWindow.BtnKeys), "settings → 키 설정");
            WinRig.Idle(app);
            var kb = (KeyBindWindow)app.Services.Windows.Get(WindowId.KeyBind);
            Assert.IsTrue(kb.IsOpen);
            return kb;
        }

        private static void AssertSameTable(KeyMap expected, KeyMap actual, string what)
        {
            for (int a = 0; a < KeyMap.ActionCount; a++)
            {
                for (int slot = 0; slot < KeyMap.Slots; slot++)
                    Assert.AreEqual(expected.Get((KeyAction)a, slot), actual.Get((KeyAction)a, slot), what + ": " + (KeyAction)a + " " + slot);
            }
        }

        /// <summary>
        /// F-027 AC-27 (review 067 F-5): `쉬기` key 1 = V set in the window survives a restart — save and quit to the title, shut the app
        /// down, boot again on the same store, 이어하기 → V sends Rest, Z nothing. Then "기본값으로" restores the whole F-024 table (every
        /// action, both keys) and the changed cell flashes (P-67).
        /// </summary>
        [Test]
        public void F027_AC27_ARebindSurvivesARestartAndDefaultsRestoreTheTable()
        {
            var store = new MemorySaveStore();
            GameApp app = AppRig.Boot(store);
            app.Services.Ui.ScreenSize = new Vector2Int(1280, 720);
            Assert.IsTrue(AppRig.ClickAndSettle(app, "btn-new-run"));
            Assert.IsTrue(AppRig.PickAndDepart(app, 0), "068 (P-64): pick, then 출발");
            Assert.IsNotNull(app.Services.Host.Session, "premise: a run");
            KeyBindWindow kb = OpenKeys(app);
            app.Services.Ui.Click(Cell(KeyAction.Rest, 0));
            WinRig.Key(app, GameKey.V);
            Assert.AreEqual(GameKey.V, app.Services.Keys.Get(KeyAction.Rest, 0));
            Assert.IsTrue(WinRig.Click(app, UiNames.BtnKeyBindBack));
            WinRig.Key(app, GameKey.Escape);   // closes the settings window
            WinRig.Key(app, GameKey.Escape);   // the Esc menu
            Assert.IsTrue(WinRig.Click(app, EscMenuWindow.BtnTitle), "저장하고 타이틀로");
            AppRig.Settle(app);
            Assert.IsTrue(store.HasRun, "premise: the run is saved");
            GameApp.Shutdown();

            app = AppRig.Boot(store);
            app.Services.Ui.ScreenSize = new Vector2Int(1280, 720);
            Assert.AreEqual(GameKey.V, app.Services.Keys.Get(KeyAction.Rest, 0), "the table is read back at boot");
            Assert.IsTrue(AppRig.ClickAndSettle(app, "btn-continue"), "이어하기");
            GameSession s = app.Services.Host.Session;
            Assert.IsNotNull(s);
            for (int i = 0; i < 400 && (app.IsPlaying || app.Services.Windows.AnyModalOpen); i++) app.ProcessFrame(InputFrame.None, 0.05f);
            int before = AppRig.Commands(app);
            WinRig.Key(app, GameKey.Z);
            Assert.AreEqual(before, AppRig.Commands(app), "Z: nothing");
            WinRig.Key(app, GameKey.V);
            Assert.AreEqual(before + 1, AppRig.Commands(app), "V: one command");
            Assert.AreEqual(CommandKind.Rest, app.Services.Router.LastIssued.Kind, "V: Rest");
            for (int i = 0; i < 2000 && (app.IsPlaying || app.Services.Router.AutoPhase || s.State == SessionState.AutoActive); i++)
                app.ProcessFrame(InputFrame.None, 0.05f);

            kb = OpenKeys(app);
            app.Services.Ui.Click(Cell(KeyAction.Rest, 1));   // a second change: the reset must cover every cell, not one
            WinRig.Key(app, GameKey.G);
            Assert.AreEqual(GameKey.G, app.Services.Keys.Get(KeyAction.Rest, 1), "premise: two cells differ from the defaults");
            app.ProcessFrame(InputFrame.None, 0.2f);
            Assert.IsTrue(WinRig.Click(app, UiNames.BtnKeyBindDefaults), "기본값으로");
            AssertSameTable(KeyMap.Default(), app.Services.Keys, "the whole F-024 table");
            Assert.AreEqual(KeyMap.Default().ToString(), app.Services.Keys.ToString());
            Assert.IsNotNull(Find(app, Cell(KeyAction.Rest, 0) + "-flash"), "the changed cell flashes");
            Assert.IsNotNull(Find(app, Cell(KeyAction.Rest, 1) + "-flash"), "so does the other one");
            Assert.IsNull(Find(app, Cell(KeyAction.Bag, 1) + "-flash"), "an unchanged cell does not");
            Assert.IsNotNull(app.Services.Host.Profile.Settings, "premise: saved settings");
            AssertSameTable(KeyMap.Default(), KeyMap.FromSettings(app.Services.Host.Profile.Settings.Keys), "and saved");
        }

        /// <summary>
        /// Review 067 F-10 (IC-21j "keybind", CODING_CONVENTION §4 scene tests) through <see cref="ShotTour.PreparePose"/>: the key
        /// settings window is open over the settings window, capturing (Rest, slot 0), and that cell reads "키를 누르세요".
        /// </summary>
        [Test]
        public void F10_TheKeybindSceneCapturesTheRestKey()
        {
            GameApp app = AppRig.Boot();
            ShotPose pose = null;
            foreach (ShotPose p in app.Services.ShotPoses)
            {
                if (p.Name == "keybind") pose = p;
            }
            Assert.IsNotNull(pose, "the keybind scene is registered");
            ShotTour.PreparePose(app, pose);
            var kb = app.Services.Windows.Get(WindowId.KeyBind) as KeyBindWindow;
            Assert.IsNotNull(kb);
            Assert.IsTrue(kb.IsOpen, app.DescribeState());
            Assert.IsTrue(app.Services.Windows.Get(WindowId.Settings).IsOpen, "over the settings window");
            Assert.IsTrue(kb.Capturing.HasValue, "capturing");
            Assert.AreEqual(KeyAction.Rest, kb.Capturing.Value.Action);
            Assert.AreEqual(0, kb.Capturing.Value.Slot);
            Assert.AreEqual(KeyBindWindow.CaptureText, Find(app, Cell(KeyAction.Rest, 0)).Text);
        }
    }
}
