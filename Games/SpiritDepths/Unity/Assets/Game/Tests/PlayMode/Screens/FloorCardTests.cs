using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// 062 P-20 floor card, P-21 arrival pan and the card rows of P-26 (F-029 3·4). Time 0 = the fade-out start (the frame whose step 4
    /// began the card); frames of <see cref="Wp3Rig.Dt"/>.
    /// </summary>
    public class FloorCardTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>P-20 AC-01: 2 → 3 (normal): alpha 1 at 0.30 and the board draws floor 3 first on an alpha-1 frame; the game fade-in
        /// starts at 1.20 and ends at 1.70.</summary>
        [Test]
        public void P20_AC01_TheNormalCardSyncsTheBoardAtBlack()
        {
            Wp3Rig rig = Wp3Rig.Start(Wp3Rig.OnStairs(2));
            int oldWidth = rig.S.Board.MapWidth;   // the 7 × 5 room; the generated floor 3 is larger
            rig.PressUntilCard(GameKey.Enter);
            Assert.AreEqual(CardVariant.Normal, rig.Director.Variant);
            Assert.AreEqual(3, rig.Session.World.Floor.Number, "premise: Core is on floor 3");
            bool seenNew = false;
            for (int k = 1; k <= 175; k++)
            {
                rig.Frame();
                float t = k * Wp3Rig.Dt;
                bool newFloor = rig.S.Board.MapWidth != oldWidth;
                if (newFloor && !seenNew)
                {
                    seenNew = true;
                    Assert.AreEqual(1f, rig.S.Fader.Alpha, 1e-4f, "the first frame of floor 3 is fully black (t " + t + ")");
                    Assert.AreEqual(0.30f, t, 0.011f);
                }
                if (k == 30) Assert.AreEqual(1f, rig.S.Fader.Alpha, 1e-4f, "0.30 s: alpha 1");
                if (k == 119) Assert.AreEqual(1f, rig.S.Fader.Alpha, 1e-4f, "black until the fade-in");
                if (k == 125) Assert.Less(rig.S.Fader.Alpha, 1f, "the fade-in started at 1.20");
                if (k == 170) Assert.AreEqual(0f, rig.S.Fader.Alpha, 1e-4f, "1.70 s: alpha 0");
            }
            Assert.IsTrue(seenNew);
            Assert.IsFalse(rig.Director.CardActive);
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-20 AC-02 + P-26 AC-03: 4 → 5 — hold 1.00 (2.20 in all), title / progress / sub line and their centres, one
        /// descend_deep; the music fades out from 0 (f 0.50 at 0.30, none at 0.60) and nothing plays until the boss wakes.</summary>
        [Test]
        public void P20_AC02_P26_AC03_TheBossCard()
        {
            Wp3Rig rig = Wp3Rig.Start(Wp3Rig.OnStairs(4));
            rig.Music.Request("bgm_moss", Runtime.Systems.MusicCue.Cut());
            rig.Frame();
            int deep0 = rig.S.Sound.PlayCount("sfx_descend_deep");
            rig.PressUntilCard(GameKey.Enter);
            Assert.AreEqual(CardVariant.Boss, rig.Director.Variant);
            Assert.AreEqual("이끼 굴", rig.Director.CardTitle);
            Assert.AreEqual("5층으로 내려가는 중", rig.Director.CardProgressText);
            Assert.AreEqual("흙냄새 섞인 커다란 숨소리가 들려요.", rig.Director.CardSub);
            rig.Run(0.30f);
            Assert.AreEqual(0.50f, rig.Music.FadeGain, 0.02f, "P-26 AC-03: f 0.50 at 0.30");
            Assert.AreEqual(1, rig.S.Sound.PlayCount("sfx_descend_deep") - deep0, "descend_deep once at 0.30");
            rig.Run(0.40f);   // 0.70: the card is fully in
            Vector2Int size = rig.S.Ui.ScreenSize;
            int u = UiZoom.U(size.x, size.y);
            Vector2Int o = UiZoom.FrameOrigin(size.x, size.y);
            Assert.AreEqual(264f, rig.S.Ui.Find(TransitionDirector.CardTitleName).Rect.center.y / u - o.y, 1f);
            Assert.AreEqual(282f, rig.S.Ui.Find(TransitionDirector.CardProgressName).Rect.center.y / u - o.y, 1f);
            Assert.AreEqual(300f, rig.S.Ui.Find(TransitionDirector.CardSubName).Rect.center.y / u - o.y, 1f);
            Assert.IsNull(rig.Music.CurrentTrack, "P-26 AC-03: no track after 0.60");
            rig.Run(1.00f);   // 1.70: fade-in started at 1.70 (0.30 + 0.20 + 1.00 + 0.20)
            Assert.IsTrue(rig.Director.CardActive);
            Assert.AreEqual(1f, rig.S.Fader.Alpha, 0.02f, "still black just at 1.70");
            rig.Run(0.50f);   // 2.20
            Assert.AreEqual(0f, rig.S.Fader.Alpha, 1e-4f, "2.20 s in all");
            Assert.IsNull(rig.Music.CurrentTrack, "no music until the boss wakes");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-20 AC-03 + F-029 AC-06: the story card (new profile, new run). Enter at 1.50 does nothing; Enter at 1.70 starts the
        /// card out on that frame (alpha 1 — the P-01 exception), no command; Esc / I / W never do anything; block order.</summary>
        [Test]
        public void P20_AC03_TheStoryCardTakesContinueFrom160()
        {
            Wp3Rig rig = Wp3Rig.Boot();
            rig.S.Ui.Click("btn-new-run");
            AppRig.Settle(rig.App);
            Assert.IsTrue(rig.S.Ui.Click("btn-starter-0"));
            Assert.IsTrue(rig.S.Ui.Click(StarterScreen.GoName), "068: 출발 (P-64 two-step select)");
            Assert.IsTrue(rig.Director.CardActive, "the entry card starts at the click");
            Assert.AreEqual(CardVariant.Story, rig.Director.Variant, "a new profile has not seen moss");
            int commands = rig.Commands;
            for (int i = 0; i < 150; i++)
            {
                GameKey k = i % 3 == 0 ? GameKey.Escape : i % 3 == 1 ? GameKey.I : GameKey.W;
                rig.App.ProcessFrame(i == 149 ? InputFrame.Key(GameKey.Enter) : InputFrame.Key(k), Wp3Rig.Dt);
            }
            Assert.AreEqual(1.50f, rig.Director.CardTime, 0.011f);
            Assert.IsFalse(rig.S.Windows.AnyModalOpen, "Esc / I / W: no window");
            Assert.AreEqual(1f, rig.Director.CardAlpha, 1e-4f, "Enter at 1.50 did nothing");
            Assert.IsFalse(rig.Director.AcceptsContinue);
            rig.Run(0.19f);
            Assert.IsTrue(rig.Director.AcceptsContinue, "from 1.60");
            Assert.AreEqual(1f, rig.S.Fader.Alpha, 1e-4f, "the fader is black (P-01 input exception)");
            rig.App.ProcessFrame(InputFrame.Key(GameKey.Enter), Wp3Rig.Dt);   // 1.70
            Assert.AreEqual(1f, rig.Director.CardAlpha, 1e-4f, "the card out starts on this frame");
            rig.Frame();
            Assert.Less(rig.Director.CardAlpha, 1f, "card out (Linear)");
            Assert.AreEqual(commands, rig.Commands, "no Core command (F-029 AC-06)");
            CollectionAssert.Contains(rig.S.Host.Profile.RegionStoriesSeen, "moss", "the story is recorded");
            AppRig.Settle(rig.App);
            Assert.AreEqual(commands, rig.Commands);
            Assert.IsNotNull(rig.S.Ui.Find("hud-party"), "the game screen");
            rig.AssertNewRunUnchanged();
        }

        /// <summary>P-20 AC-03 block order (story card): illustration &lt; title &lt; progress &lt; story box &lt; hint.</summary>
        [Test]
        public void P20_AC03_TheStoryBlocksAreInOrder()
        {
            Wp3Rig rig = Wp3Rig.Boot();
            rig.S.Ui.Click("btn-new-run");
            AppRig.Settle(rig.App);
            rig.S.Ui.Click("btn-starter-0");
            rig.S.Ui.Click(StarterScreen.GoName);   // 068: 출발 (P-64 two-step select)
            rig.Run(2.0f);
            float Y(string n) => rig.S.Ui.Find(n).Rect.center.y;
            Assert.Less(Y(TransitionDirector.CardIllust), Y(TransitionDirector.CardTitleName));
            Assert.Less(Y(TransitionDirector.CardTitleName), Y(TransitionDirector.CardProgressName));
            Assert.Less(Y(TransitionDirector.CardProgressName), Y(TransitionDirector.CardStoryBox));
            Assert.Less(Y(TransitionDirector.CardStoryBox), Y(TransitionDirector.CardHintName));
            Assert.AreEqual(TransitionDirector.HintText, rig.S.Ui.Find(TransitionDirector.CardHintName).Text);
        }

        /// <summary>P-20 AC-04: the dots at 0.10 / 0.30 / 0.55 / 0.80 s after the card-in start, and the progress text does not move.</summary>
        [Test]
        public void P20_AC04_TheDotsCycleAndTheTextStays()
        {
            Wp3Rig rig = Wp3Rig.Start(Wp3Rig.OnStairs(2));
            rig.PressUntilCard(GameKey.Enter);
            rig.Run(0.30f - Wp3Rig.Dt);
            float? x = null;
            float[] at = { 0.10f, 0.30f, 0.55f, 0.80f };
            string[] dots = { ".", "..", "...", "." };
            float done = 0f;
            for (int i = 0; i < at.Length; i++)
            {
                rig.Run(at[i] - done);
                done = at[i];
                Assert.AreEqual(dots[i], rig.Director.Dots, "card in + " + at[i]);
                UiItem p = rig.S.Ui.Find(TransitionDirector.CardProgressName);
                Assert.IsNotNull(p);
                Assert.IsTrue(p.Text.EndsWith(dots[i], System.StringComparison.Ordinal), p.Text);
                if (x.HasValue) Assert.AreEqual(x.Value, p.Rect.x, 1e-3f, "the text does not move");
                x = p.Rect.x;
            }
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-20 AC-05 + F-029 AC-04: progress lines of the new run and of the continue after a floor-3 save ("3층으로 돌아가는 중",
        /// review 062 W-8); 5 → 6 after the boss is down: "가마 광맥".</summary>
        [Test]
        public void P20_AC05_ProgressLinesAndTheKilnTitle()
        {
            var store = new MemorySaveStore();
            Wp3Rig rig = Wp3Rig.Boot(store);
            rig.S.Host.MarkRegionStorySeen("moss");
            rig.S.Ui.Click("btn-new-run");
            AppRig.Settle(rig.App);
            rig.S.Ui.Click("btn-starter-0");
            rig.S.Ui.Click(StarterScreen.GoName);   // 068: 출발 (P-64 two-step select)
            Assert.AreEqual(CardVariant.Region, rig.Director.Variant, "moss seen → region card");
            Assert.AreEqual(TransitionDirector.NewRunProgress, rig.Director.CardProgressText);
            AppRig.Settle(rig.App);
            rig.AssertNewRunUnchanged();
            rig.S.Screens.ShowTitle();
            AppRig.Settle(rig.App);
            GameSession floor3 = Wp3Rig.OnStairs(3)(rig.Db).Build();
            GameHost.Attach(floor3, store).SaveNow();   // the save the title's 이어하기 loads: a run on floor 3
            Assert.IsTrue(rig.S.Ui.Click("btn-continue"));
            Assert.AreEqual(CardVariant.Continue, rig.Director.Variant);
            Assert.AreEqual("3층으로 돌아가는 중", rig.Director.CardProgressText);
            AppRig.Settle(rig.App);
            Assert.AreEqual(3, rig.S.Host.Session.World.Floor.Number, "premise: the floor-3 save was continued");
            Assert.AreEqual(floor3.Fingerprint(), rig.S.Host.Session.Fingerprint(), "the continued run is the saved one");

            rig.Attach(Wp3Rig.OnStairs(5));
            rig.PressUntilCard(GameKey.Enter);
            Assert.AreEqual("가마 광맥", rig.Director.CardTitle);
            Assert.AreEqual(CardVariant.Story, rig.Director.Variant, "kiln not seen yet");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-20 AC-06 + F-027 AC-24: during a normal card Enter / Space / arrows / I at 0.40 and 0.90 → no command, no window,
        /// the card out still starts at 1.00.</summary>
        [Test]
        public void P20_AC06_InputDuringTheCardIsIgnored()
        {
            Wp3Rig rig = Wp3Rig.Start(Wp3Rig.OnStairs(2));
            rig.PressUntilCard(GameKey.Enter);
            int commands = rig.Commands;
            GameKey[] keys = { GameKey.Enter, GameKey.Space, GameKey.Right, GameKey.I };
            for (int k = 1; k <= 120; k++)
            {
                bool press = k == 40 || k == 90;
                if (press)
                {
                    foreach (GameKey key in keys) rig.Input(InputFrame.Key(key), 0f);
                    rig.Input(InputFrame.Key(GameKey.Escape), 0f);
                    Assert.IsTrue(rig.S.Player.Blocking, "P-03 AC-05: I / Esc do not end the card");
                }
                rig.Frame();
                if (k == 100) Assert.AreEqual(1f, rig.Director.CardAlpha, 1e-4f, "held until 1.00");
                if (k == 105) Assert.Less(rig.Director.CardAlpha, 1f, "the card out started at 1.00");
            }
            Assert.AreEqual(commands, rig.Commands, "no Core command");
            Assert.IsFalse(rig.S.Windows.AnyModalOpen, "no window");
            Assert.IsFalse(rig.S.Router.Buffer.HasValue, "nothing buffered");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-21 AC-01: on the fade-in start frame the camera is one cell north of its target (±1 screen px), 0.50 s later
        /// ≤ 0.09 cells away, never south of the target.</summary>
        [Test]
        public void P21_AC01_TheArrivalPan()
        {
            Wp3Rig rig = Wp3Rig.Start(Wp3Rig.OnStairs(2));
            rig.PressUntilCard(GameKey.Enter);
            rig.RunUntil(() => rig.App.CameraRig.ArrivalLeft > 0f);
            CameraRig cam = rig.App.CameraRig;
            Assert.Greater(cam.ArrivalLeft, 0f, "the pan runs");
            float zoom = cam.Zoom;
            Assert.AreEqual(1f, cam.Position.y - cam.Target.y, 1f / Mathf.Max(1f, zoom * 16f) + 1e-3f, "one cell north on the first frame");
            for (int i = 0; i < 50; i++)
            {
                rig.Frame();
                Assert.GreaterOrEqual(cam.Position.y - cam.Target.y, -1e-4f, "never south of the target");
            }
            Assert.LessOrEqual(Mathf.Abs(cam.Position.y - cam.Target.y), 0.09f, "0.50 s later ≤ 0.09 cells");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-21 AC-02: the continue card pans too.</summary>
        [Test]
        public void P21_AC02_TheContinueCardPans()
        {
            var store = new MemorySaveStore();
            Wp3Rig rig = Wp3Rig.Boot(store);
            rig.S.Ui.Click("btn-new-run");
            AppRig.Settle(rig.App);
            rig.S.Ui.Click("btn-starter-0");
            rig.S.Ui.Click(StarterScreen.GoName);   // 068: 출발 (P-64 two-step select)
            AppRig.Settle(rig.App);
            rig.S.Host.SaveNow();
            rig.S.Screens.ShowTitle();
            AppRig.Settle(rig.App);
            Assert.IsTrue(rig.S.Ui.Click("btn-continue"));
            Assert.AreEqual(CardVariant.Continue, rig.Director.Variant);
            rig.RunUntil(() => rig.Director.CardTime + 1e-4f >= 1.20f);   // 0.30 + 0.20 + 0.50 + 0.20: the fade-in start frame
            Assert.AreEqual(1f, rig.App.CameraRig.ArrivalLeft, 1e-4f, "the pan starts on this frame");
            CameraRig cam = rig.App.CameraRig;
            Assert.AreEqual(1f, cam.Position.y - cam.Target.y, 0.07f, "one cell north on the fade-in start frame");
            AppRig.Settle(rig.App);
            rig.AssertNewRunUnchanged();   // the continued run is the new run's state
        }

        /// <summary>P-26 AC-02: 1 → 2 — the region track's position keeps growing, f = 1 and d = 1 the whole card.</summary>
        [Test]
        public void P26_AC02_ANormalCardKeepsTheRegionMusic()
        {
            Wp3Rig rig = Wp3Rig.Start(Wp3Rig.OnStairs(1));
            rig.Music.Request("bgm_moss", Runtime.Systems.MusicCue.Cut());
            rig.Frame();
            string track = rig.Music.CurrentTrack;
            Assert.IsNotNull(track);
            double last = rig.Music.Position;
            int deep = rig.S.Sound.PlayCount("sfx_descend_deep");
            rig.PressUntilCard(GameKey.Enter);
            for (int i = 0; i < 175; i++)
            {
                rig.Frame();
                Assert.AreEqual(1f, rig.Music.FadeGain, 1e-4f, "f = 1");
                Assert.AreEqual(1f, rig.Music.DuckGain, 1e-4f, "d = 1");
                Assert.IsTrue(rig.Music.Position > last || rig.Music.CurrentTrack != track, "the position never goes back to the start");
                last = rig.Music.Position;
                track = rig.Music.CurrentTrack;
            }
            Assert.AreEqual(deep, rig.S.Sound.PlayCount("sfx_descend_deep"), "no descend_deep on a normal card");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-26 AC-06: 5 → 6 region card (kiln seen): d 0.40 at 0.50, bgm_kiln_a starts at 1.50 (card out), f 0.50 / d 0.40 at
        /// 2.00, d 0.70 at 3.30.</summary>
        [Test]
        public void P26_AC06_TheRegionCardDucksAndFadesTheKilnMusicIn()
        {
            Wp3Rig rig = Wp3Rig.Start(Wp3Rig.OnStairs(5));
            rig.S.Host.MarkRegionStorySeen("kiln");
            rig.Music.Request("bgm_moss", Runtime.Systems.MusicCue.Cut());
            rig.Frame();
            rig.PressUntilCard(GameKey.Enter);
            Assert.AreEqual(CardVariant.Region, rig.Director.Variant);
            rig.Run(0.50f);
            Assert.AreEqual(0.40f, rig.Music.DuckGain, 0.02f, "d 0.40 at 0.50");
            rig.Run(0.99f);
            Assert.AreNotEqual("bgm_kiln_a", rig.Music.CurrentTrack, "not before 1.50");
            rig.Run(0.01f);
            Assert.AreEqual("bgm_kiln_a", rig.Music.CurrentTrack, "bgm_kiln_a at the card-out start (1.50)");
            rig.Run(0.50f);
            Assert.AreEqual(0.50f, rig.Music.FadeGain, 0.02f, "f 0.50 at 2.00");
            Assert.AreEqual(0.40f, rig.Music.DuckGain, 0.02f, "d 0.40 at 2.00");
            rig.Run(1.30f);
            Assert.AreEqual(0.70f, rig.Music.DuckGain, 0.02f, "d 0.70 at 3.30");
            rig.AssertRulesUnchanged();
        }

        /// <summary>F-029 AC-04: a new run on a profile without moss → the moss story card; then the profile has "moss".</summary>
        [Test]
        public void F029_AC04_TheRegionStoryIsShownOncePerProfile()
        {
            Wp3Rig rig = Wp3Rig.Boot();
            rig.S.Ui.Click("btn-new-run");
            AppRig.Settle(rig.App);
            rig.S.Ui.Click("btn-starter-0");
            rig.S.Ui.Click(StarterScreen.GoName);   // 068: 출발 (P-64 two-step select)
            Assert.AreEqual(CardVariant.Story, rig.Director.Variant);
            Assert.AreEqual(4, rig.Director.CardStory.Count, "four story lines (CONTENT §16.3)");
            AppRig.Settle(rig.App);   // presses Enter when "계속" is accepted
            CollectionAssert.Contains(rig.S.Host.Profile.RegionStoriesSeen, "moss");
            rig.S.Screens.ShowTitle();
            AppRig.Settle(rig.App);
            rig.S.Ui.Click("btn-new-run");
            AppRig.Settle(rig.App);
            rig.S.Ui.Click("btn-starter-0");
            rig.S.Ui.Click(StarterScreen.GoName);   // 068: 출발 (P-64 two-step select)
            if (rig.S.Ui.Find("modal-new-run") != null) rig.S.Ui.Click("btn-new-run-ok");
            Assert.AreEqual(CardVariant.Region, rig.Director.Variant, "seen → the region card");
        }

        /// <summary>
        /// IC-21l ⑥ structure budget (AD-84, IC-21f, review 062 R-8): with synthesis on, music is synthesized only at boot and on
        /// black frames — <c>LateRenders</c> stays 0 after each of: boot, the new-run card (floor 1), the 2 s playlist's A → B, a 1 → 2
        /// descend card (a floor-1 run with the stairs under the hero, on the same store), save → title → continue card, a 4 → 5 boss
        /// card with bgm_boss requested (the wake's track), and a 9 → 10 card with the finale and the victory track requested.
        /// </summary>
        [Test]
        public void AD84_MusicIsSynthesizedOnlyAtBootAndOnBlackFrames()
        {
            var store = new MemorySaveStore();
            Wp3Rig rig = Wp3Rig.Boot(store, true);
            Assert.AreEqual(0, rig.S.Sound.LateRenders, "boot");
            rig.S.Ui.Click("btn-new-run");
            AppRig.Settle(rig.App);
            rig.S.Ui.Click("btn-starter-0");
            rig.S.Ui.Click(StarterScreen.GoName);   // 068: 출발 (P-64 two-step select)
            AppRig.Settle(rig.App);
            Assert.AreEqual(0, rig.S.Sound.LateRenders, "the region playlist was prewarmed at black");
            Assert.IsNotNull(rig.Music.CurrentTrack, "the moss music plays");
            rig.Run(4.5f);   // A → B of the 2 s playlist
            Assert.AreEqual(0, rig.S.Sound.LateRenders, "the playlist's B track was prewarmed too");

            // 1 → 2: the new run's floor 1 has its stairs out of sight, so a floor-1 run with the stairs under the hero takes its place
            // (same store), then Enter
            GameSession one = Wp3Rig.OnStairs(1)(rig.Db).Build();
            rig.App.AttachHost(GameHost.Attach(one, store));
            rig.PressUntilCard(GameKey.Enter);
            AppRig.Settle(rig.App);
            Assert.AreEqual(2, one.World.Floor.Number, "premise: descended to floor 2");
            Assert.AreEqual(0, rig.S.Sound.LateRenders, "after the 1 → 2 card");

            // save → title → continue
            rig.S.Host.SaveNow();
            rig.S.Screens.ShowTitle();
            AppRig.Settle(rig.App);
            Assert.IsTrue(rig.S.Ui.Click("btn-continue"));
            Assert.AreEqual(CardVariant.Continue, rig.Director.Variant);
            AppRig.Settle(rig.App);
            Assert.AreEqual(0, rig.S.Sound.LateRenders, "after the continue card");

            // 4 → 5 (boss floor) and the wake's bgm_boss
            rig.Attach(Wp3Rig.OnStairs(4));
            rig.PressUntilCard(GameKey.Enter);
            Assert.AreEqual(CardVariant.Boss, rig.Director.Variant);
            AppRig.Settle(rig.App);
            rig.Music.Request(rig.Db.BossMusicId, MusicCue.FadeIn(0.5f));
            rig.Run(0.2f);
            Assert.AreEqual(rig.Db.BossMusicId, rig.Music.CurrentTrack);
            Assert.AreEqual(0, rig.S.Sound.LateRenders, "bgm_boss was prewarmed on the boss card's black frame");

            // 9 → 10: the finale and the victory track
            rig.Attach(Wp3Rig.OnStairs(9));
            rig.PressUntilCard(GameKey.Enter);
            AppRig.Settle(rig.App);
            rig.Music.Request(MusicDirector.FinaleTrack, MusicCue.Crossfade());
            rig.Run(0.6f);
            Assert.AreEqual(MusicDirector.FinaleTrack, rig.Music.CurrentTrack);
            rig.Music.Request(MusicDirector.VictoryTrack, MusicCue.FadeIn(1f));
            rig.Run(0.2f);
            Assert.AreEqual(MusicDirector.VictoryTrack, rig.Music.CurrentTrack);
            Assert.AreEqual(0, rig.S.Sound.LateRenders, "the finale and the victory track were prewarmed on the 9 → 10 black frame");
            rig.AssertRulesUnchanged();
        }
    }
}
