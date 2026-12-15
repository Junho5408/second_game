using System;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>062: the P-23 defeat, the P-25 victory (F-029 6·7) and the P-27 Esc menu exits.</summary>
    public class StageTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>F-001 AC-11 set-up: 퐁당이 HP 1 with burn 3 — the burn tick of a Wait ends the run (floor 1).</summary>
        private static ScenarioBuilder BurnDefeat(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(7, 5);
            b.Seed(5);
            b.Hero("puddlit", 1, 3, 3).Hp(1).Status("burn", 3);
            return b;
        }

        /// <summary>Floor 10: the hero next to a phase-2 벼락종게 with HP 1 (hit roll), a 퐁당이 ally; Up wins the run.</summary>
        private static ScenarioBuilder FinalBlow(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(11, 7).Floor(10);
            b.Hero("hearthtail", 30, 5, 4);
            b.Put("puddlit", 10, Side.Ally, 3, 5).Next(100);
            b.Put("bellcrab", 1, Side.Wild, 5, 3).Hp(1).Phase(2).Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            return b;
        }

        /// <summary>Wait, then frames until the defeat timeline runs (its 0 s = the hero's faint clip start, this frame's step 4).</summary>
        internal static Wp3Rig StartDefeat(bool music = true)
        {
            Wp3Rig rig = Wp3Rig.Start(BurnDefeat);
            if (music)
            {
                rig.Music.Request("bgm_moss", MusicCue.Cut());
                rig.Frame();
            }
            rig.Press(GameKey.Space);
            if (!rig.Director.DefeatActive) rig.RunUntil(() => rig.Director.DefeatActive, 300);
            Assert.AreEqual(0f, rig.Director.DefeatTime, 1e-4f, "premise: the timeline starts now");
            return rig;
        }

        internal static Wp3Rig StartVictory()
        {
            Wp3Rig rig = Wp3Rig.Start(FinalBlow);
            rig.Press(GameKey.Up);
            Assert.AreEqual(RunResult.Victory, rig.Session.World.Run.Result, "premise: the blow won the run");
            rig.RunUntil(() => rig.Director.VictoryActive, 400);
            Assert.AreEqual(0f, rig.Director.VictoryTime, 1e-4f);
            return rig;
        }

        private static float AlphaOf(Wp3Rig rig, string name)
        {
            UiItem it = rig.S.Ui.Find(name);
            return it != null ? it.Alpha : 0f;
        }

        /// <summary>P-23 AC-01: the curtain is 0.30 (±0.01) at 1.15 s and 0.60 at 1.90 s; the HUD alpha follows the same curve.</summary>
        [Test]
        public void P23_AC01_TheCurtain()
        {
            Wp3Rig rig = StartDefeat();
            rig.Run(1.15f);
            Assert.AreEqual(0.30f, AlphaOf(rig, ResultScreen.CurtainName), 0.01f);
            Assert.AreEqual(0.50f, rig.S.HudAlpha, 0.02f, "HUD alpha = 1 − the curve (InOutSine(0.5))");
            Assert.AreEqual(0.50f, rig.S.Ui.Find("hud-party").Alpha, 0.02f, "the HUD items are drawn at that alpha");
            rig.Run(0.75f);
            Assert.AreEqual(0.60f, AlphaOf(rig, ResultScreen.CurtainName), 0.005f);
            Assert.AreEqual(0f, rig.S.HudAlpha, 1e-4f);
            Assert.IsNull(rig.S.Ui.Find("hud-party"), "no HUD at 1.90");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-23 AC-02: run_lost once at 0.60; f 0.50 at 1.05; silence 1.80–3.30; bgm_title starts at 3.30.</summary>
        [Test]
        public void P23_AC02_SoundsAndMusic()
        {
            Wp3Rig rig = StartDefeat();
            int lost = rig.S.Sound.PlayCount("sfx_run_lost");
            rig.Run(0.59f);
            Assert.AreEqual(lost, rig.S.Sound.PlayCount("sfx_run_lost"));
            rig.Run(0.01f);
            Assert.AreEqual(lost + 1, rig.S.Sound.PlayCount("sfx_run_lost"), "0.60: run_lost");
            rig.Run(0.45f);
            Assert.AreEqual(0.50f, rig.Music.FadeGain, 0.02f, "1.05: f 0.50");
            rig.Run(0.76f);
            Assert.IsNull(rig.Music.CurrentTrack, "1.81: silence");
            rig.Run(1.48f);
            Assert.IsNull(rig.Music.CurrentTrack, "3.29: still silent");
            rig.Run(0.01f);
            Assert.AreEqual("bgm_title", rig.Music.CurrentTrack, "3.30: bgm_title");
            Assert.AreEqual(lost + 1, rig.S.Sound.PlayCount("sfx_run_lost"), "once");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-23 AC-03 + AC-05: the result lines start at 2.98 + 0.08 i; "다시 하기" does nothing at 4.00 and works at 4.20.</summary>
        [Test]
        public void P23_AC03_AC05_LinesThenButtons()
        {
            Wp3Rig rig = StartDefeat();
            rig.Run(2.70f);
            Assert.AreEqual(ScreenId.Result, ((ScreenFlow)rig.S.Screens).Current, "2.70: the result screen");
            string[] names = { UiNames.ResultOutcome, UiNames.ResultFloor, UiNames.ResultHero, UiNames.ResultTime, UiNames.ResultAlly, UiNames.ResultCause, UiNames.ResultSeed };
            for (int i = 0; i < names.Length; i++)
            {
                float start = 2.98f + 0.08f * i;
                Assert.AreEqual(0f, ResultScreen.LineAlpha(start - 0.005f, i), 1e-4f);
                Assert.Greater(ResultScreen.LineAlpha(start + 0.02f, i), 0f);
            }
            rig.Run(0.47f);   // 3.17: lines 0–2 have started, line 3 (3.22) not yet
            Assert.IsNotNull(rig.S.Ui.Find(UiNames.ResultHero));
            Assert.IsNull(rig.S.Ui.Find(UiNames.ResultAlly), "line 3 starts at 3.22");
            rig.Run(0.83f);   // 4.00
            Assert.IsFalse(rig.S.Ui.Click(UiNames.BtnRetry) && ((ScreenFlow)rig.S.Screens).Current != ScreenId.Result);
            rig.Frame();
            Assert.AreEqual(ScreenId.Result, ((ScreenFlow)rig.S.Screens).Current, "4.00: the click does nothing");
            Assert.IsFalse(rig.S.Fader.Busy);
            rig.Run(0.19f);   // 4.20
            rig.AssertRulesUnchanged();   // before 다시 하기 leaves the run
            rig.S.Ui.Click(UiNames.BtnRetry);
            AppRig.Settle(rig.App);
            Assert.AreEqual(ScreenId.Starter, ((ScreenFlow)rig.S.Screens).Current, "4.20: 다시 하기 works");
        }

        /// <summary>P-23 AC-04 + F-029 AC-08 + F-027 AC-24: Enter, Space, a left click, I and Esc at 1.00 and 2.00 → the next frame's
        /// alphas are the timeline's, no window, the same screen.</summary>
        [Test]
        public void P23_AC04_InputDuringTheDefeatDoesNothing()
        {
            Wp3Rig rig = StartDefeat();
            int commands = rig.Commands;
            foreach (float at in new[] { 1.00f, 2.00f })
            {
                rig.Run(at - rig.Director.DefeatTime);
                foreach (InputFrame f in new[] { InputFrame.Key(GameKey.Enter), InputFrame.Key(GameKey.Space), InputFrame.LeftPress(new Pos(2, 2)), InputFrame.Key(GameKey.I), InputFrame.Key(GameKey.Escape) })
                    rig.Input(f, 0f);
                rig.Frame();
                float t = rig.Director.DefeatTime;
                Assert.AreEqual(ResultScreen.CurtainAlpha(t), AlphaOf(rig, ResultScreen.CurtainName), 1e-4f, "curtain at " + t);
                Assert.IsFalse(rig.S.Windows.AnyModalOpen, "no window / menu");
                Assert.IsTrue(rig.S.Player.Blocking, "P-03 AC-05: the playback did not end");
                Assert.AreEqual(ScreenId.Game, ((ScreenFlow)rig.S.Screens).Current, "the same screen state");
            }
            Assert.AreEqual(commands, rig.Commands, "no Core command");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-23 AC-07 + F-029 AC-08: a burn defeat on floor 1 → the cause and encourage lines, from 1.40 and 1.90 s.</summary>
        [Test]
        public void P23_AC07_CauseAndEncourageLines()
        {
            Wp3Rig rig = StartDefeat();
            Assert.AreEqual("그을음에 기운이 다했어요.", rig.Director.CauseLine);
            Assert.AreEqual("굴은 기다려 줄 거예요. 다른 친구와도 가 봐요.", rig.Director.EncourageLine);
            rig.Run(1.39f);
            Assert.IsNull(rig.S.Ui.Find(ResultScreen.CauseName), "not before 1.40");
            rig.Run(0.02f);
            Assert.AreEqual("그을음에 기운이 다했어요.", rig.S.Ui.Find(ResultScreen.CauseName).Text);
            Assert.IsNull(rig.S.Ui.Find(ResultScreen.EncourageName), "not before 1.90");
            rig.Run(0.50f);
            Assert.AreEqual("굴은 기다려 줄 거예요. 다른 친구와도 가 봐요.", rig.S.Ui.Find(ResultScreen.EncourageName).Text);
            Assert.AreEqual(TransitionDirector.DefeatTitle, rig.S.Ui.Find(ResultScreen.BigName).Text);
            rig.AssertRulesUnchanged();
        }

        /// <summary>CONTENT §16.5 cause lines by cause (unit: the faint's cause, then the run's cause text).</summary>
        [Test]
        public void P23_CauseLinesByCause()
        {
            Assert.AreEqual("어둠 속에서 쓰러졌어요.", TransitionDirector.CauseText(null, null));
            Assert.AreEqual("굴은 기다려 줄 거예요. 다른 친구와도 가 봐요.", TransitionDirector.EncourageText(null));
        }

        /// <summary>P-25 AC-01 + AC-02: at 2.40 the screen is the victory (no defeat card, no curtain); bgm_victory starts and is at f 1.0
        /// at 3.40.</summary>
        [Test]
        public void P25_AC01_AC02_TheVictoryScreenAndMusic()
        {
            Wp3Rig rig = StartVictory();
            Assert.AreEqual(BossBanners.FinalKind, rig.S.Banner.Kind, "0 s: the bellcrab defeat banner (stage)");
            Assert.IsTrue(rig.S.Banner.BlocksInput);
            rig.Run(2.39f);
            Assert.AreEqual(ScreenId.Game, ((ScreenFlow)rig.S.Screens).Current);
            rig.Run(0.01f);
            Assert.AreEqual(ScreenId.Victory, ((ScreenFlow)rig.S.Screens).Current, "2.40: victory");
            rig.Frame();
            Assert.IsNull(rig.S.Ui.Find(UiNames.ResultPanel), "not the defeat card");
            Assert.IsNull(rig.S.Ui.Find(ResultScreen.CurtainName), "no curtain");
            Assert.IsNull(rig.S.Ui.Find(ResultScreen.BigName), "no defeat banner");
            Assert.AreEqual("bgm_victory", rig.Music.CurrentTrack);
            rig.Run(0.99f);
            Assert.AreEqual(1f, rig.Music.FadeGain, 0.02f, "3.40: f 1.0");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-25 AC-03: scene + 1.00 → the first ring has radius 78 (±1) and alpha 0.25 (±0.02); scene + 2.00 → a second ring.</summary>
        [Test]
        public void P25_AC03_TheLightRings()
        {
            Wp3Rig rig = StartVictory();
            rig.Run(3.40f);
            var victory = new VictoryScreen(rig.S, (ScreenFlow)rig.S.Screens);
            Assert.AreEqual(1.00f, victory.SceneTime, 0.011f);
            Assert.AreEqual(1, victory.Rings.Count);
            Assert.AreEqual(78, victory.Rings[0].Radius, 1);
            Assert.AreEqual(0.25f, victory.Rings[0].Alpha, 0.02f);
            Assert.IsNotNull(rig.S.Ui.Find(VictoryScreen.RingName + "0"), "drawn");
            rig.Run(1.00f);
            Assert.AreEqual(36, victory.Rings[victory.Rings.Count - 1].Radius, 1, "scene + 2.00: a new ring at r 36");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-25 AC-04 + F-029 AC-09: Enter / Space / a "다시 하기" click at 1.00, 5.00, 6.50 do nothing; I / Esc at 1.00 open
        /// nothing; the click at 6.75 goes to the starter selection.</summary>
        [Test]
        public void P25_AC04_InputBeforeTheButtonsDoesNothing()
        {
            Wp3Rig rig = StartVictory();
            int commands = rig.Commands;
            foreach (float at in new[] { 1.00f, 5.00f, 6.50f })
            {
                rig.Run(at - rig.Director.VictoryTime);
                rig.Input(InputFrame.Key(GameKey.Enter));
                rig.Input(InputFrame.Key(GameKey.Space));
                if (at < 2f)
                {
                    rig.Input(InputFrame.Key(GameKey.I));
                    rig.Input(InputFrame.Key(GameKey.Escape));
                }
                rig.S.Ui.Click(UiNames.BtnRetry);
                rig.Frame();
                Assert.IsFalse(rig.S.Windows.AnyModalOpen, "no window at " + at);
                Assert.AreNotEqual(ScreenId.Starter, ((ScreenFlow)rig.S.Screens).Current, "nothing at " + at);
                Assert.IsFalse(rig.S.Fader.Busy, "no screen change at " + at);
            }
            Assert.AreEqual(commands, rig.Commands);
            rig.Run(6.75f - rig.Director.VictoryTime);
            rig.AssertRulesUnchanged();   // before 다시 하기 leaves the run
            Assert.IsTrue(rig.S.Ui.Click(UiNames.BtnRetry));
            AppRig.Settle(rig.App);
            Assert.AreEqual(ScreenId.Starter, ((ScreenFlow)rig.S.Screens).Current, "6.75: 다시 하기");
        }

        /// <summary>P-25 AC-06 + F-029 AC-09: the board lines of a first win with a 퐁당이 ally, no cause line.</summary>
        [Test]
        public void P25_AC06_TheBoardLines()
        {
            Wp3Rig rig = StartVictory();
            rig.Run(7.0f);
            ContentDb db = rig.Db;
            string hero = db.Species("hearthtail").Name, ally = db.Species("puddlit").Name;
            Assert.AreEqual("함께한 정령: " + hero + " · " + ally, rig.S.Ui.Find(UiNames.VictoryLine + "0").Text);
            Assert.AreEqual("도달 층 10층", rig.S.Ui.Find(UiNames.VictoryLine + "1").Text);
            StringAssert.StartsWith("주인공 " + hero + " Lv ", rig.S.Ui.Find(UiNames.VictoryLine + "2").Text);
            StringAssert.StartsWith("총 시각 ", rig.S.Ui.Find(UiNames.VictoryLine + "3").Text);
            StringAssert.StartsWith("시드 ", rig.S.Ui.Find(UiNames.VictoryLine + "4").Text);
            Assert.AreEqual(VictoryScreen.FirstWin, rig.S.Ui.Find(UiNames.VictoryLine + "5").Text);
            Assert.IsNull(rig.S.Ui.Find(ResultScreen.CauseName), "no cause line");
            Assert.AreEqual(VictoryScreen.Title, rig.S.Ui.Find(VictoryScreen.TitleName).Text);
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-25 AC-05 support: the "victory" ShotTour scene shows the victory screen (end state) with its party and board.</summary>
        [Test]
        public void P25_AC05_TheVictoryShotScene()
        {
            GameApp app = AppRig.Boot();
            ShotPose pose = null;
            foreach (ShotPose p in app.Services.ShotPoses)
            {
                if (p.Name == "victory") pose = p;
            }
            Assert.IsNotNull(pose, "the victory scene is registered");
            pose.Prepare(app);
            app.ProcessFrame(InputFrame.Empty, 0f);
            Assert.AreEqual(ScreenId.Victory, ((ScreenFlow)app.Services.Screens).Current);
            Assert.IsNotNull(app.Services.Ui.Find(VictoryScreen.PartyName + "1"), "hero and ally");
            Assert.AreEqual(VictoryScreen.FirstWin, app.Services.Ui.Find(UiNames.VictoryLine + "5").Text);
            Assert.IsTrue(app.Services.Ui.Find(UiNames.BtnRetry).Enabled, "the end state: the buttons work");
        }

        /// <summary>P-27 AC-01 + AC-03: "저장하고 타이틀로" → alpha 1 at 0.30, the title at 0.40, a resumable save; at 0.15 the toast is drawn
        /// above the fader (alpha 0.25).</summary>
        [Test]
        public void P27_AC01_AC03_SaveToTitle()
        {
            var store = new MemorySaveStore();
            Wp3Rig rig = Wp3Rig.Boot(store);
            rig.S.Host.MarkRegionStorySeen("moss");
            rig.S.Ui.Click("btn-new-run");
            AppRig.Settle(rig.App);
            rig.S.Ui.Click("btn-starter-0");
            rig.S.Ui.Click(StarterScreen.GoName);   // 068: 출발 (P-64 two-step select)
            AppRig.Settle(rig.App);
            rig.Press(GameKey.Escape);
            Assert.IsTrue(rig.S.Ui.Click(EscMenuWindow.BtnTitle));
            Assert.IsTrue(store.HasRun, "saved on the pressed frame");
            rig.Run(0.15f);
            Assert.AreEqual(0.25f, rig.S.Fader.Alpha, 0.01f);
            int toast = -1, fader = -1;
            for (int i = 0; i < rig.S.Ui.Items.Count; i++)
            {
                if (rig.S.Ui.Items[i].Name == TransitionDirector.ToastName) toast = i;
                if (rig.S.Ui.Items[i].Name == ScreenFader.ItemName) fader = i;
            }
            Assert.Greater(fader, -1);
            Assert.Greater(toast, fader, "the toast is drawn after (above) the fader");
            Assert.AreEqual(TransitionDirector.SaveToastText, rig.S.Ui.Items[toast].Text);
            rig.Run(0.15f);
            Assert.AreEqual(1f, rig.S.Fader.Alpha, 1e-4f, "0.30: black");
            rig.Run(0.10f);
            Assert.AreEqual(ScreenId.Title, ((ScreenFlow)rig.S.Screens).Current, "0.40: the title");
            Assert.AreEqual(SaveSlotStatus.Resumable, rig.S.Host.SaveStatus);
            rig.Run(0.05f);
            Assert.AreEqual("bgm_title", rig.Music.CurrentTrack, "the title's fade-in starts bgm_title");
            rig.Run(0.30f);
            Assert.IsNull(rig.S.Ui.Find(TransitionDirector.ToastName), "the toast went over 0.20 s at the fade-in");
        }

        /// <summary>P-26 AC-01: title → starter → title keeps bgm_title's position growing (no restart).</summary>
        [Test]
        public void P26_AC01_TheTitleMusicContinues()
        {
            Wp3Rig rig = Wp3Rig.Boot();
            Assert.AreEqual("bgm_title", rig.Music.CurrentTrack, "boot → title: bgm_title");
            int starts = rig.Music.StartedTracks.Count;
            rig.S.Ui.Click("btn-new-run");
            AppRig.Settle(rig.App);
            rig.S.Ui.Click("btn-starter-back");
            AppRig.Settle(rig.App);
            Assert.AreEqual("bgm_title", rig.Music.CurrentTrack);
            Assert.AreEqual(1f, rig.Music.FadeGain, 1e-4f);
            for (int i = starts; i < rig.Music.StartedTracks.Count; i++)
                Assert.AreNotEqual("bgm_title", rig.Music.StartedTracks[i], "bgm_title never restarted (2 s track: a loop is not a start)");
        }
    }
}
