using System.Collections.Generic;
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
            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(5, 2)));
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

            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(5, 2)));
            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(3, 3)));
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
            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(4, 2)));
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
            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(27, 1)));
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
            b.Item(2, 2, "glow_fruit", 2);   // 059: off the walked row — stepping onto a pile picks it up (R-031 ①)
            GameSession s = AppRig.Attach(app, b);
            for (int i = 0; i < 14; i++) WinRig.Key(app, GameKey.D);   // walk away until the pile is out of sight
            Assert.AreEqual(new Pos(15, 1), s.World.Hero.Pos);
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(2, 2)), "premise: out of sight");
            Assert.IsTrue(s.World.IsRemembered(new Pos(2, 2)), "premise: remembered");
            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(2, 2)));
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
            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(5, 2)));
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

        /// <summary>
        /// Review 057 R-22r (rewritten — was "no P15 overlay overlaps the board safe area"): the P-60 safe area (<c>UiZoom.BoardSafeArea</c>)
        /// now reaches the left column, so the guide toast and the cursor hint lie over the board; they are <c>ClickThrough</c> and the
        /// mouse passes them (UiRoot.HitTest is false at every probe point inside them), the tooltip is a label (passes through too).
        /// </summary>
        private static void AssertBoardIsFree(GameApp app, string what)
        {
            int checkedItems = 0;
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it == null || !it.Visible) continue;
                if (it.Name == InfoTooltipLayer.Name) Assert.AreEqual(UiItemKind.Label, it.Kind, what + ": the tooltip is a label");
                if (it.Name != GuideToastLayer.Name && it.Name != CursorWindow.HintName) continue;
                checkedItems++;
                Assert.IsTrue(it.ClickThrough, what + ": " + it.Name + " passes clicks to the board (ClickThrough)");
                for (float x = it.Rect.xMin + 1; x < it.Rect.xMax; x += 8)
                {
                    for (float y = it.Rect.yMin + 1; y < it.Rect.yMax; y += 8)
                        Assert.IsFalse(app.Services.Ui.HitTest(new Vector2(x, y)), what + ": " + it.Name + " point " + x + "," + y + " is free for the mouse");
                }
            }
            Assert.Greater(checkedItems, 0, what + ": premise — an overlay shows");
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

        // ------------------------------------------------------------------ F-021 AC-07 (SPIRITDEPTHS-047, review 048 W-2)

        /// <summary>Glyphs a CJK font draws full width (1 em): Hangul syllables and jamo, CJK symbols, full-width forms, the
        /// general punctuation / arrows / symbols block U+2000-U+27FF ('→', '…'), the middle dot '·' (U+00B7) — and, to stay an
        /// upper bound, ASCII capitals.</summary>
        private static bool FullWidth(char c) =>
            (c >= '\uAC00' && c <= '\uD7A3') || (c >= '\u1100' && c <= '\u11FF') || (c >= '\u3130' && c <= '\u318F')
            || c == '\u00B7' || (c >= '\u2000' && c <= '\u27FF') || (c >= '\u3000' && c <= '\u303F')
            || (c >= '\uFF00' && c <= '\uFFEF') || (c >= 'A' && c <= 'Z');

        /// <summary>Line height of the model: at least the CJK fonts' own (Noto Sans CJK KR ≈ 1.448 em, Malgun Gothic ≈ 1.33 em).</summary>
        private const float LineEm = 1.5f;

        /// <summary>
        /// An upper bound of the height of <paramref name="text"/> word-wrapped to <paramref name="width"/> px at
        /// <paramref name="fontSize"/>. Batch mode has no OnGUI and the CI machine has no Korean OS font, so the real IMGUI layout
        /// cannot be measured; this glyph model is never smaller than the real one: a <see cref="FullWidth"/> glyph 1 em, a
        /// space 0.3 em (CJK fonts: ≤ 0.3), any other character (digits, lower case, ASCII punctuation) 0.6 em; wrap only at spaces,
        /// greedily (a word wider than the line is cut) — breaking between Hangul syllables as well would only need fewer lines;
        /// line height <see cref="LineEm"/>. The real evidence is the CI screenshot.
        /// </summary>
        private static float WrappedHeight(string text, float width, int fontSize)
        {
            float em = fontSize, line = 0f, space = 0.3f * em;
            int lines = 1;
            foreach (string word in text.Split(' '))
            {
                float ww = 0f;
                foreach (char c in word) ww += (FullWidth(c) ? 1f : 0.6f) * em;
                float need = line > 0f ? line + space + ww : ww;
                if (line > 0f && need > width)
                {
                    lines++;
                    line = ww;
                }
                else
                {
                    line = need;
                }
                while (line > width)
                {
                    lines++;
                    line -= width;
                }
            }
            return lines * LineEm * em;
        }

        private struct ClickOutcome
        {
            public Pos Hero;
            public int Now;
            public bool InfoOpen;
            public Pos InfoCell;
            public string InfoText;
        }

        /// <summary>One app at <paramref name="width"/>×<paramref name="height"/>: a step shows G02 (an item in sight) when the
        /// guides are on, then a left click on a far cell (Travel, run to its end) and a right click on the item (info).</summary>
        private ClickOutcome ClickRun(int width, int height, bool guides)
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(width, height);
            FakeClock(app);   // the clock stands still: the toast stays up the whole time
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(15, 7);
            b.Hero("sparknut", 1, 2, 3);
            b.Item(4, 5, "glow_fruit");
            GameSession s = AppRig.Attach(app, b);
            app.Services.Host.SetGuidesEnabled(guides);
            _now = 0f;
            WinRig.Key(app, GameKey.Space);
            _now = 0.5f;   // P-28: past the 0.20 s fade-in; the clock then stands still again
            WinRig.Idle(app);
            Assert.AreEqual(guides, Find(app, GuideToastLayer.Name) != null, "the toast shows only with the guides on");
            if (guides) AssertBoardIsFree(app, width + "x" + height + " toast");

            WinRig.Frame(app, InputFrame.Click(new Pos(13, 2)));
            for (int i = 0; i < 80 && s.State == SessionState.AutoActive; i++) WinRig.Idle(app);
            Assert.AreNotEqual(new Pos(2, 3), s.World.Hero.Pos, "premise: the left click travelled");
            Assert.AreEqual(guides, Find(app, GuideToastLayer.Name) != null, "the toast is still up during the clicks");
            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(4, 5)));
            InfoPanel info = WinRig.Ctx(app).Info;
            var o = new ClickOutcome
            {
                Hero = s.World.Hero.Pos,
                Now = s.World.Now.Quarters,
                InfoOpen = info.IsOpen,
                InfoCell = info.Cell,
                InfoText = info.Text,
            };
            Assert.IsTrue(o.InfoOpen, "premise: the right click opened the info panel");
            GameApp.Shutdown();
            return o;
        }

        /// <summary>
        /// F-021 AC-07 [Unity] at 1920×1080 and 1280×720: the guide toast sits in the left column under the experience bar and above
        /// the log, inside the screen, overlaps no other HUD element, passes clicks to the board under it (ClickThrough — P-60 lets it lie over the board safe area), every guide text fits its text
        /// area (no clipping — conservative glyph model, <see cref="WrappedHeight"/>), and while it shows a left click on a board
        /// cell (Travel) and a right click (info) give the same results as without it.
        /// </summary>
        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        public void F021_AC07_TheToastFitsTheSideColumnAndLeavesBoardClicksAlone(int width, int height)
        {
            Rect toast = WindowLayout.Toast(width, height);
            IReadOnlyDictionary<string, Rect> hud = UiLayout.Hud(width, height);
            Assert.IsTrue(toast.xMin >= 0f && toast.yMin >= 0f && toast.xMax <= width && toast.yMax <= height, "inside the screen " + toast);
            // 067 (P-60): the toast is at the top of the guide column (4, 28, 200, H − 134 − 9n) up.
            Rect column = hud[UiNames.HudGuide];
            Assert.GreaterOrEqual(toast.yMin, column.yMin, "in the guide column");
            Assert.LessOrEqual(toast.yMax, column.yMax, "in the guide column");
            Assert.AreEqual(column.xMin, toast.xMin, "in the guide column");
            Assert.LessOrEqual(toast.xMax, column.xMax, "in the guide column");
            // P-60 (review 057 R-22r, rewritten — was "not over the board area"): the safe area reaches the left column, so the toast
            // lies over the board; it passes clicks instead (ClickThrough — asserted on the live item below and in ClickRun).
            foreach (KeyValuePair<string, Rect> e in hud)
            {
                if (e.Key != UiNames.HudGuide) Assert.IsFalse(toast.Overlaps(e.Value), "not over " + e.Key);
            }

            int fontSize = UiZoom.FontPx(UiFont.Body, UiZoom.U(width, height));
            var skin = new UiSkin();
            GUIStyle style = skin.Get(UiItemKind.Panel, UiStyles.Toast, null, fontSize);   // the toast's panel style (GuideToastLayer, 067)
            fontSize = style.fontSize;   // 067: the toast text is the small size (7 up)
            Assert.IsTrue(style.wordWrap, "premise: the toast wraps its text");
            float textW = toast.width - style.padding.horizontal, textH = toast.height - style.padding.vertical;
            skin.Release();
            GameApp probe = AppRig.Boot();
            IReadOnlyList<Core.Content.GuideDef> guides = AppRig.Db(probe).Guides;
            Assert.AreEqual(12, guides.Count, "premise: G01..G12");
            foreach (Core.Content.GuideDef g in guides)
            {
                string formatted = KeyMap.Default().Format(g.Text);   // 059: the toast shows the text with {키:…} filled (default keys)
                Assert.LessOrEqual(WrappedHeight(formatted, textW, fontSize), textH, g.Id + " fits " + textW + "x" + textH + " at " + fontSize + " px");
            }
            GameApp.Shutdown();

            // The live toast item: the same rectangle, and no other shown item over it.
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(width, height);
            FakeClock(app);
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(15, 7);
            b.Hero("sparknut", 1, 2, 3);
            b.Item(4, 5, "glow_fruit");
            AppRig.Attach(app, b);
            WinRig.Key(app, GameKey.Space);
            _now = 0.5f;   // P-28: the toast fades in over 0.20 s
            WinRig.Idle(app);
            UiItem shown = Find(app, GuideToastLayer.Name);
            Assert.IsNotNull(shown, "premise: G02 shows");
            Assert.AreEqual(toast, shown.Rect);
            Assert.IsTrue(shown.ClickThrough, "the toast passes clicks to the board (P-60, F-021 AC-07)");
            Assert.IsFalse(app.Services.Ui.HitTest(toast.center), "the mouse over the toast reaches the board");
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it == null || !it.Visible || ReferenceEquals(it, shown) || it.Name == UiNames.ScreenGame) continue;
                Assert.IsFalse(it.Rect.Overlaps(toast), (it.Name ?? it.Kind.ToString()) + " " + it.Rect + " overlaps the toast");
            }
            GameApp.Shutdown();

            ClickOutcome with = ClickRun(width, height, true);
            ClickOutcome without = ClickRun(width, height, false);
            Assert.AreEqual(without.Hero, with.Hero, "Travel ends on the same cell");
            Assert.AreEqual(without.Now, with.Now, "at the same time");
            Assert.AreEqual(without.InfoOpen, with.InfoOpen);
            Assert.AreEqual(without.InfoCell, with.InfoCell, "the info panel shows the clicked cell");
            Assert.AreEqual(without.InfoText, with.InfoText);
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
            Assert.AreEqual(0f, toast.Alpha, 1e-4f, "P-28: the toast starts at alpha 0");
            _now = 0.1f;
            WinRig.Idle(app);
            Assert.AreEqual(0.75f, toast.Alpha, 0.02f, "P-28 AC-03: 0.10 s → 0.75 (OutQuad)");
            UiItem shown = Find(app, GuideToastLayer.Name);
            Assert.IsNotNull(shown);
            Assert.AreEqual(0.75f, shown.Alpha, 0.02f, "the drawn item carries the alpha");
            Assert.AreEqual(toast.TextOf("G01"), shown.Text);
            StringAssert.StartsWith("적을 보면", shown.Text, "guides.json text");
            _now = 5.9f;
            WinRig.Idle(app);
            Assert.AreEqual(toast.TextOf("G01"), Find(app, GuideToastLayer.Name).Text);
            Assert.AreEqual(0.75f, toast.Alpha, 0.02f, "P-28 AC-03: 5.90 s → 0.75 (InQuad out, inside the 6 s)");
            _now = 6.5f;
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
            StringAssert.Contains("91/" + boss.MaxHp, AllText(app));   // P-28 (062): "n/m" on the right
            float fill = bar.Fill;
            Assert.AreEqual(91f / boss.MaxHp, fill, 1e-4f);

            // bump the boss: hit, it shrinks; 91 → ≤ 90 → phase 2 (F-018 AC-02). Played in real time: a phase clip skipped by
            // FinishAll has no red blink (P-22 "건너뛴 클립").
            app.ProcessFrame(InputFrame.Key(GameKey.Up), 0f);
            for (int i = 0; i < 240 && app.Services.Player.Blocking; i++) app.ProcessFrame(InputFrame.None, 1f / 60f);
            app.Services.Ui.Refresh();
            Assert.Less(boss.Hp, 91);
            bar = Find(app, BossBarLayer.Name);
            Assert.Less(bar.Fill, fill, "shrinks with the damage");
            Assert.AreEqual(2, boss.BossPhase, "premise: phase 2 at HP ≤ 90");
            Assert.AreEqual(UiStyles.BarFrameDanger, bar.Style, "the phase-2 blink (P-28: on 0.2 s)");
            bool logged = false;
            foreach (LogLine l in s.World.Log.Lines) logged |= l.Text.Contains("둔덕어미");
            Assert.IsTrue(logged, "and the log");
            _now = 0.3f;
            WinRig.Idle(app);
            Assert.AreEqual(UiStyles.BarFrame, Find(app, BossBarLayer.Name).Style, "P-28 AC-02: off at 0.3 s");
            _now = 0.9f;
            WinRig.Idle(app);
            Assert.AreEqual(UiStyles.BarFrameDanger, Find(app, BossBarLayer.Name).Style, "the third blink (0.8–1.0 s)");
            _now = 1.5f;
            WinRig.Idle(app);
            Assert.AreEqual(UiStyles.BarFrame, Find(app, BossBarLayer.Name).Style, "short (≤ 1.5 s): back to the plain frame");
            Assert.IsNull(app.Services.Ui.Find("hud-boss-phase"), "P-28: no phase text label (the P-22 banner replaces it)");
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
