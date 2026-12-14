using System.Collections.Generic;
using System.Text.RegularExpressions;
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
using UnityEngine.TestTools;
using CursorMode = SpiritDepths.Runtime.UI.CursorMode;   // CODING_CONVENTION §3: UnityEngine also has a CursorMode

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// The game HUD and log (F-024 HUD list, AC-02 rectangles, AC-03 reject reason; log 4 lines / full 100 lines). Runs come
    /// from ScenarioBuilder → AttachHost; frames from ProcessFrame (no real time).
    /// </summary>
    public class HudTests
    {
        private SpriteBank _bank;

        [TearDown]
        public void TearDown()
        {
            _bank?.Destroy();
            _bank = null;
            GameApp.Shutdown();
        }

        private static UiItem Find(GameApp app, string name) => app.Services.Ui.Find(name);

        /// <summary>8×4 known room: 불씨톨 Lv 1 (2,2) soaked, ally 흙강아지 Lv 1 (3,2), light <paramref name="light"/>.</summary>
        private static GameSession PartyRoom(GameApp app, int light)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 4);
            b.Light(light);
            b.Hero("sparknut", 1, 2, 2).Status("soaked", 3);
            b.Put("clodpup", 1, Side.Ally, 3, 2);
            return AppRig.Attach(app, b);
        }

        private static GameSession Corridor(GameApp app)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 1, 1);
            return AppRig.Attach(app, b);
        }

        private static bool Inside(Rect inner, Rect outer) =>
            inner.xMin >= outer.xMin && inner.yMin >= outer.yMin && inner.xMax <= outer.xMax && inner.yMax <= outer.yMax;

        private static UiItem FindInside(GameApp app, Rect area, System.Predicate<UiItem> match)
        {
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it != null && it.Visible && Inside(it.Rect, area) && match(it)) return it;
            }
            return null;
        }

        [Test]
        public void F024_HudShowsPartyLightExpFloorTimeAndMoves()
        {
            GameApp app = AppRig.Boot();
            ContentDb db = AppRig.Db(app);
            PartyRoom(app, 80);

            UiItem m0 = Find(app, "hud-member-0");
            StringAssert.Contains("불씨톨", m0.Text);
            StringAssert.Contains("Lv 1", m0.Text);
            StringAssert.Contains("흙강아지", Find(app, "hud-member-1").Text);
            Assert.AreEqual(HudTexts.EmptySlot, Find(app, "hud-member-2").Text);
            // 067 P-52 / P-54: the HP value is a pixel number over a 64×4 up bar (FillHp sprite, full width at 24/24).
            int u = UiZoom.U(app.Services.Ui.ScreenSize.x, app.Services.Ui.ScreenSize.y);
            UiItem hp0 = Find(app, UiNames.HudHp(0));
            Assert.AreEqual("24/24", hp0.Text, "HP number (불씨톨 Lv 1 HP 24, R-005)");
            Assert.IsTrue(app.Services.PixelText.Owns(hp0.Sprite), "the HP number is a pixel-font picture");
            Sprite hpFill = app.Services.Swatches.Solid(UiPalette.FillHp);
            Assert.IsNotNull(FindInside(app, m0.Rect, it => it.Kind == UiItemKind.Icon && it.Sprite == hpFill && Mathf.Approximately(it.Rect.width, 64 * u)), "HP bar");
            Assert.IsNotNull(FindInside(app, m0.Rect, it => it.Kind == UiItemKind.Icon && it.SpriteKey == SpriteKeys.Creature("sparknut")), "portrait");
            // P-55: the status icon appears at 2× for 0.10 s (it may stick out of the card then) — found by name.
            Assert.AreEqual(SpriteKeys.StatusIcon("soaked"), Find(app, UiNames.HudStatus(0, 0)).SpriteKey, "status icon");

            // Light 80 ≤ balance.lightDim (150) → "희미함", yellow fill (F-024). 067 P-54: a clear holder row (Text / Fill = the rule
            // values) with a lamp, a 64×4 up track + fill and a 3-digit pixel number.
            UiItem light = Find(app, "hud-light");
            Assert.AreEqual(UiItemKind.Panel, light.Kind);
            Assert.AreEqual(UiStyles.Clear, light.Style);
            Assert.AreEqual(80f / 500f, light.Fill, 1e-5f);
            Sprite dim = app.Services.Swatches.Solid(UiPalette.FillLightDim);
            Assert.IsNotNull(FindInside(app, light.Rect, it => it.Kind == UiItemKind.Icon && it.Sprite == dim), "yellow fill");
            Assert.AreEqual("빛 80/500 · 희미함", light.Text);
            Assert.AreEqual(" 80", Find(app, UiNames.HudLightNumber).Text);

            UiItem exp = Find(app, "hud-exp");
            Assert.AreEqual(0f, exp.Fill);
            Assert.AreEqual("경험치 0/10", exp.Text, "need(1) = 10 (R-012)");
            Assert.IsTrue(Inside(exp.Rect, m0.Rect), "P-54: the experience bar is on the hero card");
            StringAssert.Contains("1층", Find(app, "hud-floor").Text);
            Assert.AreEqual("1", Find(app, UiNames.HudFloorNumber).Text, "P-52: the floor number is a pixel number");
            Assert.AreEqual("시각 0", Find(app, "hud-time").Text);
            Assert.AreEqual("0", Find(app, UiNames.HudTimeNumber).Text);

            UiItem move1 = Find(app, "hud-move-1");
            Assert.AreEqual(UiItemKind.Button, move1.Kind);
            StringAssert.StartsWith("1", move1.Text);
            StringAssert.Contains(db.Move("spark_flick").Name, move1.Text);
            Assert.IsTrue(move1.Enabled);
            Assert.IsNotNull(FindInside(app, move1.Rect, it => it.Kind == UiItemKind.Icon && it.SpriteKey == SpriteKeys.ElementIcon("fire")), "element colour icon");
            Assert.IsFalse(Find(app, "hud-move-2").Enabled, "empty slot");
            StringAssert.Contains("따라와", Find(app, "hud-mode").Text);
            Assert.IsTrue(Find(app, "hud-btn-wait").Enabled);
            Assert.AreEqual(app.Services.Windows.IsRegistered(WindowId.Bag), Find(app, "hud-btn-bag").Enabled);
            Assert.AreEqual(app.Services.Windows.IsRegistered(WindowId.EscMenu), Find(app, "hud-btn-menu").Enabled);
            Assert.AreEqual(UiItemKind.Panel, Find(app, "hud-party").Kind, "a Panel: board clicks under the HUD are blocked (contract-05)");
        }

        [Test]
        public void F024_LightGaugeBands()
        {
            GameApp app = AppRig.Boot();
            PartyRoom(app, 500);
            UiItem light = Find(app, "hud-light");
            Assert.AreEqual(1f, light.Fill);
            Sprite full = app.Services.Swatches.Solid(UiPalette.FillLight);
            Sprite dim = app.Services.Swatches.Solid(UiPalette.FillLightDim);
            Sprite red = app.Services.Swatches.Solid(UiPalette.TrackDanger);
            Assert.IsNotNull(FindInside(app, light.Rect, it => it.Kind == UiItemKind.Icon && it.Sprite == full));

            PartyRoom(app, 0);
            light = Find(app, "hud-light");
            Assert.AreEqual(0f, light.Fill);
            Assert.IsNotNull(FindInside(app, light.Rect, it => it.Kind == UiItemKind.Icon && it.Sprite == red), "0 → red track");
            Assert.IsNull(FindInside(app, light.Rect, it => it.Kind == UiItemKind.Icon && (it.Sprite == full || it.Sprite == dim)), "nothing to fill");
            StringAssert.Contains("꺼져감", light.Text);
        }

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1280, 800)]
        [TestCase(1024, 768)]
        public void F024_AC02_TheHudLayerDrawsTheUiLayoutRectangles(int w, int h)
        {
            GameApp app = AppRig.Boot();
            PartyRoom(app, 500);
            app.Services.Ui.ScreenSize = new Vector2Int(w, h);
            app.ProcessFrame(InputFrame.Empty, 0f);
            foreach (KeyValuePair<string, Rect> e in UiLayout.Hud(w, h))
            {
                if (e.Key == "hud-boss") continue;   // P15 draws the boss bar
                if (e.Key == UiNames.HudGuide || e.Key == UiNames.HudBusy) continue;   // P-60: the guide column / busy row are areas, not items
                if (e.Key.StartsWith(UiNames.HudTagPrefix, System.StringComparison.Ordinal)) continue;   // P-57: a tag only while it applies
                UiItem it = Find(app, e.Key);
                Assert.IsNotNull(it, e.Key);
                Assert.AreEqual(e.Value, it.Rect, e.Key + " uses UiLayout.Hud as is at " + w + "x" + h);
            }
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it == null || !it.Visible) continue;
                Assert.IsTrue(it.Rect.xMin >= 0f && it.Rect.yMin >= 0f && it.Rect.xMax <= w && it.Rect.yMax <= h, it + " off screen at " + w + "x" + h);
            }
        }

        /// <summary>F-024 AC-03 (rewritten by SPIRITDEPTHS-055/058): a rejection that is not quiet (here '.' off the stairs →
        /// NotOnStairs) shows its reason as the newest log line with one reject sound and keeps the time; a quiet one (bumping the wall
        /// → Blocked, F-027 4) shows no line and plays no sound.</summary>
        [Test]
        public void F024_AC03_ARejectedCommandShowsItsReasonAndKeepsTheTime()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app);
            string timeText = Find(app, "hud-time").Text;
            GameTime t = s.World.Now;
            int rejects = app.Services.Sound.PlayCount("sfx_reject");
            app.ProcessFrame(InputFrame.Key(GameKey.Period), 0f);   // descend off the stairs
            app.Services.Player.FinishAll();
            app.ProcessFrame(InputFrame.Empty, 0f);
            Assert.IsFalse(s.LastResult.Accepted);
            Assert.AreEqual(RejectReason.NotOnStairs, s.LastResult.Reject);
            string reason = HudTexts.RejectLine(s.LastResult);
            Assert.IsFalse(string.IsNullOrEmpty(reason));
            string[] log = Find(app, "hud-log").Text.Split('\n');
            Assert.AreEqual(reason, log[log.Length - 1], "the reason is the newest log line");
            Assert.AreEqual(rejects + 1, app.Services.Sound.PlayCount("sfx_reject"), "one reject sound");
            Assert.AreEqual(timeText, Find(app, "hud-time").Text, "time display unchanged");
            Assert.AreEqual(t, s.World.Now);

            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);   // accepted → the reason line goes
            app.Services.Player.FinishAll();
            app.ProcessFrame(InputFrame.Empty, 0f);
            Assert.IsTrue(s.LastResult.Accepted);
            StringAssert.DoesNotContain(reason, Find(app, "hud-log").Text);
            Assert.AreNotEqual(timeText, Find(app, "hud-time").Text);

            // Quiet: (2,0) above the hero is the wall.
            string before = Find(app, "hud-log").Text;
            timeText = Find(app, "hud-time").Text;
            rejects = app.Services.Sound.PlayCount("sfx_reject");
            app.ProcessFrame(InputFrame.Key(GameKey.Up), 0f);
            app.Services.Player.FinishAll();
            app.ProcessFrame(InputFrame.Empty, 0f);
            Assert.IsFalse(s.LastResult.Accepted);
            Assert.AreEqual(RejectReason.Blocked, s.LastResult.Reject);
            Assert.AreEqual(before, Find(app, "hud-log").Text, "no reason line for a quiet rejection");
            Assert.AreEqual(rejects, app.Services.Sound.PlayCount("sfx_reject"), "no reject sound");
            Assert.AreEqual(timeText, Find(app, "hud-time").Text);
        }

        /// <summary>Bump a very sturdy wild many times so the log fills up to Core's 100 lines (F-024 AC-05 is Core's).</summary>
        private static GameSession LongLog(GameApp app)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 2, 2).Stats(9999, 7, 99, 6);
            b.Put("clodpup", 1, Side.Wild, 3, 2).Stats(9999, 1, 99, 1);
            GameSession s = b.Build();
            for (int i = 0; i < 300 && s.World.Log.Lines.Count < MessageLog.Capacity; i++) s.Submit(Command.Move(Dir.E));
            app.AttachHost(GameHost.Attach(s, new MemorySaveStore()));
            return s;
        }

        [Test]
        public void F024_HudLogShowsTheLastFourLines()
        {
            GameApp app = AppRig.Boot();
            GameSession s = LongLog(app);
            IReadOnlyList<LogLine> lines = s.World.Log.Lines;
            Assert.Greater(lines.Count, UiLayout.HudLogLines);
            var expected = new List<string>();
            for (int i = lines.Count - UiLayout.HudLogLines; i < lines.Count; i++) expected.Add(lines[i].Text);
            Assert.IsTrue(s.LastResult.Accepted);
            Assert.AreEqual(string.Join("\n", expected), Find(app, "hud-log").Text);
        }

        [Test]
        public void F024_FullLogWindowShowsTheStoredLinesAndTakesAllInput()
        {
            GameApp app = AppRig.Boot();
            GameSession s = LongLog(app);
            IReadOnlyList<LogLine> lines = s.World.Log.Lines;
            Assert.AreEqual(MessageLog.Capacity, lines.Count, "Core keeps 100 lines");
            var window = (LogWindow)app.Services.Windows.Get(WindowId.Log);
            GameTime t = s.World.Now;
            string fingerprint = s.Fingerprint();

            app.ProcessFrame(InputFrame.Key(GameKey.L), 0f);
            Assert.IsTrue(window.IsOpen, "L opens the full log");
            Assert.IsNotNull(Find(app, "log-full"));
            Assert.Less(window.PageLines, lines.Count);
            Assert.AreEqual(window.PageLines, window.ShownLines);
            Assert.AreEqual(0, window.Scroll);
            Assert.IsNotNull(FindInside(app, Find(app, "log-full").Rect, it => it.Kind == UiItemKind.Label && it.Text != null && it.Text.EndsWith(lines[lines.Count - 1].Text)),
                "newest line at the bottom");

            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            app.ProcessFrame(InputFrame.Click(new Pos(3, 2)), 0f);
            Assert.AreEqual(t, s.World.Now, "modal: no command while the log is open");
            Assert.AreEqual(fingerprint, s.Fingerprint());

            app.ProcessFrame(InputFrame.Key(GameKey.Up), 0f);
            Assert.AreEqual(1, window.Scroll);
            app.ProcessFrame(InputFrame.Wheel(1), 0f);
            Assert.AreEqual(4, window.Scroll);
            app.ProcessFrame(InputFrame.Key(GameKey.Down), 0f);
            Assert.AreEqual(3, window.Scroll);
            window.ScrollBy(10000);
            Assert.AreEqual(lines.Count - window.PageLines, window.Scroll, "clamped at the oldest line");
            app.ProcessFrame(InputFrame.Empty, 0f);
            Assert.IsNotNull(FindInside(app, Find(app, "log-full").Rect, it => it.Kind == UiItemKind.Label && it.Text != null && it.Text.StartsWith(lines[0].Text)),
                "the oldest stored line");

            app.ProcessFrame(InputFrame.Key(GameKey.Escape), 0f);
            Assert.IsFalse(window.IsOpen);
            Assert.IsNull(Find(app, "log-full"));

            Assert.IsTrue(app.Services.Ui.Click("hud-log"), "a click on the HUD log opens it too");
            Assert.IsTrue(window.IsOpen);
            Assert.IsTrue(app.Services.Ui.Click("btn-log-close"));
            Assert.IsFalse(window.IsOpen);
            app.ProcessFrame(InputFrame.Key(GameKey.L), 0f);
            app.ProcessFrame(InputFrame.Key(GameKey.L), 0f);
            Assert.IsFalse(window.IsOpen, "L toggles");
        }

        /// <summary>8×3 known corridor: 불씨톨 Lv 1 (1,1) (slot 1 = spark_flick, bolt, range 4), a waiting wild frostcap (4,1)
        /// with 200 HP, rolls fixed — the aim's default target.</summary>
        private static GameSession CorridorWithWild(GameApp app)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 3);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("frostcap", 1, Side.Wild, 4, 1).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            return AppRig.Attach(app, b);
        }

        private struct MoveOutcome
        {
            public Pos AimCell;
            public List<Pos> AimPath;
            public string Fingerprint;
            public bool Accepted;
            public RejectReason Reject;
            public CursorMode ModeAfter;
        }

        /// <summary>
        /// One app: slot 1 started by the HUD button (<paramref name="button"/>) or by the 1 key; asserts the aim state (AD-64:
        /// Mode Aim, Slot 1, nothing submitted, time and fingerprint unchanged), then confirms with <paramref name="confirm"/>.
        /// </summary>
        private static MoveOutcome MoveRun(bool button, GameKey confirm)
        {
            string how = (button ? "hud-move-1" : "key 1") + " + " + confirm;
            GameApp app = AppRig.Boot();
            GameSession s = CorridorWithWild(app);
            var cursor = (CursorWindow)app.Services.Windows.Get(WindowId.Cursor);
            StepResult before = s.LastResult;
            GameTime t = s.World.Now;
            string fingerprint = s.Fingerprint();

            if (button) Assert.IsTrue(app.Services.Ui.Click("hud-move-1"), how);
            else app.ProcessFrame(InputFrame.Key(GameKey.Alpha1), 0f);
            app.Services.Player.FinishAll();
            Assert.AreEqual(CursorMode.Aim, cursor.Mode, how + ": aiming (AD-64)");
            Assert.AreEqual(1, cursor.Slot, how);
            Assert.AreSame(before, s.LastResult, how + ": nothing submitted yet");
            Assert.AreEqual(t, s.World.Now, how + ": no time spent");
            Assert.AreEqual(fingerprint, s.Fingerprint(), how + ": nothing changed");
            var o = new MoveOutcome { AimCell = cursor.Cell, AimPath = new List<Pos>(cursor.Path) };

            app.ProcessFrame(InputFrame.Key(confirm), 0f);
            app.Services.Player.FinishAll();
            Assert.AreNotSame(before, s.LastResult, how + ": the confirmation submitted a command");
            o.Fingerprint = s.Fingerprint();
            o.Accepted = s.LastResult.Accepted;
            o.Reject = s.LastResult.Reject;
            o.ModeAfter = cursor.Mode;
            GameApp.Shutdown();
            return o;
        }

        /// <summary>
        /// F-024 "버튼 = 키 경로": 기다리기 = Wait; an empty slot does nothing; hud-move-1 (a targeted move, ready) starts the same
        /// aim as the 1 key (AD-64 — not an immediate <c>UseMove(1)</c>), and confirming it (Enter or the same key) gives exactly
        /// what the key path gives.
        /// </summary>
        [Test]
        public void F024_HudButtonsTakeTheKeyPath()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app);
            GameTime t = s.World.Now;
            Assert.IsTrue(app.Services.Ui.Click("hud-btn-wait"));
            app.Services.Player.FinishAll();
            Assert.AreEqual(t + GameTime.FromTurns(1), s.World.Now, "기다리기 = Wait");
            Assert.IsFalse(app.Services.Ui.Click("hud-move-2"), "empty slot");
            GameApp.Shutdown();

            MoveOutcome key = MoveRun(false, GameKey.Alpha1);
            Assert.AreEqual(new Pos(4, 1), key.AimCell, "premise: the wild is the default target");
            Assert.IsTrue(key.Accepted, "premise: the key path used the move");
            Assert.AreEqual(CursorMode.None, key.ModeAfter);

            foreach (GameKey confirm in new[] { GameKey.Enter, GameKey.Alpha1 })
            {
                MoveOutcome byButton = MoveRun(true, confirm);
                Assert.AreEqual(key.AimCell, byButton.AimCell, confirm + ": the same default target");
                CollectionAssert.AreEqual(key.AimPath, byButton.AimPath, confirm + ": the same aim line");
                Assert.AreEqual(key.Fingerprint, byButton.Fingerprint, confirm + ": the same game state");
                Assert.AreEqual(key.Accepted, byButton.Accepted, confirm.ToString());
                Assert.AreEqual(key.Reject, byButton.Reject, confirm.ToString());
                Assert.AreEqual(key.ModeAfter, byButton.ModeAfter, confirm + ": the aim ended");
            }
        }

        [Test]
        public void P14_TheHudIsRebuiltOnlyWhenTheShownStateChanges()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app);
            HudLayer hud = null;
            foreach (IUiLayer l in app.Services.Ui.Layers)
            {
                if (l is HudLayer h) hud = h;
            }
            Assert.IsNotNull(hud);
            app.ProcessFrame(InputFrame.Empty, 0.1f);
            int builds = hud.Rebuilds;
            UiItem log = Find(app, "hud-log");
            for (int i = 0; i < 3; i++) app.ProcessFrame(InputFrame.Empty, 0.1f);
            Assert.AreEqual(builds, hud.Rebuilds, "same state → the same items");
            Assert.AreSame(log, Find(app, "hud-log"));
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            Assert.Greater(hud.Rebuilds, builds);
            Assert.IsNotNull(s);
        }

        // ------------------------------------------------------------------ fix pass 1 (review 016)

        /// <summary>R-3: under the modal full-log window every HUD button is disabled — IMGUI would give a click inside the window
        /// to the HUD button drawn under it (the HUD draws first).</summary>
        [Test]
        public void R3_HudButtonsDoNotReactUnderTheModalLog()
        {
            GameApp app = AppRig.Boot();
            GameSession s = LongLog(app);
            var window = (LogWindow)app.Services.Windows.Get(WindowId.Log);
            app.ProcessFrame(InputFrame.Key(GameKey.L), 0f);
            Assert.IsTrue(window.IsOpen);
            window.ScrollBy(5);
            app.ProcessFrame(InputFrame.Empty, 0f);
            Assert.IsFalse(app.Services.Ui.Click("hud-log"), "hud-log under the window is disabled");
            Assert.AreEqual(5, window.Scroll, "the scroll was not reset by a click falling through");
            GameTime t = s.World.Now;
            Assert.IsFalse(app.Services.Ui.Click("hud-btn-wait"));
            Assert.IsFalse(app.Services.Ui.Click("hud-move-1"));
            Assert.AreEqual(t, s.World.Now);
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it.Kind == UiItemKind.Button && it.Visible && it.Name != "btn-log-close")
                    Assert.IsFalse(it.Enabled, it + " is enabled under the modal");
            }
            app.ProcessFrame(InputFrame.Key(GameKey.Escape), 0f);
            Assert.IsTrue(Find(app, "hud-log").Enabled, "enabled again once the window closed");
            Assert.IsTrue(Find(app, "hud-btn-wait").Enabled);
        }

        /// <summary>R-4: the full-log page is sized from a conservative line height (≥ 1.4 × the font: Malgun Gothic is ~1.34 em),
        /// and the body is anchored at the bottom without word wrap, so an overflow hides the oldest lines, never the newest.</summary>
        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1280, 800)]
        [TestCase(1024, 768)]
        public void R4_TheFullLogPageFitsItsBodyAndKeepsTheNewestLines(int w, int h)
        {
            Assert.GreaterOrEqual(UiLayout.LogLineHeight(w, h), 1.4f * UiZoom.FontPx(UiFont.Body, UiZoom.U(w, h)), "line height at " + w + "x" + h);
            GameApp app = AppRig.Boot();
            GameSession s = LongLog(app);
            app.Services.Ui.ScreenSize = new Vector2Int(w, h);
            app.ProcessFrame(InputFrame.Key(GameKey.L), 0f);
            var window = (LogWindow)app.Services.Windows.Get(WindowId.Log);
            IReadOnlyList<LogLine> lines = s.World.Log.Lines;
            UiItem body = FindInside(app, Find(app, "log-full").Rect,
                it => it.Kind == UiItemKind.Label && it.Text != null && it.Text.EndsWith(lines[lines.Count - 1].Text));
            Assert.IsNotNull(body);
            Assert.AreEqual(UiStyles.LogBody, body.Style);
            Assert.LessOrEqual(window.PageLines * UiLayout.LogLineHeight(w, h) + 2 * UiLayout.LogBodyPadding, body.Rect.height);
            var skin = new UiSkin();
            GUIStyle style = skin.Get(UiItemKind.Label, UiStyles.LogBody, null, UiZoom.FontPx(UiFont.Body, UiZoom.U(w, h)));
            Assert.AreEqual(TextAnchor.LowerLeft, style.alignment, "overflow goes off the top (oldest lines)");
            Assert.IsFalse(style.wordWrap, "one log line = one text line");
            skin.Release();
        }

        /// <summary>R-5: F-024 "재사용 남은 턴 숫자" — whole turns, rounded up (ready at 1.5 → 2 turns at time 0, 1 turn at time 1).</summary>
        [Test]
        public void F024_MoveSlotsShowTheCooldownTurnsLeft()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 1, 1).Cooldown("spark_flick", 1.5);
            GameSession s = AppRig.Attach(app, b);
            StringAssert.Contains("재사용까지 2턴", Find(app, "hud-move-1").Text);
            Assert.AreEqual("2", Find(app, UiNames.HudMoveTurns(1)).Text, "P-53: the turns left as a 2 up pixel number over the cover");
            Assert.IsNotNull(Find(app, UiNames.HudMoveCover(1)));
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            app.Services.Player.FinishAll();
            app.ProcessFrame(InputFrame.Empty, 0f);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            StringAssert.Contains("재사용까지 1턴", Find(app, "hud-move-1").Text);
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            app.Services.Player.FinishAll();
            app.ProcessFrame(InputFrame.Empty, 0f);
            StringAssert.DoesNotContain("재사용까지", Find(app, "hud-move-1").Text, "ready again");
            Assert.IsNull(Find(app, UiNames.HudMoveTurns(1)), "no cover number when ready");
            StringAssert.Contains("위력 " + s.World.Content.Move("spark_flick").Power, Find(app, "hud-move-1").Text);
        }

        /// <summary>R-5: knot in the member card, region in hud-floor, a non-default party mode in hud-mode.</summary>
        [Test]
        public void F024_HudShowsTheKnotRegionAndPartyMode()
        {
            GameApp app = AppRig.Boot();
            ContentDb db = AppRig.Db(app);
            var b = new ScenarioBuilder(db);
            b.RoomKnown(6, 3);
            b.Mode(PartyMode.Fight);
            b.Hero("sparknut", 1, 1, 1).Knot("sturdy_knot");
            b.Put("clodpup", 1, Side.Ally, 2, 1);
            AppRig.Attach(app, b);
            UiItem m0 = Find(app, "hud-member-0");
            // 067 P-54: the knot is an 8×8 icon on the card whose tooltip is the knot line.
            Assert.IsNotNull(FindInside(app, m0.Rect, it => it.Kind == UiItemKind.Icon && it.Tooltip == "매듭: " + db.Item("sturdy_knot").Name));
            Assert.IsNull(FindInside(app, Find(app, "hud-member-1").Rect, it => it.Tooltip != null && it.Tooltip.StartsWith("매듭")),
                "no knot → no knot icon");
            StringAssert.StartsWith("모드: 싸워", Find(app, "hud-mode").Text);

            GameSession run = ScenarioBuilder.FromNewRun(db, 3, "puddlit").Build();
            app.AttachHost(GameHost.Attach(run, new MemorySaveStore()));
            Assert.AreEqual("1층 · " + db.Region(run.World.Floor.RegionId).Name, Find(app, "hud-floor").Text);
        }

        [Test]
        public void P14_IconsFallBackToPlaceholders()
        {
            GameApp app = AppRig.Boot();
            ContentDb db = AppRig.Db(app);
            _bank = new SpriteBank(null);
            var icons = new IconResolver(_bank, () => db);
            LogAssert.Expect(LogType.Warning, new Regex(@"\[SpriteBank\] picture 'creature_sparknut' missing"));
            Sprite s = icons.Resolve(SpriteKeys.Creature("sparknut"));
            Assert.IsNotNull(s, "a placeholder instead of nothing");
            Assert.IsNull(icons.Resolve(null));
            icons.PlaceholderLook(SpriteKeys.Creature("sparknut"), out Color32 fill, out char letter);
            Assert.IsTrue(db.TryGetElement("fire", out ElementDef fire));
            Assert.AreEqual(SpriteBank.Pack(SpriteBank.ColorOf(fire.ColorHex)), SpriteBank.Pack(fill), "fire colour");
            Assert.AreEqual('S', letter);
            icons.PlaceholderLook(SpriteKeys.StatusIcon("burn"), out fill, out letter);
            Assert.AreEqual(SpriteBank.Pack(SpriteBank.ColorOf(db.Status("burn").IconColorHex)), SpriteBank.Pack(fill));
            Assert.AreEqual('B', letter);
            icons.PlaceholderLook("item_ribbon", out _, out letter);
            Assert.AreEqual('R', letter);
            Assert.IsTrue(app.Services.Ui.IconSource.Target is IconResolver, "the install routes UiRoot icons through the resolver (review 016 W-1)");
        }
    }
}
