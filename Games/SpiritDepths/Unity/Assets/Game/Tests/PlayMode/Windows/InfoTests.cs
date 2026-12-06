using NUnit.Framework;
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
    /// <summary>
    /// F-020 AC-05 (info panel and hover tooltip), F-021 AC-06 (guide notices one by one, 6 s each), F-018 AC-14 (boss bar and
    /// phase flash). Seconds come from a fake <see cref="WindowContext.Clock"/>.
    /// </summary>
    public class InfoTests
    {
        private float _now;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static UiItem Find(GameApp app, string name) => WinRig.Find(app, name);

        private void FakeClock(GameApp app) => WinRig.Ctx(app).Clock = () => _now;

        /// <summary>9×5 known room: 불씨톨 (2,2), wild 흙강아지 Lv 2 (5,2) hunting, idle until time 100.</summary>
        private static GameSession WildRoom(GameApp app, out PutSpec wild)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 5);
            b.Hero("sparknut", 1, 2, 2);
            wild = b.Put("clodpup", 2, Side.Wild, 5, 2).Ai(WildAiState.Hunting).Next(100);
            return AppRig.Attach(app, b);
        }

        [Test]
        public void F020_AC05_RightClickOpensThePanelEscOrAnotherClickClosesIt()
        {
            GameApp app = AppRig.Boot();
            GameSession s = WildRoom(app, out PutSpec wild);
            string before = s.Fingerprint();
            WinRig.Frame(app, InputFrame.Click(new Pos(5, 2), true));
            UiItem panel = Find(app, InfoPanel.PanelName);
            Assert.IsNotNull(panel, "opens in the same frame (< 0.2 s)");
            InfoPanel info = WinRig.Ctx(app).Info;
            StringAssert.Contains("흙강아지", info.Text);
            StringAssert.Contains("HP", info.Text);
            StringAssert.Contains("영입", info.Text);
            StringAssert.Contains(info.Text, panel.Text + AllText(app));
            Assert.AreEqual(wild.Id, info.Shown.Creature.Id);
            Assert.AreEqual(before, s.Fingerprint(), "looking changes nothing");
            Assert.IsTrue(Find(app, "hud-btn-wait").Enabled, "not modal");

            WinRig.Key(app, GameKey.Escape);
            Assert.IsNull(Find(app, InfoPanel.PanelName), "Esc closes");
            Assert.IsNull(Find(app, EscMenuWindow.PanelName), "and opens no menu");

            WinRig.Frame(app, InputFrame.Click(new Pos(5, 2), true));
            WinRig.Frame(app, InputFrame.Click(new Pos(3, 3), true));
            Assert.IsNotNull(Find(app, InfoPanel.PanelName), "right click elsewhere → that cell");
            Assert.AreEqual(new Pos(3, 3), info.Cell);
            WinRig.Frame(app, InputFrame.Click(new Pos(4, 3)));
            Assert.IsNull(Find(app, InfoPanel.PanelName), "a left click elsewhere closes");
            Assert.AreEqual(before, s.Fingerprint(), "that click only closed the panel");

            // X cursor + Enter (F-024 정보 보기).
            WinRig.Key(app, GameKey.X);
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            Assert.AreEqual(CursorMode.Info, cursor.Mode);
            WinRig.Keys(app, GameKey.Right, GameKey.Right, GameKey.Right, GameKey.Enter);
            Assert.AreEqual(CursorMode.None, cursor.Mode);
            Assert.IsNotNull(Find(app, InfoPanel.PanelName));
            Assert.AreEqual(wild.Id, info.Shown.Creature.Id);
            WinRig.Key(app, GameKey.D);
            Assert.IsNull(Find(app, InfoPanel.PanelName), "a game key closes the panel…");
            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos, "…and still moves");
        }

        [Test]
        public void IC18_InfoPanelNamesAnUnidentifiedFloorItemByItsDisplayNameOnly()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 1, 2, 2);
            b.Item(4, 2, "dew_heal", 2);
            GameSession s = AppRig.Attach(app, b);
            WinRig.Frame(app, InputFrame.Click(new Pos(4, 2), true));
            string text = WinRig.Ctx(app).Info.Text;
            StringAssert.Contains(Texts.ItemName(s.World, "dew_heal") + " ×2", text);
            Assert.IsFalse(text.Contains("dew_heal"), "never ItemInfo.ItemId (QA 013 O-2)");
            Assert.IsFalse(text.Contains("회복"), text);
        }

        [Test]
        public void F020_AC05_HoveringACreatureHalfASecondShowsNameAndHp()
        {
            GameApp app = AppRig.Boot();
            FakeClock(app);
            GameSession s = WildRoom(app, out PutSpec wild);
            InfoTooltipLayer tip = WinRig.Ctx(app).Tooltip;
            Pos? hover = new Pos(5, 2);
            tip.HoverSource = () => hover;
            WinRig.Idle(app);
            Assert.IsNull(Find(app, InfoTooltipLayer.Name), "not at once");
            _now = 0.4f;
            WinRig.Idle(app);
            Assert.IsNull(Find(app, InfoTooltipLayer.Name));
            _now = 0.5f;
            WinRig.Idle(app);
            UiItem t = Find(app, InfoTooltipLayer.Name);
            Assert.IsNotNull(t, "after 0.5 s");
            Creature c = s.World.Get(wild.Id);
            Assert.AreEqual("흙강아지  HP " + c.Hp + "/" + c.MaxHp, t.Text);
            hover = new Pos(4, 2);
            _now = 2f;
            WinRig.Idle(app);
            Assert.IsNull(Find(app, InfoTooltipLayer.Name), "empty cell → nothing");
            hover = new Pos(5, 2);
            _now = 2.2f;
            WinRig.Idle(app);
            Assert.IsNull(Find(app, InfoTooltipLayer.Name), "the timer restarts on a new cell");
        }

        [Test]
        public void F021_AC06_TwoGuidesOfOneStepShowInIdOrderSixSecondsEach()
        {
            GameApp app = AppRig.Boot();
            FakeClock(app);
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 5);
            b.Hero("sparknut", 1, 2, 2);
            b.Put("clodpup", 1, Side.Wild, 7, 3).Ai(WildAiState.Sleeping).Next(100);
            b.Item(5, 1, "glow_fruit");
            AppRig.Attach(app, b);
            GuideToastLayer toast = WinRig.Ctx(app).Toast;
            Assert.IsNull(Find(app, GuideToastLayer.Name));

            WinRig.Key(app, GameKey.Space);   // a wild and an item are in view → G01 and G02 in this step
            Assert.AreEqual("G01", toast.Current);
            Assert.AreEqual("G02", toast.Queue[1]);
            UiItem shown = Find(app, GuideToastLayer.Name);
            Assert.IsNotNull(shown);
            Assert.AreEqual(toast.TextOf("G01"), shown.Text);
            StringAssert.StartsWith("적을 보면", shown.Text, "guides.json text");
            _now = 5.9f;
            WinRig.Idle(app);
            Assert.AreEqual(toast.TextOf("G01"), Find(app, GuideToastLayer.Name).Text);
            _now = 6f;
            WinRig.Idle(app);
            Assert.AreEqual(toast.TextOf("G02"), Find(app, GuideToastLayer.Name).Text, "then G02");
            _now = 11.9f;
            WinRig.Idle(app);
            Assert.AreEqual(toast.TextOf("G02"), Find(app, GuideToastLayer.Name).Text);
            _now = 12f;
            WinRig.Idle(app);
            Assert.IsNull(Find(app, GuideToastLayer.Name), "6 s each, then gone");

            WinRig.Key(app, GameKey.Space);
            Assert.IsNull(Find(app, GuideToastLayer.Name), "seen guides do not come back");
        }

        [Test]
        public void F018_AC14_BossBarAppearsWhenTheBossWakesShrinksAndFlashesOnPhaseTwo()
        {
            GameApp app = AppRig.Boot();
            FakeClock(app);
            Assert.IsNull(Find(app, BossBarLayer.Name));
            BossRoom(app, WildAiState.Sleeping, out _);
            Assert.IsNull(Find(app, BossBarLayer.Name), "asleep → no bar");

            GameSession s = BossRoom(app, WildAiState.Hunting, out PutSpec bossSpec);   // awake (R-017: it saw the party)
            Creature boss = s.World.Get(bossSpec.Id);
            WinRig.Idle(app);
            UiItem bar = Find(app, BossBarLayer.Name);
            Assert.IsNotNull(bar, "awake → name and HP bar at the top");
            Assert.AreEqual(UiItemKind.Bar, bar.Kind);
            StringAssert.Contains("둔덕어미", AllText(app));
            StringAssert.Contains("HP 91/" + boss.MaxHp, AllText(app));
            float fill = bar.Fill;
            Assert.AreEqual(91f / boss.MaxHp, fill, 1e-4f);

            WinRig.Key(app, GameKey.Up);   // bump the boss: hit, it shrinks; 91 → ≤ 90 → phase 2 (F-018 AC-02)
            Assert.Less(boss.Hp, 91);
            bar = Find(app, BossBarLayer.Name);
            Assert.Less(bar.Fill, fill, "shrinks with the damage");
            Assert.AreEqual(2, boss.BossPhase, "premise: phase 2 at HP ≤ 90");
            UiItem flash = Find(app, BossBarLayer.PhaseName);
            Assert.IsNotNull(flash, "the phase-2 flash");
            StringAssert.Contains("2페이즈", flash.Text);
            Assert.AreEqual(UiStyles.BarFrameDanger, bar.Style);
            bool logged = false;
            foreach (LogLine l in s.World.Log.Lines) logged |= l.Text.Contains("둔덕어미");
            Assert.IsTrue(logged, "and the log");
            _now = 1.0f;
            WinRig.Idle(app);
            Assert.IsNotNull(Find(app, BossBarLayer.PhaseName));
            _now = 1.5f;
            WinRig.Idle(app);
            Assert.IsNull(Find(app, BossBarLayer.PhaseName), "short (≤ 1.5 s)");
            Assert.AreEqual(UiStyles.BarFrame, Find(app, BossBarLayer.Name).Style);
        }

        /// <summary>F-018 boss floor stand-in: 11×7 known room on floor 5, 화롯다람쥐 Lv 8 (5,4), 둔덕어미 HP 91 (5,3) idle until
        /// time 100, rolls: hit, V 100.</summary>
        private static GameSession BossRoom(GameApp app, WildAiState ai, out PutSpec boss)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(11, 7).Floor(5);
            b.Hero("hearthtail", 8, 5, 4);
            boss = b.Put("moundmother", 1, Side.Wild, 5, 3).Hp(91).Ai(ai).Next(100);
            b.Roll(1, 100);
            return AppRig.Attach(app, b);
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
