using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Windows
{
    /// <summary>F-026 party window and release confirm (AC-06), F-009 AC-15 (F1~F4 and the party window's buttons).</summary>
    public class PartyWindowTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static UiItem Find(GameApp app, string name) => WinRig.Find(app, name);

        /// <summary>9×5 known room: 불씨톨 Lv 3 (2,2), ally 흙강아지 (3,2), two wild 서리갓 HP 200 at (6,2) and (6,3), hunting but
        /// idle until time 100.</summary>
        private static GameSession Room(GameApp app, out PutSpec ally, out PutSpec wild, out PutSpec other)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 5);
            b.Hero("sparknut", 3, 2, 2);
            ally = b.Put("clodpup", 1, Side.Ally, 3, 2);
            wild = b.Put("frostcap", 1, Side.Wild, 6, 2).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            other = b.Put("frostcap", 1, Side.Wild, 6, 3).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            return AppRig.Attach(app, b);
        }

        [Test]
        public void F026_AC06_ReleaseConfirmFocusesCancelEnterDoesNothingYReleases()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Room(app, out PutSpec ally, out _, out _);
            World w = s.World;
            WinRig.Key(app, GameKey.P);
            Assert.IsNotNull(Find(app, PartyWindow.PanelName));
            StringAssert.Contains(WindowTexts.CreatureName(w.Get(ally.Id)), Find(app, PartyWindow.MemberName(1)).Text);
            WinRig.Key(app, GameKey.Alpha2);
            Assert.AreEqual(ally.Id, WinRig.Ctx(app).Party.MemberId);
            Assert.IsNotNull(Find(app, PartyWindow.BtnRelease));
            WinRig.Key(app, GameKey.Alpha3);
            UiItem modal = Find(app, ReleaseConfirmWindow.PanelName);
            Assert.IsNotNull(modal, "보내기 → the confirm");
            StringAssert.Contains("되돌릴 수 없어요", modal.Text + AllText(app));
            Assert.IsFalse(WinRig.Ctx(app).Release.FocusOnOk, "first focus on [취소]");
            Assert.AreEqual(UiStyles.Primary, Find(app, ReleaseConfirmWindow.BtnCancel).Style, "the focused button is marked");
            Assert.IsFalse(Find(app, PartyWindow.BtnRelease).Enabled, "the party window under the modal is disabled");

            WinRig.Key(app, GameKey.Enter);
            Assert.IsNull(Find(app, ReleaseConfirmWindow.PanelName), "Enter = cancel");
            Assert.IsNotNull(w.Get(ally.Id), "the ally stays");
            Assert.AreEqual(1, w.Allies.Count);
            Assert.AreEqual(GameTime.Zero, w.Now);

            WinRig.Key(app, GameKey.Alpha3);
            WinRig.Key(app, GameKey.N);
            Assert.IsNull(Find(app, ReleaseConfirmWindow.PanelName), "N = cancel");
            Assert.AreEqual(1, w.Allies.Count);

            WinRig.Key(app, GameKey.Alpha3);
            WinRig.Key(app, GameKey.Y);
            Assert.AreEqual(0, w.Allies.Count, "Y → Release");
            Assert.IsNull(Find(app, ReleaseConfirmWindow.PanelName));
            Assert.IsNull(Find(app, PartyWindow.PanelName), "the party window closes after the release");
        }

        [Test]
        public void F026_HeroCannotBeReleased()
        {
            GameApp app = AppRig.Boot();
            Room(app, out _, out _, out _);
            WinRig.Keys(app, GameKey.P, GameKey.Alpha1);
            Assert.IsFalse(Find(app, PartyWindow.BtnRelease).Enabled);
            WinRig.Key(app, GameKey.Alpha3);
            Assert.IsNull(Find(app, ReleaseConfirmWindow.PanelName));
            StringAssert.Contains(WindowTexts.HeroCannotLeave, Find(app, PartyWindow.HintName).Text);
            WinRig.Key(app, GameKey.Escape);
            Assert.IsNotNull(Find(app, PartyWindow.MemberName(0)), "Esc → back to the list");
            WinRig.Key(app, GameKey.Escape);
            Assert.IsNull(Find(app, PartyWindow.PanelName));
        }

        [Test]
        public void F009_AC15_FunctionKeysAndPartyButtonsChangeModeAndFocusAndTheHudFollows()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Room(app, out _, out PutSpec wild, out PutSpec other);
            World w = s.World;
            StringAssert.Contains("따라와", Find(app, "hud-mode").Text);

            WinRig.Key(app, GameKey.F2);
            Assert.AreEqual(PartyMode.Fight, w.Party.Mode);
            StringAssert.Contains("싸워", Find(app, "hud-mode").Text);
            WinRig.Key(app, GameKey.F3);
            Assert.AreEqual(PartyMode.Hold, w.Party.Mode);
            StringAssert.Contains("기다려", Find(app, "hud-mode").Text);
            WinRig.Key(app, GameKey.F1);
            Assert.AreEqual(PartyMode.Follow, w.Party.Mode);
            StringAssert.Contains("따라와", Find(app, "hud-mode").Text);

            // The party window (P): mode buttons, 집중 → the cursor → a click on a wild.
            WinRig.Key(app, GameKey.P);
            Assert.IsNotNull(Find(app, PartyWindow.PanelName));
            Assert.IsTrue(WinRig.Click(app, PartyWindow.BtnHold));
            Assert.AreEqual(PartyMode.Hold, w.Party.Mode);
            StringAssert.Contains("기다려", Find(app, "hud-mode").Text);
            Assert.AreEqual(UiStyles.Primary, Find(app, PartyWindow.BtnHold).Style, "the current mode is marked");
            Assert.IsTrue(WinRig.Click(app, PartyWindow.BtnFight));
            Assert.AreEqual(PartyMode.Fight, w.Party.Mode);
            WinRig.Key(app, GameKey.F1);
            Assert.AreEqual(PartyMode.Follow, w.Party.Mode, "F1 inside the window too");
            Assert.IsTrue(WinRig.Click(app, PartyWindow.BtnFocus));
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            Assert.AreEqual(CursorMode.Focus, cursor.Mode, "집중 → pick a wild");
            Assert.IsNull(Find(app, PartyWindow.PanelName));
            WinRig.Frame(app, InputFrame.Click(new Pos(6, 3)));
            Assert.AreEqual(CursorMode.None, cursor.Mode);
            Assert.AreEqual(other.Id, w.Party.FocusId, "the clicked wild");
            StringAssert.Contains(WindowTexts.CreatureName(w.Get(other.Id)), Find(app, "hud-mode").Text);
            Assert.AreEqual(GameTime.Zero, w.Now, "mode and focus take no time");

            // F4 focuses the target of the hero's last aim (F-024 "현재 조준 대상"): spark_flick at the first wild, then F4.
            WinRig.Keys(app, GameKey.Alpha1, GameKey.Alpha1);
            Assert.AreEqual(wild.Id, w.LastHeroTargetId);
            WinRig.Key(app, GameKey.F4);
            Assert.AreEqual(wild.Id, w.Party.FocusId);
            StringAssert.Contains(WindowTexts.CreatureName(w.Get(wild.Id)), Find(app, "hud-mode").Text);
            Assert.AreEqual(WinRig.T(1), w.Now, "only the spark_flick took time");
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
