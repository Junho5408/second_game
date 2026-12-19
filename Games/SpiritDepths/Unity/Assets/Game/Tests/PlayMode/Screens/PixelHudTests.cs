using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// SPIRITDEPTHS-067 HUD acceptance criteria: the integer grid (P-50 AC-02/03), pixel numbers (P-52 AC-01), toolbar / skill slots and
    /// tooltips (P-53 AC-01..05), party cards (P-54 AC-01..03), status icons (P-55 AC-01/02), pickup flights (P-56 AC-02/03), the
    /// P-60 layout (AC-01/02) and the busy indicator (P-61 AC-01..03). 1280×720 (U 2) unless a case says otherwise. The mouse is put in
    /// <see cref="InputFrame.Mouse"/> (GUI pixels); time advances through <c>ProcessFrame(dt)</c> (FxTime). Every test that plays
    /// commands ends with the CODING_CONVENTION §4 rules-unchanged check.
    /// </summary>
    public class PixelHudTests
    {
        private const int W = 1280, H = 720, U = 2;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        // ------------------------------------------------------------------ helpers

        private static GameApp Boot(int w = W, int h = H)
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(w, h);
            return app;
        }

        private static UiItem Find(GameApp app, string name) => app.Services.Ui.Find(name);

        private static T Layer<T>(GameApp app) where T : class, IUiLayer
        {
            foreach (IUiLayer l in app.Services.Ui.Layers)
            {
                if (l is T t) return t;
            }
            return null;
        }

        private static Vector2 Centre(string hudName, int w = W, int h = H) => UiLayout.Hud(w, h)[hudName].center;

        private static InputFrame Mouse(Vector2 p, bool down = false, bool held = false, bool up = false, bool right = false) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, p, null, down, held || down, up, null, null, right, 0f, down || right);

        private static void Frames(GameApp app, float seconds, float dt = 0.05f)
        {
            int n = Mathf.RoundToInt(seconds / dt);
            for (int i = 0; i < n; i++) app.ProcessFrame(InputFrame.None, dt);
        }

        private static void Drive(GameApp app, float dt = 0.05f, int max = 2000)
        {
            GameSession s = app.Services.Host?.Session;
            for (int i = 0; i < max; i++)
            {
                bool busy = app.IsPlaying || app.Services.Router.Buffer.HasValue || app.Services.Router.AutoPhase ||
                            (s != null && s.State == SessionState.AutoActive);
                if (!busy) return;
                app.ProcessFrame(InputFrame.None, dt);
            }
        }

        private static void Key(GameApp app, GameKey k)
        {
            app.ProcessFrame(InputFrame.Key(k), 0f);
            Drive(app);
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

        private static bool OnGrid(float v, int u) => Mathf.Abs(v / u - Mathf.Round(v / u)) < 1e-3f;

        /// <summary>A busy HUD: hero 불씨톨 (2,1) burnt 3 turns, spark_flick cooling 3 turns, on a dew; ally 흙강아지 (3,1); wild (6,1)
        /// asleep (danger + attack + loot tags).</summary>
        private static ScenarioBuilder Busy(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(8, 3);
            b.Hero("sparknut", 1, 2, 1).Status("burn", 3).Cooldown("spark_flick", 3.0);
            b.Put("clodpup", 1, Side.Ally, 3, 1);
            b.Put("clodpup", 1, Side.Wild, 6, 1).Ai(WildAiState.Sleeping).Next(100);
            b.Item(2, 1, "dew_heal");
            return b;
        }

        // ------------------------------------------------------------------ P-50

        /// <summary>P-50 AC-02: at 1280×720 and 1920×1080 every HUD item rectangle (x, y, width, height) is a multiple of U once the
        /// slides are over.</summary>
        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        public void P50_AC02_EveryHudItemIsOnTheUGrid(int w, int h)
        {
            GameApp app = Boot(w, h);
            AppRig.Attach(app, Busy(AppRig.Db(app)));
            Frames(app, 0.5f);
            int u = UiZoom.U(w, h);
            var items = new List<UiItem>();
            Layer<HudLayer>(app).Build(w, h, items);
            Assert.Greater(items.Count, 40, "premise: a full HUD");
            foreach (UiItem it in items)
            {
                Rect r = it.Rect;
                Assert.IsTrue(OnGrid(r.x, u) && OnGrid(r.y, u) && OnGrid(r.width, u) && OnGrid(r.height, u),
                    (it.Name ?? it.Kind + " " + it.Text) + " " + r + " is not on the " + u + " px grid");
            }
        }

        /// <summary>P-50 AC-03: a status icon is 8U × 8U screen pixels and a party portrait 16U × 16U.</summary>
        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        public void P50_AC03_StatusIconsAndPortraitsAreWholeUp(int w, int h)
        {
            GameApp app = Boot(w, h);
            AppRig.Attach(app, Busy(AppRig.Db(app)));
            Frames(app, 0.3f);
            int u = UiZoom.U(w, h);
            Rect st = Find(app, UiNames.HudStatus(0, 0)).Rect;
            Assert.AreEqual(8f * u, st.width);
            Assert.AreEqual(8f * u, st.height);
            Rect pic = Find(app, UiNames.HudPicture(0)).Rect;
            Assert.AreEqual(16f * u, pic.width);
            Assert.AreEqual(16f * u, pic.height);
        }

        /// <summary>
        /// P-50 AC-04 / AC-05 (the result and victory parts; the title and the starter choice are 068's P-63 / P-64): at 1280×700 (U 2,
        /// frame origin (80, −5)), 1280×688 (U 2) and 1280×687 (U 1) every frame-placed block of the defeat result and the victory
        /// screen lies inside the virtual screen (y ≥ 0, bottom ≤ the virtual height).
        /// </summary>
        [TestCase(1280, 700, 2)]
        [TestCase(1280, 688, 2)]
        [TestCase(1280, 687, 1)]
        public void P50_AC04_AC05_ResultAndVictoryBlocksFitTheVirtualScreen(int w, int h, int u)
        {
            Assert.AreEqual(u, UiZoom.U(w, h));
            Vector2Int v = UiZoom.Virtual(w, h);
            if (w == 1280 && h == 700) Assert.AreEqual(new Vector2Int(80, -5), UiZoom.FrameOrigin(w, h));
            foreach (IReadOnlyDictionary<string, Rect> screen in new[] { UiLayout.Result(w, h), UiLayout.Victory(w, h) })
            {
                foreach (KeyValuePair<string, Rect> e in screen)
                {
                    Rect r = e.Value;
                    Assert.GreaterOrEqual(r.yMin, 0f, e.Key);
                    Assert.LessOrEqual(r.yMax, v.y * u, e.Key + " bottom inside " + v.y + " up");
                    Assert.GreaterOrEqual(r.xMin, 0f, e.Key);
                    Assert.LessOrEqual(r.xMax, v.x * u, e.Key);
                }
            }
        }

        /// <summary>Asserts every item named <paramref name="prefix"/>… (or, with null, every named item) lies inside the virtual screen,
        /// except the light effects named <paramref name="effects"/>… (P-25's glow, rings and rising drops are particles / circles around a
        /// point, not frame blocks).</summary>
        private static int AssertInside(AppServices s, string prefix, string what, params string[] effects)
        {
            Vector2Int size = s.Ui.ScreenSize;
            int u = UiZoom.U(size.x, size.y);
            Vector2Int v = UiZoom.Virtual(size.x, size.y);
            int n = 0;
            foreach (UiItem it in s.Ui.Items)
            {
                if (it == null || !it.Visible || it.Name == null || (prefix != null && !it.Name.StartsWith(prefix, System.StringComparison.Ordinal))) continue;
                bool effect = false;
                foreach (string e in effects) effect |= it.Name.StartsWith(e, System.StringComparison.Ordinal);
                if (effect) continue;
                Rect r = it.Rect;
                string at = what + " " + size.x + "×" + size.y + ": " + it.Name + " " + r;
                Assert.GreaterOrEqual(r.yMin, 0f, at);
                Assert.LessOrEqual(r.yMax, v.y * u + 1e-3f, at + " bottom inside " + v.y + " up");
                Assert.GreaterOrEqual(r.xMin, 0f, at);
                Assert.LessOrEqual(r.xMax, v.x * u + 1e-3f, at);
                n++;
            }
            return n;
        }

        /// <summary>The upper item a real click at the centre of <paramref name="name"/>'s rectangle lands on (UiRoot draws in list order,
        /// so the last item that takes clicks there is on top) — asserts it is that button, then presses it through the OnGUI path.</summary>
        private static void PressAtItsPlace(Wp3Rig rig, string name)
        {
            UiItem button = rig.S.Ui.Find(name);
            Assert.IsNotNull(button, name + " is drawn");
            Assert.AreEqual(UiItemKind.Button, button.Kind, name);
            Vector2 at = button.Rect.center;
            UiItem top = null;
            IReadOnlyList<UiItem> items = rig.S.Ui.Items;
            for (int i = items.Count - 1; i >= 0 && top == null; i--)
            {
                UiItem it = items[i];
                if (it != null && it.Visible && !it.ClickThrough && it.Kind != UiItemKind.Label && it.Rect.Contains(at)) top = it;
            }
            Assert.AreSame(button, top, name + ": nothing covers its centre " + at);
            Assert.IsTrue(button.Enabled, name + " works now");
            rig.S.Ui.Press(top);
            rig.Frame(0f);
        }

        /// <summary>
        /// P-50 AC-04 / AC-05, the region story card (review 067 F-9): a story card (floor 5 → 6, 가마 광맥 not seen) at 2.00 s after its
        /// fade began — every card item (title, progress, sub, story box and lines, hint) lies inside the virtual screen at 1280×700
        /// (U 2), 1280×688 (U 2) and 1280×687 (U 1).
        /// </summary>
        [TestCase(1280, 700)]
        [TestCase(1280, 688)]
        [TestCase(1280, 687)]
        public void P50_AC04_TheStoryCardFitsTheVirtualScreen(int w, int h)
        {
            Wp3Rig rig = Wp3Rig.Start(Wp3Rig.OnStairs(5));
            rig.S.Ui.ScreenSize = new Vector2Int(w, h);
            rig.PressUntilCard(GameKey.Enter);
            Assert.AreEqual(CardVariant.Story, rig.Director.Variant, "premise: a story card");
            rig.Run(2.00f - rig.Director.CardTime);
            Assert.AreEqual(2.00f, rig.Director.CardTime, 0.006f);
            foreach (string name in new[] { TransitionDirector.CardTitleName, TransitionDirector.CardProgressName, TransitionDirector.CardStoryBox,
                                            TransitionDirector.CardStoryLine + "0", TransitionDirector.CardHintName })
                Assert.IsNotNull(rig.S.Ui.Find(name), name + " is drawn at 2.00 s");
            Assert.GreaterOrEqual(AssertInside(rig.S, "card-", "story card"), 5);
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// P-50 AC-04 / AC-05, the defeat result buttons (review 067 F-9): at 4.20 s (P-23 AC-03) at 1280×700 / 688 / 687 every named
        /// result item is inside the virtual screen, and a click at the centre of "다시 하기" goes to the starter choice, of "타이틀로"
        /// to the title.
        /// </summary>
        [TestCase(1280, 700, true)]
        [TestCase(1280, 700, false)]
        [TestCase(1280, 688, true)]
        [TestCase(1280, 688, false)]
        [TestCase(1280, 687, true)]
        [TestCase(1280, 687, false)]
        public void P50_AC04_TheDefeatButtonsWorkInPlace(int w, int h, bool retry)
        {
            Wp3Rig rig = StageTests.StartDefeat();
            rig.S.Ui.ScreenSize = new Vector2Int(w, h);
            rig.Run(4.20f);
            Assert.AreEqual(ScreenId.Result, ((ScreenFlow)rig.S.Screens).Current, "premise: the result screen");
            Assert.GreaterOrEqual(AssertInside(rig.S, null, "defeat result"), 9);
            rig.AssertRulesUnchanged();   // before the button leaves the run
            PressAtItsPlace(rig, retry ? UiNames.BtnRetry : UiNames.BtnTitle);
            AppRig.Settle(rig.App);
            Assert.AreEqual(retry ? ScreenId.Starter : ScreenId.Title, ((ScreenFlow)rig.S.Screens).Current);
        }

        /// <summary>
        /// P-50 AC-04 / AC-05, the victory buttons (review 067 F-9): at 6.80 s (P-25 AC-04: they work from 6.75) at 1280×700 / 688 / 687
        /// every named victory item (but the glow, the light rings and the rising drops — effects around the spring, not frame blocks) is inside the
        /// virtual screen, and a click at each button's centre works.
        /// </summary>
        [TestCase(1280, 700, true)]
        [TestCase(1280, 700, false)]
        [TestCase(1280, 688, true)]
        [TestCase(1280, 688, false)]
        [TestCase(1280, 687, true)]
        [TestCase(1280, 687, false)]
        public void P50_AC04_TheVictoryButtonsWorkInPlace(int w, int h, bool retry)
        {
            Wp3Rig rig = StageTests.StartVictory();
            rig.S.Ui.ScreenSize = new Vector2Int(w, h);
            rig.Run(6.80f);
            Assert.AreEqual(ScreenId.Victory, ((ScreenFlow)rig.S.Screens).Current, "premise: the victory screen");
            Assert.GreaterOrEqual(AssertInside(rig.S, null, "victory", VictoryScreen.GlowName, VictoryScreen.RingName, VictoryScreen.DropName), 9);
            rig.AssertRulesUnchanged();
            PressAtItsPlace(rig, retry ? UiNames.BtnRetry : UiNames.BtnTitle);
            AppRig.Settle(rig.App);
            Assert.AreEqual(retry ? ScreenId.Starter : ScreenId.Title, ((ScreenFlow)rig.S.Screens).Current);
        }

        // ------------------------------------------------------------------ P-52

        /// <summary>P-52 AC-01: every HUD number (HP n/m, Lv, count, floor, cooldown turns, time, light, status remaining) is drawn with
        /// the pixel font — its picture comes from <c>AppServices.PixelText</c>. P-53 AC-04 first half: "3" on the cooling slot.</summary>
        [Test]
        public void P52_AC01_HudNumbersAreDrawnWithThePixelFont()
        {
            GameApp app = Boot();
            AppRig.Attach(app, Busy(AppRig.Db(app)));
            Frames(app, 0.3f);
            var expected = new Dictionary<string, string>
            {
                { UiNames.HudHp(0), "24/24" }, { UiNames.HudLevel(0), "LV1" }, { UiNames.HudFloorNumber, "1" }, { UiNames.HudTimeNumber, "0" },
                { UiNames.HudLightNumber, "500" }, { UiNames.HudMoveTurns(1), "3" }, { UiNames.HudStatusTurns(0, 0), "3" }, { UiNames.HudTagCount, "1" },
                { UiNames.HudHp(1), null },
            };
            foreach (KeyValuePair<string, string> e in expected)
            {
                UiItem it = Find(app, e.Key);
                Assert.IsNotNull(it, e.Key);
                Assert.AreEqual(UiItemKind.Icon, it.Kind, e.Key);
                Assert.IsTrue(app.Services.PixelText.Owns(it.Sprite), e.Key + ": a pixel-font picture");
                if (e.Value != null) Assert.AreEqual(e.Value, it.Text, e.Key);
                Assert.AreSame(it.Sprite, app.Services.Ui.IconOf(it), e.Key + ": drawn with it");
            }
        }

        /// <summary>
        /// Review 067 F-1 (P-52 AC-01 over a long run): with the pixel-number cache full of strings nobody shows, 250 waits (a new time
        /// string every step) never evict a number on screen — the static HUD's LV / HP (rebuilt only when its key changes) and the
        /// dynamic floor / time / light numbers stay the cache's own live sprites after every step.
        /// </summary>
        [Test]
        public void F1_ShownPixelNumbersSurviveAFullCache()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 1, 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            Frames(app, 0.2f);
            PixelTextCache cache = app.Services.PixelText;
            for (int i = 0; cache.Count < PixelTextCache.MaxEntries; i++) cache.Get("filler" + i, new Color32(1, 2, 3, 255));
            Assert.AreEqual(PixelTextCache.MaxEntries, cache.Count, "premise: the cache is full");
            string[] shown = { UiNames.HudLevel(0), UiNames.HudHp(0), UiNames.HudFloorNumber, UiNames.HudTimeNumber, UiNames.HudLightNumber };
            UiItem lv = Find(app, UiNames.HudLevel(0));
            Sprite lvSprite = lv.Sprite;
            const int Steps = 250;
            for (int step = 0; step < Steps; step++)
            {
                Key(app, GameKey.Space);
                foreach (string name in shown)
                {
                    UiItem it = Find(app, name);
                    Assert.IsNotNull(it, name + " after step " + step);
                    Assert.IsTrue(it.Sprite != null && cache.Owns(it.Sprite), name + " shows a live cache sprite after step " + step);
                }
            }
            Assert.Greater(cache.Evicted, 0, "premise: the run evicted strings");
            Assert.AreSame(lvSprite, Find(app, UiNames.HudLevel(0)).Sprite, "LV1 was never made again — the same sprite all along");
            // Idle (the static HUD is not rebuilt): other users fill 3/4 of the cache between frames; UiRoot.Refresh's touch keeps
            // every shown number the newest entry.
            HudLayer hud = Layer<HudLayer>(app);
            int rebuilds = hud.Rebuilds;
            for (int round = 0; round < 4; round++)
            {
                for (int i = 0; i < PixelTextCache.MaxEntries * 3 / 4; i++) cache.Get("other" + round + "-" + i, new Color32(1, 2, 3, 255));
                app.ProcessFrame(InputFrame.None, 0.05f);
                foreach (string name in shown)
                {
                    UiItem it = Find(app, name);
                    Assert.IsTrue(it.Sprite != null && cache.Owns(it.Sprite), name + " still a live cache sprite in idle round " + round);
                }
            }
            Assert.AreEqual(rebuilds, hud.Rebuilds, "premise: the static HUD was not rebuilt while idle");
            var commands = new Command[Steps];
            for (int i = 0; i < Steps; i++) commands[i] = Command.Wait();
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), commands);
        }

        // ------------------------------------------------------------------ P-53

        /// <summary>
        /// P-53 AC-01 / F-027 AC-13: hovering the wait button 0.49 s → no tooltip; 0.55 s → alpha 0.5 (±0.05) and the §16.7 line with the
        /// bound key "기다리기 (Space) · 길게: 쉬기". With `기다리기/발밑 줍기` rebound to B the line reads "기다리기 (B) · 길게: 쉬기".
        /// </summary>
        [Test]
        public void P53_AC01_TheWaitTooltipAfterHalfASecondWithTheBoundKey()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 1, 1);
            AppRig.Attach(app, b);
            TooltipLayer tip = Layer<TooltipLayer>(app);
            Vector2 wait = Centre(UiNames.HudBtnWait);
            app.ProcessFrame(Mouse(wait), 0f);
            Assert.IsNull(tip.Shown, "not at once");
            app.ProcessFrame(Mouse(wait), 0.49f);
            Assert.IsNull(tip.Shown, "0.49 s: none");
            Assert.IsNull(Find(app, UiNames.Tooltip));
            app.ProcessFrame(Mouse(wait), 0.06f);
            Assert.AreEqual("기다리기 (Space) · 길게: 쉬기", tip.Shown);
            Assert.AreEqual(0.5f, tip.Alpha, 0.05f, "0.55 s: half faded in");
            UiItem shown = Find(app, UiNames.Tooltip);
            Assert.IsNotNull(shown);
            Assert.AreEqual(0.5f, shown.Alpha, 0.05f);
            Assert.IsTrue(shown.ClickThrough);
            Assert.LessOrEqual(shown.Rect.width, TooltipLayer.MaxWidthUp * U, "at most 180 up wide");
            Assert.LessOrEqual(shown.Rect.yMax, UiLayout.Hud(W, H)[UiNames.HudBtnWait].yMin, "above the button");

            app.Services.Keys = KeyMap.Default().Assign(KeyAction.WaitOrPickUp, 0, GameKey.B);
            app.ProcessFrame(Mouse(wait), 0.05f);
            Assert.AreEqual("기다리기 (B) · 길게: 쉬기", tip.Shown, "the key bound now (F-027 5)");
        }

        /// <summary>P-53 AC-02: a tooltip closed 0.20 s ago → the next button's tooltip is there at alpha 1.0 in the frame the mouse
        /// arrives (no delay, no fade).</summary>
        [Test]
        public void P53_AC02_ANeighbourTooltipWithinAQuarterSecondIsInstant()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 1, 1);
            AppRig.Attach(app, b);
            TooltipLayer tip = Layer<TooltipLayer>(app);
            app.ProcessFrame(Mouse(Centre(UiNames.HudBtnWait)), 0f);
            app.ProcessFrame(Mouse(Centre(UiNames.HudBtnWait)), 0.7f);
            Assert.AreEqual(1f, tip.Alpha, "premise: shown");
            app.ProcessFrame(Mouse(new Vector2(W / 2f, H / 2f)), 0.01f);
            Assert.IsNull(tip.Shown, "closed over the board");
            app.ProcessFrame(Mouse(new Vector2(W / 2f, H / 2f)), 0.19f);
            app.ProcessFrame(Mouse(Centre(UiNames.HudBtnRest)), 0f);
            Assert.AreEqual("쉬기 (Z)", tip.Shown);
            Assert.AreEqual(1f, tip.Alpha, "0.20 s after closing: at once");
            app.ProcessFrame(Mouse(new Vector2(W / 2f, H / 2f)), 0.01f);
            app.ProcessFrame(Mouse(new Vector2(W / 2f, H / 2f)), 0.5f);
            app.ProcessFrame(Mouse(Centre(UiNames.HudBtnSearch)), 0f);
            Assert.IsNull(tip.Shown, "0.51 s after closing: the delay again");
        }

        /// <summary>P-53 AC-03: Space (the wait action's bound key) → the wait button shows its pressed look for 0.10 s.</summary>
        [Test]
        public void P53_AC03_TheBoundKeyPressesTheButtonFor100Ms()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 1, 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            UiRoot ui = app.Services.Ui;
            Assert.IsFalse(ui.ShowsPressed(Find(app, UiNames.HudBtnWait)));
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            Assert.IsTrue(ui.ShowsPressed(Find(app, UiNames.HudBtnWait)), "pressed");
            Assert.IsFalse(ui.ShowsPressed(Find(app, UiNames.HudBtnRest)), "only that button");
            app.ProcessFrame(InputFrame.None, 0.09f);
            Assert.IsTrue(ui.ShowsPressed(Find(app, UiNames.HudBtnWait)), "0.09 s: still");
            app.ProcessFrame(InputFrame.None, 0.02f);
            Assert.IsFalse(ui.ShowsPressed(Find(app, UiNames.HudBtnWait)), "0.11 s: released");
            Drive(app);
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.Wait());
        }

        /// <summary>P-53 AC-04: a skill slot cooling 3 turns shows "3" under a cover; on the step its cooldown reaches 0 →
        /// <c>sfx_ui_ready</c> once and the slot flashes white.</summary>
        [Test]
        public void P53_AC04_TheReadySoundOnTheStepTheCooldownEnds()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 1, 1).Cooldown("spark_flick", 3.0);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            Assert.AreEqual("3", Find(app, UiNames.HudMoveTurns(1)).Text);
            Assert.IsNotNull(Find(app, UiNames.HudMoveCover(1)));
            int ready = app.Services.Sound.PlayCount(UiSounds.Ready);
            Key(app, GameKey.Space);
            Key(app, GameKey.Space);
            Assert.AreEqual("1", Find(app, UiNames.HudMoveTurns(1)).Text);
            Assert.AreEqual(ready, app.Services.Sound.PlayCount(UiSounds.Ready), "not yet");
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            Assert.AreEqual(ready + 1, app.Services.Sound.PlayCount(UiSounds.Ready), "sfx_ui_ready once");
            Assert.IsNotNull(Find(app, UiNames.HudMoveFlash(1)), "the white flash");
            Assert.IsNull(Find(app, UiNames.HudMoveTurns(1)));
            Drive(app);
            Frames(app, 0.2f);
            Assert.AreEqual(ready + 1, app.Services.Sound.PlayCount(UiSounds.Ready), "only once");
            Assert.IsNull(Find(app, UiNames.HudMoveFlash(1)), "the flash is over after 0.15 s");
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.Wait(), Command.Wait(), Command.Wait());
        }

        /// <summary>P-53 AC-05: holding the wait button — at 0.25 s the 2 up bar under it is half full (±1 up), at 0.50 s <c>Rest</c>
        /// goes out and the bar is gone; the release's click is swallowed (no Wait).</summary>
        [Test]
        public void P53_AC05_HoldingWaitRestsAfterHalfASecond()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 1, 1).Hp(20);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            HudLayer hud = Layer<HudLayer>(app);
            Vector2 wait = Centre(UiNames.HudBtnWait);
            Rect button = UiLayout.Hud(W, H)[UiNames.HudBtnWait];
            app.ProcessFrame(Mouse(wait, down: true), 0f);
            for (int i = 0; i < 5; i++) app.ProcessFrame(Mouse(wait, held: true), 0.05f);
            Assert.AreEqual(0.5f, hud.HoldProgress, 0.02f, "0.25 s: half");
            UiItem bar = Find(app, UiNames.HudHoldBar);
            Assert.IsNotNull(bar);
            Assert.AreEqual(button.width / 2f, bar.Rect.width, U, "half the button wide (±1 up)");
            Assert.AreEqual(2f * U, bar.Rect.height, "2 up");
            Assert.AreEqual(button.yMax, bar.Rect.y, "under the button");
            Assert.AreEqual(0, AppRig.Commands(app), "nothing yet");
            for (int i = 0; i < 6 && AppRig.Commands(app) == 0; i++) app.ProcessFrame(Mouse(wait, held: true), 0.05f);
            Assert.AreEqual(1, AppRig.Commands(app));
            Assert.AreEqual(CommandKind.Rest, app.Services.Router.LastIssued.Kind, "0.50 s: Rest");
            Assert.IsNull(Find(app, UiNames.HudHoldBar), "the bar is gone");
            app.ProcessFrame(Mouse(wait, up: true), 0f);
            app.Services.Ui.Click(UiNames.HudBtnWait);   // the release's GUI click
            Drive(app);
            Assert.AreEqual(1, AppRig.Commands(app), "the release did not also wait");
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.Rest());
        }

        /// <summary>P-53: holding shorter than 0.5 s → the bar goes in the release frame and the click is the normal Wait.</summary>
        [Test]
        public void P53_AShortPressIsANormalClick()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 1, 1).Hp(20);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            Vector2 wait = Centre(UiNames.HudBtnWait);
            app.ProcessFrame(Mouse(wait, down: true), 0f);
            app.ProcessFrame(Mouse(wait, held: true), 0.2f);
            Assert.IsNotNull(Find(app, UiNames.HudHoldBar));
            app.ProcessFrame(Mouse(wait, up: true), 0f);
            Assert.IsNull(Find(app, UiNames.HudHoldBar), "released early: gone that frame");
            app.Services.Ui.Click(UiNames.HudBtnWait);
            Assert.AreEqual(CommandKind.Wait, app.Services.Router.LastIssued.Kind);
            Drive(app);
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.Wait());
        }

        // ------------------------------------------------------------------ P-54

        /// <summary>P-54 AC-01: HP 8/24 → the portrait cover is 0.45 (±0.02) at 0.5 s and 0 at 1.0 s; HP 3/24 → a 0.6 s period.</summary>
        [Test]
        public void P54_AC01_TheLowHpPulse()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Hp(8);
            GameSession s = AppRig.Attach(app, b);
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.AreEqual(0f, Find(app, UiNames.HudLowHp(0)).Alpha, 0.02f, "starts at 0");
            Frames(app, 0.5f);
            Assert.AreEqual(0.45f, Find(app, UiNames.HudLowHp(0)).Alpha, 0.02f, "0.5 s: the peak");
            Assert.AreEqual(Find(app, UiNames.HudPicture(0)).Rect, Find(app, UiNames.HudLowHp(0)).Rect, "over the portrait");
            Frames(app, 0.5f);
            Assert.AreEqual(0f, Find(app, UiNames.HudLowHp(0)).Alpha, 0.02f, "1.0 s: 0");
            Assert.AreEqual(HudLayer.LowHpPeriod, HudLayer.LowHpPeriodOf(8, 24));
            Assert.AreEqual(HudLayer.CriticalHpPeriod, HudLayer.LowHpPeriodOf(3, 24));
            Assert.AreEqual(0f, HudLayer.LowHpPeriodOf(9, 24), "above a third: none");

            s.Testing.SetHp(hero.Id, 24);
            app.ProcessFrame(InputFrame.None, 0.05f);
            Assert.IsNull(Find(app, UiNames.HudLowHp(0)), "full HP: no cover");
            s.Testing.SetHp(hero.Id, 3);
            app.ProcessFrame(InputFrame.None, 0f);
            Frames(app, 0.3f);
            Assert.AreEqual(0.45f, Find(app, UiNames.HudLowHp(0)).Alpha, 0.02f, "HP 3/24: the peak at half of 0.6 s");
            Frames(app, 0.3f);
            Assert.AreEqual(0f, Find(app, UiNames.HudLowHp(0)).Alpha, 0.02f, "0 again at 0.6 s");
        }

        /// <summary>P-54 AC-02: on a level-up step the portrait is white for 0.15 s and 8 sparkles spread (0.6 s).</summary>
        [Test]
        public void P54_AC02_LevelUpFlashesThePortraitWithEightSparkles()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db, out PutSpec h)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                h = b.Hero("sparknut", 1, 1, 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app), out PutSpec hero));
            StepResult r = s.Testing.GiveExp(hero.Id, 10);
            Assert.AreEqual(2, s.World.Hero.Level, "premise: level 2");
            app.Services.Player.Enqueue(r);
            bool flashed = false;
            int sparks = 0;
            for (int i = 0; i < 40 && !flashed; i++)
            {
                app.ProcessFrame(InputFrame.None, 0.02f);
                if (Find(app, UiNames.HudFlash(0)) != null)
                {
                    flashed = true;
                    for (int k = 0; k < 12; k++)
                    {
                        if (Find(app, UiNames.HudSparkPrefix + k) != null) sparks++;
                    }
                }
            }
            Assert.IsTrue(flashed, "the portrait turns white");
            Assert.AreEqual(8, sparks, "8 sparkles");
            Assert.AreEqual(Find(app, UiNames.HudPicture(0)).Rect, Find(app, UiNames.HudFlash(0)).Rect);
            Frames(app, 0.16f, 0.04f);
            Assert.IsNull(Find(app, UiNames.HudFlash(0)), "white for 0.15 s");
            Assert.IsNotNull(Find(app, UiNames.HudSparkPrefix + "0"), "the sparkles still spread");
            Frames(app, 0.5f);
            Assert.IsNull(Find(app, UiNames.HudSparkPrefix + "0"), "gone after 0.6 s");
            Assert.AreEqual("LV2", Find(app, UiNames.HudLevel(0)).Text);
            GameSession bare = Scenario(AppRig.Db(app), out PutSpec h2).Build();
            bare.Testing.GiveExp(h2.Id, 10);
            Assert.AreEqual(bare.Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>P-54 AC-03: the mouse 0.25 s on an ally's card → an outline item over that ally's board picture (none before 0.20 s).</summary>
        [Test]
        public void P54_AC03_HoveringACardOutlinesThatMember()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 3, 1);
            AppRig.Attach(app, b);
            Vector2? at = app.Services.Board.WorldToGui(app.Services.Board.SpriteCenter(ally.Id));
            Assert.IsTrue(at.HasValue, "premise: the board has a camera");
            Vector2 card = Centre(UiNames.HudMember(1));
            app.ProcessFrame(Mouse(card), 0f);
            app.ProcessFrame(Mouse(card), 0.15f);
            Assert.IsNull(Find(app, UiNames.HudOutline), "0.15 s: not yet");
            app.ProcessFrame(Mouse(card), 0.10f);
            UiItem outline = Find(app, UiNames.HudOutline);
            Assert.IsNotNull(outline, "0.25 s: the outline");
            Assert.IsTrue(outline.Rect.Contains(at.Value), "on the ally's picture");
            Assert.IsTrue(outline.ClickThrough);
            app.ProcessFrame(Mouse(new Vector2(W / 2f, H / 2f)), 0.05f);
            Assert.IsNull(Find(app, UiNames.HudOutline), "off the card: gone");
        }

        // ------------------------------------------------------------------ P-55

        /// <summary>P-55 AC-01: burn (그을음) 3 turns → "3" on the icon, the tooltip has "그을음" and "남은 3턴"; asleep (꾸벅잠) 2 →
        /// "남은 행동 2번".</summary>
        [Test]
        public void P55_AC01_StatusIconsShowTheRemainingValue()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Ally, 2, 1).Status("burn", 3);
            b.Put("clodpup", 1, Side.Ally, 3, 1).Status("asleep", 2);
            AppRig.Attach(app, b);
            Frames(app, 0.2f);
            UiItem burn = Find(app, UiNames.HudStatus(1, 0));
            Assert.AreEqual(SpriteKeys.StatusIcon("burn"), burn.SpriteKey);
            Assert.AreEqual("3", Find(app, UiNames.HudStatusTurns(1, 0)).Text);
            StringAssert.Contains("그을음", burn.Tooltip);
            StringAssert.Contains("남은 3턴", burn.Tooltip);
            UiItem sleep = Find(app, UiNames.HudStatus(2, 0));
            StringAssert.Contains("꾸벅잠", sleep.Tooltip);
            StringAssert.Contains("남은 행동 2번", sleep.Tooltip);
            Assert.AreEqual("2", Find(app, UiNames.HudStatusTurns(2, 0)).Text);

            TooltipLayer tip = Layer<TooltipLayer>(app);
            Vector2 p = burn.Rect.center;
            app.ProcessFrame(Mouse(p), 0f);
            app.ProcessFrame(Mouse(p), 0.7f);
            Assert.AreEqual(TooltipLayer.Plain(burn.Tooltip), tip.Shown, "hovering the icon shows it");
            Assert.AreEqual("그을음\n턴마다 최대 HP 5% 피해\n남은 3턴", tip.Shown, "name, the effect line (R-009 numbers), the remaining line");
            UiItem name = RunWithText(app, "그을음");
            Assert.IsNotNull(name, "the name run");
            Assert.AreEqual(UiPalette.StatusBad, name.TextColor.Value, "a bad status name is #FFA04A");
            Assert.AreEqual(UiPalette.BodyText, RunWithText(app, "남은 3턴").TextColor.Value);
        }

        /// <summary>The tooltip run (a Label over the tooltip panel) with exactly that text; none → null.</summary>
        private static UiItem RunWithText(GameApp app, string text)
        {
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if ((it.Name == TooltipLayer.TextName || it.Name == TooltipLayer.KeyName) && it.Text == text) return it;
            }
            return null;
        }

        /// <summary>
        /// Review 067 F-16 b/c (P-55, P-53): a good status's name is #8FE3FF and a status without R-009 numbers has no effect line; in a
        /// toolbar tooltip the key name in parentheses is drawn #FFE9A8 and the rest #F4F1E8, and the panel itself draws no text.
        /// </summary>
        [Test]
        public void F16_TooltipColoursForStatusNamesAndKeyNames()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 1, 1).Status("guarded", 4).Status("scared", 2);
            AppRig.Attach(app, b);
            Frames(app, 0.2f);
            TooltipLayer tip = Layer<TooltipLayer>(app);
            Vector2 p = Find(app, UiNames.HudStatus(0, 0)).Rect.center;
            app.ProcessFrame(Mouse(p), 0f);
            app.ProcessFrame(Mouse(p), 0.7f);
            Assert.AreEqual("단단함\n방어 ×1.5\n남은 4턴", tip.Shown);
            Assert.AreEqual(UiPalette.StatusGood, RunWithText(app, "단단함").TextColor.Value, "a good status name is #8FE3FF");
            p = Find(app, UiNames.HudStatus(0, 1)).Rect.center;
            app.ProcessFrame(Mouse(p), 0f);
            app.ProcessFrame(Mouse(p), 0.7f);
            Assert.AreEqual("겁먹음\n남은 2턴", tip.Shown, "no R-009 numbers → no effect line");
            Assert.AreEqual(UiPalette.StatusBad, RunWithText(app, "겁먹음").TextColor.Value);

            p = Centre(UiNames.HudBtnWait);
            app.ProcessFrame(Mouse(p), 0f);
            app.ProcessFrame(Mouse(p), 0.7f);
            Assert.AreEqual("기다리기 (Space) · 길게: 쉬기", tip.Shown);
            UiItem key = RunWithText(app, "Space");
            Assert.IsNotNull(key, "the key name is its own run");
            Assert.AreEqual(TooltipLayer.KeyName, key.Name);
            Assert.AreEqual(UiPalette.TitleText, key.TextColor.Value, "#FFE9A8");
            UiItem before = RunWithText(app, "기다리기 ("), after = RunWithText(app, ") · 길게: 쉬기");
            Assert.AreEqual(UiPalette.BodyText, before.TextColor.Value);
            Assert.AreEqual(UiPalette.BodyText, after.TextColor.Value);
            Assert.Less(before.Rect.x, key.Rect.x);
            Assert.Less(key.Rect.x, after.Rect.x, "left to right");
            Assert.AreEqual(0, Find(app, UiNames.Tooltip).TextColor.Value.a, "the panel draws no text of its own");
        }

        /// <summary>P-55 AC-02: a status that ends → 0.20 s later its icon is drawn at 2× size and alpha 0.5 (±0.05); after 0.40 s it is
        /// gone. A new status appears at 2× for 0.10 s.</summary>
        [Test]
        public void P55_AC02_AnEndingStatusGrowsAndFades()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 1, 1).Status("soaked", 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.AreEqual(16f * U, Find(app, UiNames.HudStatus(0, 0)).Rect.width, "appears at 2×");
            Frames(app, 0.15f);
            Rect icon = Find(app, UiNames.HudStatus(0, 0)).Rect;
            Assert.AreEqual(8f * U, icon.width, "1× after 0.10 s");

            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            Assert.AreEqual(0, s.World.Hero.Statuses.Count, "premise: soaked ended at time 1");
            Frames(app, 0.20f);
            UiItem v = Vanishing(app);
            Assert.IsNotNull(v, "0.20 s: still drawn");
            Assert.AreEqual(16f * U, v.Rect.width, "2×");
            Assert.AreEqual(icon.center, v.Rect.center, "grows around the old place");
            Assert.AreEqual(0.5f, v.Alpha, 0.05f);
            Frames(app, 0.25f);
            Assert.IsNull(Vanishing(app), "gone after 0.40 s");
            Drive(app);
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.Wait());
        }

        private static UiItem Vanishing(GameApp app)
        {
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it != null && it.Name != null && it.Name.StartsWith(UiNames.HudStatusVanish, System.StringComparison.Ordinal)) return it;
            }
            return null;
        }

        // ------------------------------------------------------------------ P-56

        /// <summary>
        /// P-56 AC-02: G on a dew → the item picture flies from the hero to the bag button: at 0.25 s it is at OutQuad(0.5) = 75 % of the
        /// straight way and 12 × 4 × 0.75 × 0.25 = 9 up above it (±2 up); at 0.50 s it is gone and the bag button shows its pressed look.
        /// </summary>
        [Test]
        public void P56_AC02_ThePickupFlightArcsToTheBag()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 2, 1);
                b.Item(2, 1, "dew_heal");
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            HudLayer hud = Layer<HudLayer>(app);
            app.ProcessFrame(InputFrame.Key(GameKey.G), 0f);
            string name = UiNames.HudFlightPrefix + "0";
            for (int i = 0; i < 40 && Find(app, name) == null; i++) app.ProcessFrame(InputFrame.None, 0.01f);
            UiItem first = Find(app, name);
            Assert.IsNotNull(first, "the flight starts");
            Vector2 from = first.Rect.center;
            Vector2 to = Centre(UiNames.HudBtnBag);
            app.ProcessFrame(InputFrame.None, 0.25f);
            UiItem mid = Find(app, name);
            Assert.IsNotNull(mid);
            Vector2 straight = Vector2.Lerp(from, to, 0.75f);
            Assert.AreEqual(straight.x, mid.Rect.center.x, 2f * U, "75 % of the way");
            Assert.AreEqual(straight.y - 9f * U, mid.Rect.center.y, 2f * U, "9 up above the straight line");
            Assert.AreEqual(ItemIcons.Key(s.World, "dew_heal"), mid.SpriteKey);
            app.ProcessFrame(InputFrame.None, 0.26f);
            Assert.IsNull(Find(app, name), "0.50 s: arrived");
            Assert.AreEqual(0, hud.FlightCount);
            Assert.IsTrue(app.Services.Ui.ShowsPressed(Find(app, UiNames.HudBtnBag)), "the bag button is pressed");
            Assert.IsNotNull(Find(app, UiNames.HudBagGlow), "and brighter");
            Drive(app);
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.PickUp());
        }

        /// <summary>P-56 AC-03: two pickups of two kinds in one played step → the second flight starts 0.08 s after the first.</summary>
        [Test]
        public void P56_AC03_TwoPickupsInOneStepAreStaggered()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 2, 1);
                b.Item(2, 1, "dew_heal");
                b.Item(2, 1, "glow_fruit");
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            StepResult r = s.Testing.Repeat(Command.PickUp(), 2);
            Assert.AreEqual(2, CountPickups(r), "premise: two kinds in one result");
            app.Services.Player.Enqueue(r);
            string one = UiNames.HudFlightPrefix + "0", two = UiNames.HudFlightPrefix + "1";
            for (int i = 0; i < 40 && Find(app, one) == null; i++) app.ProcessFrame(InputFrame.None, 0.01f);
            Assert.IsNotNull(Find(app, one), "the first flight");
            Assert.IsNull(Find(app, two), "the second waits");
            app.ProcessFrame(InputFrame.None, 0.07f);
            Assert.IsNull(Find(app, two), "0.07 s: not yet");
            app.ProcessFrame(InputFrame.None, 0.02f);
            Assert.IsNotNull(Find(app, two), "0.09 s: started at 0.08 s");
            Drive(app);
            GameSession bare = Scenario(AppRig.Db(app)).Build();
            bare.Testing.Repeat(Command.PickUp(), 2);
            Assert.AreEqual(bare.Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }

        private static int CountPickups(StepResult r)
        {
            int n = 0;
            foreach (GameEvent e in r.Events)
            {
                if (e is ItemPickedUpEvent) n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ P-60

        /// <summary>P-60 AC-01 (layout): the table's rectangles — boss bar, floor, time, guide column (room for a 4-line guide, 42 up),
        /// log, party, busy, skills + toolbar, tag column — do not overlap one another and are on the screen.</summary>
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1920, 1080)]
        public void P60_AC01_TheHudRectanglesDoNotOverlap(int w, int h)
        {
            IReadOnlyDictionary<string, Rect> r = UiLayout.Hud(w, h);
            string[] table =
            {
                UiNames.HudBoss, UiNames.HudFloor, UiNames.HudTime, UiNames.HudGuide, UiNames.HudLog, UiNames.HudParty, UiNames.HudBusy,
                UiNames.HudBar, UiNames.HudTags,
            };
            int u = UiZoom.U(w, h);
            Assert.GreaterOrEqual(r[UiNames.HudGuide].height, 42 * u, "a 4-line guide fits");
            for (int i = 0; i < table.Length; i++)
            {
                Rect a = r[table[i]];
                Assert.IsTrue(a.xMin >= 0 && a.yMin >= 0 && a.xMax <= w && a.yMax <= h, table[i] + " on screen");
                for (int j = i + 1; j < table.Length; j++) Assert.IsFalse(a.Overlaps(r[table[j]]), table[i] + " / " + table[j]);
            }
            for (int k = 0; k < 5; k++)
            {
                RectInt s = UiLayout.TagSlotUp(w, h, k);
                Rect slot = new Rect(s.x * u, s.y * u, s.width * u, s.height * u);
                Assert.IsTrue(slot.xMin >= r[UiNames.HudTags].xMin && slot.yMin >= r[UiNames.HudTags].yMin && slot.xMax <= r[UiNames.HudTags].xMax &&
                              slot.yMax <= r[UiNames.HudTags].yMax, "slot " + k + " inside the tag column");
            }
        }

        /// <summary>P-60 AC-02: the opaque HUD rectangles cover less than 20 % of the screen (10.1 % at 640×360 up, 12.6 % at 512×360).</summary>
        [TestCase(1024, 720, 0.126f)]
        [TestCase(1280, 720, 0.101f)]
        [TestCase(1920, 1080, 0.101f)]
        public void P60_AC02_TheHudCoversLessThanAFifth(int w, int h, float expected)
        {
            float f = UiLayout.HudFootprint(w, h);
            Assert.Less(f, 0.20f);
            Assert.AreEqual(expected, f, 0.002f);
        }

        // ------------------------------------------------------------------ P-61

        /// <summary>P-61 AC-01: the busy icon is there in the frame a move clip starts and gone in the frame it ends (input ready); it is
        /// click-through. Not shown when idle.</summary>
        [Test]
        public void P61_AC01_BusyWhileABlockingClipPlays()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 1, 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            HudLayer hud = Layer<HudLayer>(app);
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.IsFalse(hud.BusyShown);
            Assert.IsNull(Find(app, UiNames.HudBusy));
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            Assert.IsTrue(app.Services.Player.Blocking, "premise: the move clip");
            Assert.IsTrue(hud.BusyShown, "the frame it starts");
            UiItem busy = Find(app, UiNames.HudBusy);
            Assert.IsNotNull(busy);
            Assert.IsTrue(busy.ClickThrough);
            Assert.IsFalse(app.Services.Ui.HitTest(busy.Rect.center), "clicks go to the board");
            Assert.AreEqual(8f * U, busy.Rect.width);
            int frames = 0;
            while (app.Services.Player.Blocking && frames++ < 100)
            {
                app.ProcessFrame(InputFrame.None, 0.02f);
                Assert.AreEqual(app.Services.Player.Blocking, hud.BusyShown, "follows the blocking clip frame by frame");
            }
            Assert.IsFalse(hud.BusyShown, "gone at input-ready");
            Assert.IsNull(Find(app, UiNames.HudBusy));
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.Move(Dir.E, true));
        }

        /// <summary>P-61 AC-02: during Travel the icon shows with "아무 키: 멈추기"; both go in the frame the last step's playback ends.</summary>
        [Test]
        public void P61_AC02_TravelShowsAnyKeyStops()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 3);
                b.Hero("sparknut", 1, 1, 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            HudLayer hud = Layer<HudLayer>(app);
            AppRig.ClickCell(app, new Pos(6, 1));
            Command travel = app.Services.Router.LastIssued;
            Assert.AreEqual(CommandKind.Travel, travel.Kind);
            app.ProcessFrame(InputFrame.None, 0.02f);
            Assert.IsTrue(hud.BusyShown);
            Assert.AreEqual(HudTexts.BusyText, Find(app, UiNames.HudBusyText).Text);
            Assert.IsTrue(Find(app, UiNames.HudBusyText).ClickThrough);
            int frames = 0;
            while ((app.IsPlaying || app.Services.Router.AutoPhase) && frames++ < 500) app.ProcessFrame(InputFrame.None, 0.02f);
            Assert.AreEqual(new Pos(6, 1), s.World.Hero.Pos, "premise: arrived");
            Assert.IsFalse(hud.BusyShown, "the frame the last playback ended");
            Assert.IsNull(Find(app, UiNames.HudBusyText));
            Assert.IsNull(Find(app, UiNames.HudBusy));
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), travel);
        }

        /// <summary>P-61 AC-03: the icon's step is floor(app time × 12) mod 8 — after 0.5 s hidden it shows that value, not step 0.</summary>
        [Test]
        public void P61_AC03_TheAngleFollowsTheAppTime()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 3);
                b.Hero("sparknut", 1, 1, 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            HudLayer hud = Layer<HudLayer>(app);
            Key(app, GameKey.D);
            Assert.IsFalse(hud.BusyShown);
            app.ProcessFrame(InputFrame.None, 0.5f);
            app.ProcessFrame(InputFrame.None, 0.013f);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            Assert.IsTrue(hud.BusyShown);
            int expected = ((int)Mathf.Floor((float)app.Services.FxTime * HudLayer.BusyStepsPerSecond)) % 8;
            Assert.AreEqual(expected, hud.BusyStep);
            Assert.AreEqual(expected.ToString(), Find(app, UiNames.HudBusy).Text);
            Drive(app);
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.Move(Dir.E, true), Command.Move(Dir.E, true));
        }

        /// <summary>
        /// P-61 with 070's art (087, review 070 R-3): the drawn busy icon is the <c>ui_busy</c> frame of the rotation step — step =
        /// floor(app time × 12) mod 8 (45° each), frame = step mod 4 (the art's 4 frames 0°/45°/90°/135°; the seed is point-symmetric).
        /// Checked on every frame of a Travel (1280×720) through <c>UiRoot.IconOf</c>, the sprite the GUI draws; at least two different
        /// steps, at least one off frame 0, are seen — a sprite stuck on frame 0 fails.
        /// </summary>
        [Test]
        public void P61_TheBusyArtShowsTheFrameOfTheStep()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 3);
                b.Hero("sparknut", 1, 1, 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            HudLayer hud = Layer<HudLayer>(app);
            SpriteBank bank = app.Services.Sprites;
            Assert.IsTrue(bank.Has("ui_busy"), "premise: 070's busy art is shipped");
            Assert.AreEqual(4, bank.FrameCount("ui_busy"), "premise: 4 frames");
            var art = new Sprite[4];
            for (int f = 0; f < 4; f++) art[f] = bank.Get("ui_busy", f);
            Assert.AreNotEqual(art[0], art[1], "premise: distinct frame sprites");

            AppRig.ClickCell(app, new Pos(6, 1));
            Command travel = app.Services.Router.LastIssued;
            Assert.AreEqual(CommandKind.Travel, travel.Kind);
            var steps = new HashSet<int>();
            bool offFrame0 = false;
            int frames = 0;
            while ((app.IsPlaying || app.Services.Router.AutoPhase) && frames++ < 500)
            {
                app.ProcessFrame(InputFrame.None, 0.02f);
                if (!hud.BusyShown) continue;
                int step = (int)Mathf.Floor((float)app.Services.FxTime * 12f) % 8;
                Assert.AreEqual(step, hud.BusyStep, "premise: the step of the app time");
                UiItem busy = Find(app, UiNames.HudBusy);
                Assert.IsNotNull(busy);
                Assert.AreSame(art[step % 4], app.Services.Ui.IconOf(busy), "step " + step + " draws frame " + (step % 4));
                steps.Add(step);
                if (step % 4 != 0) offFrame0 = true;
            }
            Assert.AreEqual(new Pos(6, 1), s.World.Hero.Pos, "premise: arrived");
            Assert.GreaterOrEqual(steps.Count, 2, "two times with different steps");
            Assert.IsTrue(offFrame0, "a step whose frame is not 0 was drawn");
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), travel);
        }

        /// <summary>
        /// P-50 / P-54 focus mark (087, review 070 R-5): with a focused wild the <c>ui_icon_focus</c> art is drawn at 8U × 8U (1 ap = 1 up;
        /// U 2 at 1280×720, 3 at 1920×1080 — P-50 table), and its visible 6×6 (ap 1..6, the art has a 1 ap clear margin) lies inside the
        /// 10×10 up mode cell at the right end of the light row — P-60 party panel (4, H − 98, 112, 94), P-54 light row 112×10 at its
        /// bottom, so the cell is (106, H − 14, 10, 10) up — over the top-right pixel of the 8×8 mode icon in that cell.
        /// </summary>
        [TestCase(1280, 720, 2)]
        [TestCase(1920, 1080, 3)]
        public void P50_P54_TheFocusMarkIsDrawnAt8UBy8U(int w, int h, int u)
        {
            GameApp app = Boot(w, h);
            ScenarioBuilder Scenario(ContentDb db, out PutSpec wild)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(8, 3);
                b.Hero("sparknut", 1, 1, 1);
                wild = b.Put("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Sleeping).Next(100);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app), out PutSpec w0));
            Command focus = Command.Focus(w0.Id);
            app.Services.Host.Submit(focus);
            Drive(app);
            Frames(app, 0.1f);
            Assert.AreEqual(w0.Id, s.World.Party.FocusId, "premise: the wild is focused");
            Assert.IsTrue(app.Services.Sprites.Has("ui_icon_focus"), "premise: 070's focus art is shipped");

            var items = new List<UiItem>();
            Layer<HudLayer>(app).Build(w, h, items);
            UiItem mark = null;
            foreach (UiItem it in items)
            {
                if (it.SpriteKey == "ui_icon_focus") mark = it;
            }
            Assert.IsNotNull(mark, "the focus mark is drawn from the art");
            Assert.AreEqual(8f * u, mark.Rect.width, "8U wide");
            Assert.AreEqual(8f * u, mark.Rect.height, "8U high");
            Assert.IsTrue(OnGrid(mark.Rect.x, u) && OnGrid(mark.Rect.y, u), "on the U grid: " + mark.Rect);

            int vh = h / u;
            var cell = new Rect(106 * u, (vh - 14) * u, 10 * u, 10 * u);
            var visible = new Rect(mark.Rect.x + u, mark.Rect.y + u, 6 * u, 6 * u);
            Assert.IsTrue(cell.xMin <= visible.xMin && visible.xMax <= cell.xMax && cell.yMin <= visible.yMin && visible.yMax <= cell.yMax,
                "the visible 6×6 " + visible + " is inside the mode cell " + cell);
            var modeIcon = new Rect(cell.x + u, cell.y + u, 8 * u, 8 * u);
            Assert.IsTrue(visible.Contains(new Vector2(modeIcon.xMax - 0.5f * u, modeIcon.yMin + 0.5f * u)),
                "over the mode icon's top-right pixel " + modeIcon);
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app), out _), focus);
        }

        /// <summary>
        /// P-60 AC-04, the live HUD wiring (review 067 F-15), 1280×720: several short log entries and a newest entry wider than 220 up →
        /// 5 rows "hud-log-line-0..4"; the newest entry is wrapped at a space into 2 rows no wider than 220 up (as measured with the
        /// HUD's own small font size) drawn at alpha 1.0, the older rows at 0.85; the rows sit inside the log rectangle, newest at the
        /// bottom.
        /// </summary>
        [Test]
        public void P60_AC04_TheHudLogWrapsAt220UpAndFadesOlderRows()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db, out PutSpec h)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                h = b.Hero("sparknut", 1, 1, 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app), out PutSpec hero));
            s.Testing.GiveExp(hero.Id, 200);   // several level-ups and learned moves: short log entries
            Assert.GreaterOrEqual(s.World.Log.Lines.Count, 4, "premise: several log entries");
            int px = UiZoom.FontPx(UiFont.Small, U);
            Font font = app.Services.Ui.Font;
            System.Func<string, int> measure = t => TextMeasure.Width(t, px, font);
            var words = new List<string>();
            for (int i = 0; measure(string.Join(" ", words)) <= 260 * U; i++) words.Add("긴알림" + i);
            string longNotice = string.Join(" ", words);
            Assert.Greater(measure(longNotice), 220 * U, "premise: the newest entry is wider than 220 up");
            Frames(app, 0.1f);   // the router takes the attached session first (it clears old notices then)
            app.Services.Notices.Show(longNotice, false);
            Frames(app, 0.1f);
            Assert.AreEqual(longNotice, app.Services.Notices.Current, "premise: the notice is up");

            Rect log = UiLayout.Hud(W, H)[UiNames.HudLog];
            var rows = new List<UiItem>();
            for (int i = 0; i < 10; i++)
            {
                UiItem it = Find(app, HudLayer.LogLineName(i));
                if (it != null) rows.Add(it);
            }
            var dump = new List<string>();
            foreach (UiItem r in rows) dump.Add(r.Text + "@" + r.Alpha);
            Assert.AreEqual(5, rows.Count, "five rows at 1280×720: " + string.Join(" | ", dump));
            UiItem last = rows[4], before = rows[3];
            Assert.AreEqual(longNotice, before.Text + " " + last.Text, "the newest entry split at a space into the last two rows: " + string.Join(" | ", dump));
            foreach (UiItem r in new[] { before, last })
            {
                Assert.LessOrEqual(measure(r.Text), 220 * U, "a row is at most 220 up wide");
                Assert.AreEqual(HudLayer.LogNewestAlpha, r.Alpha, 1e-4f, "the newest entry at alpha 1.0");
            }
            for (int i = 0; i < 3; i++) Assert.AreEqual(HudLayer.LogOlderAlpha, rows[i].Alpha, 1e-4f, "older rows at 0.85");
            Assert.AreEqual(1f, HudLayer.LogNewestAlpha);
            Assert.AreEqual(0.85f, HudLayer.LogOlderAlpha);
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(log.Contains(rows[i].Rect.center), "inside the log rectangle");
                if (i > 0) Assert.Greater(rows[i].Rect.y, rows[i - 1].Rect.y, "newest at the bottom");
            }
            Assert.AreEqual(log.yMax, last.Rect.yMax, 1e-3f);
            Assert.AreEqual(0, AppRig.Commands(app));
        }

        /// <summary>
        /// P-60 AC-03 (review 067 F-4; CPU form, AD-78): no box behind the log at 1280×720 with 5 rows — the log button's style has no
        /// background in any state, and every item over the log rectangle is that button or a click-through text row (or its shadow):
        /// no Panel, no Icon, so the pixels between the letters are the board's.
        /// </summary>
        [Test]
        public void P60_AC03_NoBoxBehindTheLog()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db, out PutSpec h)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                h = b.Hero("sparknut", 1, 1, 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app), out PutSpec hero));
            s.Testing.GiveExp(hero.Id, 200);
            Frames(app, 0.2f);
            Assert.IsNotNull(Find(app, HudLayer.LogLineName(4)), "premise: five log rows");
            var skin = app.Services.Ui.Skin as UiSkin;
            Assert.IsNotNull(skin);
            GUIStyle style = skin.Get(UiItemKind.Button, UiStyles.Log, null, app.Services.Ui.FontSize);
            Assert.IsNull(style.normal.background, "normal");
            Assert.IsNull(style.hover.background, "hover");
            Assert.IsNull(style.active.background, "active");
            Assert.IsNull(style.focused.background, "focused");
            Rect log = UiLayout.Hud(W, H)[UiNames.HudLog];
            int texts = 0;
            bool aboveBoard = false;   // the screen layers under the HUD (the game screen's holder) are the board's place
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it != null && it.Name != null && it.Name.StartsWith("hud-", System.StringComparison.Ordinal)) aboveBoard = true;
                if (!aboveBoard || it == null || !it.Visible || !it.Rect.Overlaps(log)) continue;
                if (it.Name == UiNames.HudLog)
                {
                    Assert.AreEqual(UiItemKind.Button, it.Kind);
                    Assert.AreEqual(UiStyles.Log, it.Style);
                    Assert.AreEqual(0, it.TextColor.Value.a, "the button draws no text of its own");
                    continue;
                }
                Assert.AreEqual(UiItemKind.Label, it.Kind, (it.Name ?? "(unnamed)") + " over the log is a text row, not a box");
                Assert.IsTrue(it.ClickThrough, (it.Name ?? "(unnamed)") + " is click-through");
                texts++;
            }
            Assert.AreEqual(10, texts, "5 rows and their 5 shadows");
        }

        /// <summary>A defeat with a visible wild (danger tag + count), an ally with a status icon and log rows: 퐁당이 HP 1 burnt dies on
        /// the burn tick of a Wait.</summary>
        private static ScenarioBuilder BusyDefeat(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(7, 5);
            b.Seed(5);
            b.Hero("puddlit", 1, 3, 3).Hp(1).Status("burn", 3);
            b.Put("clodpup", 1, Side.Ally, 2, 3).Status("guarded", 9);
            b.Put("clodpup", 1, Side.Wild, 6, 3).Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        /// <summary>
        /// P-60 AC-06 (review 067 F-4; ARCHITECTURE §14.5 "새 HUD 요소의 HudAlpha"): in the P-23 defeat the HUD items 067 added are drawn at
        /// the HUD alpha — at 1.15 s the danger tag, its count, the HP number, a status icon, a log row and the wait button are at 0.50
        /// (±0.02); at 1.90 s and 4.20 s none of them is drawn. On the 2 → 3 floor card the fader is opaque from 0.30 s to 1.20 s and is
        /// drawn after (above) every HUD item.
        /// </summary>
        [Test]
        public void P60_AC06_NewHudItemsFollowTheHudAlpha()
        {
            Wp3Rig rig = Wp3Rig.Start(BusyDefeat);
            rig.S.Ui.ScreenSize = new Vector2Int(W, H);   // the fixture size (batch mode's Screen is 640×480)
            rig.Frame();
            string[] names =
            {
                UiNames.HudTagDanger, UiNames.HudTagCount, UiNames.HudHp(0), UiNames.HudStatus(1, 0), HudLayer.LogLineName(0), UiNames.HudBtnWait,
            };
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i] != HudLayer.LogLineName(0)) Assert.IsNotNull(rig.S.Ui.Find(names[i]), "premise: " + names[i] + " before the defeat");
            }
            rig.Press(GameKey.Space);   // the burn tick and the faint write the first log rows
            if (!rig.Director.DefeatActive) rig.RunUntil(() => rig.Director.DefeatActive, 300);
            Assert.AreEqual(RunResult.Defeat, rig.Session.World.Run.Result, "premise: the run is lost");
            rig.Run(1.15f);
            Assert.AreEqual(0.50f, rig.S.HudAlpha, 0.02f, "premise: the HUD alpha");
            foreach (string n in names)
            {
                UiItem it = rig.S.Ui.Find(n);
                Assert.IsNotNull(it, n + " at 1.15 s");
                // a log row keeps its own P-60 alpha (older rows 0.85) under the HUD alpha
                float own = n == HudLayer.LogLineName(0) && rig.S.Ui.Find(HudLayer.LogLineName(1)) != null ? HudLayer.LogOlderAlpha : 1f;
                Assert.AreEqual(0.50f * own, it.Alpha, 0.02f, n + " is drawn at the HUD alpha");
            }
            rig.Run(0.75f);
            foreach (string n in names) Assert.IsNull(rig.S.Ui.Find(n), n + " gone at 1.90 s");
            rig.Run(2.30f);
            foreach (string n in names) Assert.IsNull(rig.S.Ui.Find(n), n + " gone at 4.20 s");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-60 AC-06, the floor card part (review 067 F-4): from 0.30 s to 1.20 s of the 2 → 3 card the fader is opaque and comes
        /// after every HUD item in the drawn list (drawn above it).</summary>
        [Test]
        public void P60_AC06_TheFaderCoversTheHudDuringTheFloorCard()
        {
            Wp3Rig rig = Wp3Rig.Start(Wp3Rig.OnStairs(2));
            rig.S.Ui.ScreenSize = new Vector2Int(W, H);   // BUG-SPIRITDEPTHS-067-1: batch mode's Screen is 640×480
            rig.Frame();
            Assert.IsNotNull(rig.S.Ui.Find(UiNames.HudHp(0)), "premise: the HUD before the card");
            Assert.AreEqual(new Vector2Int(W, H), rig.S.Ui.ScreenSize, "premise: the UI screen is the fixture size");
            rig.PressUntilCard(GameKey.Enter);   // card time 0 (FloorCardTests: k frames later = k × Dt)
            rig.Run(0.30f);
            int checkedFrames = 0, hudSeen = 0;
            for (float t = 0.30f; t <= 1.20f + 1e-4f; t += 0.10f)
            {
                Assert.AreEqual(1f, rig.S.Fader.Alpha, 1e-4f, "opaque at card time " + t);
                IReadOnlyList<UiItem> items = rig.S.Ui.Items;
                int fader = -1, lastHud = -1;
                for (int i = 0; i < items.Count; i++)
                {
                    string n = items[i]?.Name;
                    if (n == ScreenFader.ItemName) fader = i;
                    else if (n != null && n.StartsWith("hud-", System.StringComparison.Ordinal)) lastHud = i;
                }
                Assert.GreaterOrEqual(fader, 0, "the fader is drawn at " + t);
                Assert.AreEqual(1f, items[fader].Alpha, 1e-4f);
                Assert.AreEqual(new Rect(0, 0, W, H), items[fader].Rect, "over the whole screen");
                Assert.Less(lastHud, fader, "every HUD item is drawn before (under) the fader at " + t);
                if (lastHud >= 0) hudSeen++;
                checkedFrames++;
                rig.Run(0.10f);
            }
            Assert.AreEqual(10, checkedFrames);
            Assert.Greater(hudSeen, 0, "premise: the HUD is in the list under the fader on some card frames");
            rig.AssertRulesUnchanged();
        }

        // ------------------------------------------------------------------ review 067 F-11 / F-16 a / W-3 / F-12

        /// <summary>Review 067 F-11 (P-54 "HP 막대 … 위에 hp/max"): the HP number lies on the 64×4 up bar — inside it left to right and
        /// covering its height — and even "999/999" stays inside the bar and the card's 5 up border.</summary>
        [Test]
        public void F11_TheHpNumberSitsOnTheBar()
        {
            GameApp app = Boot();
            AppRig.Attach(app, Busy(AppRig.Db(app)));
            Frames(app, 0.2f);
            Rect card = UiLayout.Hud(W, H)[UiNames.HudMember(0)];
            Rect bar = HudLayer.HpBarRect(card, U);
            Assert.AreEqual(new Rect(card.x + 26 * U, card.y + 10 * U, 64 * U, 4 * U), bar);
            UiItem hp = Find(app, UiNames.HudHp(0));
            Assert.AreEqual("24/24", hp.Text);
            foreach (Rect r in new[] { hp.Rect, HudLayer.HpNumberRect(card, "100/100", U), HudLayer.HpNumberRect(card, "999/999", U) })
            {
                Assert.GreaterOrEqual(r.xMin, bar.xMin, r + " starts on the bar");
                Assert.LessOrEqual(r.xMax, bar.xMax, r + " ends on the bar");
                Assert.LessOrEqual(r.yMin, bar.yMin, r + " covers the bar's top");
                Assert.GreaterOrEqual(r.yMax, bar.yMax, r + " covers the bar's bottom");
                Assert.LessOrEqual(r.xMax, card.xMax - 5 * U, r + " inside the card border");
                Assert.GreaterOrEqual(r.yMin, card.yMin + 5 * U);
                Assert.LessOrEqual(r.yMax, card.yMax - 5 * U);
            }
        }

        /// <summary>Review 067 F-16 a (P-54): an HP drop shows the lost part of the bar #F4F1E8 for 0.15 s (from the new fill to the old).</summary>
        [Test]
        public void F16_TheLostHpPartFlashesForAMoment()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            GameSession s = AppRig.Attach(app, b);
            Frames(app, 0.2f);
            Assert.IsNull(Find(app, UiNames.HudHpLost(0)), "premise: full HP, nothing lost");
            Assert.AreEqual(24, s.World.Hero.MaxHp, "premise");
            s.Testing.SetHp(hero.Id, 12);
            app.ProcessFrame(InputFrame.None, 0.05f);
            UiItem lost = Find(app, UiNames.HudHpLost(0));
            Assert.IsNotNull(lost, "the lost part");
            Rect bar = HudLayer.HpBarRect(UiLayout.Hud(W, H)[UiNames.HudMember(0)], U);
            Assert.AreEqual(new Rect(bar.x + 32 * U, bar.y, 32 * U, bar.height), lost.Rect, "from 12/24 (32 up) to 24/24 (64 up)");
            Assert.AreSame(app.Services.Swatches.Solid(UiPalette.HpLost), lost.Sprite, "#F4F1E8");
            Frames(app, 0.10f);
            Assert.IsNotNull(Find(app, UiNames.HudHpLost(0)), "still at 0.10 s");
            Frames(app, 0.05f);
            Assert.IsNull(Find(app, UiNames.HudHpLost(0)), "gone at 0.15 s");
            s.Testing.SetHp(hero.Id, 20);
            app.ProcessFrame(InputFrame.None, 0.05f);
            Assert.IsNull(Find(app, UiNames.HudHpLost(0)), "a rise shows nothing");
        }

        /// <summary>Review 067 F-16 a (P-54): after a level-up the "LV n" number is 2× (same right and top edges) and 1× again after
        /// 0.20 s.</summary>
        [Test]
        public void F16_TheLevelNumberPopsAfterALevelUp()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db, out PutSpec h)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                h = b.Hero("sparknut", 1, 1, 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app), out PutSpec hero));
            Frames(app, 0.1f);
            Rect one = Find(app, UiNames.HudLevel(0)).Rect;
            Assert.AreEqual(PixelTextCache.SizeUp("LV1").y * U, one.height, "premise: 1×");
            StepResult r = s.Testing.GiveExp(hero.Id, 10);
            app.Services.Player.Enqueue(r);
            bool popped = false;
            for (int i = 0; i < 40 && !popped; i++)
            {
                app.ProcessFrame(InputFrame.None, 0.02f);
                popped = Find(app, UiNames.HudFlash(0)) != null;
            }
            Assert.IsTrue(popped, "premise: the level-up moment");
            UiItem big = Find(app, UiNames.HudLevel(0));
            Assert.AreEqual("LV2", big.Text);
            Assert.AreEqual(PixelTextCache.SizeUp("LV2", 2).y * U, big.Rect.height, "2×");
            Assert.AreEqual(one.xMax, big.Rect.xMax, "same right edge");
            Assert.AreEqual(one.yMin, big.Rect.yMin, "same top edge");
            Frames(app, 0.22f, 0.02f);
            UiItem small = Find(app, UiNames.HudLevel(0));
            Assert.AreEqual(PixelTextCache.SizeUp("LV2").y * U, small.Rect.height, "1× after 0.20 s");
            Assert.AreEqual(one.position, small.Rect.position);
            Drive(app);
            GameSession bare = Scenario(AppRig.Db(app), out PutSpec h2).Build();
            bare.Testing.GiveExp(h2.Id, 10);
            Assert.AreEqual(bare.Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>Review 067 F-16 a (P-54): an evolution cross-fades the portrait — the old species picture over the new one, alpha
        /// 1 → 0 in 0.30 s.</summary>
        [Test]
        public void F16_EvolutionCrossFadesThePortrait()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db, out PutSpec h)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                h = b.Hero("sparknut", 9, 2, 3);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app), out PutSpec hero));
            Frames(app, 0.1f);
            StepResult r = s.Testing.GiveExp(hero.Id, 400);
            Assert.AreEqual("hearthtail", s.World.Hero.SpeciesId, "premise: evolved");
            app.Services.Player.Enqueue(r);
            UiItem fade = null;
            float seen = 0f;
            for (int i = 0; i < 200 && fade == null; i++)
            {
                app.ProcessFrame(InputFrame.None, 0.01f);
                fade = Find(app, UiNames.HudEvolveFade(0));
                seen = (float)app.Services.FxTime;
            }
            Assert.IsNotNull(fade, "the old picture fades");
            Assert.AreEqual(SpriteKeys.Creature("sparknut"), fade.SpriteKey);
            Assert.AreEqual(Find(app, UiNames.HudPicture(0)).Rect, fade.Rect, "over the portrait");
            Assert.AreEqual(SpriteKeys.Creature("hearthtail"), Find(app, UiNames.HudPicture(0)).SpriteKey, "the new species below");
            Assert.Greater(fade.Alpha, 0.9f, "starts opaque");
            app.ProcessFrame(InputFrame.None, 0.15f);
            Assert.AreEqual(0.5f, Find(app, UiNames.HudEvolveFade(0)).Alpha, 0.06f, "half way at 0.15 s");
            app.ProcessFrame(InputFrame.None, 0.16f);
            Assert.IsNull(Find(app, UiNames.HudEvolveFade(0)), "gone after 0.30 s");
            Drive(app);
            GameSession bare = Scenario(AppRig.Db(app), out PutSpec h2).Build();
            bare.Testing.GiveExp(h2.Id, 400);
            Assert.AreEqual(bare.Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>Review 067 W-3: a cooling move replaced by learning a new one (ready) is not "ready" — no sfx_ui_ready, no flash.</summary>
        [Test]
        public void W3_ReplacingACoolingMoveIsNotReady()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            PutSpec hero = b.Hero("sparknut", 4, 1, 1).Moves("spark_flick", "bump", "cinder_nip").Cooldown("cinder_nip", 5.0);
            GameSession s = AppRig.Attach(app, b);
            Frames(app, 0.1f);
            Assert.AreEqual("5", Find(app, UiNames.HudMoveTurns(3)).Text, "premise: cinder_nip cooling");
            int ready = app.Services.Sound.PlayCount(UiSounds.Ready);
            s.Testing.GiveExp(hero.Id, s.World.Content.NeedExp(4));
            Assert.AreEqual(SessionState.AwaitingLearnChoice, s.State, "premise: hearth_glow wants a slot");
            Frames(app, 0.1f);
            SpiritDepths.Tests.PlayMode.Windows.WinRig.Ctx(app).Submit(Command.LearnChoice(hero.Id, 3));
            Assert.AreEqual("hearth_glow", s.World.Hero.MoveSlots[2], "premise: slot 3 replaced");
            Frames(app, 0.3f);
            Assert.IsNull(Find(app, UiNames.HudMoveTurns(3)), "premise: the new move is ready");
            Assert.AreEqual(ready, app.Services.Sound.PlayCount(UiSounds.Ready), "no ready sound");
            Assert.IsNull(Find(app, UiNames.HudMoveFlash(3)));
        }

        /// <summary>
        /// Review 067 F-12 (CODING_CONVENTION §3 "프레임마다 할당하지 않는다", structural): 300 idle frames of a busy HUD make no pixel
        /// sprite, reuse the same layout dictionary and the same number strings (status turns, tag count, light) and do not rebuild the
        /// static part.
        /// </summary>
        [Test]
        public void F12_IdleFramesMakeNoNewNumbersOrLayouts()
        {
            GameApp app = Boot();
            ScenarioBuilder b = Busy(AppRig.Db(app));
            b.Put("clodpup", 1, Side.Ally, 4, 1).Status("guarded", 450);   // "450": above the small numbers .NET keeps as constants
            AppRig.Attach(app, b);
            Frames(app, 1.0f);
            HudLayer hud = Layer<HudLayer>(app);
            int made = app.Services.PixelText.Made, rebuilds = hud.Rebuilds;
            IReadOnlyDictionary<string, Rect> layout = hud.Layout(W, H);
            string big = Find(app, UiNames.HudStatusTurns(2, 0)).Text;
            Assert.AreEqual("450", big, "premise");
            string turns = Find(app, UiNames.HudStatusTurns(0, 0)).Text, count = Find(app, UiNames.HudTagCount).Text;
            string level = Find(app, UiNames.HudLevel(0)).Text, tip = Find(app, UiNames.HudStatus(0, 0)).Tooltip;
            for (int i = 0; i < 300; i++)
            {
                app.ProcessFrame(InputFrame.None, 0.016f);
                Assert.AreSame(turns, Find(app, UiNames.HudStatusTurns(0, 0)).Text, "the status number string is reused");
                Assert.AreSame(big, Find(app, UiNames.HudStatusTurns(2, 0)).Text, "a big number string is reused too");
                Assert.AreSame(count, Find(app, UiNames.HudTagCount).Text, "the tag count string is reused");
                Assert.AreSame(level, Find(app, UiNames.HudLevel(0)).Text, "the LV string is reused");
                Assert.AreSame(tip, Find(app, UiNames.HudStatus(0, 0)).Tooltip, "the status tooltip is made once");
            }
            Assert.AreEqual(made, app.Services.PixelText.Made, "no new pixel sprite");
            Assert.AreSame(layout, hud.Layout(W, H), "one layout per screen size");
            Assert.AreEqual(rebuilds, hud.Rebuilds, "the static part is not rebuilt");
            Assert.AreNotSame(layout, hud.Layout(1920, 1080), "a new size → a new layout");
        }

        // ------------------------------------------------------------------ P-62

        /// <summary>P-62 AC-03: a disabled HUD button (an empty skill slot) plays no sound when clicked.</summary>
        [Test]
        public void P62_AC03_ADisabledButtonIsSilent()
        {
            GameApp app = Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 1, 1);
            AppRig.Attach(app, b);
            UiItem empty = Find(app, UiNames.HudMove(3));
            Assert.IsFalse(empty.Enabled, "premise: an empty slot");
            int soft = app.Services.Sound.PlayCount(UiSounds.Soft), click = app.Services.Sound.PlayCount(UiSounds.Click);
            Assert.IsFalse(app.Services.Ui.Click(UiNames.HudMove(3)));
            Assert.AreEqual(soft, app.Services.Sound.PlayCount(UiSounds.Soft));
            Assert.AreEqual(click, app.Services.Sound.PlayCount(UiSounds.Click));
            Assert.AreEqual(0, AppRig.Commands(app));
        }
    }
}
