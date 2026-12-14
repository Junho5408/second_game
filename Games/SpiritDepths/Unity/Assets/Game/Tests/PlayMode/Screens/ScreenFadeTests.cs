using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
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
    /// P-01 screen fades (SPIRITDEPTHS-058, IC-21b/d): fade timing (AC-01/02), the screen changes on the black frame (AC-03), input
    /// blocked at alpha ≥ 0.5 (AC-04, <c>InputRouter.UiBlocked</c>), title panels without a fade (AC-05), one change for a double
    /// click (AC-06) — and review 057 N-1: the title's settings window takes Esc, arrows and Enter.
    /// </summary>
    public class ScreenFadeTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static ScreenFlow Flow(GameApp app) => app.Services.Screens as ScreenFlow;

        private static List<(ScreenId screen, float alpha)> Record(GameApp app)
        {
            var list = new List<(ScreenId, float)>();
            Flow(app).Changed += id => list.Add((id, app.Services.Fader.Alpha));
            return list;
        }

        /// <summary>P-01 AC-01/02/03: title → starter: 0.10 s alpha 0.25, 0.20 s black and the starter appears on that frame (title
        /// before); 0.15 s later alpha 0.25, 0.30 s later 0.</summary>
        [Test]
        public void P01_AC01_AC02_AC03_TitleToStarterFade()
        {
            GameApp app = AppRig.Boot();
            if (!AppRig.ScreensInstalled(app)) Assert.Ignore("screens not installed");
            ScreenFlow flow = Flow(app);
            Assert.AreEqual(ScreenId.Title, flow.Current);
            var changes = Record(app);
            Assert.IsTrue(app.Services.Ui.Click(UiNames.BtnNewRun));
            app.ProcessFrame(InputFrame.None, 0.10f);
            Assert.AreEqual(0.25f, app.Services.Fader.Alpha, 0.02f, "(0.10/0.20)²");
            Assert.AreEqual(ScreenId.Title, flow.Current, "still the title before the black frame");
            app.ProcessFrame(InputFrame.None, 0.10f);
            Assert.AreEqual(1f, app.Services.Fader.Alpha, 1e-4f);
            Assert.AreEqual(ScreenId.Starter, flow.Current, "the starter screen on the black frame");
            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(1f, changes[0].alpha, 1e-4f, "AC-03: alpha 1.0 when the screen changes");
            app.ProcessFrame(InputFrame.None, 0.15f);
            Assert.AreEqual(0.25f, app.Services.Fader.Alpha, 0.02f, "(1 − 0.5)²");
            app.ProcessFrame(InputFrame.None, 0.15f);
            Assert.AreEqual(0f, app.Services.Fader.Alpha);

            // AC-03 for the way back and for the boot.
            Assert.IsTrue(AppRig.ClickAndSettle(app, UiNames.BtnStarterBack));
            Assert.AreEqual(ScreenId.Title, flow.Current);
            Assert.AreEqual(2, changes.Count);
            Assert.AreEqual(1f, changes[1].alpha, 1e-4f, "starter → title on black");
        }

        /// <summary>P-01 AC-03: the boot starts black; the title is set while black, then fades in over 1.00 s after a 0.10 s hold.</summary>
        [Test]
        public void P01_AC03_BootStartsBlack()
        {
            GameApp app = AppRig.BootRaw();
            if (!AppRig.ScreensInstalled(app)) Assert.Ignore("screens not installed");
            Assert.AreEqual(1f, app.Services.Fader.Alpha, "black from the start");
            Assert.AreEqual(ScreenId.Title, Flow(app).Current);
            app.ProcessFrame(InputFrame.None, 0.10f);
            Assert.AreEqual(1f, app.Services.Fader.Alpha, 1e-4f, "held black");
            app.ProcessFrame(InputFrame.None, 0.50f);
            Assert.AreEqual(0.25f, app.Services.Fader.Alpha, 0.02f, "(1 − 0.5)²");
            AppRig.Settle(app);
            Assert.AreEqual(0f, app.Services.Fader.Alpha);
        }

        /// <summary>P-01 AC-04: at alpha 0.6 keys and buttons do nothing; at 0.4 they work.</summary>
        [Test]
        public void P01_AC04_InputIsBlockedFromAlphaHalf()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            var fader = app.Services.Fader;
            int c0 = AppRig.Commands(app);

            fader.FadeOut(1f, null);
            app.ProcessFrame(InputFrame.None, 0.7746f);
            Assert.AreEqual(0.6f, fader.Alpha, 0.005f, "premise: alpha 0.6");
            Assert.IsTrue(app.Services.Router.UiBlocked);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            UiItem wait = app.Services.Ui.Find(UiNames.HudBtnWait);
            if (wait != null)
            {
                app.Services.Ui.Press(wait);
                app.ProcessFrame(InputFrame.None, 0f);
                Assert.IsFalse(app.Services.Ui.HasPendingPress, "the press was dropped");
            }
            app.ProcessFrame(InputFrame.Click(new Pos(3, 2)), 0f);
            Assert.AreEqual(c0, AppRig.Commands(app), "no command at alpha 0.6");
            Assert.AreEqual(GameTime.Zero, s.World.Now);

            fader.SetBlack();
            fader.FadeIn(1f);
            app.ProcessFrame(InputFrame.None, 0.3676f);
            Assert.AreEqual(0.4f, fader.Alpha, 0.005f, "premise: alpha 0.4");
            Assert.IsFalse(app.Services.Router.UiBlocked);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            Assert.AreEqual(c0 + 1, AppRig.Commands(app), "the key works at alpha 0.4");
            app.Services.Player.FinishAll();
            if (wait != null)
            {
                app.Services.Ui.Refresh();
                app.Services.Ui.Press(app.Services.Ui.Find(UiNames.HudBtnWait));
                app.ProcessFrame(InputFrame.None, 0f);
                Assert.AreEqual(c0 + 2, AppRig.Commands(app), "the HUD button works at alpha 0.4");
            }
            // Review 058 W-1r (CODING_CONVENTION §4): the same commands straight to Core give the same state.
            var bare = new ScenarioBuilder(AppRig.Db(app));
            bare.RoomKnown(9, 3);
            bare.Hero("sparknut", 5, 1, 2);
            GameSession core = bare.Build();
            core.Submit(Command.Move(Dir.E, true));
            if (wait != null) core.Submit(Command.Wait());
            Assert.AreEqual(core.Fingerprint(), s.Fingerprint(), "the fader changed no rule");
        }

        /// <summary>P-01 AC-05: the title's records panel opens on the same frame with no fade.</summary>
        [Test]
        public void P01_AC05_TitlePanelsDoNotFade()
        {
            GameApp app = AppRig.Boot();
            if (!AppRig.ScreensInstalled(app)) Assert.Ignore("screens not installed");
            Assert.IsTrue(app.Services.Ui.Click(UiNames.BtnRecords));
            Assert.IsNotNull(app.Services.Ui.Find(UiNames.TitleRecords), "shown at once");
            Assert.AreEqual(0f, app.Services.Fader.Alpha);
        }

        /// <summary>P-01 AC-06: "타이틀로" twice 0.05 s apart → one screen change.</summary>
        [Test]
        public void P01_AC06_ADoubleClickChangesTheScreenOnce()
        {
            GameApp app = AppRig.Boot();
            if (!AppRig.ScreensInstalled(app)) Assert.Ignore("screens not installed");
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 5, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            string before = s.Fingerprint();
            ScreenFlow flow = Flow(app);
            flow.ShowResult();
            app.Services.Ui.Refresh();
            Assert.AreEqual(ScreenId.Result, flow.Current);
            var changes = Record(app);
            Assert.IsTrue(app.Services.Ui.Click(UiNames.BtnTitle));
            app.ProcessFrame(InputFrame.None, 0.05f);
            app.Services.Ui.Click(UiNames.BtnTitle);
            AppRig.Settle(app);
            Assert.AreEqual(ScreenId.Title, flow.Current);
            Assert.AreEqual(1, changes.Count, "one screen change");
            Assert.AreEqual(1f, changes[0].alpha, 1e-4f, "AC-03: on the black frame");
            Assert.AreEqual(before, s.Fingerprint(), "review 058 W-1r: the screen change changed no rule state");
        }

        /// <summary>P-01 AC-03 (review 058 R-5): result → starter ("다시 하기", 0.30 / 0 / 0.40) changes the screen only on the
        /// black frame, 0.30 s after the click.</summary>
        [Test]
        public void P01_AC03_ResultToStarterChangesOnBlack()
        {
            GameApp app = AppRig.Boot();
            if (!AppRig.ScreensInstalled(app)) Assert.Ignore("screens not installed");
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 5, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            string before = s.Fingerprint();
            ScreenFlow flow = Flow(app);
            flow.ShowResult();
            app.Services.Ui.Refresh();
            var changes = Record(app);
            Assert.IsTrue(app.Services.Ui.Click(UiNames.BtnRetry));
            app.ProcessFrame(InputFrame.None, 0.29f);
            Assert.AreEqual(ScreenId.Result, flow.Current, "still the result at 0.29 s");
            Assert.AreEqual(0, changes.Count);
            app.ProcessFrame(InputFrame.None, 0.02f);
            Assert.AreEqual(ScreenId.Starter, flow.Current, "the starter at 0.30 s");
            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(1f, changes[0].alpha, 1e-4f, "changed on the black frame");
            app.ProcessFrame(InputFrame.None, 0.20f);
            Assert.AreEqual(0.25f, app.Services.Fader.Alpha, 0.02f, "fading in over 0.40 s");
            Assert.AreEqual(before, s.Fingerprint(), "review 058 W-1r: the screen change changed no rule state");
        }

        /// <summary>P-01 AC-03 (review 058 R-5): game → title ("저장하고 타이틀로", 0.30 / 0.10 / 0.80) changes on the black frame.</summary>
        [Test]
        public void P01_AC03_GameToTitleChangesOnBlack()
        {
            GameApp app = AppRig.Boot();
            if (!AppRig.ScreensInstalled(app) || !app.Services.Windows.IsRegistered(WindowId.EscMenu)) Assert.Ignore("menus not installed");
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 5, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            string before = s.Fingerprint();
            ScreenFlow flow = Flow(app);
            Assert.AreEqual(ScreenId.Game, flow.Current);
            app.ProcessFrame(InputFrame.Key(GameKey.Escape), 0f);
            app.Services.Ui.Refresh();
            var changes = Record(app);
            Assert.IsTrue(app.Services.Ui.Click(EscMenuWindow.BtnTitle));
            app.ProcessFrame(InputFrame.None, 0.29f);
            Assert.AreEqual(ScreenId.Game, flow.Current, "still the game at 0.29 s");
            Assert.AreEqual(0, changes.Count);
            app.ProcessFrame(InputFrame.None, 0.02f);
            Assert.AreEqual(ScreenId.Title, flow.Current, "the title at 0.30 s");
            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(1f, changes[0].alpha, 1e-4f, "changed on the black frame");
            app.ProcessFrame(InputFrame.None, 0.09f);
            Assert.AreEqual(1f, app.Services.Fader.Alpha, 1e-4f, "held black 0.10 s");
            Assert.AreEqual(before, s.Fingerprint(), "review 058 W-1r: the screen change changed no rule state");
        }

        /// <summary>Review 057 N-1: on the title (no session) the settings window takes ↓/↑, ← → and Enter, and Esc closes it.</summary>
        [Test]
        public void N1_TitleSettingsTakeArrowsEnterAndEsc()
        {
            GameApp app = AppRig.Boot();
            if (!AppRig.ScreensInstalled(app) || !app.Services.Windows.IsRegistered(WindowId.Settings)) Assert.Ignore("settings not installed");
            Assert.IsNull(app.Services.Host.Session, "premise: the title has no session");
            Assert.IsTrue(app.Services.Ui.Click(UiNames.BtnSettings));
            var settings = (SettingsWindow)app.Services.Windows.Get(WindowId.Settings);
            Assert.IsTrue(settings.IsOpen);
            int bgm = app.Services.Host.Profile.Settings.BgmVolume;
            bool fast = app.Services.Fx.Fast;

            void Key(GameKey k)
            {
                app.ProcessFrame(InputFrame.Key(k), 0f);
                app.Services.Ui.Refresh();
            }
            Key(GameKey.Left);
            Assert.AreEqual(bgm - 10, app.Services.Host.Profile.Settings.BgmVolume, "← lowers the music volume");
            Key(GameKey.Down);
            Key(GameKey.Down);
            Assert.AreEqual(2, settings.Selected, "↓ moves the selection");
            Key(GameKey.Enter);
            Assert.AreEqual(!fast, app.Services.Fx.Fast, "Enter toggles the speed row");
            Key(GameKey.Up);
            Assert.AreEqual(1, settings.Selected, "↑ moves back");
            Key(GameKey.Escape);
            Assert.IsFalse(settings.IsOpen, "Esc closes the window");
            Assert.AreEqual(ScreenId.Title, Flow(app).Current);
        }
    }
}
