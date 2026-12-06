using NUnit.Framework;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;
// UnityEngine.CursorMode exists too; without the alias every CursorMode below is CS0104 in Unity (run 47705269419).
using CursorMode = SpiritDepths.Runtime.UI.CursorMode;

namespace SpiritDepths.Tests.PlayMode.Windows
{
    /// <summary>
    /// F-020 AC-05 (info panel and hover tooltip), F-021 AC-06 (guide notices one by one, 6 s each), F-018 AC-14 (boss bar and
    /// phase flash). Seconds come from a fake <see cref="WindowContext.Clock"/>.
    /// </summary>
    public class InfoTests
    {
        private float _now;

        /// <summary>NUnit keeps one fixture instance for all tests of the class (review 017 R-1): the fake clock restarts at 0.</summary>
        [SetUp]
        public void SetUp() => _now = 0f;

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
        public void IC18_AnUnknownCellShowsOnlyTheQueryText()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.Room(30, 3);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = AppRig.Attach(app, b);
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(27, 1)) || s.World.IsRemembered(new Pos(27, 1)), "premise: never seen");
            WinRig.Frame(app, InputFrame.Click(new Pos(27, 1), true));
            InfoPanel info = WinRig.Ctx(app).Info;
            Assert.IsNotNull(Find(app, InfoPanel.PanelName));
            Assert.AreEqual(CellVisibility.Unknown, info.Shown.Visibility);
            Assert.AreEqual(info.Shown.TerrainName, info.Text, "exactly the query's text — no terrain of the placeholder tile");
            StringAssert.Contains("가 보지 않은", info.Text);
        }

        [Test]
        public void IC18_ARememberedPileShowsCountUnknownAndTheNoteOnce()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.Room(30, 3);
            b.Hero("sparknut", 1, 1, 1);
            b.Item(2, 1, "glow_fruit", 2);
            GameSession s = AppRig.Attach(app, b);
            for (int i = 0; i < 14; i++) WinRig.Key(app, GameKey.D);   // walk away until the pile is out of sight
            Assert.AreEqual(new Pos(15, 1), s.World.Hero.Pos);
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(2, 1)), "premise: out of sight");
            Assert.IsTrue(s.World.IsRemembered(new Pos(2, 1)), "premise: remembered");
            WinRig.Frame(app, InputFrame.Click(new Pos(2, 1), true));
            InfoPanel info = WinRig.Ctx(app).Info;
            Assert.AreEqual(CellVisibility.Remembered, info.Shown.Visibility);
            StringAssert.Contains("빛열매 (" + InfoPanel.CountUnknown + ")", info.Text);
            Assert.IsFalse(info.Text.Contains("×0"), info.Text);
            string note = "지금은 보이지 않는다";
            int first = info.Text.IndexOf(note, System.StringComparison.Ordinal);
            Assert.IsTrue(first >= 0, info.Text);
            Assert.AreEqual(-1, info.Text.IndexOf(note, first + 1, System.StringComparison.Ordinal), "the note once: " + info.Text);
        }

        [Test]
        public void W2_TheOpenPanelFollowsTheWorld()
        {
            GameApp app = AppRig.Boot();
            GameSession s = WildRoom(app, out PutSpec wild);
            WinRig.Frame(app, InputFrame.Click(new Pos(5, 2), true));
            InfoPanel info = WinRig.Ctx(app).Info;
            Creature c = s.World.Get(wild.Id);
            StringAssert.Contains("HP " + c.Hp + "/", info.Text);
            s.Testing.SetHp(wild.Id, 3);
            Assert.IsTrue(WinRig.Click(app, "hud-btn-wait"), "the HUD under the non-modal panel");
            Assert.IsNotNull(Find(app, InfoPanel.PanelName));
            StringAssert.Contains("HP 3/", info.Text, "recomputed after the step");
        }

        [Test]
        public void R10_PreviewsUseOnlyWhatThePartySees()
        {
            GameApp app = AppRig.Boot();
            FakeClock(app);
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.Room(12, 5);
            b.Wall((3, 1), (3, 2), (3, 3));
            b.Hero("sparknut", 1, 1, 2);
            b.Bag("dew_heal", 1);
            PutSpec hidden = b.Put("clodpup", 1, Side.Wild, 5, 2).Ai(WildAiState.Hunting).Next(100);
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;
            Assert.IsFalse(w.IsPartyVisible(new Pos(5, 2)), "premise: behind the wall");
            WindowContext ctx = WinRig.Ctx(app);

            // Hover: no tooltip for an unseen creature.
            ctx.Tooltip.HoverSource = () => new Pos(5, 2);
            WinRig.Idle(app);
            _now = 2f;
            WinRig.Idle(app);
            Assert.IsNull(Find(app, InfoTooltipLayer.Name));
            Assert.IsNull(ctx.Tooltip.Shown);
            ctx.Tooltip.HoverSource = () => null;

            // Throw cursor: an unseen cell in range is red and rejected.
            WinRig.OpenItemMenu(app, WinRig.SlotOf(w, "dew_heal"));
            WinRig.Key(app, GameKey.Alpha2);
            CursorWindow cursor = ctx.Cursor;
            Assert.AreEqual(CursorMode.Throw, cursor.Mode);
            for (int i = 0; i < 4; i++) WinRig.Key(app, GameKey.Right);
            Assert.AreEqual(new Pos(5, 2), cursor.Cell);
            Assert.IsFalse(cursor.Valid, "distance 4 but not seen → red");
            WinRig.Key(app, GameKey.Escape);

            // Focus: clicking the unseen wild focuses nothing.
            WinRig.Key(app, GameKey.P);
            Assert.IsTrue(WinRig.Click(app, PartyWindow.BtnFocus));
            Assert.AreEqual(CursorMode.Focus, cursor.Mode);
            WinRig.Frame(app, InputFrame.Click(new Pos(5, 2)));
            Assert.IsNull(w.Party.FocusId);
            Assert.AreEqual(WindowTexts.CursorNoWild, cursor.Message);
            Assert.AreEqual(CursorMode.Focus, cursor.Mode, "still choosing");
            Assert.IsNotNull(w.Get(hidden.Id));
            Assert.AreEqual(GameTime.Zero, w.Now);
        }

        /// <summary>No P15 overlay panel overlaps the board safe area, and nothing there takes the mouse (labels pass through).</summary>
        private static void AssertBoardIsFree(GameApp app, string what)
        {
            Vector2Int size = app.Services.Ui.ScreenSize;
            Rect board = UiLayout.BoardSafeArea(size.x, size.y);
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it == null || !it.Visible || it.Kind == UiItemKind.Label) continue;
                bool p15Overlay = it.Name == GuideToastLayer.Name || it.Name == CursorWindow.HintName || it.Name == InfoTooltipLayer.Name;
                if (p15Overlay) Assert.IsFalse(it.Rect.Overlaps(board), what + ": " + it.Name + " covers the board area " + it.Rect + " / " + board);
            }
            for (float x = board.xMin + 1; x < board.xMax; x += 16)
            {
                for (float y = board.yMin + 1; y < board.yMax; y += 16)
                    Assert.IsFalse(app.Services.Ui.HitTest(new Vector2(x, y)), what + ": board point " + x + "," + y + " is free for the mouse");
            }
        }

        [Test]
        public void R8_TheToastCursorHintAndTooltipBlockNoBoardInput()
        {
            GameApp app = AppRig.Boot();
            FakeClock(app);
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 5);
            b.Hero("sparknut", 1, 2, 2).Moves("spark_flick");
            b.Put("clodpup", 1, Side.Wild, 5, 3).Ai(WildAiState.Hunting).Next(100);
            b.Item(5, 1, "glow_fruit");
            GameSession s = AppRig.Attach(app, b);
            WindowContext ctx = WinRig.Ctx(app);
            ctx.Tooltip.HoverSource = () => new Pos(5, 3);
            WinRig.Key(app, GameKey.Space);   // G01 + G02 → the toast shows
            _now = 1f;
            WinRig.Idle(app);   // half a second over the wild → the tooltip shows (it hides while a modal such as the aim is open)
            Assert.IsNotNull(Find(app, GuideToastLayer.Name));
            Assert.IsNotNull(Find(app, InfoTooltipLayer.Name));
            AssertBoardIsFree(app, "toast + tooltip");
            WinRig.Key(app, GameKey.Alpha1);   // aiming → the cursor hint shows
            Assert.AreEqual(CursorMode.Aim, ctx.Cursor.Mode);
            Assert.IsNotNull(Find(app, GuideToastLayer.Name));
            Assert.IsNotNull(Find(app, CursorWindow.HintName));
            AssertBoardIsFree(app, "toast + cursor hint");

            // A board click while the guide shows still reaches the cursor / the run.
            WinRig.Frame(app, InputFrame.Click(new Pos(5, 3)));
            Assert.AreEqual(CursorMode.None, ctx.Cursor.Mode, "the click confirmed the aimed move");
            Assert.AreEqual(WinRig.T(2), s.World.Now, "Space (1) + the move (1)");
            Assert.IsNotNull(Find(app, GuideToastLayer.Name), "the guide is still showing");
            WinRig.Frame(app, InputFrame.Click(new Pos(3, 2)));
            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos, "a board click moves the hero under a showing guide");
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
