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
            Assert.AreEqual(burn.Tooltip, tip.Shown, "hovering the icon shows it");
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
