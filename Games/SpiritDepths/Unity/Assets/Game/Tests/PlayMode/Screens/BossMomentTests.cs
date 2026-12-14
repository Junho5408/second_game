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

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>062: P-22 boss banners, P-24 wake / phase 2 / defeat, P-28 boss bar (F-029 5), P-12 boss sounds.</summary>
    public class BossMomentTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>Floor <paramref name="floor"/>: 화롯다람쥐 Lv 8 at (5,4) under a boss at (5,3) with <paramref name="hp"/> HP (hit roll).</summary>
        private static Func<ContentDb, ScenarioBuilder> Room(int floor, string boss, int hp, WildAiState ai, int phase = 1, int heroLevel = 8)
        {
            return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(11, 7).Floor(floor);
                b.Hero("hearthtail", heroLevel, 5, 4);
                PutSpec p = b.Put(boss, 1, Side.Wild, 5, 3).Hp(hp).Ai(ai).Next(100);
                if (phase > 1) p.Phase(phase);
                if (ai == WildAiState.Sleeping) b.Roll(100);   // a sleeping target is hit without a d100 (only V)
                else b.Roll(1, 100);
                return b;
            };
        }

        private static int MaxHp(ContentDb db, string boss)
        {
            ScenarioBuilder b = Room(5, boss, 1, WildAiState.Sleeping)(db);
            World w = b.Build().World;
            foreach (Creature c in w.Creatures)
            {
                if (c.IsBoss) return c.MaxHp;
            }
            return 0;
        }

        /// <summary>Up (the bump), then frames until <paramref name="kind"/> clip started; returns the rig at that clip's 0 s.</summary>
        private static void BumpUntilClip(Wp3Rig rig, string kind)
        {
            bool started = false;
            void On(Clip c)
            {
                if (c.Kind == kind) started = true;
            }
            rig.S.Player.ClipStarted += On;
            rig.Press(GameKey.Up);
            if (!started) rig.RunUntil(() => started, 300);
            rig.S.Player.ClipStarted -= On;
        }

        /// <summary>P-24 AC-01 + P-28 AC-01 + P-22 (wake): roar once; the bar is hidden on arrival and down 0.25 s after the wake; the wake
        /// banner (big "둔덕어미") after the step; bgm_boss at f 1.0 0.50 s after the wake.</summary>
        [Test]
        public void P24_AC01_P28_AC01_TheWake()
        {
            Wp3Rig rig = Wp3Rig.Boot();
            int max = MaxHp(rig.Db, "moundmother");
            rig.Attach(Room(5, "moundmother", max, WildAiState.Sleeping));
            Assert.IsNull(rig.S.Ui.Find(BossBarLayer.Name), "asleep: no bar");
            int roar = rig.S.Sound.PlayCount(SfxTable.BossRoar);
            BumpUntilClip(rig, "boss_wake");
            Assert.AreNotEqual(WildAiState.Sleeping, rig.Session.World.Creatures[1].Ai, "premise: the hit woke the boss");
            Assert.AreEqual(1, rig.S.Sound.PlayCount(SfxTable.BossRoar) - roar, "roar once");
            BossBarLayer bar = WinCtx(rig).BossBar;
            Assert.Less(bar.Reveal, 1f, "the bar starts coming down");
            rig.Run(0.25f);
            Assert.AreEqual(1f, bar.Reveal, 1e-3f, "P-28 AC-01: down 0.25 s after the wake");
            rig.Run(0.25f);
            Assert.AreEqual(rig.Db.BossMusicId, rig.Music.CurrentTrack, "0.50: bgm_boss");
            Assert.AreEqual(1f, rig.Music.FadeGain, 0.02f);
            rig.RunUntil(() => rig.S.Banner.Showing, 300);
            Assert.AreEqual(BossBanners.WakeKind, rig.S.Banner.Kind);
            rig.Frame();
            Assert.AreEqual(rig.Db.Species("moundmother").Name, rig.S.Banner.Lines[0].Text);
            Assert.IsFalse(rig.S.Banner.BlocksInput, "a wake banner never blocks (overlay)");
            rig.Run(2.5f);
            Assert.IsFalse(rig.S.Banner.Showing, "2.20 s in all");
            int again = rig.S.Sound.PlayCount(SfxTable.BossRoar);
            rig.Press(GameKey.Space);
            rig.Run(1.0f);
            Assert.AreEqual(again, rig.S.Sound.PlayCount(SfxTable.BossRoar), "no second wake");
            Assert.IsFalse(rig.S.Banner.Showing, "no second wake banner");
            rig.AssertRulesUnchanged();
        }

        private static WindowContext WinCtx(Wp3Rig rig) => ((WindowBase)rig.S.Windows.Get(WindowId.Bag)).Context;

        /// <summary>P-22 AC-02: wake and phase 2 in one step → only the phase banner ("기세가 바뀌었어요!" + the moundmother line).</summary>
        [Test]
        public void P22_AC02_WakeAndPhaseInOneStepShowOnlyThePhaseBanner()
        {
            Wp3Rig rig = Wp3Rig.Start(Room(5, "moundmother", 91, WildAiState.Sleeping));
            rig.Press(GameKey.Up);
            rig.RunUntil(() => rig.S.Banner.Showing, 400);
            Assert.AreEqual(BossBanners.PhaseKind, rig.S.Banner.Kind);
            rig.Run(0.5f);
            string all = "";
            foreach (BannerLine l in rig.S.Banner.Lines) all += l.Text + "|";
            Assert.AreEqual(BossBanners.PhaseTitle + "|둔덕어미가 새끼 흙강아지들을 불러요!|", all);
            rig.Run(1.2f);
            Assert.IsFalse(rig.S.Banner.Showing, "1.50 s in all");
            rig.Press(GameKey.Space);
            rig.Run(2.0f);
            Assert.IsFalse(rig.S.Banner.Showing && rig.S.Banner.Kind == BossBanners.WakeKind, "no wake banner later either");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-22 AC-01 + P-24 AC-03: the moundmother defeat — banner 0 s = the frame after the step's playback; title 0.75 at 0.15,
        /// 1 at 0.30 to 2.80, gone at 3.30; small 0.75 at 0.25. Slain at 0.30, f 0.50 at 1.50, bgm_moss's first track at 4.30, f 1.0 at
        /// 6.30 (clip start = 0).</summary>
        [Test]
        public void P22_AC01_P24_AC03_TheMoundmotherDefeat()
        {
            Wp3Rig rig = Wp3Rig.Start(Room(5, "moundmother", 1, WildAiState.Hunting, 2));
            rig.Music.Request(rig.Db.BossMusicId, MusicCue.Cut());
            rig.Frame();
            int slain = rig.S.Sound.PlayCount(SfxTable.BossSlain);
            BumpUntilClip(rig, "boss_defeat");
            Assert.IsTrue(rig.Session.World.Run.Result == RunResult.None, "premise: floor 5, the run goes on");
            Assert.AreEqual(0.50f, rig.S.Flash.Alpha, 1e-3f, "P-12 table: the defeat flash #FFFFFF 0.50");
            rig.Run(0.29f);
            Assert.AreEqual(slain, rig.S.Sound.PlayCount(SfxTable.BossSlain));
            rig.Run(0.01f);
            Assert.AreEqual(slain + 1, rig.S.Sound.PlayCount(SfxTable.BossSlain), "0.30: slain");
            rig.Run(1.20f);
            Assert.AreEqual(0.50f, rig.Music.FadeGain, 0.02f, "1.50: f 0.50");
            string first = rig.Music.TracksOf("bgm_moss")[0];
            rig.Run(2.79f);
            Assert.AreNotEqual(first, rig.Music.CurrentTrack, "not before 4.30");
            rig.Run(0.01f);
            Assert.AreEqual(first, rig.Music.CurrentTrack, "4.30: the moss music");
            rig.Run(2.00f);
            Assert.AreEqual(1f, rig.Music.FadeGain, 0.02f, "6.30: f 1.0");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-22 AC-01 banner curve (the moundmother defeat spec), on the live banner (review 062 W-7): big line 0.75 at 0.15,
        /// 1 at 0.30 and 2.80, gone at 3.30; small line 0.75 at 0.25 — <c>Banner.Lines</c> and the drawn title item.</summary>
        [Test]
        public void P22_AC01_TheDefeatBannerCurve()
        {
            Wp3Rig rig = Wp3Rig.Start(Room(5, "moundmother", 1, WildAiState.Hunting, 2));
            rig.Press(GameKey.Up);
            rig.RunUntil(() => !rig.S.Player.Blocking, 400);   // the step's playback ended on this frame; the banner was queued
            Assert.IsTrue(rig.S.Banner.Queued, "queued at the step's end");
            rig.Frame();
            Assert.AreEqual(BossBanners.DefeatKind, rig.S.Banner.Kind);
            Assert.AreEqual(0f, rig.S.Banner.Elapsed, 1e-4f, "the banner's 0 s is the next frame (F-029 5)");
            rig.Frame();
            Assert.AreEqual(Wp3Rig.Dt, rig.S.Banner.Elapsed, 1e-4f);
            rig.Run(0.14f);   // 0.15
            Assert.IsTrue(rig.S.Banner.Lines[0].Big);
            Assert.AreEqual(0.75f, rig.S.Banner.Lines[0].Alpha, 0.01f, "0.15: big line 0.75");
            Assert.AreEqual(0.75f, rig.S.Ui.Find(Banner.TitleName).Alpha, 0.01f, "the drawn title too");
            Assert.AreEqual(0.75f, rig.S.Ui.Find(Banner.TitleBottomName).Alpha, 0.01f, "and its lower band");
            Assert.AreEqual(0.3056f, rig.S.Banner.Lines[1].Alpha, 0.01f, "0.15: the small line is 0.10 s behind (OutQuad(1/6))");
            rig.Run(0.10f);   // 0.25
            Assert.IsFalse(rig.S.Banner.Lines[1].Big);
            Assert.AreEqual(0.75f, rig.S.Banner.Lines[1].Alpha, 0.01f, "0.25: small line 0.75");
            rig.Run(0.05f);   // 0.30
            Assert.AreEqual(1f, rig.S.Banner.Lines[0].Alpha, 1e-3f, "0.30: 1");
            rig.Run(2.50f);   // 2.80
            Assert.AreEqual(1f, rig.S.Banner.Lines[0].Alpha, 1e-3f, "2.80: 1");
            Assert.AreEqual(1f, rig.S.Ui.Find(Banner.TitleName).Alpha, 1e-3f);
            BannerSpec spec = BossBanners.Defeat(rig.Db, "moundmother");
            UiItem top = rig.S.Ui.Find(Banner.TitleName), bottom = rig.S.Ui.Find(Banner.TitleBottomName);
            Assert.AreEqual(spec.TitleTop, top.TextColor.Value, "two-band gradient (W-2): the line in the top colour");
            Assert.AreEqual(spec.TitleBottom, bottom.TextColor.Value, "… its lower half in the bottom colour");
            Assert.IsTrue(bottom.Clip.HasValue);
            Assert.AreEqual(top.Rect.center.y, bottom.Clip.Value.y, 1e-3f, "clipped to the lower half");
            Assert.AreEqual(top.Rect.yMax, bottom.Clip.Value.yMax, 1e-3f);
            Assert.AreNotEqual(spec.TitleTop, spec.TitleBottom, "premise: two colours");
            rig.Run(0.25f);   // 3.05
            Assert.AreEqual(0.5f, rig.S.Banner.Lines[0].Alpha, 0.03f, "fading out (linear 0.50)");
            rig.Run(0.25f);   // 3.30
            Assert.IsFalse(rig.S.Banner.Showing, "gone at 3.30");
            Assert.AreEqual(0, rig.S.Banner.Lines.Count);
            Assert.IsNull(rig.S.Ui.Find(Banner.TitleName));
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-22 AC-07 (I half): during the wake banner I opens the bag and removes the banner at once; a later Esc only closes
        /// the bag (the Esc half: <see cref="P22_AC07_EscEndsTheBossBannerAndOpensTheMenu"/>).</summary>
        [Test]
        public void P22_AC07_AWindowKeyEndsTheBossBanner()
        {
            Wp3Rig rig = Wp3Rig.Boot();
            int max = MaxHp(rig.Db, "moundmother");
            rig.Attach(Room(5, "moundmother", max, WildAiState.Sleeping));
            rig.Press(GameKey.Up);
            rig.RunUntil(() => rig.S.Banner.Showing, 400);
            rig.Run(0.5f);
            rig.Press(GameKey.I);
            Assert.IsFalse(rig.S.Banner.Showing, "the banner is gone on that frame");
            Assert.IsTrue(rig.S.Windows.Get(WindowId.Bag).IsOpen, "the bag opened");
            rig.Press(GameKey.Escape);
            rig.Frame();
            Assert.IsFalse(rig.S.Banner.Showing, "it does not come back");
            Assert.IsNotNull(rig.S.Ui.Find(BossBarLayer.Name), "the bar stays");
            Assert.AreEqual(rig.Db.BossMusicId, rig.Music.CurrentTrack);
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-22 AC-07 (Esc half, review 062 R-5): the same wake banner, Esc as the first key at banner 0.50 → on that frame no
        /// banner line is left and the Esc menu is open; the bar stays and bgm_boss plays on.</summary>
        [Test]
        public void P22_AC07_EscEndsTheBossBannerAndOpensTheMenu()
        {
            Wp3Rig rig = Wp3Rig.Boot();
            int max = MaxHp(rig.Db, "moundmother");
            rig.Attach(Room(5, "moundmother", max, WildAiState.Sleeping));
            rig.Press(GameKey.Up);
            rig.RunUntil(() => rig.S.Banner.Showing, 400);
            Assert.AreEqual(BossBanners.WakeKind, rig.S.Banner.Kind);
            rig.Run(0.5f);
            Assert.IsFalse(rig.S.Windows.AnyModalOpen, "premise: nothing open");
            rig.AssertRulesUnchanged();
            int commands = rig.Commands;
            rig.Press(GameKey.Escape);
            Assert.IsFalse(rig.S.Banner.Showing, "the banner is gone on that frame");
            Assert.AreEqual(0, rig.S.Banner.Lines.Count, "no line left");
            Assert.IsNull(rig.S.Ui.Find(Banner.TitleName));
            Assert.IsTrue(rig.S.Windows.Get(WindowId.EscMenu).IsOpen, "the Esc menu");
            Assert.IsNotNull(rig.S.Ui.Find(BossBarLayer.Name), "the bar stays");
            Assert.AreEqual(rig.Db.BossMusicId, rig.Music.CurrentTrack);
            Assert.AreEqual(commands, rig.Commands);
        }

        /// <summary>
        /// P-22 AC-08 (b) (review 062 R-1): I at 0.05 of the hero's attack clip that defeats the moundmother — on that frame the playback
        /// ended, the bag is open, no defeat banner (shown or queued) and the region music is scheduled; that frame is 0 s (AD-85):
        /// f 0.50 at 1.50, no track at 3.00, <c>bgm_moss</c>'s first track not at 4.29 but at 4.30 with the bag still open — opening a
        /// window does not cancel the schedule (IC-21f).
        /// </summary>
        [Test]
        public void P22_AC08b_ASkippedDefeatKeepsTheSchedule()
        {
            Wp3Rig rig = Wp3Rig.Start(Room(5, "moundmother", 1, WildAiState.Hunting, 2));
            rig.Music.Request(rig.Db.BossMusicId, MusicCue.Cut());
            rig.Frame();
            rig.Press(GameKey.Up);
            Assert.IsTrue(rig.S.Player.Blocking, "premise: the attack clip plays");
            Assert.AreNotEqual(SessionState.AwaitingLearnChoice, rig.Session.State, "premise: no learn choice");
            rig.Run(0.05f);
            Assert.IsNull(rig.Music.Scheduled, "premise: the defeat clip has not started yet");
            rig.Press(GameKey.I);
            Assert.IsFalse(rig.S.Player.Blocking, "the playback ended on that frame");
            Assert.IsTrue(rig.S.Windows.Get(WindowId.Bag).IsOpen, "the bag");
            Assert.IsFalse(rig.S.Banner.Showing || rig.S.Banner.Queued, "no defeat banner");
            Assert.IsNotNull(rig.Music.Scheduled, "the region music is scheduled");
            string first = rig.Music.TracksOf("bgm_moss")[0];
            rig.Run(1.50f);
            Assert.AreEqual(0.50f, rig.Music.FadeGain, 0.02f, "1.50: f 0.50");
            rig.Run(1.50f);
            Assert.IsNull(rig.Music.CurrentTrack, "3.00: no track");
            rig.Run(1.29f);
            Assert.AreNotEqual(first, rig.Music.CurrentTrack, "not at 4.29");
            rig.Run(0.01f);
            Assert.AreEqual(first, rig.Music.CurrentTrack, "4.30: the moss music");
            Assert.IsTrue(rig.S.Windows.Get(WindowId.Bag).IsOpen, "with the bag still open");
            Assert.IsFalse(rig.S.Banner.Showing, "no banner later");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-22 AC-08 (a): I during the hero's attack clip (0.05 s) skips the wake — its music starts at that frame (f 0.50 at 0.25,
        /// 1.0 at 0.50), the bag opens, no wake banner, the bar is down at once.</summary>
        [Test]
        public void P22_AC08_ASkippedWakeCountsFromTheFinishAllFrame()
        {
            Wp3Rig rig = Wp3Rig.Boot();
            int max = MaxHp(rig.Db, "moundmother");
            rig.Attach(Room(5, "moundmother", max, WildAiState.Sleeping));
            rig.Press(GameKey.Up);
            rig.Run(0.05f);
            rig.Press(GameKey.I);
            Assert.IsFalse(rig.S.Player.Blocking, "the playback ended on that frame");
            Assert.IsTrue(rig.S.Windows.Get(WindowId.Bag).IsOpen);
            Assert.AreEqual(1f, WinCtx(rig).BossBar.Reveal, 1e-4f, "the bar is down at once");
            rig.Run(0.25f);
            Assert.AreEqual(0.50f, rig.Music.FadeGain, 0.02f, "0.25: f 0.50");
            rig.Run(0.25f);
            Assert.AreEqual(1f, rig.Music.FadeGain, 0.02f);
            Assert.IsFalse(rig.S.Banner.Showing, "no wake banner");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-24 AC-02: the bellcrab phase 2 — phase-1 picture at 0.29, phase-2 at 0.41; bgm_boss_finale 1.0 s after the event.</summary>
        [Test]
        public void P24_AC02_TheBellcrabPhaseTwo()
        {
            Wp3Rig rig = Wp3Rig.Boot();
            int max = MaxHp(rig.Db, "bellcrab");
            rig.Attach(Room(10, "bellcrab", max / 2 + 1, WildAiState.Hunting, 1, 30));
            rig.Music.Request(rig.Db.BossMusicId, MusicCue.Cut());
            rig.Frame();
            int phaseSfx = rig.S.Sound.PlayCount(SfxTable.BossPhase);
            BumpUntilClip(rig, "boss_phase");
            Assert.AreEqual(0.40f, rig.S.Flash.Alpha, 1e-3f, "P-12 table: the phase flash #FFFFFF 0.40");
            Assert.AreEqual(FxColors.White, rig.S.Flash.Color);
            Assert.AreEqual(1, rig.S.Sound.PlayCount(SfxTable.BossPhase) - phaseSfx, "audio-09: sfx_boss_phase once");
            int id = rig.Session.World.Creatures[1].Id;
            Assert.AreEqual(2, rig.Session.World.Creatures[1].BossPhase, "premise: phase 2");
            rig.Run(0.29f);
            Assert.AreEqual(1, rig.S.Board.ShownPhase(id), "0.29: phase-1 picture");
            rig.Run(0.12f);
            Assert.AreEqual(2, rig.S.Board.ShownPhase(id), "0.41: phase-2 picture");
            rig.Run(0.59f);
            Assert.AreEqual(MusicDirector.FinaleTrack, rig.Music.CurrentTrack, "1.0 s: bgm_boss_finale");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-28 AC-02: phase 2 — the frame is danger-coloured at 0.1, plain at 0.3 and after 1.2.</summary>
        [Test]
        public void P28_AC02_ThePhaseBlink()
        {
            Wp3Rig rig = Wp3Rig.Start(Room(5, "moundmother", 91, WildAiState.Hunting));
            BumpUntilClip(rig, "boss_phase");
            BossBarLayer bar = WinCtx(rig).BossBar;
            rig.Run(0.10f);
            Assert.IsTrue(bar.Flashing, "0.1: on");
            Assert.AreNotEqual(0, bar.ShakeUp, "the bar shakes 1 up");
            rig.Run(0.20f);
            Assert.IsFalse(bar.Flashing, "0.3: off");
            Assert.AreEqual(0, bar.ShakeUp, "the shake is 0.30 s");
            rig.Run(1.0f);
            Assert.IsFalse(bar.Flashing, "after 1.2: plain");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-24 AC-06: the scheduled moss music is cancelled by "저장하고 타이틀로" at defeat + 2.00 — bgm_moss_a never becomes the
        /// current track and the title's fade-in starts bgm_title.</summary>
        [Test]
        public void P24_AC06_SaveToTitleCancelsTheSchedule()
        {
            Wp3Rig rig = Wp3Rig.Start(Room(5, "moundmother", 1, WildAiState.Hunting, 2));
            BumpUntilClip(rig, "boss_defeat");
            Assert.IsNotNull(rig.Music.Scheduled, "premise: the moss music is scheduled");
            rig.Run(2.00f);
            rig.AssertRulesUnchanged();   // before the run is left
            rig.Press(GameKey.Escape);
            Assert.IsTrue(rig.S.Ui.Click(EscMenuWindow.BtnTitle));
            Assert.IsNull(rig.Music.Scheduled, "cancelled on the pressed frame");
            int starts = rig.Music.StartedTracks.Count;
            rig.Run(3.0f);
            string first = rig.Music.TracksOf("bgm_moss")[0];
            for (int i = starts; i < rig.Music.StartedTracks.Count; i++) Assert.AreNotEqual(first, rig.Music.StartedTracks[i]);
            Assert.AreEqual("bgm_title", rig.Music.CurrentTrack);
        }

        /// <summary>P-24 AC-06 (second half): a descend card before defeat + 4.30 cancels the schedule; the kiln music starts at the
        /// card-out start.</summary>
        [Test]
        public void P24_AC06_ACardCancelsTheSchedule()
        {
            Func<ContentDb, ScenarioBuilder> room = db =>
            {
                ScenarioBuilder b = Room(5, "moundmother", 1, WildAiState.Hunting, 2)(db);
                b.Stairs(5, 5);
                return b;
            };
            Wp3Rig rig = Wp3Rig.Start(room);
            rig.S.Host.MarkRegionStorySeen("kiln");
            BumpUntilClip(rig, "boss_defeat");
            rig.RunUntil(() => !rig.S.Player.Blocking, 400);
            rig.Press(GameKey.Down);   // onto the stairs
            rig.RunUntil(() => !rig.S.Player.Blocking, 400);
            rig.PressUntilCard(GameKey.Enter);
            Assert.IsNull(rig.Music.Scheduled, "the card cancelled the schedule");
            int starts = rig.Music.StartedTracks.Count;
            rig.RunUntil(() => !rig.Director.CardActive, 400);
            string moss = rig.Music.TracksOf("bgm_moss")[0], kiln = rig.Music.TracksOf("bgm_kiln")[0];
            for (int i = starts; i < rig.Music.StartedTracks.Count; i++) Assert.AreNotEqual(moss, rig.Music.StartedTracks[i]);
            Assert.AreEqual(kiln, rig.Music.CurrentTrack);
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-22 AC-05 mechanism (IC-21a / F-029 5): while a boss banner is queued or up — and on the frame it ends — a choice
        /// window may not open (<c>WindowContext.ChoiceAllowed</c>); the next frame it may. The window path (<c>Banner.EndNow</c>) frees
        /// it at once.</summary>
        [Test]
        public void P22_AC05_AChoiceWaitsForTheBossBanner()
        {
            Wp3Rig rig = Wp3Rig.Start(Room(5, "moundmother", 1, WildAiState.Hunting, 2));
            WindowContext ctx = WinCtx(rig);
            Assert.IsTrue(ctx.ChoiceAllowed, "premise");
            rig.S.Banner.QueueBoss(BossBanners.Defeat(rig.Db, "moundmother"));
            Assert.IsFalse(ctx.ChoiceAllowed, "queued");
            rig.Run(3.30f);   // the banner's 0 s was the first of these frames: 3.29 s now
            Assert.IsTrue(rig.S.Banner.Showing);
            Assert.IsFalse(ctx.ChoiceAllowed, "up");
            rig.Frame();      // 3.30: it ends
            Assert.IsFalse(rig.S.Banner.Showing);
            Assert.IsFalse(ctx.ChoiceAllowed, "the frame it ended (alpha 0)");
            rig.Frame();
            Assert.IsTrue(ctx.ChoiceAllowed, "the next frame");
            rig.S.Banner.QueueBoss(BossBanners.Defeat(rig.Db, "moundmother"));
            rig.Run(1.0f);
            rig.S.Banner.EndNow();
            Assert.IsTrue(ctx.ChoiceAllowed, "EndNow (window path) frees the choice on that frame");
            Assert.IsFalse(rig.S.Banner.Showing);
        }

        /// <summary>P-22 AC-04 (second half) + F-029 AC-09: during the bellcrab defeat banner D / Space / I / Esc → no command, no window;
        /// the banner keeps its 2.30 s.</summary>
        [Test]
        public void P22_AC04_TheFinalBannerTakesNoInput()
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
            rig.Press(GameKey.Up);
            rig.RunUntil(() => rig.S.Banner.Showing && rig.S.Banner.Kind == BossBanners.FinalKind, 400);
            int commands = rig.Commands;
            rig.Run(0.5f);
            foreach (GameKey k in new[] { GameKey.D, GameKey.Space, GameKey.I, GameKey.Escape }) rig.Press(k);
            Assert.AreEqual(commands, rig.Commands);
            Assert.IsFalse(rig.S.Windows.AnyModalOpen);
            Assert.IsTrue(rig.S.Banner.Showing);
            rig.Run(1.75f);
            Assert.IsTrue(rig.S.Banner.Showing, "2.25 s: still there");
            rig.Run(0.10f);
            Assert.IsFalse(rig.S.Banner.Showing, "2.30 s in all");
            rig.AssertRulesUnchanged();
        }
    }
}
