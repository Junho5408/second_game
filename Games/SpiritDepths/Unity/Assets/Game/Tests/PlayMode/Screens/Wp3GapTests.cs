using System;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// 062 follow-up: P-22 AC-04 (first half) / AC-05 / AC-06 (boss banner and a learn choice, F-029 AC-07), P-24 AC-04 / AC-05, P-03
    /// AC-06 (run-ending steps), P-23 AC-06 (the drawing state at a frame point) and the card_floor / card_story shot scenes.
    /// </summary>
    public class Wp3GapTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static WindowContext Ctx(Wp3Rig rig) => ((WindowBase)rig.S.Windows.Get(WindowId.Bag)).Context;

        private static bool Open(Wp3Rig rig, WindowId id) => rig.S.Windows.Get(id).IsOpen;

        /// <summary>Frames until a clip of <paramref name="kind"/> started (after <paramref name="press"/>); the clip's 0 s = now.</summary>
        private static void PressUntilClip(Wp3Rig rig, GameKey press, string kind)
        {
            bool started = false;
            void On(Clip c)
            {
                if (c.Kind == kind) started = true;
            }
            rig.S.Player.ClipStarted += On;
            rig.Press(press);
            if (!started) rig.RunUntil(() => started, 400);
            rig.S.Player.ClipStarted -= On;
        }

        /// <summary>F-029 AC-07 growth set-up: floor 5, 화롯다람쥐 Lv 8 (exp 44, three moves — Lv 9 learns ash_wave) strikes a phase-2
        /// 둔덕어미 with HP 1 (hit roll): the defeat's exp levels it up and leaves a learn choice.</summary>
        private static ScenarioBuilder GrowthDefeat(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(11, 7).Floor(5);
            b.Hero("hearthtail", 8, 5, 4).Moves("spark_flick", "cinder_nip", "hearth_glow").Exp(44);
            b.Put("moundmother", 1, Side.Wild, 5, 3).Hp(1).Phase(2).Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            return b;
        }

        /// <summary>Up, then frames until the step's playback ended (the frame the banner is queued); asserts the premise.</summary>
        private static Wp3Rig GrowthToBanner(Action<Wp3Rig> duringPlayback = null)
        {
            Wp3Rig rig = Wp3Rig.Start(GrowthDefeat);
            rig.Press(GameKey.Up);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, rig.Session.State, "premise: the defeat leaves a learn choice");
            duringPlayback?.Invoke(rig);
            if (rig.S.Player.Blocking) rig.RunUntil(() => !rig.S.Player.Blocking, 600);
            return rig;
        }

        /// <summary>P-22 AC-04 (first half): during the moundmother wake banner D sends Move(E, pickup) at once — the banner never blocks.</summary>
        [Test]
        public void P22_AC04_TheWakeBannerDoesNotBlock()
        {
            // a sleeping 둔덕어미 that the hero's bump wakes (no learn choice, nothing else pending)
            Wp3Rig rig = Wp3Rig.Start(db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(11, 7).Floor(5);
                b.Hero("hearthtail", 8, 5, 4);
                b.Put("moundmother", 1, Side.Wild, 5, 3).Ai(WildAiState.Sleeping).Next(100);
                b.Roll(100);
                return b;
            });
            rig.Press(GameKey.Up);
            rig.RunUntil(() => rig.S.Banner.Showing && rig.S.Banner.Kind == BossBanners.WakeKind, 400);
            rig.Run(0.3f);
            Assert.IsFalse(rig.S.Player.Blocking, "premise: input ready");
            int commands = rig.Commands;
            rig.Press(GameKey.D);
            Assert.AreEqual(commands + 1, rig.Commands, "the command went out during the banner");
            Assert.AreEqual(Core.Commands.CommandKind.Move, rig.S.Router.LastIssued.Kind);
            Assert.AreEqual(Core.Util.Dir.E, rig.S.Router.LastIssued.Dir);
            Assert.IsTrue(rig.S.Router.LastIssued.Pickup);
            Assert.IsTrue(rig.S.Banner.Showing, "the banner goes on");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-22 AC-05: the level-up playback ends before the defeat banner starts; no learn window while it is up; 3.30 s later
        /// the next frame opens the window.</summary>
        [Test]
        public void P22_AC05_TheLearnWindowWaitsForTheDefeatBanner()
        {
            Wp3Rig rig = GrowthToBanner();
            Assert.IsTrue(rig.S.Banner.Queued, "the banner comes only after the whole step (growth included)");
            Assert.IsFalse(Open(rig, WindowId.LearnChoice));
            rig.Frame();
            Assert.AreEqual(BossBanners.DefeatKind, rig.S.Banner.Kind);
            rig.Run(3.29f);
            Assert.IsTrue(rig.S.Banner.Showing);
            Assert.IsFalse(Open(rig, WindowId.LearnChoice), "no learn window while the banner is up");
            rig.Frame();   // 3.30: the banner ends (alpha 0)
            Assert.IsFalse(rig.S.Banner.Showing);
            Assert.IsFalse(Open(rig, WindowId.LearnChoice), "not on the frame it ended");
            rig.Frame();
            Assert.IsTrue(Open(rig, WindowId.LearnChoice), "the next frame");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-22 AC-06 (a): I at banner 1.00 → the banner's lines are gone, only the learn window opens (no bag), no command;
        /// skipping with 4 does not bring the banner back.</summary>
        [Test]
        public void P22_AC06a_AWindowKeyOpensOnlyTheChoice()
        {
            Wp3Rig rig = GrowthToBanner();
            rig.Frame();
            rig.Run(1.00f);
            int commands = rig.Commands;
            rig.Press(GameKey.I);
            Assert.IsFalse(rig.S.Banner.Showing, "the banner is gone on that frame");
            Assert.AreEqual(0, rig.S.Banner.Lines.Count);
            Assert.IsTrue(Open(rig, WindowId.LearnChoice), "the learn window");
            Assert.IsFalse(Open(rig, WindowId.Bag), "not the bag");
            Assert.AreEqual(commands, rig.Commands);
            rig.Press(GameKey.Alpha4);   // 배우지 않기
            rig.Run(0.5f);
            Assert.IsFalse(Open(rig, WindowId.LearnChoice));
            Assert.IsFalse(rig.S.Banner.Showing, "the banner does not come back");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-22 AC-06 (b): D pressed and released at banner 0.50 → the banner keeps its 3.30 s, the learn window opens the frame
        /// after, no Move goes out (dropped).</summary>
        [Test]
        public void P22_AC06b_AGameKeyDuringTheBannerIsDropped()
        {
            Wp3Rig rig = GrowthToBanner();
            rig.Frame();                    // banner 0 s
            rig.Run(0.50f);
            int commands = rig.Commands;
            rig.Press(GameKey.D);           // pressed at 0.50 …
            Assert.AreEqual(commands, rig.Commands, "dropped at once");
            rig.Frame();                    // … released at 0.51
            Assert.IsTrue(rig.S.Banner.Showing);
            Assert.AreEqual(BossBanners.DefeatKind, rig.S.Banner.Kind);
            rig.Run(2.78f);                 // 3.29
            Assert.IsTrue(rig.S.Banner.Showing, "its own length");
            Assert.IsFalse(Open(rig, WindowId.LearnChoice));
            rig.Frame();                    // 3.30: gone
            Assert.IsFalse(rig.S.Banner.Showing);
            rig.Frame();
            Assert.IsTrue(Open(rig, WindowId.LearnChoice), "the frame after");
            Assert.AreEqual(commands, rig.Commands, "no Move");
            Assert.IsFalse(rig.S.Router.Buffer.HasValue, "nothing buffered (dropped)");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-22 AC-06 (c): I while the growth step still plays (the boss defeat clip — before the banner) → the playback ends on
        /// that frame (Busy false), only the learn window opens, and the defeat banner never shows (nor after closing the window).</summary>
        [Test]
        public void P22_AC06c_AWindowKeyBeforeTheBannerSkipsIt()
        {
            Wp3Rig rig = Wp3Rig.Start(GrowthDefeat);
            PressUntilClip(rig, GameKey.Up, "boss_defeat");
            Assert.AreEqual(SessionState.AwaitingLearnChoice, rig.Session.State, "premise: the defeat leaves a learn choice");
            rig.Run(0.30f);
            Assert.IsTrue(rig.S.Player.Blocking, "premise: still playing");
            Assert.IsFalse(rig.S.Banner.Showing || rig.S.Banner.Queued);
            int commands = rig.Commands;
            rig.Press(GameKey.I);
            Assert.IsFalse(rig.S.Player.Blocking, "the playback ended on that frame");
            Assert.IsTrue(Open(rig, WindowId.LearnChoice), "the learn window");
            Assert.IsFalse(Open(rig, WindowId.Bag), "only the learn window");
            Assert.AreEqual(commands, rig.Commands);
            Assert.IsFalse(rig.S.Banner.Showing || rig.S.Banner.Queued, "no banner");
            rig.Run(1.0f);
            Assert.IsFalse(rig.S.Banner.Showing, "the defeat banner never comes");
            rig.Press(GameKey.Alpha4);
            rig.Run(0.5f);
            Assert.IsFalse(Open(rig, WindowId.LearnChoice));
            Assert.IsFalse(rig.S.Banner.Showing, "not after the choice either");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-24 AC-04: continuing onto floor 5 with the boss already hunting → no wake effects or banner, the bar shows at once,
        /// bgm_boss fades in over 1.00 s from the card-out start (1.00 s on a continue card).</summary>
        [Test]
        public void P24_AC04_ContinueOntoAnAwakeBoss()
        {
            var store = new MemorySaveStore();
            Wp3Rig probe = Wp3Rig.Boot();
            var b = new ScenarioBuilder(probe.Db);
            b.RoomKnown(11, 7).Floor(5);
            b.Hero("hearthtail", 8, 5, 5);
            b.Put("moundmother", 1, Side.Wild, 5, 1).Ai(WildAiState.Hunting).Next(100);
            GameSession saved = b.Build();
            GameHost.Attach(saved, store).SaveNow();
            GameApp.Shutdown();

            Wp3Rig rig = Wp3Rig.Boot(store);
            int roar = rig.S.Sound.PlayCount(SfxTable.BossRoar);
            Assert.IsTrue(rig.S.Ui.Click("btn-continue"));
            Assert.AreEqual(CardVariant.Continue, rig.Director.Variant);
            rig.RunUntil(() => rig.Director.CardTime + 1e-4f >= 1.00f);
            Assert.AreEqual(rig.Db.BossMusicId, rig.Music.CurrentRequest, "the card-out start asks for bgm_boss");
            rig.Frame();
            Assert.AreEqual(rig.Db.BossMusicId, rig.Music.CurrentTrack);
            rig.RunUntil(() => rig.Director.CardTime + 1e-4f >= 1.50f);
            Assert.AreEqual(0.50f, rig.Music.FadeGain, 0.03f, "fade-in 1.00");
            AppRig.Settle(rig.App);
            Assert.AreEqual(1f, Ctx(rig).BossBar.Reveal, 1e-4f, "the bar is shown at once");
            Assert.IsNotNull(rig.S.Ui.Find(BossBarLayer.Name));
            Assert.AreEqual(roar, rig.S.Sound.PlayCount(SfxTable.BossRoar), "no wake roar");
            Assert.IsFalse(rig.S.Banner.Showing, "no wake banner");
            Assert.AreEqual(saved.Fingerprint(), rig.S.Host.Session.Fingerprint(), "the rules: the continued run is the saved one");
        }

        /// <summary>P-24 AC-05: floor 10, wake and phase 2 in one step — clips in order (wake 0.40, phase 0.60); bgm_boss f 0.80 at 0.40,
        /// f 0.40 at 0.70 with the finale not started, the finale at 0.80, from 1.00 only the finale at f 0.33, 1.0 at 1.40; one phase
        /// banner.</summary>
        [Test]
        public void P24_AC05_WakeAndPhaseOnFloorTen()
        {
            Wp3Rig rig = Wp3Rig.Boot();
            int max;
            {
                var p = new ScenarioBuilder(rig.Db);
                p.RoomKnown(5, 5).Floor(10);
                p.Hero("hearthtail", 30, 1, 1);
                p.Put("bellcrab", 1, Side.Wild, 3, 3);
                World pw = p.Build().World;
                max = pw.Creatures[1].MaxHp;
            }
            rig.Attach(db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(11, 7).Floor(10);
                b.Hero("hearthtail", 30, 5, 4);
                b.Put("bellcrab", 1, Side.Wild, 5, 3).Hp(max / 2 + 1).Ai(WildAiState.Sleeping).Next(100);
                b.Roll(100);
                return b;
            });
            string phaseStartedAt = null;
            float t = 0f;
            void On(Clip c)
            {
                if (c.Kind == "boss_phase") phaseStartedAt = t.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            }
            PressUntilClip(rig, GameKey.Up, "boss_wake");
            Assert.AreEqual(2, rig.Session.World.Creatures[1].BossPhase, "premise: the hit also changed the phase");
            rig.S.Player.ClipStarted += On;
            for (int k = 1; k <= 140; k++)
            {
                t = k * Wp3Rig.Dt;
                rig.Frame();
                if (k == 40) Assert.AreEqual(0.80f, rig.Music.FadeGain, 0.02f, "0.40: bgm_boss f 0.80");
                if (k == 70)
                {
                    Assert.AreEqual(rig.Db.BossMusicId, rig.Music.CurrentTrack);
                    Assert.AreEqual(0.40f, rig.Music.FadeGain, 0.02f, "0.70: bgm_boss f 0.40");
                    Assert.AreEqual(MusicDirector.FinaleTrack, rig.Music.PendingTrack, "the finale not started yet");
                }
                if (k == 80) Assert.AreEqual(MusicDirector.FinaleTrack, rig.Music.CurrentTrack, "0.80: the finale starts");
                if (k == 100)
                {
                    Assert.IsFalse(rig.S.Player.Blocking, "the step's playback ended at 1.00");
                    Assert.AreEqual(MusicDirector.FinaleTrack, rig.Music.CurrentTrack);
                    Assert.IsNull(rig.Music.OutgoingTrack, "only the finale");
                    Assert.AreEqual(0.33f, rig.Music.FadeGain, 0.02f);
                }
                if (k == 140) Assert.AreEqual(1f, rig.Music.FadeGain, 0.02f, "1.40: f 1.0");
            }
            rig.S.Player.ClipStarted -= On;
            Assert.AreEqual("0.40", phaseStartedAt, "the phase clip starts after the 0.40 s wake");
            Assert.AreEqual(BossBanners.PhaseKind, rig.S.Banner.Kind, "one banner: phase 2");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-03 AC-06 (a), the part TurnRhythmTests.F027_AC24_P03_AC06a leaves open: I at 0.05 and Esc at 0.10 of the wild's attack
        /// clip open nothing and keep the playback; the attack clip ends at its length and the P-23 timeline (hero faint = defeat 0 s)
        /// starts on that frame — not earlier and not one frame later.</summary>
        [Test]
        public void P03_AC06a_TheDefeatTimelineStartsWhenTheAttackClipEnds()
        {
            Wp3Rig rig = Wp3Rig.Start(db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(5, 3);
                b.Hero("sparknut", 1, 1, 2).Hp(1);
                b.Put("clodpup", 1, Side.Wild, 2, 2).Ai(WildAiState.Hunting).Next(0.5);
                b.Roll(1, 100, 1, 100, 1, 100, 1, 100);
                return b;
            });
            rig.Press(GameKey.Space);
            Assert.AreEqual(SessionState.RunEnded, rig.Session.State, "premise: the wild's hit ends the run");
            EventPlayer player = rig.S.Player;
            Assert.IsTrue(player.Current != null && ClipPlanner.IsCombat(player.Current.Kind), "premise: the wild's attack clip plays");
            string kind = player.Current.Kind;
            float length = player.ClipLength;
            Assert.Greater(length, 0.12f);
            rig.Run(0.05f);
            rig.Press(GameKey.I);
            rig.Run(0.05f);
            rig.Press(GameKey.Escape);
            Assert.IsFalse(rig.S.Windows.AnyModalOpen, "no window / menu");
            Assert.IsTrue(player.Blocking, "still busy");
            Assert.AreEqual(kind, player.Current.Kind);
            int frames = 10;
            while (!rig.Director.DefeatActive && frames < 200)
            {
                Assert.AreEqual(kind, player.Current?.Kind, "the attack clip until the defeat starts");
                rig.Frame();
                frames++;
            }
            // the first 0.01 s frame at or past the clip's length (060: the clip follows the wild's move shape — a bolt is 0.2433 s)
            int expected = (int)Math.Ceiling(length / Wp3Rig.Dt - 1e-3);
            Assert.AreEqual(expected, frames, "the attack clip ended at its length and the P-23 timeline starts on that frame");
            Assert.AreEqual("faint", player.Current?.Kind, "the hero's faint");
            Assert.AreEqual(0f, rig.Director.DefeatTime, 1e-4f, "P-23 0 s");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-03 AC-06 (b): the winning step — I at defeat clip 0.50 → no window; the defeat clip keeps its 1.00 s and the final
        /// banner (P-25 0 s) starts right after it.</summary>
        [Test]
        public void P03_AC06b_TheWinningStepIgnoresWindowKeys()
        {
            Wp3Rig rig = Wp3Rig.Start(db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(11, 7).Floor(10);
                b.Hero("hearthtail", 30, 5, 4);
                b.Put("bellcrab", 1, Side.Wild, 5, 3).Hp(1).Phase(2).Ai(WildAiState.Hunting).Next(100);
                b.Roll(1, 100);
                return b;
            });
            PressUntilClip(rig, GameKey.Up, "boss_defeat");
            rig.Run(0.50f);
            rig.Press(GameKey.I);
            Assert.IsFalse(rig.S.Windows.AnyModalOpen);
            Assert.IsTrue(rig.S.Player.Blocking);
            int k = 50;
            while (!rig.Director.VictoryActive && k < 150)
            {
                rig.Frame();
                k++;
            }
            Assert.AreEqual(1.00f, k * Wp3Rig.Dt, 0.011f, "the defeat clip keeps its 1.00 s");
            Assert.AreEqual(BossBanners.FinalKind, rig.S.Banner.Kind, "then the final banner");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// P-23 AC-06 (review 062 R-9, AD-78 CPU composition): at 4.20 s the pixel at frame point (20, 340) =
        /// (the board pixel without curtain and HUD) × 0.4 + #070A12 × 0.6, ±2/255 per channel. The board pixel is composed with
        /// <see cref="BoardView.ComposeRegion"/> at the ap under the point (GUI → world through the camera's WorldToGui); the UI items
        /// over the point are blended on it in draw order — only the curtain covers it (alpha 0.60, #070A12) and no HUD item is drawn.
        /// </summary>
        [Test]
        public void P23_AC06_TheBoardShowsThroughTheCurtain()
        {
            Wp3Rig rig = Wp3Rig.Start(db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(41, 31);   // the whole screen is floor
                b.Seed(5);
                b.Hero("puddlit", 1, 20, 15).Hp(1).Status("burn", 3);
                return b;
            });
            rig.Press(GameKey.Space);
            if (!rig.Director.DefeatActive) rig.RunUntil(() => rig.Director.DefeatActive, 300);
            rig.Run(4.20f);
            Assert.AreEqual(ScreenId.Result, ((ScreenFlow)rig.S.Screens).Current, "premise: the result screen");
            Vector2Int size = rig.S.Ui.ScreenSize;
            int u = UiZoom.U(size.x, size.y);
            Vector2Int o = UiZoom.FrameOrigin(size.x, size.y);
            var p = new Vector2((o.x + 20f + 0.5f) * u, (o.y + 340f + 0.5f) * u);

            // the board pixel under p: invert the (affine) world → GUI map
            BoardView board = rig.S.Board;
            Vector2? g0 = board.WorldToGui(Vector2.zero), g1 = board.WorldToGui(Vector2.right), g2 = board.WorldToGui(Vector2.up);
            Assert.IsTrue(g0.HasValue && g1.HasValue && g2.HasValue, "premise: the board camera");
            Vector2 ex = g1.Value - g0.Value, ey = g2.Value - g0.Value, d = p - g0.Value;
            float det = ex.x * ey.y - ex.y * ey.x;
            Assert.AreNotEqual(0f, det);
            float wx = (d.x * ey.y - d.y * ey.x) / det, wy = (ex.x * d.y - ex.y * d.x) / det;
            var ap = new RectInt(Mathf.FloorToInt(wx * BoardView.CellPixels), Mathf.FloorToInt(wy * BoardView.CellPixels), 1, 1);
            Color32 composed = board.ComposeRegion(ap)[0];
            Assert.AreEqual(255, composed.a, "the board is drawn under the curtain (an opaque floor pixel at ap " + ap.x + "," + ap.y + ")");
            float[] c = { composed.r / 255f, composed.g / 255f, composed.b / 255f };
            float[] boardPx = (float[])c.Clone();

            // the UI over p, in draw order
            int covering = 0;
            UiItem cover = null;
            foreach (UiItem it in rig.S.Ui.Items)
            {
                if (it == null || !it.Visible) continue;
                Assert.IsFalse(it.Name != null && it.Name.StartsWith("hud-", StringComparison.Ordinal), "no HUD item: " + it.Name);
                if (!it.Rect.Contains(p) || it.Alpha <= 0f) continue;
                covering++;
                cover = it;
                Assert.IsNotNull(it.Sprite, "a sprite item can be composed: " + it.Name);
                uint[] px = SpriteBank.PixelsOf(it.Sprite, out int w, out int h);
                Assert.IsNotNull(px);
                int tx = Mathf.Clamp((int)((p.x - it.Rect.x) / it.Rect.width * w), 0, w - 1);
                int ty = Mathf.Clamp((int)((p.y - it.Rect.y) / it.Rect.height * h), 0, h - 1);
                Color32 src = SpriteBank.Unpack(px[ty * w + tx]);
                float a = it.Alpha * src.a / 255f;
                c[0] = c[0] * (1f - a) + src.r / 255f * a;
                c[1] = c[1] * (1f - a) + src.g / 255f * a;
                c[2] = c[2] * (1f - a) + src.b / 255f * a;
            }
            Assert.AreEqual(1, covering, "only one item over the point");
            Assert.AreEqual(ResultScreen.CurtainName, cover.Name);
            float[] curtain = { 0x07 / 255f, 0x0A / 255f, 0x12 / 255f };
            for (int k = 0; k < 3; k++)
                Assert.AreEqual(boardPx[k] * 0.4f + curtain[k] * 0.6f, c[k], 2f / 255f, "channel " + k + ": board × 0.4 + #070A12 × 0.6");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-20 AC-07 support (PRESENTATION §0.4): the card_floor scene is the normal 2 → 3 card 0.80 s after the fade-out start,
        /// fully in; the card_story scene the new-profile floor-1 story card at 2.00 s with its box and hint. Both keep the stage.</summary>
        [Test]
        public void P20_AC07_TheCardShotScenes()
        {
            GameApp app = AppRig.Boot();
            ShotPose floor = null, story = null;
            foreach (ShotPose p in app.Services.ShotPoses)
            {
                if (p.Name == "card_floor") floor = p;
                if (p.Name == "card_story") story = p;
            }
            Assert.IsNotNull(floor);
            Assert.IsNotNull(story);
            Assert.IsTrue(floor.KeepsStage && story.KeepsStage);
            TransitionDirector d = app.Services.Transitions;
            floor.Prepare(app);
            Assert.IsTrue(d.CardActive);
            Assert.AreEqual(CardVariant.Normal, d.Variant);
            Assert.AreEqual(3, app.Services.Host.Session.World.Floor.Number, "2 → 3");
            Assert.AreEqual(0.80f, d.CardTime, 1f / 60f + 1e-4f);
            Assert.AreEqual(1f, d.CardAlpha, 1e-4f, "fully in");
            app.Services.Ui.Refresh();
            Assert.IsNotNull(app.Services.Ui.Find(TransitionDirector.CardTitleName));
            Assert.IsNotNull(app.Services.Ui.Find(TransitionDirector.CardProgressName));

            story.Prepare(app);
            Assert.IsTrue(d.CardActive);
            Assert.AreEqual(CardVariant.Story, d.Variant, "a new profile has not seen the floor-1 region");
            Assert.AreEqual(1, app.Services.Host.Session.World.Floor.Number);
            Assert.AreEqual(2.00f, d.CardTime, 1f / 60f + 1e-4f);
            Assert.IsTrue(d.AcceptsContinue, "box and hint are up");
            app.Services.Ui.Refresh();
            Assert.IsNotNull(app.Services.Ui.Find(TransitionDirector.CardStoryBox));
            Assert.IsNotNull(app.Services.Ui.Find(TransitionDirector.CardHintName));
        }
    }
}
