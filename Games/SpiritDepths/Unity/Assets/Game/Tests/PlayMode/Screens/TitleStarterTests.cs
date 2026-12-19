using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Save;
using SpiritDepths.Core.Session;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// SPIRITDEPTHS-068 — P-63 animated title (AC-01..04, AC-05's scene), F-029 1 tips / AC-01, P-64 two-step starter select (AC-01..05,
    /// F-029 AC-02 / AC-03) and the title / starter ShotTour scenes. Every test sets <c>Ui.ScreenSize</c> to 960×720 (U 2, frame origin
    /// (0, 0)); CI batch mode is 640×480. Times on a screen are <see cref="ScreenFlow.ScreenTime"/> (title) and
    /// <see cref="ScreenFlow.SinceSelected"/> (starter), advanced with 0.01 s frames.
    /// </summary>
    public class TitleStarterTests
    {
        private const int W = 960, H = 720, U = 2;
        private const float Dt = 0.01f;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static UiItem Find(GameApp app, string name) => app.Services.Ui.Find(name);

        private static ScreenFlow Flow(GameApp app) => (ScreenFlow)app.Services.Screens;

        private static GameApp Boot(ISaveStore store = null)
        {
            GameApp app = AppRig.Boot(store);
            app.Services.Ui.ScreenSize = new Vector2Int(W, H);
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.AreEqual(U, UiZoom.U(W, H), "premise: U 2");
            return app;
        }

        /// <summary>A profile JSON (the codec's own encoding of a new profile) with <paramref name="totalRuns"/> runs and, when given, one
        /// recent defeat record of <paramref name="recentStarter"/>.</summary>
        private static string ProfileJson(int totalRuns, string recentStarter = null)
        {
            string json = ProfileCodec.Encode(new Profile());
            Assert.IsTrue(json.Contains("\"totalRuns\":0"), "premise: compact profile JSON");
            json = json.Replace("\"totalRuns\":0", "\"totalRuns\":" + totalRuns);
            if (recentStarter != null)
            {
                Assert.IsTrue(json.Contains("\"recent\":[]"), "premise: no record yet");
                json = json.Replace("\"recent\":[]", "\"recent\":[{\"result\":\"defeat\",\"floor\":2,\"starter\":\"" + recentStarter +
                                                     "\",\"hero\":\"" + recentStarter + "\",\"level\":3,\"time\":\"40\",\"allies\":[],\"cause\":null,\"seed\":7}]");
            }
            return json;
        }

        private static GameApp BootWithProfile(int totalRuns, string recentStarter = null)
        {
            var store = new MemorySaveStore();
            store.WriteProfile(ProfileJson(totalRuns, recentStarter));
            GameApp app = Boot(store);
            Assert.AreEqual(totalRuns, app.Services.Host.Profile.TotalRuns, "premise: the profile was read");
            return app;
        }

        /// <summary>Shows the title again (title → title has no fade), one 0 s frame: title time 0.</summary>
        private static ScreenFlow TitleFromZero(GameApp app)
        {
            ScreenFlow flow = Flow(app);
            Assert.AreEqual(ScreenId.Title, flow.Current, "premise: on the title");
            app.ProcessFrame(InputFrame.None, 0.5f);
            flow.ShowTitle();
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.AreEqual(ScreenId.Title, flow.Current);
            Assert.AreEqual(0f, flow.ScreenTime, 1e-4f, "premise: title time 0");
            return flow;
        }

        private static void RunTitleTo(GameApp app, float t)
        {
            ScreenFlow flow = Flow(app);
            for (int i = 0; i < 2000 && flow.ScreenTime + 1e-4f < t; i++) app.ProcessFrame(InputFrame.None, Dt);
            Assert.AreEqual(t, flow.ScreenTime, 0.002f, "premise: title time " + t);
        }

        private static void RunSelectedTo(GameApp app, float t)
        {
            ScreenFlow flow = Flow(app);
            for (int i = 0; i < 2000 && flow.SinceSelected + 1e-4f < t; i++) app.ProcessFrame(InputFrame.None, Dt);
            Assert.AreEqual(t, flow.SinceSelected, 0.002f, "premise: " + t + " s after the selection");
        }

        private static int Count(GameApp app, string name)
        {
            int n = 0;
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it != null && it.Name == name) n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ P-63 title

        /// <summary>P-63 AC-01: 1.0 s after the title shows, the four background layers have moved up 3, 6, 10, 16 up (±1).</summary>
        [Test]
        public void P63_AC01_TheFourLayersMoveUpAtTheirSpeeds()
        {
            GameApp app = Boot();
            TitleFromZero(app);
            for (int l = 0; l < 4; l++)
            {
                UiItem tile = Find(app, TitleScreen.LayerName + l + "-0");
                Assert.IsNotNull(tile, "layer " + l + " is drawn");
                Assert.AreEqual(0f, tile.Rect.y, 1e-3f, "0 s: no offset (layer " + l + ")");
            }
            RunTitleTo(app, 1.0f);
            float[] expected = { 3f, 6f, 10f, 16f };
            for (int l = 0; l < 4; l++)
            {
                float offset = -Find(app, TitleScreen.LayerName + l + "-0").Rect.y / U;
                Assert.AreEqual(expected[l], offset, 1f, "layer " + l + ": " + expected[l] + " up after 1.0 s");
            }
        }

        /// <summary>Review 068 R-4 (P-63 "배경만 화면 전체"): at U = 1 window sizes the code-drawn layers need more than 8 tiles; every layer's
        /// tiles cover the whole screen at several times (offsets).</summary>
        [TestCase(1024, 600)]
        [TestCase(800, 600)]
        [TestCase(1280, 687)]
        public void R4_TheLayersCoverTheScreen(int w, int h)
        {
            GameApp app = Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(w, h);
            Assert.AreEqual(1, UiZoom.U(w, h), "premise: U 1");
            TitleFromZero(app);
            foreach (float t in new[] { 0f, 5.0f, 8.5f, 11.3f })
            {
                RunTitleTo(app, t);
                for (int l = 0; l < 4; l++)
                {
                    var tiles = new List<Rect>();
                    string prefix = TitleScreen.LayerName + l + "-";
                    foreach (UiItem it in app.Services.Ui.Items)
                    {
                        if (it != null && it.Name != null && it.Name.StartsWith(prefix, System.StringComparison.Ordinal)) tiles.Add(it.Rect);
                    }
                    Assert.Greater(tiles.Count, 0, "layer " + l + " is drawn");
                    for (float y = 0.5f; y < h; y += 7f)
                    {
                        for (float x = 0.5f; x < w; x += 31f)
                        {
                            bool covered = false;
                            foreach (Rect r in tiles) covered |= r.Contains(new Vector2(x, y));
                            Assert.IsTrue(covered, "layer " + l + " covers (" + x + ", " + y + ") at " + t + " s, " + w + "×" + h);
                        }
                        bool right = false;
                        foreach (Rect r in tiles) right |= r.Contains(new Vector2(w - 0.5f, y));
                        Assert.IsTrue(right, "layer " + l + " covers the right edge at y " + y);
                    }
                    bool bottom = false;
                    foreach (Rect r in tiles) bottom |= r.Contains(new Vector2(w / 2f, h - 0.5f));
                    Assert.IsTrue(bottom, "layer " + l + " covers the bottom edge");
                }
            }
        }

        /// <summary>P-63 AC-02: with no drop landing, the logo glow alpha is 0.15 at 0 s and 0.45 at 2.0 s (±0.02). The drop boost
        /// (P-63 "빛 방울이 닿는 프레임에 덮개 알파 +0.25를 더하고 0.30초 동안 0으로 줄인다"; a drop lands every 1.6 s, so at 3.2 s) from spec
        /// literals only (review 068 W-7): 0.15 + 0.30 × Pulse(t, 4.0) + 0.25 × (1 − (t − 3.2) / 0.30), Pulse(t, T) = 0.5 − 0.5 cos(2πt/T)
        /// — +0.25 at 3.2 s, +0.125 at 3.35 s, nothing at 3.5 s.</summary>
        [Test]
        public void P63_AC02_TheLogoGlowPulses()
        {
            GameApp app = Boot();
            TitleFromZero(app);
            Assert.AreEqual(0.15f, Find(app, TitleScreen.LogoGlowName).Alpha, 0.02f, "0 s");
            RunTitleTo(app, 2.0f);
            Assert.AreEqual(0.45f, Find(app, TitleScreen.LogoGlowName).Alpha, 0.02f, "2.0 s (the last drop landed at 1.6 s)");
            RunTitleTo(app, 3.2f);
            Assert.AreEqual(SpecGlow(3.2f) + 0.25f, Find(app, TitleScreen.LogoGlowName).Alpha, 0.02f, "3.2 s: the landing adds +0.25");
            RunTitleTo(app, 3.35f);
            Assert.AreEqual(SpecGlow(3.35f) + 0.125f, Find(app, TitleScreen.LogoGlowName).Alpha, 0.02f, "3.35 s: half of the boost is left");
            RunTitleTo(app, 3.5f);
            Assert.AreEqual(SpecGlow(3.5f), Find(app, TitleScreen.LogoGlowName).Alpha, 0.02f, "3.5 s: the boost is gone after 0.30 s");
        }

        /// <summary>P-63: the logo glow without a drop boost, 0.15 ↔ 0.45 Pulse(4.0 s), written from the spec (not the screen's function).</summary>
        private static float SpecGlow(float t) => 0.15f + 0.30f * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * t / 4f));

        /// <summary>P-63 AC-03: no control-help footer, one tip line; a profile with 3 runs → tip 4 at 0 s, it starts fading at 8.00 s,
        /// alpha 0 at 8.30 s, tip 5 at alpha 1.0 at 8.60 s.</summary>
        [Test]
        public void P63_AC03_TipsRotateEvery8Seconds()
        {
            GameApp app = BootWithProfile(3);
            TitleFromZero(app);
            KeyMap keys = app.Services.Keys;
            Assert.IsNull(Find(app, UiNames.TitleFooter), "no control-help footer");
            foreach (UiItem it in app.Services.Ui.Items)
            {
                if (it?.Text != null) StringAssert.DoesNotContain("이동 방향키·WASD", it.Text, it.Name);
            }
            Assert.AreEqual(1, Count(app, TitleScreen.TipName), "one tip line");
            UiItem tip = Find(app, TitleScreen.TipName);
            Assert.AreEqual(keys.Format(ScreenTexts.Tips[3]), tip.Text, "0 s: tip 4");
            Assert.AreEqual(1f, tip.Alpha, 1e-4f);
            RunTitleTo(app, 8.0f);
            Assert.AreEqual(keys.Format(ScreenTexts.Tips[3]), Find(app, TitleScreen.TipName).Text, "8.00: still tip 4");
            Assert.AreEqual(1f, Find(app, TitleScreen.TipName).Alpha, 0.04f, "8.00: the fade starts");
            RunTitleTo(app, 8.15f);
            Assert.AreEqual(0.5f, Find(app, TitleScreen.TipName).Alpha, 0.05f, "8.15: half way out");
            Assert.AreEqual(keys.Format(ScreenTexts.Tips[3]), Find(app, TitleScreen.TipName).Text);
            RunTitleTo(app, 8.30f);
            Assert.AreEqual(0f, Find(app, TitleScreen.TipName).Alpha, 0.04f, "8.30: alpha 0");
            RunTitleTo(app, 8.60f);
            Assert.AreEqual("오른쪽 클릭으로 무엇이든 살펴볼 수 있어요.", Find(app, TitleScreen.TipName).Text, "8.60: tip 5");
            Assert.AreEqual(1f, Find(app, TitleScreen.TipName).Alpha, 0.04f, "8.60: alpha 1.0");
            Assert.AreEqual(1, Count(app, TitleScreen.TipName), "still one tip line");
        }

        /// <summary>P-63 AC-04: `쉬기` rebound to V → tip 4 reads "V 키로 쉬어요. 잠든 적만 보일 때도 쉴 수 있어요."</summary>
        [Test]
        public void P63_AC04_TheTipUsesTheBoundKey()
        {
            GameApp app = BootWithProfile(3);
            app.Services.Keys = app.Services.Keys.Assign(KeyAction.Rest, 0, GameKey.V);
            TitleFromZero(app);
            Assert.AreEqual("V 키로 쉬어요. 잠든 적만 보일 때도 쉴 수 있어요.", Find(app, TitleScreen.TipName).Text);
        }

        /// <summary>F-029 AC-01: total runs 0 → tip 1, 3 → tip 4, 6 → tip 1 (6 mod 6 = 0); the menu items and their order are the same as
        /// before (continue / delete save, new run, records, settings, top to bottom).</summary>
        [TestCase(0, 0)]
        [TestCase(3, 3)]
        [TestCase(6, 0)]
        public void F029_AC01_TheFirstTipAndTheMenu(int totalRuns, int tip)
        {
            GameApp app = BootWithProfile(totalRuns);
            TitleFromZero(app);
            Assert.AreEqual(app.Services.Keys.Format(ScreenTexts.Tips[tip]), Find(app, TitleScreen.TipName).Text);
            if (tip == 0) Assert.AreEqual("방향키를 누르고 있으면 계속 걸어요.", Find(app, TitleScreen.TipName).Text, "CONTENT §16.1 tip 1");
            AssertMenuOrder(app, UiNames.BtnNewRun, UiNames.BtnRecords, UiNames.BtnSettings);
            Assert.IsNull(Find(app, UiNames.BtnContinue), "no save: no continue");
        }

        private static void AssertMenuOrder(GameApp app, params string[] names)
        {
            float y = float.NegativeInfinity;
            foreach (string n in names)
            {
                UiItem b = Find(app, n);
                Assert.IsNotNull(b, n);
                Assert.Greater(b.Rect.y, y, n + " is below the previous item");
                Assert.AreEqual(120f * U, b.Rect.width, 1e-3f, "P-63: 120 up wide");
                y = b.Rect.y;
            }
        }

        // ------------------------------------------------------------------ P-64 starter select

        /// <summary>A resumable save: a run started from the title (starter 0), then back to the title (as ScreenFlowTests does).</summary>
        private static GameApp BootWithResumableSave()
        {
            var store = new MemorySaveStore();
            GameApp app = Boot(store);
            Assert.IsTrue(AppRig.ClickAndSettle(app, UiNames.BtnNewRun));
            Assert.IsTrue(AppRig.PickAndDepart(app, 0), "premise: a run");
            app.Services.Screens.ShowTitle();
            AppRig.Settle(app);
            app.Services.Ui.Refresh();
            Assert.AreEqual(SaveSlotStatus.Resumable, app.Services.Host.SaveStatus, "premise: a resumable save");
            return app;
        }

        /// <summary>P-64 AC-01 / F-029 AC-02: a pick button only selects (the screen stays, no session); "출발" starts the run.</summary>
        [Test]
        public void P64_AC01_APickSelectsAndOnlyDepartStarts()
        {
            GameApp app = Boot();
            Assert.IsTrue(AppRig.ClickAndSettle(app, UiNames.BtnNewRun));
            ScreenFlow flow = Flow(app);
            Assert.AreEqual(0, flow.SelectedStarter, "no records → 불씨톨");
            Assert.IsTrue(app.Services.Ui.Click("btn-starter-2"));
            AppRig.Settle(app);
            Assert.AreEqual(2, flow.SelectedStarter, "서리토 selected");
            Assert.AreEqual(ScreenId.Starter, flow.Current, "the screen stays");
            Assert.IsNull(app.Services.Host.Session, "no run yet");
            Assert.AreEqual("서리토", Find(app, StarterScreen.InfoNameLabel).Text, "the info panel follows the selection");
            Assert.IsNotNull(Find(app, StarterScreen.GoName), "the 출발 button");
            Assert.AreEqual(StarterScreen.StartText, Find(app, StarterScreen.GoName).Text);
            Assert.IsTrue(AppRig.ClickAndSettle(app, StarterScreen.GoName));
            Assert.IsNotNull(app.Services.Host.Session, "출발 starts the run");
            Assert.AreEqual("frostbun", app.Services.Host.Session.World.Run.StarterId);
        }

        /// <summary>F-029 AC-02: the newest run's starter (퐁당이) is selected; clicking 서리토 selects it and stays; → wraps to 불씨톨; 2 → 퐁당이;
        /// Enter → a new run with 퐁당이 and the floor-1 card.</summary>
        [Test]
        public void F029_AC02_TheTwoStepSelectWithKeys()
        {
            GameApp app = BootWithProfile(1, "puddlit");
            Assert.IsTrue(AppRig.ClickAndSettle(app, UiNames.BtnNewRun));
            ScreenFlow flow = Flow(app);
            Assert.AreEqual(1, flow.SelectedStarter, "the newest run's starter (퐁당이)");
            Assert.IsTrue(app.Services.Ui.Click("btn-starter-2"));
            Assert.AreEqual(2, flow.SelectedStarter);
            Assert.AreEqual(ScreenId.Starter, flow.Current);
            Assert.IsNull(app.Services.Host.Session);
            app.ProcessFrame(InputFrame.Key(GameKey.Right), 0f);
            Assert.AreEqual(0, flow.SelectedStarter, "→ from the end wraps to 불씨톨");
            app.ProcessFrame(InputFrame.Key(GameKey.Alpha2), 0f);
            Assert.AreEqual(1, flow.SelectedStarter, "2 → 퐁당이");
            Assert.IsNull(app.Services.Host.Session, "keys only select");
            app.ProcessFrame(InputFrame.Key(GameKey.Enter), 0f);
            bool card = false;
            for (int i = 0; i < 300 && !card; i++)
            {
                app.ProcessFrame(InputFrame.None, Dt);
                card = app.Services.Transitions != null && app.Services.Transitions.CardActive;
            }
            Assert.IsNotNull(app.Services.Host.Session, "Enter starts the run");
            Assert.AreEqual("puddlit", app.Services.Host.Session.World.Run.StarterId);
            Assert.AreEqual(1, app.Services.Host.Session.World.Floor.Number);
            Assert.IsTrue(card, "the floor-1 card");
        }

        /// <summary>P-64 AC-02: 0.20 s after a selection the showcase brightness is 1.4 − 0.4 × OutQuad(0.5) = 1.10 (±0.02); drawn as the
        /// white overlay's alpha 0.10. Premise: clip-less art (no attack clip) with the base creature picture.</summary>
        [Test]
        public void P64_AC02_TheShowcaseBrightensOnASelection()
        {
            GameApp app = ShippedArt.BootClipLess();
            app.Services.Ui.ScreenSize = new Vector2Int(W, H);
            Assert.IsTrue(app.Services.Sprites.Library.TryGet(SpriteKeys.Creature("puddlit"), out _), "premise: the base picture exists");
            Assert.IsFalse(app.Services.Sprites.Library.TryGet(SpriteKeys.CreatureClip(SpriteKeys.Creature("puddlit"), "attack"), out _),
                "premise: clip-less art");
            Assert.IsTrue(AppRig.ClickAndSettle(app, UiNames.BtnNewRun));
            ScreenFlow flow = Flow(app);
            StarterScreen screen = Layer(app);
            Assert.AreEqual(1f, screen.ShowcaseBrightness, 1e-4f, "no selection yet: 1.0");
            Assert.IsNull(Find(app, StarterScreen.ShowcaseGlowName), "no overlay at 1.0");
            int select = app.Services.Sound.PlayCount(UiSounds.Select);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            Assert.AreEqual(1, flow.SelectedStarter);
            Assert.AreEqual(select + 1, app.Services.Sound.PlayCount(UiSounds.Select), "sfx_ui_select");
            Assert.AreEqual(1.4f, screen.ShowcaseBrightness, 1e-3f, "0 s: 1.4");
            RunSelectedTo(app, 0.20f);
            Assert.AreEqual(1.10f, screen.ShowcaseBrightness, 0.02f, "0.20 s: 1.10");
            UiItem glow = Find(app, StarterScreen.ShowcaseGlowName);
            Assert.IsNotNull(glow, "the white overlay");
            Assert.AreEqual(0.10f, glow.Alpha, 0.02f, "drawn as alpha brightness − 1");
            Assert.AreEqual(Find(app, StarterScreen.ShowcaseName).Rect, glow.Rect);
            RunSelectedTo(app, 0.40f);
            Assert.AreEqual(1f, screen.ShowcaseBrightness, 1e-3f, "0.40 s: 1.0");
            app.ProcessFrame(InputFrame.Key(GameKey.Alpha2), 0f);
            Assert.AreEqual(select + 1, app.Services.Sound.PlayCount(UiSounds.Select), "the same starter again: no sound");
            Assert.AreEqual(1f, screen.ShowcaseBrightness, 1e-3f, "and no greeting");
        }

        private static StarterScreen Layer(GameApp app)
        {
            foreach (IUiLayer l in app.Services.Ui.Layers)
            {
                if (l is StarterScreen s) return s;
            }
            Assert.Fail("the starter screen layer");
            return null;
        }

        /// <summary>P-64 AC-03: from 서리토, D → 불씨톨; the background's new colour crosses over 0.30 s (alpha 0.5 at 0.15 s).</summary>
        [Test]
        public void P64_AC03_DWrapsAndTheBackgroundCrossfades()
        {
            GameApp app = Boot();
            Assert.IsTrue(AppRig.ClickAndSettle(app, UiNames.BtnNewRun));
            ScreenFlow flow = Flow(app);
            StarterScreen screen = Layer(app);
            ContentDb db = AppRig.Db(app);
            app.ProcessFrame(InputFrame.Key(GameKey.Alpha3), 0f);
            RunSelectedTo(app, 0.5f);
            Assert.AreEqual(2, flow.SelectedStarter, "premise: 서리토");
            Assert.IsNull(Find(app, StarterScreen.BackNewName), "premise: no crossfade running");

            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            Assert.AreEqual(0, flow.SelectedStarter, "서리토 → D → 불씨톨");
            Assert.AreEqual(0f, screen.BackgroundBlend, 1e-4f);
            Color32 old = StarterScreen.BottomColour(db, 2), now = StarterScreen.BottomColour(db, 0);
            Assert.AreNotEqual(old, now, "premise: the two elements differ");
            Assert.AreEqual(old, screen.BackgroundBottom, "0 s: the old colour");
            RunSelectedTo(app, 0.15f);
            Assert.AreEqual(0.5f, screen.BackgroundBlend, 0.04f);
            Assert.AreEqual(0.5f, Find(app, StarterScreen.BackNewName).Alpha, 0.04f, "the new background half way in");
            RunSelectedTo(app, 0.30f);
            Assert.AreEqual(now, screen.BackgroundBottom, "0.30 s: the new colour");
            Assert.IsNull(Find(app, StarterScreen.BackNewName), "the crossfade is over");
        }

        /// <summary>P-64 AC-04 (and F-029 AC-03): with a resumable save, picks · arrows · numbers open no confirm; Enter → the confirm,
        /// fader alpha 0, sfx_ui_open once, no sfx_ui_confirm; 취소 → the selection stays (sfx_ui_close); Enter again → "새로 시작" → on
        /// that frame sfx_ui_confirm once and the fade-out starts (no sfx_ui_click), fader alpha 1 at 0.30 s.</summary>
        [Test]
        public void P64_AC04_DepartWithASaveAsksFirst()
        {
            GameApp app = BootWithResumableSave();
            Assert.IsTrue(AppRig.ClickAndSettle(app, UiNames.BtnNewRun));
            ScreenFlow flow = Flow(app);
            SoundBoard sound = app.Services.Sound;
            int open = sound.PlayCount(UiSounds.Open), confirm = sound.PlayCount(UiSounds.Confirm), click = sound.PlayCount(UiSounds.Click);
            int close = sound.PlayCount(UiSounds.Close);

            Assert.IsTrue(app.Services.Ui.Click("btn-starter-2"));
            app.ProcessFrame(InputFrame.Key(GameKey.Left), 0f);
            app.ProcessFrame(InputFrame.Key(GameKey.Alpha3), 0f);
            Assert.AreEqual(2, flow.SelectedStarter);
            Assert.IsFalse(flow.ConfirmingNewRun, "F-029 AC-03: picks, arrows and numbers open no confirm");
            Assert.IsNull(Find(app, UiNames.ModalNewRun));

            app.ProcessFrame(InputFrame.Key(GameKey.Enter), 0f);
            Assert.IsTrue(flow.ConfirmingNewRun, "Enter → the confirm");
            Assert.IsNotNull(Find(app, UiNames.ModalNewRun));
            Assert.AreEqual(0f, app.Services.Fader.Alpha, 1e-4f, "no fade");
            Assert.AreEqual(open + 1, sound.PlayCount(UiSounds.Open), "sfx_ui_open once");
            Assert.AreEqual(confirm, sound.PlayCount(UiSounds.Confirm), "no sfx_ui_confirm");
            Assert.IsNull(app.Services.Host.Session);

            Assert.IsTrue(app.Services.Ui.Click(UiNames.BtnNewRunCancel));
            Assert.IsFalse(flow.ConfirmingNewRun, "취소 closes the confirm");
            Assert.AreEqual(2, flow.SelectedStarter, "the selection stays");
            Assert.AreEqual(close + 1, sound.PlayCount(UiSounds.Close), "sfx_ui_close");
            app.ProcessFrame(InputFrame.None, 0.1f);   // past the SoundBoard's 0.04 s same-sound filter

            app.ProcessFrame(InputFrame.Key(GameKey.Enter), 0f);
            Assert.IsTrue(flow.ConfirmingNewRun, "the confirm again");
            Assert.AreEqual(open + 2, sound.PlayCount(UiSounds.Open));
            int clickBefore = sound.PlayCount(UiSounds.Click);
            Assert.IsTrue(app.Services.Ui.Click(UiNames.BtnNewRunOk));
            Assert.AreEqual(confirm + 1, sound.PlayCount(UiSounds.Confirm), "새로 시작: sfx_ui_confirm once on that frame");
            Assert.AreEqual(clickBefore, sound.PlayCount(UiSounds.Click), "no sfx_ui_click");
            Assert.AreEqual(click, clickBefore, "no sfx_ui_click for picks, keys or the confirm buttons either");
            Assert.IsTrue(app.Services.Fader.Busy, "the fade-out starts");
            for (int i = 0; i < 30; i++) app.ProcessFrame(InputFrame.None, Dt);
            Assert.AreEqual(1f, app.Services.Fader.Alpha, 0.02f, "0.30 s: black");
            AppRig.Settle(app);
            Assert.AreEqual("frostbun", app.Services.Host.Session.World.Run.StarterId, "the run starts with the selection");
        }

        /// <summary>P-64 AC-04 (no save): clicking "출발" → sfx_ui_confirm once, sfx_ui_click 0.</summary>
        [Test]
        public void P64_AC04_DepartWithoutASaveStartsAtOnce()
        {
            GameApp app = Boot();
            Assert.IsTrue(AppRig.ClickAndSettle(app, UiNames.BtnNewRun));
            SoundBoard sound = app.Services.Sound;
            int confirm = sound.PlayCount(UiSounds.Confirm), click = sound.PlayCount(UiSounds.Click);
            Assert.IsTrue(app.Services.Ui.Click(StarterScreen.GoName));
            Assert.AreEqual(confirm + 1, sound.PlayCount(UiSounds.Confirm), "sfx_ui_confirm once");
            Assert.AreEqual(click, sound.PlayCount(UiSounds.Click), "no sfx_ui_click");
            Assert.IsFalse(Flow(app).ConfirmingNewRun);
            Assert.IsTrue(app.Services.Fader.Busy, "the run's fade-out starts");
        }

        /// <summary>P-64 AC-05: 퐁당이 → the role line "고루 잘하는 회복형" and the two intro lines sit under the name and above the stats.</summary>
        [Test]
        public void P64_AC05_TheRoleAndIntroLines()
        {
            GameApp app = Boot();
            Assert.IsTrue(AppRig.ClickAndSettle(app, UiNames.BtnNewRun));
            app.ProcessFrame(InputFrame.Key(GameKey.Alpha2), 0f);
            UiItem name = Find(app, StarterScreen.InfoNameLabel), role = Find(app, StarterScreen.RoleName);
            UiItem intro0 = Find(app, StarterScreen.IntroName + 0), intro1 = Find(app, StarterScreen.IntroName + 1);
            UiItem stat0 = Find(app, StarterScreen.StatName + 0);
            Assert.AreEqual("퐁당이", name.Text);
            Assert.AreEqual("고루 잘하는 회복형", role.Text);
            Assert.AreEqual("물방울처럼 통통 튀는 샘물 정령.", intro0.Text);
            Assert.AreEqual("다친 친구를 샘물로 달래 줄 수 있어요.", intro1.Text);
            Assert.LessOrEqual(name.Rect.yMax, role.Rect.y + 1e-3f, "the role under the name");
            Assert.LessOrEqual(role.Rect.yMax, intro0.Rect.y + 1e-3f, "the intro under the role");
            Assert.LessOrEqual(intro0.Rect.yMax, intro1.Rect.y + 1e-3f);
            Assert.LessOrEqual(intro1.Rect.yMax, stat0.Rect.y + 1e-3f, "the stats under the intro");
            Rect panel = Find(app, StarterScreen.InfoName).Rect;
            foreach (UiItem it in new[] { name, role, intro0, intro1, stat0, Find(app, StarterScreen.MoveName) })
            {
                Assert.IsTrue(panel.Contains(new Vector2(it.Rect.xMin, it.Rect.yMin)) && it.Rect.xMax <= panel.xMax + 1e-3f &&
                              it.Rect.yMax <= panel.yMax + 1e-3f, it.Name + " inside the info panel");
            }
        }

        // ------------------------------------------------------------------ ShotTour scenes

        private static ShotPose Pose(GameApp app, string name)
        {
            foreach (ShotPose p in app.Services.ShotPoses)
            {
                if (p.Name == name) return p;
            }
            Assert.Fail("the " + name + " scene is registered");
            return null;
        }

        /// <summary>PRESENTATION §0.4 (IC-21j, review 068 R-2): the title scene is the title 2.0 s after it showed, with the logo, the seed,
        /// three spirits, the menu and the tip line (P-63 AC-05); the starter scene is the starter screen 1.0 s after it showed with 불씨톨
        /// selected and no greeting — also on a profile whose newest run was 퐁당이.</summary>
        [Test]
        public void TheTitleAndStarterScenesShowTheirScreens()
        {
            GameApp app = BootWithProfile(1, "puddlit");
            ShotPose title = Pose(app, "title");
            Assert.IsTrue(title.KeepsStage, "the scene holds its clock");
            ShotTour.PreparePose(app, title);
            ScreenFlow flow = Flow(app);
            Assert.AreEqual(ScreenId.Title, flow.Current, app.DescribeState());
            Assert.AreEqual(2.0f, flow.ScreenTime, 0.02f, "2.0 s after it showed");
            Assert.AreEqual(0f, app.Services.Fader.Alpha, 1e-4f, "the fade is over");
            foreach (string n in new[]
                     {
                         UiNames.TitleLogo, TitleScreen.LogoGlowName, TitleScreen.SeedName, TitleScreen.SpiritName + 0, TitleScreen.SpiritName + 1,
                         TitleScreen.SpiritName + 2, UiNames.BtnNewRun, UiNames.BtnRecords, UiNames.BtnSettings, TitleScreen.TipName,
                     })
                Assert.IsNotNull(Find(app, n), n);
            // 087 (review 070 W-2): the scene draws the shipped title art, not the code fallback — layer 0's first tile is the
            // "title_layer_0" sprite (not a "title_fallback_layer_0" tile) and the logo is the "title_logo" picture (not the 16 up text)
            SpriteBank bank = app.Services.Sprites;
            Assert.IsTrue(bank.Has("title_layer_0") && bank.Has("title_logo"), "premise: title.json is shipped");
            UiItem layer0 = Find(app, TitleScreen.LayerName + "0-0");
            Assert.IsNotNull(layer0, "layer 0 is drawn");
            Assert.AreSame(bank.Get("title_layer_0"), layer0.Sprite, "layer 0 uses the art");
            Assert.IsFalse(layer0.Sprite.name.Contains("fallback"), "not the code-drawn layer: " + layer0.Sprite.name);
            UiItem logo = Find(app, UiNames.TitleLogo);
            Assert.AreEqual(UiItemKind.Icon, logo.Kind, "the logo is a picture, not the text fallback");
            Assert.AreSame(bank.Get("title_logo"), logo.Sprite, "the logo uses the art");

            ShotPose starter = Pose(app, "starter");
            Assert.IsTrue(starter.KeepsStage);
            ShotTour.PreparePose(app, starter);
            Assert.AreEqual(ScreenId.Starter, flow.Current, app.DescribeState());
            Assert.AreEqual(0, flow.SelectedStarter, "불씨톨 (the newest run was 퐁당이)");
            Assert.AreEqual(1.0f, flow.ScreenTime, 0.02f, "1.0 s after it showed");
            Assert.IsTrue(float.IsPositiveInfinity(flow.SinceSelected), "no selection was made: no greeting");
            Assert.AreEqual(1f, Layer(app).ShowcaseBrightness, 1e-4f, "no greeting brightness");
            Assert.IsNull(Find(app, StarterScreen.BackNewName), "no background crossfade");
            Assert.IsNotNull(Find(app, StarterScreen.ShowcaseName));
            Assert.AreEqual("불씨톨", Find(app, StarterScreen.InfoNameLabel).Text);
        }
    }
}
