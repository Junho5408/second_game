using System;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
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
    /// <para>SPIRITDEPTHS-085 (review 068 X-1 / W-2 and W-4) adds: a self skill buffered during a step starts on its submit frame with
    /// the played HP (AD-86, IC-21d Execute); a burn or regrowth tick on the boss changes n on the frame its clip starts; a boss that
    /// wakes mid-step shows the HP played so far when its bar comes down; FinishAll on a non-defeating step shows the rule state on
    /// that frame; a Blocking clip after the defeat clip in the same step does not keep the bar (it is cut the frame after the defeat
    /// clip ends — <c>EndDefeat</c>, not the step-end fallback). The boss's ticking status is put for 10 turns (ticks at t = 1, 2, …).</para>
    /// </summary>
    public class BossBarPlayedHpTests
    {
        private const int MaxHp = 180;   // P-28 AC-04 / AC-05: m = 180

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>The room above. 085 options: <paramref name="bossStatus"/> on the boss for 10 turns; <paramref name="asleep"/> = the
        /// boss sleeps (a hit on a sleeper has no hit roll — only the variance 100 is forced); <paramref name="selfSkill"/> = the hero's
        /// one move slot is hearth_glow (a self move, no aim — fire, so the boss's burn is not its own); <paramref name="wildAt"/> ≥ 0 = a
        /// hunting clodpup Lv 3 at (8,4) whose turn comes at that time (it acts inside the hero's step); <paramref name="slowHero"/> = the
        /// hero is slowed (an action costs 2, so its step runs to t = 2 and holds the ticks at t = 1 and 2).</summary>
        private static Func<ContentDb, ScenarioBuilder> Room(int hp, string bossStatus = null, bool asleep = false, bool selfSkill = false,
            double wildAt = -1, bool slowHero = false)
        {
            return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(11, 7).Floor(5);
                PutSpec hero = b.Hero("hearthtail", 8, 5, 4);
                if (selfSkill) hero.Moves("hearth_glow");
                if (slowHero) hero.Status("slowed", 10);
                PutSpec boss = b.Put("moundmother", 1, Side.Wild, 5, 3).Hp(hp).Ai(asleep ? WildAiState.Sleeping : WildAiState.Hunting)
                                .Next(100).Phase(2);
                if (bossStatus != null) boss.Status(bossStatus, 10);
                if (wildAt >= 0) b.Put("clodpup", 3, Side.Wild, 8, 4).Ai(WildAiState.Hunting).Next(wildAt);
                if (asleep) b.Roll(100);
                else b.Roll(1, 100);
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
        private static Wp3Rig Start(int hp, out int bossId) => Start(Room(hp), hp, out bossId);

        private static Wp3Rig Start(Func<ContentDb, ScenarioBuilder> room, int hp, out int bossId)
        {
            Wp3Rig rig = Begin(room);
            Creature boss = BossBarLayer.Boss(rig.Session.World);
            Assert.IsNotNull(boss, "premise: the moundmother is awake");
            Assert.AreEqual(MaxHp, boss.MaxHp, "premise: m = 180");
            Assert.AreEqual(hp + "/" + MaxHp, HpText(rig), "premise: the bar shows the rule state");
            bossId = boss.Id;
            return rig;
        }

        /// <summary>085: boots the scenario at 1280×720 (CI batch mode is 640×480) and runs one frame.</summary>
        private static Wp3Rig Begin(Func<ContentDb, ScenarioBuilder> room)
        {
            Wp3Rig rig = Wp3Rig.Start(room);
            rig.S.Ui.ScreenSize = new Vector2Int(W, H);
            rig.Frame();
            return rig;
        }

        private const int W = 1280, H = 720;

        /// <summary>085: the boss bar layer (its <see cref="BossBarLayer.ShownHp"/>).</summary>
        private static BossBarLayer Layer(Wp3Rig rig)
        {
            foreach (IUiLayer l in rig.S.Ui.Layers)
            {
                if (l is BossBarLayer b) return b;
            }
            Assert.Fail("the boss bar layer is installed");
            return null;
        }

        /// <summary>085: the boss's played HP is <paramref name="hp"/> — the layer's value, "hp/180" and the fill hp/180 of the bar.</summary>
        private static void AssertShows(Wp3Rig rig, int hp, string when)
        {
            Assert.AreEqual(hp, Layer(rig).ShownHp, when + ": the played HP");
            Assert.AreEqual(hp + "/" + MaxHp, HpText(rig), when + ": n/m");
            UiItem bar = Bar(rig);
            Assert.IsNotNull(bar, when + ": the bar is drawn");
            Assert.AreEqual(hp / (float)MaxHp, bar.Fill, 1e-4f, when + ": the fill");
        }

        /// <summary>085: the boss's HpChanged events of a clip (none → empty).</summary>
        private static HpChangedEvent BossHp(Clip c, int bossId)
        {
            HpChangedEvent last = null;
            foreach (GameEvent e in c.Events)
            {
                if (e is HpChangedEvent h && h.Id == bossId) last = h;
            }
            return last;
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
        // ------------------------------------------------------------------ SPIRITDEPTHS-085 (review 068 X-1 / W-2, W-4)

        /// <summary>
        /// Review 068 X-1 / W-2 (AD-86, IC-21d Execute "a cursor-sent self skill gets Player.Tick(0f) like Send"): HP 100 and burning,
        /// Up (the attack plays), 1 (skill 1 = hearth_glow, no aim) is buffered during the attack; on the frame the buffered skill is
        /// submitted (frame step 5, right after the attack step finished in step 4) its step has started — the player blocks and more
        /// clips started than when the attack step finished — and the bar still shows the played HP: the rule state after the attack
        /// step, although the rule state has moved on (the skill step's burn tick).
        /// </summary>
        [Test]
        public void X1_ABufferedSelfSkillStartsOnItsSubmitFrameWithThePlayedHp()
        {
            Wp3Rig rig = Start(Room(100, "burn", selfSkill: true), 100, out int bossId);
            Assert.IsFalse(CursorWindow.NeedsAim(rig.Session.World, 1), "premise: skill 1 needs no aim");
            rig.Press(GameKey.Up);
            Assert.IsTrue(Playing(rig, "melee"), "premise: the attack step plays");
            rig.Input(InputFrame.Key(GameKey.Alpha1), Wp3Rig.Dt);
            Assert.IsTrue(rig.S.Router.Buffer.HasValue, "premise: skill 1 is buffered while the attack plays");
            Assert.AreEqual(1, rig.Commands, "premise: only the attack was sent");

            int clipsAtEnd = -1, played = -1, frames = 0;
            void OnFinished(StepResult r) => clipsAtEnd = rig.S.Player.ClipsStarted;
            rig.S.Player.StepFinished += OnFinished;
            try
            {
                while (rig.Commands == 1 && frames++ < 300)
                {
                    played = rig.Session.World.Get(bossId).Hp;   // before the skill is sent the rule state is the attack step's end
                    rig.Input(InputFrame.None, Wp3Rig.Dt);
                }
            }
            finally
            {
                rig.S.Player.StepFinished -= OnFinished;
            }
            Assert.AreEqual(2, rig.Commands, "premise: the buffered skill was sent");
            Assert.AreEqual(CommandKind.UseMove, rig.S.Router.LastIssued.Kind, "premise: the skill");
            Assert.GreaterOrEqual(clipsAtEnd, 0, "premise: the attack step finished on the submit frame");
            Assert.Less(rig.Session.World.Get(bossId).Hp, played, "premise: the skill step burns the boss — the rule state moved on");
            Assert.IsTrue(rig.S.Player.Blocking, "the skill step plays");
            Assert.Greater(rig.S.Player.ClipsStarted, clipsAtEnd, "the skill step started on its submit frame");
            AssertShows(rig, played, "the submit frame");

            rig.RunUntil(() => !rig.App.IsPlaying, 400);
            rig.Frame();
            AssertShows(rig, rig.Session.World.Get(bossId).Hp, "after the skill step");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// Review 068 W-4 (P-28 "공격이 아닌 HpChanged(그을음 틱·회복 …)는 그 클립이 시작하는 프레임에 바뀐다"): HP 100 with burn (−3 a tick) or
        /// regrowth (+9), the hero slowed (its step runs to t = 2) and a clodpup whose turn comes at t = 1.5. Up hits at clip time 0.10;
        /// the t = 1 tick plays as its own clip, then the clodpup's bolt (Blocking) and the t = 2 tick. Every frame from the hit's moment
        /// up to the first tick clip's start shows the HP after the hit; the frame that clip starts — while the step still plays — shows
        /// the tick's HpAfter, and it stays so until the second tick's clip; the step's end shows the rule state.
        /// </summary>
        [TestCase("burn", -3)]
        [TestCase("regrowth", 9)]
        public void W4_ATickChangesTheBarWhenItsClipStarts(string status, int tick)
        {
            Wp3Rig rig = Start(Room(100, status, wildAt: 1.5, slowHero: true), 100, out int bossId);
            int frame = 0, impactFrame = -1, hitAfter = -1;
            var tickFrames = new System.Collections.Generic.List<int>();
            var tickAfters = new System.Collections.Generic.List<int>();
            var shown = new System.Collections.Generic.List<int>();
            void OnClip(Clip c)
            {
                HpChangedEvent h = BossHp(c, bossId);
                if (h == null) return;
                if (c.Kind == "melee")
                {
                    hitAfter = h.HpAfter;
                    return;
                }
                Assert.AreEqual(tick, h.Delta, "premise: the " + status + " tick");
                Assert.Less(c.ImpactAt, 0f, "premise: a clip without an impact moment");
                tickFrames.Add(frame);
                tickAfters.Add(h.HpAfter);
            }
            void OnImpact(Clip c)
            {
                if (c.Kind == "melee") impactFrame = frame;
            }
            rig.S.Player.ClipStarted += OnClip;
            rig.S.Player.Impact += OnImpact;
            bool midStep = false;
            try
            {
                rig.Press(GameKey.Up);
                shown.Add(Layer(rig).ShownHp);   // frame 0: the press
                for (frame = 1; frame < 600 && rig.App.IsPlaying; frame++)
                {
                    rig.Frame();
                    shown.Add(Layer(rig).ShownHp);
                    if (tickFrames.Count > 0 && frame == tickFrames[0])
                    {
                        midStep = rig.App.IsPlaying;
                        AssertShows(rig, tickAfters[0], "the frame the first tick clip starts");
                    }
                }
            }
            finally
            {
                rig.S.Player.ClipStarted -= OnClip;
                rig.S.Player.Impact -= OnImpact;
            }
            Assert.AreEqual(100 - 10, hitAfter, "premise: the attack hit for 10");
            Assert.Greater(impactFrame, 0, "premise: the hit's moment came");
            Assert.AreEqual(2, tickFrames.Count, "premise: two ticks (t = 1 and 2) in the step");
            Assert.Greater(tickFrames[0], impactFrame, "premise: the first tick plays after the hit");
            Assert.IsTrue(midStep, "premise: the step still plays after the first tick clip started (the clodpup's turn)");
            Assert.Greater(tickFrames[1], tickFrames[0], "premise: the second tick plays later");
            Assert.AreEqual(hitAfter + tick, tickAfters[0], "premise: the first tick follows the hit");
            for (int f = 0; f < impactFrame; f++) Assert.AreEqual(100, shown[f], "before the hit (frame " + f + ")");
            for (int f = impactFrame; f < tickFrames[0]; f++) Assert.AreEqual(hitAfter, shown[f], "after the hit, before the tick clip (frame " + f + ")");
            for (int f = tickFrames[0]; f < tickFrames[1]; f++) Assert.AreEqual(tickAfters[0], shown[f], "after the first tick (frame " + f + ")");
            Assert.AreEqual(tickAfters[1], shown[tickFrames[1]], "the second tick clip's first frame");
            rig.Frame();
            AssertShows(rig, rig.Session.World.Get(bossId).Hp, "after the step");
            Assert.AreEqual(tickAfters[1], rig.Session.World.Get(bossId).Hp, "the rule state is the last tick's HpAfter");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// Review 068 W-4 (P-28 "걸음 재생 중에 보스 바가 나타나면 … 그때까지 재생된 HP", R2-2): a sleeping, burning boss at HP 100; Up hits it
        /// (at 0.10), which wakes it (its boss_wake clip follows), then the turn's burn tick plays. The bar is hidden until the wake clip
        /// starts; on that frame it shows the HP after the hit — not the rule state, which already has the later tick — and on the tick
        /// clip's start frame the tick's HpAfter.
        /// </summary>
        [Test]
        public void W4_ABossWakingMidStepShowsTheHpPlayedSoFar()
        {
            Wp3Rig rig = Begin(Room(100, "burn", asleep: true));
            Assert.IsNull(BossBarLayer.Boss(rig.Session.World), "premise: the boss sleeps");
            Assert.IsNull(Bar(rig), "premise: no bar for a sleeping boss");
            int bossId = 0;
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.IsBoss) bossId = c.Id;
            }
            int frame = 0, wakeFrame = -1, tickFrame = -1, tickAfter = -1, hitAfter = -1;
            bool hitShown = false;
            void OnClip(Clip c)
            {
                if (c.Kind == "boss_wake" && wakeFrame < 0) wakeFrame = frame;
                HpChangedEvent h = BossHp(c, bossId);
                if (h == null) return;
                if (c.Kind == "melee") hitAfter = h.HpAfter;
                else if (tickFrame < 0)
                {
                    tickFrame = frame;
                    tickAfter = h.HpAfter;
                }
            }
            void OnImpact(Clip c)
            {
                if (c.Kind == "melee") hitShown = true;
            }
            rig.S.Player.ClipStarted += OnClip;
            rig.S.Player.Impact += OnImpact;
            try
            {
                rig.Press(GameKey.Up);
                Assert.IsNotNull(BossBarLayer.Boss(rig.Session.World), "premise: the rule state has the boss awake at once");
                for (frame = 1; frame < 400 && rig.App.IsPlaying; frame++)
                {
                    rig.Frame();
                    if (wakeFrame < 0) Assert.IsNull(Bar(rig), "hidden until the wake clip starts (frame " + frame + ")");
                    else if (wakeFrame == frame)
                    {
                        Assert.IsTrue(hitShown, "premise: the hit's moment came before the wake clip");
                        Assert.Less(tickFrame, 0, "premise: the tick has not played yet");
                        Assert.AreNotEqual(hitAfter, rig.Session.World.Get(bossId).Hp, "premise: the rule state already has the tick");
                        AssertShows(rig, hitAfter, "the wake clip's first frame");
                    }
                    else if (tickFrame == frame) AssertShows(rig, tickAfter, "the tick clip's first frame");
                    else if (tickFrame < 0) AssertShows(rig, hitAfter, "during the wake clip (frame " + frame + ")");
                }
            }
            finally
            {
                rig.S.Player.ClipStarted -= OnClip;
                rig.S.Player.Impact -= OnImpact;
            }
            Assert.Greater(wakeFrame, 0, "premise: the wake clip played");
            Assert.Greater(tickFrame, wakeFrame, "premise: the burn tick played after the wake");
            Assert.AreEqual(100 - 10, hitAfter, "premise: the hit did 10");
            rig.Frame();
            AssertShows(rig, rig.Session.World.Get(bossId).Hp, "after the step");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// Review 068 W-4 (P-28 FinishAll "그 프레임에 끝 상태 — n·막대는 그 걸음 뒤의 규칙 상태"): HP 40 and burning, Up, I (a window key,
        /// P-22) at attack 0.05 s — before the hit — finishes the step: on that frame the bar is drawn with the rule state after the
        /// whole step (hit and tick), and stays so on the next frame.
        /// </summary>
        [Test]
        public void W4_FinishAllOnANonDefeatingStepShowsTheEndStateOnThatFrame()
        {
            Wp3Rig rig = Start(Room(40, "burn"), 40, out int bossId);
            rig.Press(GameKey.Up);
            rig.RunUntil(() => Playing(rig, "melee") && rig.S.Player.ClipTime >= 0.04f - 1e-4f, 100);
            Assert.AreEqual(0.04f, rig.S.Player.ClipTime, 0.005f, "premise: 0.04 s, the next frame is 0.05 s");
            AssertShows(rig, 40, "before the hit");
            int end = rig.Session.World.Get(bossId).Hp;
            Assert.IsTrue(end > 0 && end < 40 - 3, "premise: the step hits and burns but does not defeat (" + end + ")");
            rig.Input(InputFrame.Key(GameKey.I), Wp3Rig.Dt);
            Assert.IsFalse(rig.App.IsPlaying, "premise: the window key finished the playback");
            AssertShows(rig, end, "the FinishAll frame");
            rig.Frame();
            AssertShows(rig, end, "the next frame");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// Review 068 W-4 (P-28 격파한 걸음 / AD-86 "F+1부터 없음", <c>EndDefeat</c> vs the step-end fallback): HP 5 with a hunting clodpup
        /// whose turn (t = 0.5) comes inside the hero's step — after the 1.00 s defeat clip the clodpup's bolt plays as a Blocking clip of
        /// the same step. The bar shows "0/180" through the frame the defeat clip ends and is gone from the next frame although the step
        /// still plays (the bolt), and never comes back.
        /// </summary>
        [Test]
        public void W4_ABlockingClipAfterTheDefeatClipDoesNotKeepTheBar()
        {
            Wp3Rig rig = Start(Room(5, wildAt: 0.5), 5, out int bossId);
            rig.Press(GameKey.Up);
            rig.RunUntil(() => Playing(rig, "boss_defeat"), 300);
            int frames = 0;
            while (Playing(rig, "boss_defeat") && frames++ < 300)
            {
                AssertShows(rig, 0, "during the defeat clip");
                rig.Frame();
            }
            Assert.IsTrue(rig.App.IsPlaying, "premise: the step goes on after the defeat clip");
            AssertShows(rig, 0, "the frame the defeat clip ended");
            rig.Frame();
            Clip next = rig.S.Player.Current;
            Assert.IsNotNull(next, "premise: a clip of the same step plays");
            Assert.AreEqual(ClipClass.Blocking, next.Class, "premise: a Blocking clip");
            Assert.AreNotEqual("boss_defeat", next.Kind, "premise: after the defeat clip");
            Assert.IsNull(Bar(rig), "cut on the next frame while the step still plays");
            Assert.IsNull(rig.S.Ui.Find(BossBarLayer.HpLabel), "no n/m either");
            Assert.AreEqual(-1, Layer(rig).ShownHp, "no shown HP");
            for (int i = 0; i < 400 && rig.App.IsPlaying; i++)
            {
                rig.Frame();
                Assert.IsNull(Bar(rig), "not drawn again during the step (frame " + i + ")");
            }
            rig.Run(0.5f);
            Assert.IsNull(Bar(rig), "nor after it");
            Assert.IsNull(rig.Session.World.Get(bossId), "premise: the boss is defeated");
            rig.AssertRulesUnchanged();
        }
    }
}
