using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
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
    /// 062 fix round 1 (review R-2, R-3, R-4, R-6, R-7, R-8, W-5): the region-music schedule and boss banners around a lost run, the
    /// small-notify queue, the Prewarm stall, the P-28 boss bar body, the IC-21l ⑥ structure budget and the victory ring textures.
    /// </summary>
    public class Wp3FixTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static WindowContext Ctx(Wp3Rig rig) => ((WindowBase)rig.S.Windows.Get(WindowId.Bag)).Context;

        private static bool HasEvent<T>(StepResult r) where T : GameEvent
        {
            if (r == null) return false;
            foreach (GameEvent e in r.Events)
            {
                if (e is T) return true;
            }
            return false;
        }

        /// <summary>
        /// Floor 5: 화롯다람쥐 Lv 30 with HP 1 at (5,4) under a 둔덕어미 (phase <paramref name="phase"/>, <paramref name="bossHp"/> HP,
        /// hunting) at (5,3); a hunting 흙강아지 at (4,4) whose next action is at <paramref name="pupNext"/>. Every roll hits.
        /// </summary>
        private static Func<ContentDb, ScenarioBuilder> BossThenHeroDown(int bossHp, int phase, double pupNext)
        {
            return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(11, 7).Floor(5);
                b.Hero("hearthtail", 30, 5, 4).Hp(1);
                PutSpec boss = b.Put("moundmother", 1, Side.Wild, 5, 3).Hp(bossHp).Ai(WildAiState.Hunting).Next(100);
                if (phase > 1) boss.Phase(phase);
                b.Put("clodpup", 1, Side.Wild, 4, 4).Ai(WildAiState.Hunting).Next(pupNext);
                b.Roll(1, 100, 1, 100, 1, 100, 1, 100, 1, 100, 1, 100);
                return b;
            };
        }

        /// <summary>Frames for <paramref name="seconds"/>: no boss banner on any of them, and bgm_moss's first track never starts before
        /// bgm_title (from <paramref name="fromStart"/> in StartedTracks).</summary>
        private static void AssertNoMossNoBanner(Wp3Rig rig, int fromStart, float seconds, bool noBanner = true)
        {
            int n = Mathf.RoundToInt(seconds / Wp3Rig.Dt);
            for (int i = 0; i < n; i++)
            {
                rig.Frame();
                bool result = ((ScreenFlow)rig.S.Screens).Current == ScreenId.Result;
                if (!noBanner && !result) continue;
                Assert.IsFalse(rig.S.Banner.Showing, "no boss banner over the defeat / result (frame " + i + "): " + rig.S.Banner.Kind);
                Assert.IsNull(rig.S.Banner.Kind);
            }
            string moss = rig.Music.TracksOf("bgm_moss")[0];
            IReadOnlyList<string> started = rig.Music.StartedTracks;
            for (int i = fromStart; i < started.Count; i++)
            {
                Assert.AreNotEqual(moss, started[i], "bgm_moss_a never starts after the run was lost");
                if (started[i] == MusicDirector.TitleTrack) break;
            }
            CollectionAssert.Contains(started, MusicDirector.TitleTrack, "the title music came");
            Assert.AreEqual(MusicDirector.TitleTrack, rig.Music.CurrentTrack);
        }

        // ------------------------------------------------------------------ R-2 / R-3

        /// <summary>R-2 + R-3: the moundmother falls and the hero falls in the same step → no region music is scheduled, no boss banner
        /// shows (also not over the result screen), and the music goes to bgm_title without bgm_moss_a.</summary>
        [Test]
        public void R2_R3_BossDefeatAndHeroDefeatInOneStep()
        {
            Wp3Rig rig = Wp3Rig.Start(BossThenHeroDown(1, 2, 0.5));
            rig.Music.Request(rig.Db.BossMusicId, MusicCue.Cut());
            rig.Frame();
            int starts = rig.Music.StartedTracks.Count;
            bool defeatClip = false;
            void On(Clip c)
            {
                if (c.Kind == "boss_defeat") defeatClip = true;
            }
            rig.S.Player.ClipStarted += On;
            rig.Press(GameKey.Up);
            StepResult r = rig.Session.LastResult;
            Assert.IsTrue(HasEvent<BossDefeatedEvent>(r), "premise: the boss fell");
            Assert.AreEqual(RunResult.Defeat, rig.Session.World.Run.Result, "premise: the hero fell in the same step");
            if (!defeatClip) rig.RunUntil(() => defeatClip, 400);
            rig.S.Player.ClipStarted -= On;
            Assert.IsFalse(rig.Director.DefeatActive, "premise: the boss defeat clip plays before the hero's faint");
            Assert.IsNull(rig.Music.Scheduled, "the boss defeat clip of a run-ending step schedules nothing");
            rig.RunUntil(() => rig.Director.DefeatActive, 400);
            Assert.IsNull(rig.Music.Scheduled, "nothing scheduled for a run-ending step");
            rig.AssertRulesUnchanged();
            AssertNoMossNoBanner(rig, starts, 8.0f);
            Assert.AreEqual(ScreenId.Result, ((ScreenFlow)rig.S.Screens).Current);
        }

        /// <summary>R-2: the moundmother falls (the region music is scheduled), then about 2 s later the hero falls → the defeat start
        /// cancels the schedule; bgm_moss_a never starts before bgm_title. Review 062 W-9 (073): the first step's defeat banner
        /// (3.30 s) still runs when the hero falls; the defeat start ends it on that frame, so no boss banner shows over the P-23
        /// curtain and big line (the banner layer draws above the curtain) nor over the result screen.</summary>
        [Test]
        public void R2_HeroDefeatTwoSecondsAfterTheBossDefeat()
        {
            Wp3Rig rig = Wp3Rig.Start(BossThenHeroDown(1, 2, 1.5));
            rig.Music.Request(rig.Db.BossMusicId, MusicCue.Cut());
            rig.Frame();
            int starts = rig.Music.StartedTracks.Count;
            bool defeatClip = false;
            void On(Clip c)
            {
                if (c.Kind == "boss_defeat") defeatClip = true;
            }
            rig.S.Player.ClipStarted += On;
            rig.Press(GameKey.Up);
            if (!defeatClip) rig.RunUntil(() => defeatClip, 400);
            rig.S.Player.ClipStarted -= On;
            Assert.AreEqual(RunResult.None, rig.Session.World.Run.Result, "premise: the run goes on after the boss defeat");
            Assert.IsNotNull(rig.Music.Scheduled, "premise: the moss music is scheduled");
            rig.Run(2.00f);
            Assert.IsFalse(rig.S.Player.Blocking);
            rig.Press(GameKey.Space);
            Assert.AreEqual(RunResult.Defeat, rig.Session.World.Run.Result, "premise: the pup's hit ends the run in the second step");
            Assert.IsTrue(rig.S.Banner.Showing, "premise: the first step's boss banner still runs when the hero falls");
            Assert.AreEqual(BossBanners.DefeatKind, rig.S.Banner.Kind, "premise: it is the moundmother's defeat banner");
            rig.RunUntil(() => rig.Director.DefeatActive, 400);
            Assert.IsNull(rig.Music.Scheduled, "the defeat start cancelled the schedule");
            Assert.IsFalse(rig.S.Banner.Showing || rig.S.Banner.Queued, "W-9: the defeat start ended the boss banner on its frame");
            Assert.AreEqual(0, rig.S.Banner.Lines.Count, "W-9: no banner line is drawn over the curtain");
            rig.AssertRulesUnchanged();
            AssertNoMossNoBanner(rig, starts, 8.0f);   // no boss banner on any frame of the defeat stage or the result screen
        }

        /// <summary>R-3: phase 2 and the hero's defeat in one step → no phase banner, through the result screen.</summary>
        [Test]
        public void R3_PhaseTwoAndHeroDefeatInOneStepShowNoBanner()
        {
            Wp3Rig rig = Wp3Rig.Start(BossThenHeroDown(91, 1, 0.5));
            rig.Press(GameKey.Up);
            StepResult r = rig.Session.LastResult;
            Assert.IsTrue(HasEvent<BossPhaseChangedEvent>(r), "premise: phase 2");
            Assert.AreEqual(RunResult.Defeat, rig.Session.World.Run.Result, "premise: the hero fell in the same step");
            Assert.IsNull(BossBanners.For(r, rig.Session.World, rig.Db), "no boss banner for a run-ending step");
            rig.AssertRulesUnchanged();
            int n = 0;
            while (n++ < 800)
            {
                rig.Frame();
                Assert.IsFalse(rig.S.Banner.Showing || rig.S.Banner.Queued, "no phase banner (" + n + ")");
            }
            Assert.AreEqual(ScreenId.Result, ((ScreenFlow)rig.S.Screens).Current, "premise: the result screen came");
        }

        /// <summary>R-2 (IC-21 "화면 전환", P-26): the result screen's change at P-23 2.70 cancels a scheduled request and clears banners
        /// and notifies; the stage itself goes on (no FinishAll).</summary>
        [Test]
        public void R2_TheResultScreenChangeCancelsAndClears()
        {
            Wp3Rig rig = Wp3Rig.Start(db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(7, 5);
                b.Seed(5);
                b.Hero("puddlit", 1, 3, 3).Hp(1).Status("burn", 3);
                return b;
            });
            rig.Press(GameKey.Space);
            if (!rig.Director.DefeatActive) rig.RunUntil(() => rig.Director.DefeatActive, 300);
            rig.RunUntil(() => rig.Director.DefeatTime + 1e-4f >= 2.60f);
            rig.Music.Schedule("bgm_moss", MusicCue.FadeIn(2f), 5.0);
            rig.S.Banner.Notify(BannerSpec.Notify("recruit", "새 동료: 퐁당이", FxColors.Hex(0xFF9EC8)));
            rig.S.Banner.QueueBoss(BossBanners.Wake(rig.Db, "moundmother"));
            rig.Frame();
            Assert.IsNotNull(rig.Music.Scheduled, "premise: scheduled");
            Assert.IsTrue(rig.S.Banner.Showing, "premise: a banner is up");
            rig.RunUntil(() => ((ScreenFlow)rig.S.Screens).Current == ScreenId.Result, 30);
            Assert.AreEqual(2.70f, rig.Director.DefeatTime, 0.011f, "premise: the result screen at 2.70");
            Assert.IsNull(rig.Music.Scheduled, "the screen change cancelled the schedule");
            Assert.AreEqual(0, rig.S.Banner.Lines.Count, "banners and notifies are cleared");
            Assert.IsTrue(rig.Director.DefeatActive, "the stage goes on");
            rig.AssertRulesUnchanged();
        }

        /// <summary>Review 062 contract-12 (IC-21c): the stage clock follows <c>FxSettings.TimeScale</c> like the playback.</summary>
        [Test]
        public void TheStageClockFollowsTheTimeScale()
        {
            Wp3Rig rig = Wp3Rig.Start(Wp3Rig.OnStairs(2));
            rig.PressUntilCard(GameKey.Enter);
            float t = rig.Director.CardTime;
            rig.S.Fx.TimeScale = 0.5f;
            try
            {
                rig.Run(0.20f);
                Assert.AreEqual(t + 0.10f, rig.Director.CardTime, 1e-3f, "0.20 s of frames at scale 0.5 = 0.10 s of card time");
            }
            finally
            {
                rig.S.Fx.TimeScale = 1f;
            }
            rig.Run(0.10f);
            Assert.AreEqual(t + 0.20f, rig.Director.CardTime, 1e-3f);
            rig.AssertRulesUnchanged();
        }

        // ------------------------------------------------------------------ R-4

        /// <summary>
        /// P-22 AC-03 mechanism (review R-4; the recruit / evolve triggers are 064's, P-33): two notifies on one frame — the first alone
        /// through 1.99 s, gone at 2.00 when the second starts (0 s, drawn from the next frame); alpha OutQuad 0.75 at 0.10; centred at
        /// 62 % of the screen height; <c>EndNow</c> (the window path) keeps it; a screen change clears both.
        /// </summary>
        [Test]
        public void P22_AC03_TheSmallNotifyQueue()
        {
            Wp3Rig rig = Wp3Rig.Start(Wp3Rig.OnStairs(2));
            Banner banner = rig.S.Banner;
            banner.Notify(BannerSpec.Notify("recruit", "새 동료: 퐁당이", FxColors.Hex(0xFF9EC8)));
            banner.Notify(BannerSpec.Notify("evolve", "퐁당이 → 물방울이", FxColors.Hex(0xFFE08A)));
            rig.Run(0.10f);
            Assert.AreEqual(1, banner.Lines.Count, "one notify at a time");
            Assert.AreEqual("recruit", banner.Lines[0].Kind);
            Assert.AreEqual(0.75f, banner.Lines[0].Alpha, 0.01f, "0.10: OutQuad(0.5)");
            UiItem item = rig.S.Ui.Find(Banner.NotifyName);
            Assert.IsNotNull(item);
            Vector2Int size = rig.S.Ui.ScreenSize;
            Assert.AreEqual(size.y * Banner.NotifyCentre, item.Rect.center.y, 1f, "centre at 62 % of the height");
            Assert.AreEqual(0.62f, Banner.NotifyCentre, 1e-6f);
            banner.EndNow();
            Assert.AreEqual(1, banner.Lines.Count, "EndNow keeps a notify");
            rig.Run(1.75f);   // 1.85: half-way out (out 0.30 from 1.70)
            Assert.AreEqual(0.5f, banner.Lines[0].Alpha, 0.04f);
            rig.Run(0.14f);   // 1.99
            Assert.AreEqual(1, banner.Lines.Count);
            Assert.AreEqual("recruit", banner.Lines[0].Kind, "1.99: still the first");
            rig.Frame();      // 2.00: the first ends, the second starts at 0 s (alpha 0)
            foreach (BannerLine l in banner.Lines) Assert.AreNotEqual("recruit", l.Kind, "2.00: the first is gone");
            rig.Frame();
            Assert.AreEqual(1, banner.Lines.Count);
            Assert.AreEqual("evolve", banner.Lines[0].Kind, "then the second");
            Assert.Greater(banner.Lines[0].Alpha, 0f);
            Assert.Less(banner.Lines[0].Alpha, 0.2f, "it fades in from its own 0 s");
            rig.S.Router.OnScreenChange();
            Assert.AreEqual(0, banner.Lines.Count, "a screen change clears notifies");
            Assert.IsFalse(banner.Visible);
            rig.AssertRulesUnchanged();
        }

        /// <summary>R-4 (IC-21 §1.5): the floor card's black frame clears notifies (and a queued one never shows on the new floor).</summary>
        [Test]
        public void P22_TheCardBlackFrameClearsNotifies()
        {
            Wp3Rig rig = Wp3Rig.Start(Wp3Rig.OnStairs(2));
            rig.PressUntilCard(GameKey.Enter);
            rig.S.Banner.Notify(BannerSpec.Notify("recruit", "새 동료: 퐁당이", FxColors.Hex(0xFF9EC8)));
            rig.S.Banner.Notify(BannerSpec.Notify("evolve", "퐁당이 → 물방울이", FxColors.Hex(0xFFE08A)));
            rig.RunUntil(() => rig.Director.CardTime + 1e-4f >= 0.20f);
            Assert.AreEqual(1, rig.S.Banner.Lines.Count, "premise: up before the black frame");
            rig.RunUntil(() => rig.Director.CardTime + 1e-4f >= 0.31f);
            Assert.AreEqual(0, rig.S.Banner.Lines.Count, "the black frame cleared them");
            rig.Run(3.0f);
            Assert.AreEqual(0, rig.S.Banner.Lines.Count, "the queued one never shows");
            rig.AssertRulesUnchanged();
        }

        // ------------------------------------------------------------------ R-6

        /// <summary>R-6 (AD-84): with synthesis on, the frame after the new-run card's black frame (which prewarmed the region music) is
        /// clamped — a 0.33 s frame leaves the card mid card-in (CardAlpha &lt; 1), not past it.</summary>
        [Test]
        public void R6_APrewarmStallDoesNotSkipTheCardIn()
        {
            Wp3Rig rig = Wp3Rig.Boot(null, true);
            rig.S.Host.MarkRegionStorySeen("moss");
            rig.S.Ui.Click("btn-new-run");
            AppRig.Settle(rig.App);
            Assert.IsTrue(rig.S.Ui.Click("btn-starter-0"));
            Assert.IsTrue(rig.S.Ui.Click(StarterScreen.GoName), "068: 출발 (P-64 two-step select)");
            Assert.IsTrue(rig.Director.CardActive);
            Assert.IsNull(rig.S.Sound.CachedClip(rig.Music.TracksOf("bgm_moss")[0]), "premise: the region music is not made yet");
            rig.RunUntil(() => rig.S.Sound.PrewarmStalled, 100);   // the black frame prewarmed it
            float t = rig.Director.CardTime;
            Assert.AreEqual(TransitionDirector.FadeOutSeconds, t, 0.011f, "premise: the black frame");
            Assert.IsNotNull(rig.S.Sound.CachedClip(rig.Music.TracksOf("bgm_moss")[0]));
            rig.App.ProcessFrame(InputFrame.None, 0.33f);   // the stall's frame
            Assert.AreEqual(t + GameApp.StallFrameSeconds, rig.Director.CardTime, 1e-3f, "the stall is not presentation time");
            Assert.Less(rig.Director.CardAlpha, 1f, "the card-in still animates");
            Assert.Greater(rig.Director.CardAlpha, 0f);
            Assert.IsFalse(rig.S.Sound.PrewarmStalled, "taken");
            rig.App.ProcessFrame(InputFrame.None, 0.10f);
            Assert.AreEqual(t + GameApp.StallFrameSeconds + 0.10f, rig.Director.CardTime, 1e-3f, "later frames are not clamped");
            Assert.AreEqual(0, rig.S.Sound.LateRenders);
        }

        // ------------------------------------------------------------------ R-7

        /// <summary>P-28 body (review R-7): portrait 16×16 up at the left, the name above the bar at the left, "n/m" above it at the
        /// right, the bar 160×6 up; HUD alpha applies to all.</summary>
        [Test]
        public void P28_TheBossBarBody()
        {
            Wp3Rig rig = Wp3Rig.Start(db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(11, 7).Floor(5);
                b.Hero("hearthtail", 8, 5, 5);
                b.Put("moundmother", 1, Side.Wild, 5, 1).Hp(80).Ai(WildAiState.Hunting).Next(100);
                return b;
            });
            rig.Frame();
            Creature boss = BossBarLayer.Boss(rig.Session.World);
            Assert.IsNotNull(boss);
            Vector2Int size = rig.S.Ui.ScreenSize;
            int u = UiZoom.U(size.x, size.y);
            UiItem portrait = rig.S.Ui.Find(BossBarLayer.PortraitName), bar = rig.S.Ui.Find(BossBarLayer.Name);
            UiItem name = rig.S.Ui.Find(BossBarLayer.NameLabel), hp = rig.S.Ui.Find(BossBarLayer.HpLabel);
            Assert.IsNotNull(portrait);
            Assert.AreEqual(UiItemKind.Icon, portrait.Kind);
            Assert.AreEqual(SpriteKeys.Creature("moundmother"), portrait.SpriteKey);
            Assert.AreEqual(16f * u, portrait.Rect.width, 1e-3f);
            Assert.AreEqual(16f * u, portrait.Rect.height, 1e-3f);
            Assert.AreEqual(UiItemKind.Bar, bar.Kind);
            Assert.AreEqual(160f * u, bar.Rect.width, 1e-3f, "bar 160 up");
            Assert.AreEqual(6f * u, bar.Rect.height, 1e-3f, "bar 6 up");
            Assert.AreEqual(80f / boss.MaxHp, bar.Fill, 1e-4f);
            Assert.Greater(bar.Rect.x, portrait.Rect.xMax - 1e-3f, "portrait left of the bar");
            Assert.AreEqual(size.x / 2f, (portrait.Rect.x + bar.Rect.xMax) / 2f, u, "centred at the top");
            Assert.AreEqual(rig.Db.Species("moundmother").Name, name.Text);
            Assert.AreEqual(8 * u, name.FontPx, "name 8 up");
            Assert.LessOrEqual(name.Rect.yMax, bar.Rect.y + 1e-3f, "the name above the bar");
            Assert.AreEqual(bar.Rect.x, name.Rect.x, 1e-3f, "at its left");
            Assert.AreEqual("80/" + boss.MaxHp, hp.Text, "n/m");
            Assert.AreEqual(UiStyles.SmallRight, hp.Style, "right-aligned");
            Assert.AreEqual(bar.Rect.xMax, hp.Rect.xMax, 1e-3f, "at the right");
            Assert.LessOrEqual(hp.Rect.yMax, bar.Rect.y + 1e-3f);
            rig.S.HudAlpha = 0.5f;
            rig.S.Ui.Refresh();
            Assert.AreEqual(0.5f, rig.S.Ui.Find(BossBarLayer.PortraitName).Alpha, 1e-4f);
            Assert.AreEqual(0.5f, rig.S.Ui.Find(BossBarLayer.HpLabel).Alpha, 1e-4f);
            rig.S.HudAlpha = 1f;
        }

        private static Func<ContentDb, ScenarioBuilder> BellcrabAtHalf(int max) => db =>
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(11, 7).Floor(10);
            b.Hero("hearthtail", 30, 5, 4);
            b.Put("bellcrab", 1, Side.Wild, 5, 3).Hp(max / 2 + 1).Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            return b;
        };

        private static int BellcrabMax(ContentDb db)
        {
            World w = BellcrabAtHalf(4)(db).Build().World;   // any valid HP: only MaxHp is read
            foreach (Creature c in w.Creatures)
            {
                if (c.IsBoss) return c.MaxHp;
            }
            return 0;
        }

        /// <summary>P-28 / IC-21c (review R-7): the bellcrab phase 2 skipped by FinishAll (I during the hero's attack clip) → the bar's
        /// portrait is the phase-2 picture on that frame.</summary>
        [Test]
        public void P28_ASkippedPhaseClipSwapsThePortraitAtOnce()
        {
            Wp3Rig rig = Wp3Rig.Boot();
            rig.Attach(BellcrabAtHalf(BellcrabMax(rig.Db)));
            rig.Frame();
            Assert.AreEqual(SpriteKeys.Creature("bellcrab"), rig.S.Ui.Find(BossBarLayer.PortraitName).SpriteKey, "phase 1");
            Assert.IsTrue(rig.S.Sprites.Has(SpriteKeys.CreaturePhase2("bellcrab")), "premise: the phase-2 picture");
            rig.Press(GameKey.Up);
            Assert.AreEqual(2, rig.Session.World.Creatures[1].BossPhase, "premise: phase 2");
            rig.Run(0.05f);
            Assert.AreEqual(SpriteKeys.Creature("bellcrab"), rig.S.Ui.Find(BossBarLayer.PortraitName).SpriteKey,
                "the attack clip still plays: the phase-1 portrait (in step with the board picture)");
            rig.Press(GameKey.I);
            Assert.IsFalse(rig.S.Player.Blocking, "skipped");
            Assert.AreEqual(SpriteKeys.CreaturePhase2("bellcrab"), rig.S.Ui.Find(BossBarLayer.PortraitName).SpriteKey,
                "the phase-2 portrait on that frame");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-28 (review R-7): played in real time, the portrait swaps with the board picture at the phase clip's 0.30 s.</summary>
        [Test]
        public void P28_ThePortraitSwapsWithTheBoardPicture()
        {
            Wp3Rig rig = Wp3Rig.Boot();
            rig.Attach(BellcrabAtHalf(BellcrabMax(rig.Db)));
            bool started = false;
            void On(Clip c)
            {
                if (c.Kind == "boss_phase") started = true;
            }
            rig.S.Player.ClipStarted += On;
            rig.Press(GameKey.Up);
            if (!started) rig.RunUntil(() => started, 300);
            rig.S.Player.ClipStarted -= On;
            rig.Run(0.29f);
            Assert.AreEqual(SpriteKeys.Creature("bellcrab"), rig.S.Ui.Find(BossBarLayer.PortraitName).SpriteKey, "0.29: phase 1");
            rig.Run(0.12f);
            Assert.AreEqual(SpriteKeys.CreaturePhase2("bellcrab"), rig.S.Ui.Find(BossBarLayer.PortraitName).SpriteKey, "0.41: phase 2");
            rig.AssertRulesUnchanged();
        }

        // ------------------------------------------------------------------ W-5

        /// <summary>W-5 (IC-21l ③): the victory scene makes no texture after its first frame (rings are drawn from pre-made sizes).</summary>
        [Test]
        public void P25_TheVictoryRingsMakeNoTexturesPerFrame()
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
            rig.RunUntil(() => ((ScreenFlow)rig.S.Screens).Current == ScreenId.Victory, 800);
            rig.Run(0.10f);
            int textures = rig.S.Swatches.TextureCount;
            for (int i = 0; i < 400; i++)
            {
                rig.Frame();
                Assert.AreEqual(textures, rig.S.Swatches.TextureCount, "no texture at victory frame " + i);
            }
            Assert.IsNotNull(rig.S.Ui.Find(VictoryScreen.RingName + "0"), "premise: rings are drawn");
            rig.AssertRulesUnchanged();
        }
    }
}
