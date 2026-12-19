using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;
using CursorMode = SpiritDepths.Runtime.UI.CursorMode;   // CODING_CONVENTION §3: UnityEngine also has a CursorMode

namespace SpiritDepths.Tests.PlayMode.Windows
{
    /// <summary>
    /// SPIRITDEPTHS-067 window acceptance criteria: modal chrome and outside clicks (P-51 AC-01..04), the bag grid (P-56 AC-01), the info
    /// panel's "클릭하면" line (P-58 AC-01..03), the pixel cursor ids (P-59 AC-01/02), the floor tooltip and the click-through guide
    /// column (P-60 AC-07), the settings sound preview (P-62) and the skill info / long press of F-027 AC-13. 1280×720 (U 2).
    /// </summary>
    public class PixelWindowTests
    {
        private const int W = 1280, H = 720, U = 2;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static GameApp Boot()
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(W, H);
            return app;
        }

        private static UiItem Find(GameApp app, string name) => WinRig.Find(app, name);

        private static InputFrame Mouse(Vector2 p, bool down = false, bool held = false, bool up = false, bool right = false) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, p, null, down, held || down, up, null, null, right, 0f, down || right);

        /// <summary>A full left click at <paramref name="p"/>: the press frame, then the release frame.</summary>
        private static void ClickAt(GameApp app, Vector2 p)
        {
            app.ProcessFrame(Mouse(p, down: true), 0f);
            app.ProcessFrame(Mouse(p, up: true), 0f);
        }

        private static T Layer<T>(GameApp app) where T : class, IUiLayer
        {
            foreach (IUiLayer l in app.Services.Ui.Layers)
            {
                if (l is T t) return t;
            }
            return null;
        }

        private static ScenarioBuilder BagRoom(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(8, 5);
            b.Hero("sparknut", 1, 2, 2);
            b.Bag("dew_heal", 2);
            b.Bag("glow_fruit", 1);
            return b;
        }

        private static void AssertRulesUnchanged(GameSession played, ScenarioBuilder bare, params Command[] commands)
        {
            GameSession core = bare.Build();
            foreach (Command c in commands)
            {
                core.Submit(c);
                if (core.State == SessionState.AutoActive) core.RunAuto();
            }
            Assert.AreEqual(core.Fingerprint(), played.Fingerprint(), "the presentation did not change the rules");
        }

        private static string Hex(Color32 c) => c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2") + c.a.ToString("X2");

        // ------------------------------------------------------------------ P-51

        /// <summary>P-51 AC-01: the open bag has a full-screen scrim (style Scrim, #000000 α0.5) and a 2 up shadow under its frame; a
        /// click outside the frame closes it like I / Esc; a click inside does not.</summary>
        [Test]
        public void P51_AC01_TheBagHasAScrimAndAnOutsideClickClosesIt()
        {
            GameApp app = Boot();
            AppRig.Attach(app, BagRoom(AppRig.Db(app)));
            WinRig.Key(app, GameKey.I);
            var bag = (WindowBase)app.Services.Windows.Get(WindowId.Bag);
            Assert.IsTrue(bag.IsOpen);
            UiItem scrim = Find(app, UiNames.WindowScrim);
            Assert.IsNotNull(scrim);
            Assert.AreEqual(new Rect(0, 0, W, H), scrim.Rect, "the whole screen");
            Assert.AreEqual(UiStyles.Scrim, scrim.Style);
            Assert.AreEqual(128, UiPalette.Scrim.a, "#000000 α0.5");
            Assert.AreEqual(0, UiPalette.Scrim.r);
            Assert.IsTrue(bag.FrameRect.HasValue);
            Rect frame = bag.FrameRect.Value;
            UiItem shadow = Find(app, UiNames.WindowShadow);
            Assert.AreEqual(new Rect(frame.x + 2 * U, frame.y + 2 * U, frame.width, frame.height), shadow.Rect, "2 up right and down");
            Assert.IsTrue(app.Services.Ui.HitTest(new Vector2(4, 4)), "the scrim blocks the board");

            ClickAt(app, frame.center);
            Assert.IsTrue(bag.IsOpen, "a click inside keeps it");
            int closes = app.Services.Sound.PlayCount(UiSounds.Close);
            ClickAt(app, new Vector2(frame.xMax + 20, frame.yMax + 20));
            Assert.IsFalse(bag.IsOpen, "the outside click is the bag's Esc");
            Assert.AreEqual(closes + 1, app.Services.Sound.PlayCount(UiSounds.Close), "sfx_ui_close as with Esc");
            Assert.IsNull(Find(app, UiNames.WindowScrim));
            Assert.AreEqual(0, AppRig.Commands(app), "the click went to no board cell");

            WinRig.Key(app, GameKey.I);
            app.ProcessFrame(Mouse(new Vector2(4, 4), down: true), 0f);
            app.ProcessFrame(Mouse(frame.center, up: true), 0f);
            Assert.IsTrue(bag.IsOpen, "pressed outside, released inside: no outside click");
        }

        /// <summary>
        /// 068 (review 067 W-1, review 068 R-8): the bare left release reaches the modal from <c>InputRouter.HandleWindows</c> under the
        /// router's own rules. (a) A press inside the bag frame and a release outside it is no outside click — the bag stays open, and the
        /// release reaches no board cell. (b) A release on a frame the fader blocks (alpha ≥ 0.5, step 3b) is dropped like any blocked
        /// input — the bag stays open, though its press went down outside.
        /// </summary>
        [Test]
        public void W1_InsideToOutsideIsNoEscAndABlockedReleaseIsDropped()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, BagRoom(AppRig.Db(app)));
            WinRig.Key(app, GameKey.I);
            var bag = (WindowBase)app.Services.Windows.Get(WindowId.Bag);
            Assert.IsTrue(bag.IsOpen, "premise: the bag is open");
            Rect frame = bag.FrameRect.Value;
            var outside = new Vector2(frame.xMax + 20, frame.yMax + 20);

            // (a) inside → outside
            app.ProcessFrame(Mouse(frame.center, down: true), 0f);
            app.ProcessFrame(Mouse(outside, up: true), 0f);
            Assert.IsTrue(bag.IsOpen, "(a) pressed inside, released outside: no Esc");

            // control: the same release after an outside press closes it (the release does reach the window)
            app.ProcessFrame(Mouse(outside, down: true), 0f);
            app.ProcessFrame(Mouse(outside, up: true), 0f);
            Assert.IsFalse(bag.IsOpen, "premise: an outside click closes the bag");

            // (b) outside press, then the release on a fader-blocked frame
            WinRig.Key(app, GameKey.I);
            Assert.IsTrue(bag.IsOpen, "premise: open again");
            app.ProcessFrame(Mouse(outside, down: true), 0f);
            app.Services.Fader.SetBlack();
            Assert.IsTrue(app.Services.Router.UiBlocked, "premise: the fader blocks input");
            app.ProcessFrame(Mouse(outside, up: true), 0f);
            Assert.IsTrue(bag.IsOpen, "(b) a blocked release is dropped: the bag stays open");
            app.Services.Fader.Clear();
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.IsTrue(bag.IsOpen, "and it stays open after the block");
            Assert.AreEqual(0, AppRig.Commands(app), "no click reached the board");
            AssertRulesUnchanged(s, BagRoom(AppRig.Db(app)));
        }

        /// <summary>
        /// 068 (review 068 R-8 c): after the run ended (IC-21d 3c) a session's open modal gets <b>only</b> the bare release — a press and
        /// keys are dropped. The bag is open and its outside press went down while the run was on; the run ends (a burn tick, sent straight
        /// to the host); the bare outside release then closes it like Esc. Opened again, a full outside click and Esc are both dropped.
        /// </summary>
        [Test]
        public void W1_AfterTheRunEndedAModalGetsOnlyTheBareRelease()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(7, 5);
            b.Hero("puddlit", 1, 3, 3).Hp(1).Status("burn", 3);
            b.Bag("dew_heal", 1);
            GameSession s = AppRig.Attach(app, b);
            WinRig.Key(app, GameKey.I);
            var bag = (WindowBase)app.Services.Windows.Get(WindowId.Bag);
            Assert.IsTrue(bag.IsOpen, "premise: the bag is open");
            Rect frame = bag.FrameRect.Value;
            var outside = new Vector2(frame.xMax + 20, frame.yMax + 20);

            app.ProcessFrame(Mouse(outside, down: true), 0f);
            app.Services.Host.Submit(Command.Wait());
            Assert.AreEqual(SessionState.RunEnded, s.State, "premise: the burn tick ended the run");
            Assert.IsTrue(app.Services.Router.RunEndLocked, "premise: step 3c gates the input");
            Assert.IsTrue(bag.IsOpen, "premise: the bag is still open");
            app.ProcessFrame(Mouse(outside, up: true), 0f);
            Assert.IsFalse(bag.IsOpen, "the bare release still reaches the modal: closed like Esc");

            app.Services.Windows.Open(WindowId.Bag);
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.IsTrue(bag.IsOpen, "premise: the bag opens again (WindowHost.Open, a test path)");
            app.ProcessFrame(Mouse(outside, down: true), 0f);
            app.ProcessFrame(Mouse(outside, up: true), 0f);
            Assert.IsTrue(bag.IsOpen, "the run ended: a full outside click (its press dropped) does not close it");
            app.ProcessFrame(InputFrame.Key(GameKey.Escape), 0f);
            Assert.IsTrue(bag.IsOpen, "the run ended: Esc is dropped too");
        }

        /// <summary>P-51 AC-02: the learn choice (Esc does not close it) stays open after an outside click.</summary>
        [Test]
        public void P51_AC02_AnOutsideClickKeepsTheLearnChoice()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 5);
            PutSpec hero = b.Hero("hearthtail", 8, 2, 2).Moves("spark_flick", "cinder_nip", "hearth_glow");
            GameSession s = AppRig.Attach(app, b);
            app.Services.Player.Enqueue(s.Testing.GiveExp(hero.Id, 45));
            WinRig.Idle(app);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, s.State, "premise: the learn choice");
            Assert.IsNotNull(Find(app, LearnChoiceWindow.PanelName));
            ClickAt(app, new Vector2(6, 6));
            Assert.IsNotNull(Find(app, LearnChoiceWindow.PanelName), "still open");
            Assert.AreEqual(SessionState.AwaitingLearnChoice, s.State);
            Assert.AreEqual(0, AppRig.Commands(app), "the outside click sent nothing");
            var bare = new ScenarioBuilder(AppRig.Db(app));   // review 067 W-5: CODING_CONVENTION §4 rules-unchanged check
            bare.RoomKnown(8, 5);
            PutSpec h2 = bare.Hero("hearthtail", 8, 2, 2).Moves("spark_flick", "cinder_nip", "hearth_glow");
            GameSession core = bare.Build();
            core.Testing.GiveExp(h2.Id, 45);
            Assert.AreEqual(core.Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>
        /// P-51 AC-03 (AD-78 CPU compose): the bag's frame is drawn with the window chrome — composing that piece 9-slice into the frame
        /// rectangle gives #1F1B2A (alpha 1) inside and #FFF4C8 at the top-left light seed's centre. First with the <b>shipped art</b>
        /// (070's <c>ui_frame_window</c>, which the app's SpriteBank loads — its rounded corner pixel is clear, unlike the fallback's
        /// opaque #463B2C bevel), then with the ui_chrome set stripped (the skin given an empty bank) — the code-drawn fallback, which
        /// the AC also asks to pass (087, review 070 W-3).
        /// </summary>
        [Test]
        public void P51_AC03_TheBagFrameComposesToTheWindowFillAndSeed()
        {
            GameApp app = Boot();
            AppRig.Attach(app, BagRoom(AppRig.Db(app)));
            WinRig.Key(app, GameKey.I);
            var bag = (WindowBase)app.Services.Windows.Get(WindowId.Bag);
            Rect frame = bag.FrameRect.Value;
            UiItem panel = null;
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it != null && it.Kind == UiItemKind.Panel && it.Rect == frame && it.Name != null) panel = it;
            }
            Assert.IsNotNull(panel, "the frame panel");
            var skin = app.Services.Ui.Skin as UiSkin;
            Assert.IsNotNull(skin);
            GUIStyle style = skin.Get(UiItemKind.Panel, panel.Style, null, app.Services.Ui.FontSize);
            Assert.AreSame(skin.TextureNamed("window@" + U), style.normal.background, "the window chrome piece ×U");
            Assert.AreEqual(5 * U, style.border.left, "9-slice border = 5 up");
            int w = Mathf.RoundToInt(frame.width), h = Mathf.RoundToInt(frame.height);
            // review 067 F-13: compose the texture the skin really draws (its background with its border), not the colour table
            Texture2D bg = style.normal.background;
            Color32[] drawn = UiChrome.FlipRows(bg.GetPixels32(), bg.width);
            Assert.AreEqual(UiChrome.Size(ChromePiece.Window) * U, bg.width);
            Color32[] px = NineSlice.Compose(drawn, bg.width, style.border.left, 1, w, h);
            Assert.IsTrue(app.Services.Sprites.Has("ui_frame_window"), "premise: the shipped art has the window piece");
            Assert.AreEqual(0, px[0].a, "the shipped art's clear corner (the fallback's corner is the opaque #463B2C bevel)");
            Assert.AreEqual("1F1B2AFF", Hex(px[(h / 2) * w + w / 2]), "fill");
            Assert.AreEqual("FFF4C8FF", Hex(px[(2 * U) * w + 2 * U]), "top-left seed centre");

            // the same frame with the ui_chrome set stripped: the code-drawn fallback passes too
            var empty = new SpriteBank(null);
            try
            {
                Assert.IsFalse(empty.Has("ui_frame_window"), "premise: no chrome art");
                skin.Art = empty;
                style = skin.Get(UiItemKind.Panel, panel.Style, null, app.Services.Ui.FontSize);
                bg = style.normal.background;
                Assert.AreEqual(UiChrome.Size(ChromePiece.Window) * U, bg.width);
                px = NineSlice.Compose(UiChrome.FlipRows(bg.GetPixels32(), bg.width), bg.width, style.border.left, 1, w, h);
                Assert.AreEqual("463B2CFF", Hex(px[0]), "the fallback's outer bevel");
                Assert.AreEqual("1F1B2AFF", Hex(px[(h / 2) * w + w / 2]), "fallback fill");
                Assert.AreEqual("FFF4C8FF", Hex(px[(2 * U) * w + 2 * U]), "fallback top-left seed centre");
            }
            finally
            {
                skin.Art = app.Services.Sprites;
                empty.Destroy();
            }
        }

        /// <summary>P-51 AC-04: a pressed button keeps its pressed look for 0.10 s after the press.</summary>
        [Test]
        public void P51_AC04_APressedButtonLooksPressedFor100Ms()
        {
            GameApp app = Boot();
            AppRig.Attach(app, BagRoom(AppRig.Db(app)));
            UiRoot ui = app.Services.Ui;
            Assert.IsTrue(ui.Click(UiNames.HudBtnBag));
            Assert.IsTrue(ui.ShowsPressed(Find(app, UiNames.HudBtnBag)));
            app.ProcessFrame(InputFrame.None, 0.09f);
            Assert.IsTrue(ui.ShowsPressed(Find(app, UiNames.HudBtnBag)), "0.09 s");
            app.ProcessFrame(InputFrame.None, 0.02f);
            Assert.IsFalse(ui.ShowsPressed(Find(app, UiNames.HudBtnBag)), "0.11 s");
            Assert.AreEqual(0.10f, UiRoot.PressedLookSeconds);
        }

        // ------------------------------------------------------------------ P-56

        /// <summary>P-56 AC-01: the bag has 16 slots of 24U × 24U px with a 1 up gap; a slot's tooltip is the item name; the selected slot
        /// has the selected style; a slot click is <c>sfx_ui_soft</c>; a stack of 2 shows a pixel count.</summary>
        [Test]
        public void P56_AC01_SixteenSlotsOf24Up()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, BagRoom(AppRig.Db(app)));
            WinRig.Key(app, GameKey.I);
            for (int i = 0; i < 16; i++)
            {
                UiItem slot = Find(app, BagWindow.SlotName(i));
                Assert.IsNotNull(slot, "slot " + i);
                Assert.AreEqual(24f * U, slot.Rect.width, "slot " + i);
                Assert.AreEqual(24f * U, slot.Rect.height);
            }
            Assert.IsNull(Find(app, BagWindow.SlotName(16)));
            Assert.AreEqual(25f * U, Find(app, BagWindow.SlotName(1)).Rect.x - Find(app, BagWindow.SlotName(0)).Rect.x, "24 + 1 up gap");
            int dew = WinRig.SlotOf(s.World, "dew_heal");
            Assert.IsNotNull(Find(app, BagWindow.SlotName(dew)).Tooltip, "the item name tooltip");
            UiItem count = Find(app, BagWindow.CountName(dew));
            Assert.AreEqual("2", count.Text);
            Assert.IsTrue(app.Services.PixelText.Owns(count.Sprite), "a pixel number");
            int soft = app.Services.Sound.PlayCount(UiSounds.Soft);
            int fruit = WinRig.SlotOf(s.World, "glow_fruit");
            WinRig.Click(app, BagWindow.SlotName(fruit));
            Assert.AreEqual(soft + 1, app.Services.Sound.PlayCount(UiSounds.Soft), "a slot click is soft");
        }

        // ------------------------------------------------------------------ P-58

        private static ScenarioBuilder Ac14(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Wild, 6, 2).Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        private static InfoPanel Info(GameApp app) => (InfoPanel)app.Services.Windows.Get(WindowId.Info);

        private static string LineAt(GameApp app, Pos cell)
        {
            WinRig.Frame(app, InputFrame.RightClickAt(cell));
            InfoPanel p = Info(app);
            string line = p.IsOpen ? p.ClickAction : "(closed)";
            WinRig.Key(app, GameKey.Escape);
            return line;
        }

        /// <summary>
        /// P-58 AC-01 / F-028 AC-20: the right-click panel's top line is the left-click action of that cell — far wild "가서 공격하기",
        /// empty neighbour "이동하기", far floor "여기로 가기", adjacent wild "공격하기"; the prefix is #A9A3B8, the action #FFE9A8.
        /// AC-02: the hero's own cell (nothing to do) and a wall have no line, icon or rule.
        /// </summary>
        [Test]
        public void P58_AC01_AC02_TheClickLineOfEachCell()
        {
            GameApp app = Boot();
            AppRig.Attach(app, Ac14(AppRig.Db(app)));
            Assert.AreEqual(ClickLine.ApproachAttack, LineAt(app, new Pos(6, 2)));
            Assert.AreEqual(ClickLine.Move, LineAt(app, new Pos(2, 2)));
            Assert.AreEqual(ClickLine.Travel, LineAt(app, new Pos(8, 2)));

            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(6, 2)));
            UiItem prefix = Find(app, InfoPanel.ClickPrefixName), action = Find(app, InfoPanel.ClickActionName);
            Assert.AreEqual(ClickLine.Prefix, prefix.Text);
            Assert.AreEqual("A9A3B8FF", Hex(prefix.TextColor.Value));
            Assert.AreEqual(ClickLine.ApproachAttack, action.Text);
            Assert.AreEqual("FFE9A8FF", Hex(action.TextColor.Value));
            Assert.IsNotNull(Find(app, InfoPanel.ClickIconName));
            Assert.IsNotNull(Find(app, InfoPanel.ClickRuleName));
            WinRig.Key(app, GameKey.Escape);

            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(1, 2)));
            Assert.IsTrue(Info(app).IsOpen, "premise: the own cell's panel");
            Assert.IsNull(Info(app).ClickAction);
            Assert.IsNull(Find(app, InfoPanel.ClickPrefixName), "no line");
            Assert.IsNull(Find(app, InfoPanel.ClickIconName), "no icon");
            Assert.IsNull(Find(app, InfoPanel.ClickRuleName), "no rule");
            WinRig.Key(app, GameKey.Escape);
            string wall = LineAt(app, new Pos(0, 2));
            Assert.IsTrue(wall == null || wall == "(closed)", "a wall: no line (" + wall + ")");
        }

        /// <summary>
        /// F-028 AC-20 / P-58 AC-01, the rows the first test does not cover (review 067 F-14 a), with no wild in sight: the own cell's
        /// item "줍기", an adjacent ally "자리 바꾸기", an adjacent item "가서 줍기", a far item "가서 줍기", far stairs "가서 내려가기".
        /// </summary>
        [Test]
        public void P58_AC01_TheRowsWithoutAVisibleWild()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Ally, 1, 1);
            b.Item(1, 2, "dew_heal");
            b.Item(2, 2, "glow_fruit");
            b.Item(5, 2, "glow_fruit");
            b.Stairs(8, 2);
            GameSession s = AppRig.Attach(app, b);
            Assert.AreEqual(0, StepAlerts.VisibleWilds(s.World).Count, "premise: no wild in sight");
            Assert.AreEqual(ClickLine.PickUp, LineAt(app, new Pos(1, 2)), "own cell item");
            Assert.AreEqual(ClickLine.Swap, LineAt(app, new Pos(1, 1)), "adjacent ally");
            Assert.AreEqual(ClickLine.GoPickUp, LineAt(app, new Pos(2, 2)), "adjacent item, no wild in sight");
            Assert.AreEqual(ClickLine.GoPickUp, LineAt(app, new Pos(5, 2)), "far item");
            Assert.AreEqual(ClickLine.TravelDescend, LineAt(app, new Pos(8, 2)), "far stairs");
            Assert.AreEqual(0, AppRig.Commands(app));
        }

        /// <summary>
        /// F-028 AC-20 / P-58 AC-01 (review 067 F-14 a), with a wild in sight: the own cell's stairs "내려가기", an adjacent wild
        /// "공격하기", an adjacent item "이동하기" (no pick-up by stepping, R-031 ① c), a far item still "가서 줍기".
        /// </summary>
        [Test]
        public void P58_AC01_TheRowsWithAVisibleWild()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 3);
            b.Stairs(1, 2);
            b.Hero("sparknut", 1, 1, 2);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Sleeping).Next(100);
            b.Item(2, 2, "glow_fruit");
            b.Item(6, 2, "glow_fruit");
            GameSession s = AppRig.Attach(app, b);
            Assert.AreEqual(1, StepAlerts.VisibleWilds(s.World).Count, "premise: a wild in sight");
            Assert.AreEqual(ClickLine.Descend, LineAt(app, new Pos(1, 2)), "own cell stairs");
            Assert.AreEqual(ClickLine.Attack, LineAt(app, new Pos(2, 1)), "adjacent wild");
            Assert.AreEqual(ClickLine.Move, LineAt(app, new Pos(2, 2)), "adjacent item with a wild in sight");
            Assert.AreEqual(ClickLine.GoPickUp, LineAt(app, new Pos(6, 2)), "far item even with a wild in sight");
            Assert.AreEqual(0, AppRig.Commands(app));
        }

        /// <summary>
        /// Review 067 W-4: an unseen remembered cell is judged by what the party remembers — an item lying there unseen (never remembered)
        /// gives "여기로 가기", not "가서 줍기" (no hidden state leaks); the board and the info panel agree.
        /// </summary>
        [Test]
        public void W4_AnUnseenCellUsesTheRememberedItem()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Item(18, 1, "glow_fruit");
            GameSession s = AppRig.Attach(app, b);
            var far = new Pos(18, 1);
            Assert.IsFalse(s.World.IsPartyVisible(far), "premise: out of sight");
            Assert.IsTrue(s.World.Floor.IsRemembered(far), "premise: a remembered cell");
            Assert.IsNull(s.World.Floor.RememberedTopItem[s.World.Floor.Grid.Index(far)], "premise: the item was never seen");
            Assert.IsNotNull(s.World.Floor.PileAt(far), "premise: but it lies there");
            Assert.AreEqual(ClickLine.Travel, LineAt(app, far), "what the party knows: an empty cell");
        }

        /// <summary>Review 067 F-16 d (P-50): the info panel's "클릭하면" line items sit on the U grid (x, y, width, height multiples of U).</summary>
        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        public void F16_TheClickLineIsOnTheUGrid(int w, int h)
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(w, h);
            AppRig.Attach(app, Ac14(AppRig.Db(app)));
            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(6, 2)));
            int u = UiZoom.U(w, h);
            foreach (string name in new[] { InfoPanel.ClickPrefixName, InfoPanel.ClickActionName, InfoPanel.ClickRuleName, InfoPanel.PanelName })
            {
                Rect r = Find(app, name).Rect;
                foreach (float v in new[] { r.x, r.y, r.width, r.height })
                    Assert.AreEqual(0f, Mathf.Abs(v / u - Mathf.Round(v / u)), 1e-3f, name + " " + r + " on the " + u + " px grid");
            }
            Assert.Greater(Find(app, InfoPanel.ClickActionName).Rect.x, Find(app, InfoPanel.ClickPrefixName).Rect.x);
            // the measured prefix width (font dependent) is rounded up to whole up before it places the action
            Assert.AreEqual(62, InfoPanel.OnGrid(61, 2));
            Assert.AreEqual(64, InfoPanel.OnGrid(64, 2));
            Assert.AreEqual(99, InfoPanel.OnGrid(97, 3));
            Assert.AreEqual(5, InfoPanel.OnGrid(5, 0));
        }

        /// <summary>P-58 AC-03: the line is fixed while the panel is open; after the wild became adjacent, reopening says "공격하기".</summary>
        [Test]
        public void P58_AC03_TheLineIsTakenWhenThePanelOpens()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db, out PutSpec w)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 3);
                b.Hero("sparknut", 1, 1, 2);
                w = b.Put("clodpup", 1, Side.Wild, 4, 2).Ai(WildAiState.Sleeping).Next(100);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app), out PutSpec wild));
            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(4, 2)));
            Assert.AreEqual(ClickLine.ApproachAttack, Info(app).ClickAction);
            WinRig.Idle(app);
            WinRig.Idle(app);
            Assert.AreEqual(ClickLine.ApproachAttack, Find(app, InfoPanel.ClickActionName).Text, "unchanged while open");
            WinRig.Key(app, GameKey.Escape);
            WinRig.Key(app, GameKey.D);
            WinRig.Key(app, GameKey.D);
            app.Services.Player.FinishAll();
            WinRig.Idle(app);
            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos, "premise: next to the wild");
            WinRig.Frame(app, InputFrame.RightClickAt(new Pos(4, 2)));
            Assert.AreEqual(ClickLine.Attack, Info(app).ClickAction, "reopened: 공격하기");
            WinRig.Key(app, GameKey.Escape);
            GameSession bare = Scenario(AppRig.Db(app), out _).Build();
            bare.Submit(Command.Move(Dir.E, true));
            bare.Submit(Command.Move(Dir.E, true));
            Assert.AreEqual(bare.Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }

        // ------------------------------------------------------------------ P-59

        /// <summary>P-59 AC-01: entering the aim mode → cursor id <c>cursor_aim</c>; leaving it → <c>cursor_point</c>.</summary>
        [Test]
        public void P59_AC01_TheAimCursor()
        {
            GameApp app = Boot();
            AppRig.Attach(app, Ac14(AppRig.Db(app)));
            CursorSprites cur = app.Services.PixelCursor;
            Assert.IsNotNull(cur);
            WinRig.Idle(app);
            Assert.AreEqual(CursorSprites.Point, cur.CurrentId);
            WinRig.Key(app, GameKey.Alpha1);
            Assert.AreEqual(CursorMode.Aim, WinRig.Ctx(app).Cursor.Mode, "premise: aiming");
            Assert.AreEqual(CursorSprites.Aim, cur.CurrentId);
            WinRig.Key(app, GameKey.Escape);
            Assert.AreEqual(CursorSprites.Point, cur.CurrentId);
            Assert.AreEqual(new Vector2Int(5, 5), CursorSprites.HotspotOf(CursorSprites.Aim));
            Assert.AreEqual(new Vector2Int(1, 1), CursorSprites.HotspotOf(CursorSprites.Point));
            Assert.AreEqual(new Vector2Int(6, 6), CursorSprites.HotspotOf(CursorSprites.Grab));
        }

        /// <summary>P-59 AC-02: over an adjacent visible wild and over a visible wild 3 cells away the id is <c>cursor_attack</c>; over an
        /// empty floor cell <c>cursor_point</c>.</summary>
        [Test]
        public void P59_AC02_TheAttackCursorOverVisibleWilds()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Sleeping).Next(100);
            b.Put("clodpup", 1, Side.Wild, 4, 2).Ai(WildAiState.Sleeping).Next(100);
            AppRig.Attach(app, b);
            CursorSprites cur = app.Services.PixelCursor;
            WinRig.Frame(app, InputFrame.Hover(new Pos(2, 1)));
            Assert.AreEqual(CursorSprites.Attack, cur.CurrentId, "adjacent wild");
            WinRig.Frame(app, InputFrame.Hover(new Pos(4, 2)));
            Assert.AreEqual(CursorSprites.Attack, cur.CurrentId, "a wild 3 away");
            WinRig.Frame(app, InputFrame.Hover(new Pos(6, 1)));
            Assert.AreEqual(CursorSprites.Point, cur.CurrentId, "empty floor");
            Assert.AreEqual(new Vector2Int(5, 5), CursorSprites.HotspotOf(CursorSprites.Attack));
        }

        // ------------------------------------------------------------------ P-60 AC-07

        /// <summary>P-60 AC-07: hovering the floor mark 0.5 s → the §16.7 floor line ("{region} {N}층"); while a guide toast shows, the
        /// guide column takes no clicks (HitTest false → the board gets the cell, F-021 AC-07).</summary>
        [Test]
        public void P60_AC07_TheFloorTooltipAndAClickThroughGuideColumn()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 5);
            b.Floor(3);
            b.Hero("sparknut", 1, 2, 2);
            b.Put("clodpup", 1, Side.Wild, 7, 3).Ai(WildAiState.Sleeping).Next(100);
            b.Item(5, 1, "glow_fruit");
            GameSession s = AppRig.Attach(app, b);
            string expected = HudTexts.FloorTip(s.World);
            StringAssert.Contains("3층", expected);
            if (s.World.Floor.RegionId != null && s.World.Content.TryGetRegion(s.World.Floor.RegionId, out RegionDef region))
                Assert.AreEqual(region.Name + " 3층", expected);
            TooltipLayer tip = Layer<TooltipLayer>(app);
            Vector2 floor = UiLayout.Hud(W, H)[UiNames.HudFloor].center;
            app.ProcessFrame(Mouse(floor), 0f);
            app.ProcessFrame(Mouse(floor), 0.6f);
            Assert.AreEqual(expected, tip.Shown);

            WinRig.Key(app, GameKey.Space);   // a wild and an item come into view → a guide
            app.ProcessFrame(InputFrame.None, 0.3f);
            UiItem toast = Find(app, GuideToastLayer.Name);
            Assert.IsNotNull(toast, "premise: a guide shows");
            Rect col = UiLayout.Hud(W, H)[UiNames.HudGuide];
            Assert.IsTrue(col.Contains(toast.Rect.center), "in the guide column");
            Assert.IsFalse(app.Services.Ui.HitTest(toast.Rect.center), "clicks pass to the board");

            // review 067 F-14 b: a board click while the toast shows sends the same command as without it (F-021 AC-07)
            app.Services.Player.FinishAll();
            WinRig.Idle(app);
            Assert.IsNotNull(Find(app, GuideToastLayer.Name), "premise: the toast still shows");
            var cell = new Pos(3, 2);
            Command expectedCommand = InputMapper.ClickCommand(s.World, s.World.Hero.Pos, cell);
            Assert.IsNotNull(expectedCommand, "premise: the cell has a click command");
            int before = AppRig.Commands(app);
            AppRig.ClickCell(app, cell);
            AppRig.Settle(app);
            Assert.AreEqual(before + 1, AppRig.Commands(app), "the click went to the board");
            Assert.AreEqual(expectedCommand.ToString(), app.Services.Router.LastIssued.ToString(), "the same command as without the toast");
            var bare = new ScenarioBuilder(AppRig.Db(app));   // W-5: the rules-unchanged check
            bare.RoomKnown(9, 5);
            bare.Floor(3);
            bare.Hero("sparknut", 1, 2, 2);
            bare.Put("clodpup", 1, Side.Wild, 7, 3).Ai(WildAiState.Sleeping).Next(100);
            bare.Item(5, 1, "glow_fruit");
            AssertRulesUnchanged(s, bare, Command.Wait(), expectedCommand);
        }

        /// <summary>P-60 AC-07 / CONTENT §16.7 (review 067 F-14 b): on floor 7 the floor mark's tooltip is "가마 광맥 7층".</summary>
        [Test]
        public void P60_AC07_TheFloorSevenTooltip()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 5);
            b.Floor(7);
            b.Hero("sparknut", 1, 2, 2);
            AppRig.Attach(app, b);
            TooltipLayer tip = Layer<TooltipLayer>(app);
            Vector2 floor = UiLayout.Hud(W, H)[UiNames.HudFloor].center;
            app.ProcessFrame(Mouse(floor), 0f);
            app.ProcessFrame(Mouse(floor), 0.6f);
            Assert.AreEqual("가마 광맥 7층", tip.Shown);
            Assert.AreEqual("7", Find(app, UiNames.HudFloorNumber).Text);
        }

        // ------------------------------------------------------------------ P-62

        /// <summary>P-62: the sfx volume +/− plays one <c>sfx_ui_soft</c> at the new volume (the preview), no extra press sound.</summary>
        [Test]
        public void P62_TheSfxVolumeButtonsPreviewOnce()
        {
            GameApp app = Boot();
            AppRig.Attach(app, BagRoom(AppRig.Db(app)));
            app.Services.Windows.Open(WindowId.Settings);
            WinRig.Idle(app);
            int soft = app.Services.Sound.PlayCount(UiSounds.Soft), click = app.Services.Sound.PlayCount(UiSounds.Click);
            Assert.AreEqual(string.Empty, Find(app, SettingsWindow.BtnSfxDown).Sound, "the −/+ buttons have no press sound of their own");
            Assert.AreEqual(string.Empty, Find(app, SettingsWindow.BtnSfxUp).Sound);
            Assert.AreEqual(UiSounds.Soft, Find(app, SettingsWindow.BtnBgmDown).Sound, "premise: other volume buttons keep theirs");
            Assert.IsTrue(app.Services.Ui.Click(SettingsWindow.BtnSfxDown));
            Assert.AreEqual(soft + 1, app.Services.Sound.PlayCount(UiSounds.Soft), "one preview");
            Assert.AreEqual(click, app.Services.Sound.PlayCount(UiSounds.Click));
        }

        /// <summary>The last request of <paramref name="id"/>.</summary>
        private static SfxRequest LastRequest(GameApp app, string id)
        {
            IReadOnlyList<SfxRequest> all = app.Services.Sound.Requests;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (all[i].Id == id) return all[i];
            }
            Assert.Fail("no " + id + " request");
            return default;
        }

        /// <summary>
        /// P-62 (review 067 F-7): ← / → on the effects volume row play exactly one <c>sfx_ui_soft</c> each, already at the new volume —
        /// the gains of two previews (70 then 60) are in the ratio (70 / 60)² of the volume curve, not (80 / 70)².
        /// </summary>
        [Test]
        public void P62_TheSfxRowKeysPreviewOnceAtTheNewVolume()
        {
            GameApp app = Boot();
            AppRig.Attach(app, BagRoom(AppRig.Db(app)));
            SettingsWindow settings = WinRig.Ctx(app).Settings;
            settings.Open(null);
            WinRig.Idle(app);
            WinRig.Key(app, GameKey.Down);
            Assert.AreEqual(SettingsWindow.RowSfx, settings.Selected, "premise: the effects row");
            Assert.AreEqual(80, app.Services.Sound.SfxVolume, "premise: the default volume");
            app.Services.Sound.Tick(0.1f);   // past the same-id filter of earlier sounds
            int soft = app.Services.Sound.PlayCount(UiSounds.Soft);
            WinRig.Key(app, GameKey.Left);
            Assert.AreEqual(70, app.Services.Sound.SfxVolume);
            Assert.AreEqual(soft + 1, app.Services.Sound.PlayCount(UiSounds.Soft), "← : one preview");
            float g70 = LastRequest(app, UiSounds.Soft).Gain;
            app.Services.Sound.Tick(0.1f);
            WinRig.Key(app, GameKey.Left);
            Assert.AreEqual(60, app.Services.Sound.SfxVolume);
            Assert.AreEqual(soft + 2, app.Services.Sound.PlayCount(UiSounds.Soft), "← again: one more");
            float g60 = LastRequest(app, UiSounds.Soft).Gain;
            Assert.Greater(g60, 0f, "premise: the soft sound has a recipe");
            Assert.AreEqual(70f * 70f / (60f * 60f), g70 / g60, 1e-3f, "each preview at the volume just set");
            app.Services.Sound.Tick(0.1f);
            WinRig.Key(app, GameKey.Right);
            Assert.AreEqual(70, app.Services.Sound.SfxVolume);
            Assert.AreEqual(soft + 3, app.Services.Sound.PlayCount(UiSounds.Soft), "→ : one preview");
            Assert.AreEqual(g70, LastRequest(app, UiSounds.Soft).Gain, 1e-5f);
        }

        // ------------------------------------------------------------------ F-027 AC-13

        /// <summary>
        /// F-027 AC-13: a right click on skill button 1 → its info panel (power / range), no Core command, no aim; a 0.6 s press and
        /// release → the same panel, no aim; a 0.2 s press and release → the aim mode as before (F-022). Every HUD button and tag has a
        /// tooltip.
        /// </summary>
        [Test]
        public void F027_AC13_SkillInfoByRightClickOrLongPress()
        {
            GameApp app = Boot();
            AppRig.Attach(app, Ac14(AppRig.Db(app)));
            HudLayer hud = Layer<HudLayer>(app);
            CursorWindow cursor = WinRig.Ctx(app).Cursor;
            Vector2 slot = UiLayout.Hud(W, H)[UiNames.HudMove(1)].center;

            app.ProcessFrame(Mouse(slot, right: true), 0f);
            Assert.AreEqual(1, hud.InfoSlot, "right click → info");
            UiItem info = Find(app, UiNames.HudMoveInfo);
            Assert.IsNotNull(info);
            StringAssert.Contains("위력", info.Text);
            Assert.AreNotEqual(CursorMode.Aim, cursor.Mode);
            Assert.AreEqual(0, AppRig.Commands(app));
            app.ProcessFrame(Mouse(new Vector2(W / 2f, H / 2f), down: true), 0f);
            app.ProcessFrame(Mouse(new Vector2(W / 2f, H / 2f), up: true), 0f);
            Assert.AreEqual(0, hud.InfoSlot, "a click elsewhere closes it");

            app.ProcessFrame(Mouse(slot, down: true), 0f);
            for (int i = 0; i < 12; i++) app.ProcessFrame(Mouse(slot, held: true), 0.05f);
            app.ProcessFrame(Mouse(slot, up: true), 0f);
            app.Services.Ui.Click(UiNames.HudMove(1));   // the release's GUI click
            Assert.AreEqual(1, hud.InfoSlot, "0.6 s press → info");
            Assert.AreNotEqual(CursorMode.Aim, cursor.Mode, "no aim");
            Assert.AreEqual(0, AppRig.Commands(app));
            app.ProcessFrame(Mouse(new Vector2(W / 2f, H / 2f), down: true), 0f);
            app.ProcessFrame(Mouse(new Vector2(W / 2f, H / 2f), up: true), 0f);
            Assert.AreEqual(0, hud.InfoSlot);

            app.ProcessFrame(Mouse(slot, down: true), 0f);
            app.ProcessFrame(Mouse(slot, held: true), 0.2f);
            app.ProcessFrame(Mouse(slot, up: true), 0f);
            app.Services.Ui.Click(UiNames.HudMove(1));
            Assert.AreEqual(CursorMode.Aim, cursor.Mode, "0.2 s press → aim (F-022)");
            WinRig.Key(app, GameKey.Escape);

            foreach (string name in UiLayout.HudButtons)
                Assert.IsFalse(string.IsNullOrEmpty(Find(app, name).Tooltip), name + " has a tooltip");
            Assert.IsFalse(string.IsNullOrEmpty(Find(app, UiNames.HudMove(1)).Tooltip));
            Assert.IsFalse(string.IsNullOrEmpty(Find(app, UiNames.HudLog).Tooltip));
            Assert.IsFalse(string.IsNullOrEmpty(Find(app, UiNames.HudPortrait(0)).Tooltip));
            Assert.IsFalse(string.IsNullOrEmpty(Find(app, UiNames.HudTagDanger).Tooltip));
            Assert.IsFalse(string.IsNullOrEmpty(Find(app, UiNames.HudTagAttack).Tooltip));
        }
    
        /// <summary>A hero with spark_flick (no effect) and cinder_nip (그을음 30%) cooling 2 turns; a sleeping wild far away.</summary>
        private static ScenarioBuilder InfoRoom(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2).Moves("spark_flick", "cinder_nip").Cooldown("cinder_nip", 2.0);
            b.Put("clodpup", 1, Side.Wild, 8, 2).Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        /// <summary>
        /// F-027 AC-13 / F-027 6 (review 067 F-2): the skill info panel has the F-026 learn-window columns one per line — name, element,
        /// "위력 n", "거리 n", "재사용 n턴", the effect — then "재사용까지 n턴" while cooling; it is sized from its lines (lines × 9 up +
        /// 6 up high) and lies inside the screen.
        /// </summary>
        [Test]
        public void F027_AC13_TheSkillInfoHasTheLearnWindowColumns()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, InfoRoom(AppRig.Db(app)));
            ContentDb db = AppRig.Db(app);
            HudLayer hud = Layer<HudLayer>(app);
            Assert.IsTrue(db.TryGetMove("cinder_nip", out MoveDef move) && move.Effects.Count > 0, "premise: a move with an effect");
            Assert.IsTrue(db.TryGetElement(move.ElementId, out ElementDef element));
            Assert.IsTrue(db.TryGetStatus("burn", out StatusDef burn));
            app.ProcessFrame(Mouse(UiLayout.Hud(W, H)[UiNames.HudMove(2)].center, right: true), 0f);
            Assert.AreEqual(2, hud.InfoSlot);
            UiItem info = Find(app, UiNames.HudMoveInfo);
            Assert.IsNotNull(info);
            string[] lines = info.Text.Split('\n');
            CollectionAssert.AreEqual(new[]
            {
                move.Name, element.Name, "위력 " + move.Power, "거리 " + move.Range, "재사용 " + move.Cooldown + "턴", burn.Name + " 30%", "재사용까지 2턴",
            }, lines);
            Assert.AreEqual("재사용 " + move.Cooldown + "턴", lines[4], "the base cooldown");
            StringAssert.Contains(string.Join(" · ", lines, 0, 6), LearnChoiceWindow.MoveLine(db, "cinder_nip"), "the same columns as the learn window");
            Assert.AreEqual((lines.Length * SkillInfoWindow.LineUp + 2 * SkillInfoWindow.PadUp) * U, info.Rect.height, "sized from its lines");
            Assert.GreaterOrEqual(info.Rect.yMin, 0f);
            Assert.LessOrEqual(info.Rect.xMax, W);
            Assert.Less(info.Rect.yMax, UiLayout.Hud(W, H)[UiNames.HudMove(2)].yMin, "above the slot");

            WinRig.Key(app, GameKey.Escape);
            app.ProcessFrame(Mouse(UiLayout.Hud(W, H)[UiNames.HudMove(1)].center, right: true), 0f);
            string[] plain = Find(app, UiNames.HudMoveInfo).Text.Split('\n');
            Assert.AreEqual(5, plain.Length, "no effect, not cooling: five lines");
            Assert.AreEqual(5 * SkillInfoWindow.LineUp * U + 2 * SkillInfoWindow.PadUp * U, Find(app, UiNames.HudMoveInfo).Rect.height);
            Assert.AreEqual(0, AppRig.Commands(app));
            AssertRulesUnchanged(s, InfoRoom(db));
        }

        /// <summary>
        /// Review 067 F-3: the key that closes the skill info panel does only that — Esc does not open the menu, Space sends no Wait, the
        /// skill key does not aim, a move key does not walk; no command at all.
        /// </summary>
        [TestCase(GameKey.Escape)]
        [TestCase(GameKey.Space)]
        [TestCase(GameKey.Alpha1)]
        [TestCase(GameKey.D)]
        public void F3_TheKeyThatClosesTheSkillInfoDoesNothingElse(GameKey key)
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, InfoRoom(AppRig.Db(app)));
            HudLayer hud = Layer<HudLayer>(app);
            WindowContext ctx = WinRig.Ctx(app);
            Assert.IsTrue(app.Services.Keys.Pressed(InputFrame.Key(GameKey.Alpha1), KeyAction.Skill1), "premise: 1 = skill 1");
            app.ProcessFrame(Mouse(UiLayout.Hud(W, H)[UiNames.HudMove(1)].center, right: true), 0f);
            Assert.AreEqual(1, hud.InfoSlot, "premise: open");
            app.ProcessFrame(InputFrame.Key(key), 0f);
            for (int i = 0; i < 20; i++) app.ProcessFrame(InputFrame.None, 0.05f);
            Assert.AreEqual(0, hud.InfoSlot, "closed");
            Assert.IsNull(Find(app, UiNames.HudMoveInfo));
            Assert.IsFalse(ctx.EscMenu.IsOpen, "no menu");
            Assert.AreNotEqual(CursorMode.Aim, ctx.Cursor.Mode, "no aim");
            Assert.AreEqual(0, AppRig.Commands(app), "no command");
            Assert.AreEqual(new Pos(1, 2), s.World.Hero.Pos, "no step");
            app.ProcessFrame(InputFrame.Key(key), 0f);
            Assert.IsTrue(key == GameKey.Escape ? ctx.EscMenu.IsOpen : AppRig.Commands(app) > 0 || ctx.Cursor.Mode == CursorMode.Aim,
                "premise: the same key pressed again does its job");
        }
}
}
