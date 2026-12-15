using System;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// SPIRITDEPTHS-068 — 074 design change H-1 (PRESENTATION P-28 "막대·n/m이 바뀌는 때와 격파 뒤", AC-04 (a)–(e), AC-05): the boss bar
    /// shows the <b>played</b> HP. An attack's HpChanged shows at the clip's hit moment (melee 0.10 s), the same frame as the overhead
    /// bar; the defeating step shows 0/m with an empty fill from the hit until the 1.00 s defeat clip ends, the bar is cut on the next
    /// frame and does not come back on that floor; FinishAll (a window key, P-22) applies the end state on that frame.
    /// Room: floor 5, hearthtail Lv 8 at (5,4) under an awake (hunting) moundmother at (5,3), phase 2 already (no phase change in the
    /// step), hit roll forced; Up = the melee basic attack. Frames of <see cref="Wp3Rig.Dt"/>; every test ends with the rules check.
    /// </summary>
    public class BossBarPlayedHpTests
    {
        private const int MaxHp = 180;   // P-28 AC-04 / AC-05: m = 180

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static Func<ContentDb, ScenarioBuilder> Room(int hp)
        {
            return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(11, 7).Floor(5);
                b.Hero("hearthtail", 8, 5, 4);
                b.Put("moundmother", 1, Side.Wild, 5, 3).Hp(hp).Ai(WildAiState.Hunting).Next(100).Phase(2);
                b.Roll(1, 100);
                return b;
            };
        }

        private static UiItem Bar(Wp3Rig rig) => rig.S.Ui.Find(BossBarLayer.Name);

        private static string HpText(Wp3Rig rig) => rig.S.Ui.Find(BossBarLayer.HpLabel)?.Text;

        private static float FillWidth(Wp3Rig rig)
        {
            UiItem bar = Bar(rig);
            Assert.IsNotNull(bar, "the boss bar is drawn");
            return UiItems.FillRect(bar.Rect, bar.Fill).width;
        }

        private static bool Playing(Wp3Rig rig, string kind)
        {
            Clip c = rig.S.Player.Current;
            return c != null && c.Kind == kind;
        }

        /// <summary>Starts the scenario, one frame, and checks the premise: the bar shows hp/180 from the rule state.</summary>
        private static Wp3Rig Start(int hp, out int bossId)
        {
            Wp3Rig rig = Wp3Rig.Start(Room(hp));
            rig.Frame();
            Creature boss = BossBarLayer.Boss(rig.Session.World);
            Assert.IsNotNull(boss, "premise: the moundmother is awake");
            Assert.AreEqual(MaxHp, boss.MaxHp, "premise: m = 180");
            Assert.AreEqual(hp + "/" + MaxHp, HpText(rig), "premise: the bar shows the rule state");
            bossId = boss.Id;
            return rig;
        }

        /// <summary>Up, then frames until the melee clip's time is 0.05 s.</summary>
        private static void PressUntilAttack005(Wp3Rig rig)
        {
            rig.Press(GameKey.Up);
            rig.RunUntil(() => Playing(rig, "melee") && rig.S.Player.ClipTime >= 0.05f - 1e-4f, 100);
            Assert.AreEqual(0.05f, rig.S.Player.ClipTime, 0.005f, "premise: the attack clip at 0.05 s");
        }

        /// <summary>
        /// P-28 AC-04 (a)–(d): HP 5 — (a) attack 0.05 s: drawn, "5/180", the fill as before the step; (b) from the hit-moment frame to
        /// the frame the defeat clip ends: drawn, "0/180", fill 0; (c) defeat 0.90 s: drawn, "0/180", alpha 1; (d) the next frame and
        /// through the defeat banner and after it: not drawn.
        /// </summary>
        [Test]
        public void P28_AC04_abcd_TheDefeatingStep()
        {
            Wp3Rig rig = Start(5, out int bossId);
            float before = FillWidth(rig);
            Assert.Greater(before, 0f, "premise: a fill before the step");

            PressUntilAttack005(rig);
            Assert.IsNotNull(Bar(rig), "(a) drawn");
            Assert.AreEqual("5/180", HpText(rig), "(a) the played HP is still 5");
            Assert.AreEqual(before, FillWidth(rig), 1e-3f, "(a) the fill as before the step");
            Assert.IsNull(rig.Session.World.Get(bossId), "premise: the rule state already has the boss defeated");

            // (b): up to the hit moment it stays 5/180; from the first frame with clip time ≥ 0.10 it is 0/180 and an empty fill
            int frames = 0;
            while (Playing(rig, "melee") && rig.S.Player.ClipTime < 0.10f - 1e-4f && frames++ < 50)
            {
                Assert.AreEqual("5/180", HpText(rig), "(b) before the hit moment");
                rig.Frame();
            }
            Assert.IsTrue(Playing(rig, "melee"), "premise: still in the attack clip at its hit moment");
            bool sawDefeat = false, checkedC = false;
            frames = 0;
            while (frames++ < 400)
            {
                Assert.IsNotNull(Bar(rig), "(b) drawn every frame from the hit to the defeat clip's end (frame " + frames + ")");
                Assert.AreEqual("0/180", HpText(rig), "(b) 0/m");
                Assert.AreEqual(0f, Bar(rig).Fill, 1e-6f, "(b) fill 0");
                Assert.AreEqual(0f, FillWidth(rig), 1e-6f, "(b) fill 0 up");
                bool defeat = Playing(rig, "boss_defeat");
                if (defeat)
                {
                    sawDefeat = true;
                    if (!checkedC && rig.S.Player.ClipTime >= 0.90f - 1e-4f)
                    {
                        checkedC = true;
                        Assert.AreEqual(0.90f, rig.S.Player.ClipTime, 0.005f, "premise: defeat 0.90 s");
                        Assert.AreEqual(1f, Bar(rig).Alpha, 1e-4f, "(c) alpha 1 — no fade");
                        Assert.AreEqual(1f, rig.S.Ui.Find(BossBarLayer.HpLabel).Alpha, 1e-4f, "(c) alpha 1");
                    }
                }
                else if (sawDefeat) break;   // this frame the defeat clip ended (still drawn, asserted above)
                rig.Frame();
            }
            Assert.IsTrue(sawDefeat, "premise: the 1.00 s defeat clip played");
            Assert.IsTrue(checkedC, "(c) was checked");

            rig.Frame();
            Assert.IsNull(Bar(rig), "(d) cut on the next frame");
            Assert.IsNull(rig.S.Ui.Find(BossBarLayer.HpLabel), "(d) no n/m either");
            bool bannerSeen = false;
            for (int i = 0; i < 600; i++)
            {
                rig.Frame();
                bannerSeen |= rig.S.Banner.Showing;
                Assert.IsNull(Bar(rig), "(d) not drawn again (frame " + i + ")");
                if (bannerSeen && !rig.S.Banner.Showing && !rig.App.IsPlaying) break;
            }
            Assert.IsTrue(bannerSeen, "premise: the defeat banner played");
            rig.Run(0.5f);
            Assert.IsNull(Bar(rig), "(d) not drawn after the banner either");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-28 AC-04 (e): the same step, I (a window key, P-22 FinishAll) at attack 0.05 s → the bar is not drawn on that frame.</summary>
        [Test]
        public void P28_AC04_e_AWindowKeyEndsItOnThatFrame()
        {
            Wp3Rig rig = Start(5, out _);
            rig.Press(GameKey.Up);
            rig.RunUntil(() => Playing(rig, "melee") && rig.S.Player.ClipTime >= 0.04f - 1e-4f, 100);
            Assert.AreEqual(0.04f, rig.S.Player.ClipTime, 0.005f, "premise: 0.04 s, the next frame is 0.05 s");
            Assert.AreEqual("5/180", HpText(rig), "premise: before the hit");
            rig.Input(InputFrame.Key(GameKey.I), Wp3Rig.Dt);
            Assert.IsFalse(rig.App.IsPlaying, "premise: the window key finished the playback");
            Assert.IsNull(Bar(rig), "(e) not drawn on that frame");
            rig.Frame();
            Assert.IsNull(Bar(rig), "(e) and not after");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// P-28 AC-05: HP 40, damage d (1 ≤ d &lt; 40) — attack 0.05 s: "40/180", the fill as before; on the hit-moment frame (the frame
        /// the player's Impact fires, the overhead bar's P-14 AC-04 frame) "(40 − d)/180" and the fill changes on that same frame.
        /// </summary>
        [Test]
        public void P28_AC05_ADamagingHitChangesAtTheHitMoment()
        {
            Wp3Rig rig = Start(40, out int bossId);
            float before = FillWidth(rig);
            int impactFrame = -1, frame = 0;
            void OnImpact(Clip c)
            {
                if (c.Kind == "melee") impactFrame = frame;
            }
            rig.S.Player.Impact += OnImpact;
            try
            {
                PressUntilAttack005(rig);
                int hpAfter = rig.Session.World.Get(bossId).Hp;
                int d = 40 - hpAfter;
                Assert.IsTrue(d >= 1 && d < 40, "premise: 1 ≤ d < 40 (d = " + d + ")");
                Assert.AreEqual("40/180", HpText(rig), "attack 0.05 s: 40/m");
                Assert.AreEqual(before, FillWidth(rig), 1e-3f, "the fill as before the step");

                for (frame = 1; frame < 50 && impactFrame < 0; frame++)
                {
                    rig.Frame();
                    if (impactFrame < 0)
                    {
                        Assert.AreEqual("40/180", HpText(rig), "before the hit moment");
                        Assert.AreEqual(before, FillWidth(rig), 1e-3f, "before the hit moment");
                    }
                }
                Assert.GreaterOrEqual(impactFrame, 1, "premise: the hit moment came");
                Assert.GreaterOrEqual(rig.S.Player.ClipTime, 0.10f - 1e-4f, "premise: the hit moment is clip time 0.10");
                Assert.AreEqual(hpAfter + "/180", HpText(rig), "(40 − d)/m on the hit-moment frame");
                float after = FillWidth(rig);
                Assert.Less(after, before - 1e-3f, "the fill changed on the same frame");
                Assert.AreEqual(UiItems.FillRect(Bar(rig).Rect, hpAfter / (float)MaxHp).width, after, 1e-3f);
            }
            finally
            {
                rig.S.Player.Impact -= OnImpact;
            }
            rig.RunUntil(() => !rig.App.IsPlaying, 400);
            rig.Frame();
            Assert.AreEqual(rig.Session.World.Get(bossId).Hp + "/180", HpText(rig), "the rule state after the playback");
            rig.AssertRulesUnchanged();
        }
    }
}
