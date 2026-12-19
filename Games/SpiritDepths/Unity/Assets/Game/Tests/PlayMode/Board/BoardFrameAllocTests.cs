using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-089 (review 088 W-1..W-4 and the 088 report, CODING_CONVENTION §3 "프레임마다 할당하지 않는다"): the board frames that
    /// 088 left allocating, and the content of the 088 caches.
    /// <list type="bullet">
    /// <item>W-1: a creature playing a run (with the move's hop window) or an attack clip (with its lunge), or holding one, allocates
    /// nothing per board frame — the clip key, the clip picture and its frames are kept per (picture key, clip name).</item>
    /// <item>The 088 report: ambient particles (moss spores from tall grass and water, wall drips) reuse pooled particles, and an asleep
    /// creature's "z" icons reuse pooled objects — no allocation over a steady window after warm-up.</item>
    /// <item>W-2: every idle frame drawn is the bank's frame of the shown picture key (a non-zero frame is seen).</item>
    /// <item>W-3: without art, the kept placeholder is made again when the creature joins the party (a real recruit in the same World)
    /// and when its species (and element) changes.</item>
    /// <item>094 (review 089 W-1..W-3): the kept clip picture follows a boss phase change mid-clip; the boss placeholder follows the
    /// phase-2 element; a "z" that faded out at the end of a rest is reused like a new one.</item>
    /// </list>
    /// Allocation is measured with the Unity profiler's GC.Alloc recorder on this thread (the BoardTickAllocTests way). 1280×720; every
    /// test ends with the rules check.
    /// </summary>
    public class BoardFrameAllocTests
    {
        private const int W = 1280, H = 720;
        private const float Dt = 1f / 60f;
        private const int WarmUpFrames = 240;
        private const int MeasuredFrames = 90;

        /// <summary>Ambient particles made and cleared before the warm-up (fewer than <see cref="ParticlePool.AmbientCap"/>).</summary>
        private const int PoolFill = 40;

        /// <summary>088 PartyOutline (BoardView, private): the light outline of a party creature's placeholder (P13).</summary>
        private static readonly Color32 PartyOutline = new Color32(0xF4, 0xF1, 0xE8, 0xFF);

        private static object _sink;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>A known 11×7 room on floor 7 (kiln, no ambient emitter): the hero sparknut at (2, 3) and a waiting wild clodpup at
        /// (7, 4) without statuses.</summary>
        private static ScenarioBuilder Plain(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(11, 7);
            b.Floor(7);
            b.Hero("sparknut", 5, 2, 3);
            b.Put("clodpup", 3, Side.Wild, 7, 4).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
            return b;
        }

        /// <summary>A known 11×7 room on floor 7: the hero sparknut at (2, 3) and the bellcrab boss in phase 2 at (6, 3), waiting.</summary>
        private static ScenarioBuilder BossRoom(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(11, 7);
            b.Floor(7);
            b.Hero("sparknut", 5, 2, 3);
            b.Put("bellcrab", 1, Side.Wild, 6, 3).Phase(2).Ai(WildAiState.Hunting).Next(100);
            return b;
        }

        /// <summary>094 (review 089 W-1): <see cref="BossRoom"/> with the bellcrab boss in phase 1.</summary>
        private static ScenarioBuilder Phase1BossRoom(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(11, 7);
            b.Floor(7);
            b.Hero("sparknut", 5, 2, 3);
            b.Put("bellcrab", 1, Side.Wild, 6, 3).Phase(1).Ai(WildAiState.Hunting).Next(100);
            return b;
        }

        /// <summary>094 (review 089 W-2, the Wp3FixTests BellcrabAtHalf room): a known 11×7 room on floor 10, the hero hearthtail (level
        /// 30) at (5, 4) below the phase-1 bellcrab boss at (5, 3) with HP max / 2 + 1, sure rolls — the hero's bump (Up) crosses
        /// bosses.json phase2HpPct and BossPhaseListener turns the boss to phase 2.</summary>
        private static ScenarioBuilder BellcrabAtHalf(ContentDb db)
        {
            var probe = new ScenarioBuilder(db);
            probe.RoomKnown(11, 7).Floor(10);
            probe.Hero("hearthtail", 30, 5, 4);
            probe.Put("bellcrab", 1, Side.Wild, 5, 3).Ai(WildAiState.Hunting).Next(100);
            int max = 0;
            foreach (Creature c in probe.Build().World.Creatures)
            {
                if (c.IsBoss) max = c.MaxHp;
            }
            var b = new ScenarioBuilder(db);
            b.RoomKnown(11, 7).Floor(10);
            b.Hero("hearthtail", 30, 5, 4);
            b.Put("bellcrab", 1, Side.Wild, 5, 3).Hp(max / 2 + 1).Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            return b;
        }

        /// <summary>A known 11×7 room on floor 7: the hero sparknut at (2, 3) and a wild clodpup at (7, 4), asleep (P-29: crouch and
        /// a "z" every 0.9 s).</summary>
        private static ScenarioBuilder AsleepRoom(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(11, 7);
            b.Floor(7);
            b.Hero("sparknut", 5, 2, 3);
            b.Put("clodpup", 3, Side.Wild, 7, 4).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100)
                .Status("asleep", 50);
            return b;
        }

        /// <summary>A known 20×12 room on the moss floor (1): tall grass on rows 1–5 (x 1–18, under the top wall's faces, so a wall drip
        /// falls on grass, not on water), water on rows 7–9 (x 2–17), the hero sparknut on the floor at (1, 10). The cells the hero sees
        /// emit spores (P-47).</summary>
        private static ScenarioBuilder MossRoom(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(20, 12);
            b.Floor(1);
            for (int y = 1; y <= 5; y++)
            {
                for (int x = 1; x <= 18; x++) b.Grass((x, y));
            }
            for (int y = 7; y <= 9; y++)
            {
                for (int x = 2; x <= 17; x++) b.Water((x, y));
            }
            b.Hero("sparknut", 5, 1, 10);
            return b;
        }

        /// <summary>The recruit room of MomentTests P33 (a sure roll): a bond ribbon in the bag, the hero sparknut at (2, 3), a
        /// sleeping wild clodpup at (3, 3).</summary>
        private static ScenarioBuilder RecruitRoom(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 5);
            b.Bag("bond_ribbon", 1).Roll(1);
            b.Hero("sparknut", 5, 2, 3);
            b.Put("clodpup", 3, Side.Wild, 3, 3).Moves().Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        private static PixelArtLibrary NoArt(ContentDb db) => PixelArtLibrary.Parse();

        private static FxRig Start(Func<ContentDb, ScenarioBuilder> scenario, Func<ContentDb, PixelArtLibrary> art = null)
        {
            FxRig rig = FxRig.Start(scenario, art: art);
            rig.App.Services.Ui.ScreenSize = new Vector2Int(W, H);
            for (int i = 0; i < 6; i++) rig.Frame(Dt);
            return rig;
        }

        private static int WildOf(FxRig rig, string speciesId)
        {
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side == Side.Wild && c.SpeciesId == speciesId) return c.Id;
            }
            Assert.Fail("premise: the wild " + speciesId);
            return 0;
        }

        // ------------------------------------------------------------------ W-1 clip frames

        /// <summary>
        /// W-1: the wild clodpup plays its run clip while moving one cell (held in the P-02 hop window, which asks for the run picture
        /// every transform) or its attack clip with the lunge (which asks for the attack picture), each board frame; or holds the clip
        /// (ShotTour's HoldCreatureClip). After a warm-up pass of the same clip, the measured pass (clip restarted at the window's
        /// start) records no GC allocation. With the shipped art without clip pictures (clipLess) the fallback — idle frame 0 with the
        /// code hop or lunge — allocates nothing either. Premises: the clip picture exists (or not), the clip is still playing at the
        /// end, and the drawn picture changed inside the window (playing) or stayed (held, or the fallback's frame 0).
        /// </summary>
        [TestCase("run", false, false)]
        [TestCase("attack", false, false)]
        [TestCase("run", true, false)]
        [TestCase("attack", true, false)]
        [TestCase("run", false, true)]
        [TestCase("attack", false, true)]
        public void A089_AClipFrameAllocatesNothing(string clip, bool held, bool clipLess)
        {
            FxRig rig = FxRig.Start(Plain, clipLessArt: clipLess);
            rig.App.Services.Ui.ScreenSize = new Vector2Int(W, H);
            for (int i = 0; i < 6; i++) rig.Frame(Dt);
            BoardView board = rig.Board;
            SpriteBank bank = rig.App.Services.Sprites;
            int wild = WildOf(rig, "clodpup");
            string clipKey = SpriteKeys.CreatureClip(board.ShownPictureKey(wild), clip);
            Assert.AreEqual(!clipLess, bank.Has(clipKey), "premise: the clip picture " + clipKey + (clipLess ? " is missing" : " is shipped"));
            var from = new Pos(7, 4);
            var target = new Pos(6, 4);
            if (clip == "run") board.BeginMove(wild, from, new Pos(8, 4));

            int changes = 0;
            Action pass = () =>
            {
                if (held) board.HoldCreatureClip(wild, clip, 0.5f, 0.25f);
                else board.PlayCreatureClip(wild, clip, 0.5f);
                Sprite last = board.CreatureSprite(wild);
                for (int i = 0; i < MeasuredFrames; i++)
                {
                    if (clip == "run") board.SetMoveProgress(0.5f);
                    else board.Lunge(wild, target, Mathf.Clamp01(i * Dt / 0.20f));
                    board.Tick(Dt);
                    Sprite now = board.CreatureSprite(wild);
                    if (!ReferenceEquals(now, last)) changes++;
                    last = now;
                }
            };
            pass();   // warm-up: every clip frame drawn once
            changes = 0;
            if (AllocSamples(() => _sink = new object[4]) == 0)
                Assert.Ignore("the GC.Alloc recorder records nothing in this player — the allocation cannot be measured here");
            Assert.AreEqual(0, AllocSamples(pass), "a board frame of a " + (held ? "held " : "") + clip + " clip allocates nothing");
            Assert.AreEqual(clip, board.CurrentClip(wild), "the clip still plays");
            if (held || clipLess) Assert.AreEqual(0, changes, "the held clip frame (or the fallback's idle frame 0) stays");
            else Assert.Greater(changes, 1, "the clip frames changed inside the measurement");
            if (clipLess)
                Assert.AreSame(bank.Get(board.ShownPictureKey(wild), 0), board.CreatureSprite(wild), "no clip picture: the idle frame 0 (P-17)");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// W-1 (what is drawn): over a run clip of the wild clodpup, every frame drawn is the bank's frame
        /// <see cref="BoardView.RunFrame"/>(clip picture, run clock) of <c>creature_clodpup_run</c>; an attack clip ends on the bank's
        /// last attack frame. Two run frames are seen. The kept clip frames are the bank's sprites.
        /// </summary>
        [Test]
        public void A089_TheKeptClipFramesAreTheBanksFrames()
        {
            FxRig rig = Start(Plain);
            BoardView board = rig.Board;
            SpriteBank bank = rig.App.Services.Sprites;
            int wild = WildOf(rig, "clodpup");
            string run = SpriteKeys.CreatureClip(board.ShownPictureKey(wild), "run");
            Assert.IsTrue(bank.Library.TryGet(run, out PixelSprite runPicture), "premise: the run picture");
            board.PlayCreatureClip(wild, "run", 0.5f);
            bool nonZero = false;
            for (int i = 0; i < 60; i++)
            {
                board.Tick(Dt);
                float? clock = board.RunClock(wild);
                Assert.IsTrue(clock.HasValue, "premise: running");
                int f = BoardView.RunFrame(runPicture, clock.Value, false);
                nonZero |= f != 0;
                Assert.AreSame(bank.Get(run, f), board.CreatureSprite(wild), "run frame " + f + " at " + clock.Value);
            }
            Assert.IsTrue(nonZero, "premise: a run frame other than 0 was drawn");

            string attack = SpriteKeys.CreatureClip(board.ShownPictureKey(wild), "attack");
            Assert.Greater(bank.FrameCount(attack), 1, "premise: an attack picture with several frames");
            board.PlayCreatureClip(wild, "attack", 0.2f);
            for (int i = 0; i < 30; i++) board.Tick(Dt);
            Assert.AreSame(bank.Get(attack, bank.FrameCount(attack) - 1), board.CreatureSprite(wild), "the attack's last frame");
            board.PlayCreatureClip(wild, "idle", 0f);
            board.Tick(Dt);
            Assert.AreSame(bank.Get(board.ShownPictureKey(wild), board.IdleFrame(wild)), board.CreatureSprite(wild), "back to the idle frame");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// 094 (review 089 W-1): the kept clip picture follows the picture key. The bellcrab boss in phase 1 plays (or holds) its attack
        /// clip — drawn with <c>creature_bellcrab_attack</c>; <see cref="BoardView.SetBossPhase"/>(2) during the clip and the next
        /// <see cref="BoardView.Tick"/> draw the same clip frame of <c>creature_bellcrab_p2_attack</c>, and every later frame of the
        /// clip is the phase-2 picture's. Played: the frame sequence of a phase-1 pass is recorded first and the phase changes on the
        /// tick where frame 0 turns into frame 1. Premises: both pictures have the same frame count and fps (so the frame index is the
        /// same), their frames are different sprites, a frame other than 0 is drawn after the change, the clip still plays.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void A094_TheClipPictureFollowsTheBossPhase(bool held)
        {
            const string p1 = "creature_bellcrab_attack", p2 = "creature_bellcrab_p2_attack";
            FxRig rig = Start(Phase1BossRoom);
            BoardView board = rig.Board;
            SpriteBank bank = rig.App.Services.Sprites;
            int boss = WildOf(rig, "bellcrab");
            Assert.AreEqual(SpriteKeys.Creature("bellcrab"), board.ShownPictureKey(boss), "premise: the phase-1 picture");
            Assert.AreEqual(p1, SpriteKeys.CreatureClip(board.ShownPictureKey(boss), "attack"), "premise: the phase-1 attack key");
            Assert.IsTrue(bank.Library.TryGet(p1, out PixelSprite one), "premise: " + p1);
            Assert.IsTrue(bank.Library.TryGet(p2, out PixelSprite two), "premise: " + p2);
            Assert.Greater(one.Frames.Count, 1, "premise: several attack frames");
            Assert.AreEqual(one.Frames.Count, two.Frames.Count, "premise: the same frame count");
            Assert.AreEqual(one.Fps, two.Fps, "premise: the same fps");
            for (int f = 0; f < one.Frames.Count; f++)
                Assert.IsFalse(ReferenceEquals(bank.Get(p1, f), bank.Get(p2, f)), "premise: frame " + f + " differs between the phases");

            if (held)
            {
                board.HoldCreatureClip(boss, "attack", 0.5f, 0.1f);
                board.Tick(Dt);
                int f = FrameOf(bank, p1, board.CreatureSprite(boss));
                Assert.Greater(f, 0, "premise: a phase-1 attack frame other than 0 is held");
                board.SetBossPhase(boss, 2);
                for (int i = 0; i < 10; i++)
                {
                    board.Tick(Dt);
                    Assert.AreEqual("attack", board.CurrentClip(boss), "premise: the clip is still held");
                    Assert.AreSame(bank.Get(p2, f), board.CreatureSprite(boss), "the held frame " + f + " of the phase-2 attack (tick " + i + ")");
                }
            }
            else
            {
                const int ticks = 30;
                var seq = new int[ticks];
                board.PlayCreatureClip(boss, "attack", 0.5f);
                for (int k = 0; k < ticks; k++)
                {
                    board.Tick(Dt);
                    seq[k] = FrameOf(bank, p1, board.CreatureSprite(boss));
                    Assert.IsTrue(seq[k] >= 0, "premise: a phase-1 attack frame (tick " + k + ")");
                }
                int change = -1;
                for (int k = 1; k < ticks && change < 0; k++)
                {
                    if (seq[k] == 1 && seq[k - 1] == 0) change = k;
                }
                Assert.Greater(change, 0, "premise: frame 0 turns into frame 1 inside the pass");
                Assert.AreEqual(one.Frames.Count - 1, seq[ticks - 1], "premise: the pass reaches the last frame");

                board.PlayCreatureClip(boss, "attack", 0.5f);
                for (int k = 0; k < change; k++)
                {
                    board.Tick(Dt);
                    Assert.AreSame(bank.Get(p1, seq[k]), board.CreatureSprite(boss), "premise: the replay draws the same phase-1 frames");
                }
                board.SetBossPhase(boss, 2);
                for (int k = change; k < ticks; k++)
                {
                    board.Tick(Dt);
                    Assert.AreEqual("attack", board.CurrentClip(boss), "premise: the clip still plays (tick " + k + ")");
                    Assert.AreSame(bank.Get(p2, seq[k]), board.CreatureSprite(boss), "frame " + seq[k] + " of the phase-2 attack (tick " + k + ")");
                }
            }
            Assert.AreEqual(SpriteKeys.CreaturePhase2("bellcrab"), board.ShownPictureKey(boss), "premise: the phase-2 picture");
            rig.AssertRulesUnchanged();
        }

        /// <summary>The frame index of <paramref name="key"/> whose bank sprite is <paramref name="drawn"/>; −1 when none is.</summary>
        private static int FrameOf(SpriteBank bank, string key, Sprite drawn)
        {
            int n = bank.FrameCount(key);
            for (int f = 0; f < n; f++)
            {
                if (ReferenceEquals(bank.Get(key, f), drawn)) return f;
            }
            return -1;
        }

        // ------------------------------------------------------------------ 088 report: ambient particles, sleep "z"

        /// <summary>
        /// 088 report: on the moss floor with tall grass and water (spores) and the top wall (drips), after warm-up
        /// <see cref="MeasuredFrames"/> board frames record no GC allocation while new ambient particles keep coming — removed particles
        /// (and their renderers) are reused, and an emitter's spawn makes nothing (the drip ripple's closure was made on every spawn).
        /// Premises: spores were spawned inside the window and ambient particles are alive.
        /// </summary>
        [Test]
        public void A089_AmbientParticlesAllocateNothing()
        {
            FxRig rig = Start(MossRoom);
            BoardView board = rig.Board;
            ParticlePool pool = board.Particles;
            // The pool grows to the largest number alive at once; filled here with more than this room keeps alive (about 30), so
            // the measurement sees only reuse, not a new peak.
            pool.Burst(ParticleSpec.Spore, Vector2.zero, PoolFill, true);
            pool.Clear();
            for (int i = 0; i < WarmUpFrames; i++) board.Tick(Dt);
            Assert.Greater(pool.AmbientCount, 0, "premise: ambient particles are alive");
            int spawned = pool.AmbientSpawned, spores = pool.SpawnedOf("spore");
            if (AllocSamples(() => _sink = new object[4]) == 0)
                Assert.Ignore("the GC.Alloc recorder records nothing in this player — the allocation cannot be measured here");
            Assert.AreEqual(0, AllocSamples(() =>
            {
                for (int i = 0; i < MeasuredFrames; i++) board.Tick(Dt);
            }), "board frames with ambient spores allocate nothing");
            Assert.Greater(pool.AmbientSpawned, spawned, "ambient particles were made inside the measurement");
            Assert.Greater(pool.SpawnedOf("spore"), spores, "spores were made inside the measurement");
            Assert.Greater(pool.AmbientCount, 0, "ambient particles are still alive");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// 088 report: an asleep wild clodpup gets a "z" every 0.9 s (P-30, at most 2, 1.5 s each). After warm-up, board frames over
        /// 3 s record no GC allocation while new "z" icons come — gone icons are reused. Premise: the "z" count rose inside the window.
        /// </summary>
        [Test]
        public void A089_SleepZIconsAllocateNothing()
        {
            FxRig rig = Start(AsleepRoom);
            BoardView board = rig.Board;
            int wild = WildOf(rig, "clodpup");
            CollectionAssert.AreEqual(new[] { "asleep" }, board.StatusDisplays(wild), "premise: asleep is displayed");
            for (int i = 0; i < WarmUpFrames; i++) board.Tick(Dt);
            int rises = 0, last = board.SleepZCount(wild);
            Action frames = () =>
            {
                for (int i = 0; i < 180; i++)
                {
                    board.Tick(Dt);
                    int n = board.SleepZCount(wild);
                    if (n > last) rises++;
                    last = n;
                }
            };
            if (AllocSamples(() => _sink = new object[4]) == 0)
                Assert.Ignore("the GC.Alloc recorder records nothing in this player — the allocation cannot be measured here");
            Assert.AreEqual(0, AllocSamples(frames), "board frames with an asleep creature allocate nothing");
            Assert.Greater(rises, 1, "new z icons came inside the measurement");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// 089 (the pooled "z" looks and times as a new one): over 10 s of an asleep creature, a "z" comes every 0.9 s (P-30) — the
        /// same spacing in the first 5 s (new objects) and the next 5 s (pooled ones) — and every "z" that comes starts at alpha 1
        /// (age 0, no fade), drawn as the bank's "z" picture.
        /// </summary>
        [Test]
        public void A089_APooledZIconStartsLikeANewOne()
        {
            FxRig rig = Start(AsleepRoom);
            BoardView board = rig.Board;
            int wild = WildOf(rig, "clodpup");
            int last = board.SleepZCount(wild), prevRise = -1, rises = 0;
            int expected = Mathf.RoundToInt(BoardView.ZEvery / Dt);
            Sprite zArt = ZArt(rig);
            for (int i = 0; i < 600; i++)
            {
                board.Tick(Dt);
                int n = board.SleepZCount(wild);
                if (n > last)
                {
                    var alphas = board.SleepZAlphas(wild);
                    Assert.AreEqual(1f, alphas[alphas.Count - 1], 1e-4f, "a new z starts at full alpha (frame " + i + ")");
                    foreach (SpriteRenderer r in ZRenderers(board))
                        Assert.AreSame(zArt, r.sprite, "every z is drawn as the bank's z picture (frame " + i + ")");
                    if (prevRise >= 0) Assert.AreEqual(expected, i - prevRise, 1, "a z every 0.9 s (frame " + i + ")");
                    prevRise = i;
                    rises++;
                }
                Assert.LessOrEqual(n, BoardView.MaxZ, "at most " + BoardView.MaxZ + " z");
                last = n;
            }
            Assert.Greater(rises, 8, "premise: z icons kept coming over 10 s (most of them pooled)");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// 094 (review 089 W-3): a "z" that ended by the rest fade-out is reused like a new one. The hero rests
        /// (<see cref="BoardView.SetResting"/>(true)) until it has 2 "z"; the rest ends (false) and both fade out within
        /// <see cref="BoardView.RestFadeSeconds"/> — well before their <see cref="BoardView.ZLife"/> — so the pool holds exactly those 2.
        /// The wild clodpup falls asleep (<see cref="BoardView.SetAiSleep"/>) and its first "z" takes one of them (premise: the same
        /// GameObject). It starts at alpha 1, drawn as the bank's "z" picture, and lives a full ZLife with the life alpha (no fade left
        /// over from the hero's rest: FadeFrom, FadeAge and FadeFresh are reset).
        /// </summary>
        [Test]
        public void A094_AZIconFadedByTheRestIsReusedLikeANewOne()
        {
            FxRig rig = Start(Plain);
            BoardView board = rig.Board;
            Sprite zArt = ZArt(rig);
            int wild = WildOf(rig, "clodpup");
            int hero = rig.Session.World.Hero.Id;
            Assert.AreEqual(0, board.SleepZCount(wild), "premise: the wild is awake");
            Assert.AreEqual(0, ZRenderers(board).Count, "premise: no z yet");

            board.SetResting(true);
            for (int i = 0; i < 120 && board.SleepZCount(hero) < BoardView.MaxZ; i++) board.Tick(Dt);
            Assert.AreEqual(BoardView.MaxZ, board.SleepZCount(hero), "premise: the resting hero has 2 z");
            var faded = new System.Collections.Generic.List<GameObject>();
            foreach (SpriteRenderer r in ZRenderers(board)) faded.Add(r.gameObject);
            Assert.AreEqual(BoardView.MaxZ, faded.Count, "premise: the hero's 2 z objects");

            board.SetResting(false);
            board.Tick(Dt);
            var fading = board.SleepZAlphas(hero);
            Assert.AreEqual(BoardView.MaxZ, fading.Count, "premise: the 2 z are fading");
            int fadeTicks = Mathf.CeilToInt(BoardView.RestFadeSeconds / Dt) + 2;
            for (int i = 0; i < fadeTicks; i++) board.Tick(Dt);
            Assert.IsTrue((fadeTicks + 1) * Dt < BoardView.ZLife - BoardView.ZEvery, "premise: both z went by the fade, not by their age");
            Assert.AreEqual(0, board.SleepZCount(hero), "premise: the hero's z faded out");
            Assert.AreEqual(0, ZRenderers(board).Count, "premise: no z is shown");
            foreach (GameObject go in faded) Assert.IsFalse(go.activeSelf, "premise: the faded z is pooled (hidden)");

            board.SetAiSleep(wild, true);
            Assert.AreEqual(1, board.SleepZCount(wild), "premise: the wild's first z at once");
            var shown = ZRenderers(board);
            Assert.AreEqual(1, shown.Count, "premise: one z is shown");
            SpriteRenderer z = shown[0];
            Assert.IsTrue(faded.Contains(z.gameObject), "premise: the wild's z is a pooled one that faded out");
            Assert.AreEqual(1f, board.SleepZAlphas(wild)[0], 1e-4f, "the reused z starts at full alpha");
            Assert.AreEqual(1f, z.color.a, 1e-4f, "the reused z is drawn at full alpha");
            Assert.AreSame(zArt, z.sprite, "the reused z is the bank's z picture");

            int lifeTicks = Mathf.RoundToInt(BoardView.ZLife / Dt);
            int gone = -1;
            for (int k = 1; k <= lifeTicks + 10 && gone < 0; k++)
            {
                board.Tick(Dt);
                if (!z.gameObject.activeSelf)
                {
                    gone = k;
                    break;
                }
                float age = (k - 1) * Dt;   // the first tick after its start does not age it (Fresh)
                Assert.AreEqual(1f - age / BoardView.ZLife, board.SleepZAlphas(wild)[0], 1e-3f, "the life alpha, no fade (tick " + k + ")");
                Assert.AreEqual(1f - age / BoardView.ZLife, z.color.a, 1e-3f, "drawn with the life alpha (tick " + k + ")");
            }
            Assert.AreEqual(lifeTicks + 1, gone, 1, "the reused z lives a full ZLife");
            rig.AssertRulesUnchanged();
        }

        /// <summary>The "z" renderers shown under the board root (active, enabled, named "Z").</summary>
        private static System.Collections.Generic.List<SpriteRenderer> ZRenderers(BoardView board)
        {
            var list = new System.Collections.Generic.List<SpriteRenderer>();
            foreach (SpriteRenderer r in board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.enabled && r.gameObject.name == "Z") list.Add(r);
            }
            return list;
        }

        /// <summary>The bank's "z" picture (premise: the shipped <c>emo_z</c>).</summary>
        private static Sprite ZArt(FxRig rig)
        {
            SpriteBank bank = rig.App.Services.Sprites;
            Assert.IsTrue(bank.Has(SpriteKeys.EmoZ), "premise: the shipped emo_z");
            return bank.Get(SpriteKeys.EmoZ);
        }

        /// <summary>
        /// 089 (a pooled particle starts like a new one): a pool whose particles were removed at the end of their life and by a cell's
        /// fade-out (<see cref="ParticlePool.FadeCell"/>) emits a particle with a given velocity and life; frame by frame it is drawn
        /// exactly as the same particle from a fresh pool (position, alpha, size, kind; alive as long).
        /// </summary>
        [Test]
        public void A089_APooledParticleStartsLikeANewOne()
        {
            FxRig rig = Start(Plain);
            SpriteBank bank = rig.App.Services.Sprites;
            var used = new ParticlePool(rig.Board.Root, bank, new FxRandom(1UL));
            var fresh = new ParticlePool(rig.Board.Root, bank, new FxRandom(1UL));
            var cell = new Pos(3, 3);
            used.EmitAt(ParticleSpec.Spore, Vector2.zero, new Vector2(0f, 4f), 0.5f);
            used.Burst(ParticleSpec.Spore, Vector2.zero, 1, true, cell);
            used.FadeCell(cell, 0.1f);
            for (int i = 0; i < 60; i++) used.Tick(Dt);
            Assert.AreEqual(0, used.Live.Count, "premise: both particles went (life over, faded out)");

            var start = new Vector2(1f, 2f);
            var vel = new Vector2(3f, 5f);
            used.EmitAt(ParticleSpec.Spore, start, vel, 2f);
            used.EmitAt(ParticleSpec.Spore, start, vel, 2f);
            fresh.EmitAt(ParticleSpec.Spore, start, vel, 2f);
            fresh.EmitAt(ParticleSpec.Spore, start, vel, 2f);
            for (int i = 0; i < 130; i++)
            {
                Assert.AreEqual(fresh.Live.Count, used.Live.Count, "alive as long as a new particle (frame " + i + ")");
                for (int k = 0; k < fresh.Live.Count; k++)
                {
                    ParticleView a = fresh.Live[k], b = used.Live[k];
                    Assert.AreEqual(a.Kind, b.Kind, "kind");
                    Assert.AreEqual(a.Position, b.Position, "position (frame " + i + ")");
                    Assert.AreEqual(a.Alpha, b.Alpha, 1e-6f, "alpha (frame " + i + ")");
                    Assert.AreEqual(a.SizeAp, b.SizeAp, "size");
                    Assert.AreEqual(a.Ambient, b.Ambient, "group");
                    Assert.AreEqual(a.SourceCell, b.SourceCell, "source cell");
                }
                used.Tick(Dt);
                fresh.Tick(Dt);
            }
            Assert.AreEqual(0, fresh.Live.Count, "premise: the 2 s life ended");
            used.Clear();
            fresh.Clear();
            rig.AssertRulesUnchanged();
        }

        // ------------------------------------------------------------------ W-2 idle frames

        /// <summary>
        /// W-2: over a full idle cycle (plus a frame) of every shown creature — the hero and the wild clodpup, or the hero and the phase-2
        /// bellcrab boss (its phase picture) — each frame drawn is AreSame the bank's frame <see cref="BoardView.IdleFrame"/> of
        /// <see cref="BoardView.ShownPictureKey"/>, and a frame other than 0 is drawn (so the check is not passed by frame 0 alone).
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void A089_EveryIdleFrameIsTheBanksFrame(bool boss)
        {
            FxRig rig = Start(boss ? BossRoom : (Func<ContentDb, ScenarioBuilder>)Plain);
            BoardView board = rig.Board;
            SpriteBank bank = rig.App.Services.Sprites;
            int hero = rig.Session.World.Hero.Id;
            int other = WildOf(rig, boss ? "bellcrab" : "clodpup");
            int[] ids = { hero, other };
            if (boss) Assert.AreEqual(SpriteKeys.CreaturePhase2("bellcrab"), board.ShownPictureKey(other), "premise: the phase picture");
            float cycle = Mathf.Max(board.IdleCycle(hero), board.IdleCycle(other));
            int frames = Mathf.CeilToInt(cycle / Dt) + 2;
            bool nonZero = false;
            for (int i = 0; i < frames; i++)
            {
                board.Tick(Dt);
                foreach (int id in ids)
                {
                    int f = board.IdleFrame(id);
                    nonZero |= f != 0;
                    Assert.AreSame(bank.Get(board.ShownPictureKey(id), f), board.CreatureSprite(id),
                        "#" + id + " idle frame " + f + " of " + board.ShownPictureKey(id));
                }
            }
            Assert.IsTrue(nonZero, "premise: an idle frame other than 0 was drawn");
            rig.AssertRulesUnchanged();
        }

        // ------------------------------------------------------------------ W-3 placeholder, W-4 release

        /// <summary>
        /// W-3: without art every creature is the P13 placeholder (element colour, first letter, 14 px, the party outline). The wild
        /// clodpup is the earth "C" without outline; recruited (a sure roll, the same World) it is the earth "C" with the party outline;
        /// <see cref="BoardView.SetSpecies"/> to puddlit (water) → the water "P" with the outline. Each is AreSame the bank's placeholder.
        /// </summary>
        [Test]
        public void A089_ThePlaceholderFollowsRecruitAndSpecies()
        {
            FxRig rig = Start(RecruitRoom, NoArt);
            BoardView board = rig.Board;
            int wild = WildOf(rig, "clodpup");
            Assert.AreSame(Placeholder(rig, "earth", 'C', false), board.CreatureSprite(wild), "the wild placeholder");

            rig.Submit(Command.UseItem(0, TargetRef.Creature(wild)));
            RecruitAttemptedEvent ra = FxRig.First<RecruitAttemptedEvent>(rig.Session.LastResult);
            Assert.IsNotNull(ra, "premise: a recruit attempt");
            Assert.IsTrue(ra.Success, "premise: the recruit succeeded");
            rig.Settle();
            Creature c = rig.Session.World.Get(wild);
            Assert.IsNotNull(c, "premise: the recruited creature");
            Assert.AreNotEqual(Side.Wild, c.Side, "premise: it joined the party");
            Assert.AreSame(rig.Session.World, board.World, "premise: the same World is drawn");
            board.Tick(Dt);
            Assert.AreSame(Placeholder(rig, "earth", 'C', true), board.CreatureSprite(wild), "the party placeholder (outline)");

            board.SetSpecies(wild, "puddlit");
            board.Tick(Dt);
            Assert.AreSame(Placeholder(rig, "water", 'P', true), board.CreatureSprite(wild), "the new species' placeholder");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// W-3 / W-4: the hero and the wild clodpup are hidden — their actors go back to the pool holding no placeholder and no World
        /// (W-4) — and the board is synced again: each gets an actor from the pool and draws its own placeholder (the earth "C" without
        /// outline, the fire "S" with the party outline).
        /// </summary>
        [Test]
        public void A089_APooledActorDrawsItsOwnPlaceholder()
        {
            FxRig rig = Start(Plain, NoArt);
            BoardView board = rig.Board;
            int wild = WildOf(rig, "clodpup");
            int hero = rig.Session.World.Hero.Id;
            Assert.AreSame(Placeholder(rig, "earth", 'C', false), board.CreatureSprite(wild), "premise: the wild placeholder");
            Assert.AreSame(Placeholder(rig, "fire", 'S', true), board.CreatureSprite(hero), "premise: the hero placeholder");
            board.HideCreature(hero);
            board.HideCreature(wild);
            Assert.IsFalse(board.IsCreatureShown(wild), "premise: hidden");
            AssertPooledActorsKeepNoPlaceholder(board);
            board.SyncFromWorld(rig.Session.World);
            Assert.AreSame(Placeholder(rig, "earth", 'C', false), board.CreatureSprite(wild), "the wild placeholder again");
            Assert.AreSame(Placeholder(rig, "fire", 'S', true), board.CreatureSprite(hero), "the hero placeholder again");
            rig.AssertRulesUnchanged();
        }

        /// <summary>W-4: every actor in the board's pool (private <c>_actorPool</c>) holds no placeholder and no World (reflection — the
        /// fields are private; a missing field fails here so a rename updates this check).</summary>
        private static void AssertPooledActorsKeepNoPlaceholder(BoardView board)
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            FieldInfo poolField = typeof(BoardView).GetField("_actorPool", all);
            Assert.IsNotNull(poolField, "BoardView._actorPool");
            var pool = poolField.GetValue(board) as IList;
            Assert.IsNotNull(pool, "the actor pool");
            Assert.Greater(pool.Count, 1, "premise: the two hidden actors are pooled");
            foreach (object actor in pool)
            {
                FieldInfo sprite = actor.GetType().GetField("Placeholder", all);
                FieldInfo world = actor.GetType().GetField("PlaceholderWorld", all);
                Assert.IsNotNull(sprite, "Actor.Placeholder");
                Assert.IsNotNull(world, "Actor.PlaceholderWorld");
                Assert.IsNull(sprite.GetValue(actor), "a pooled actor keeps no placeholder");
                Assert.IsNull(world.GetValue(actor), "a pooled actor keeps no World");
            }
        }

        /// <summary>
        /// 094 (review 089 W-2): without art the boss placeholder follows the phase-2 element. The phase-1 bellcrab is the electric
        /// 32 px "B" (no outline); the hero's bump crosses phase2HpPct, BossPhaseListener changes its element (electric → fire, the
        /// same species, World, boss and side), the step is played to its end (the board syncs from the World) and the next
        /// <see cref="BoardView.Tick"/> draws the fire 32 px "B" — AreSame the bank's placeholder.
        /// </summary>
        [Test]
        public void A094_TheBossPlaceholderFollowsThePhaseElement()
        {
            FxRig rig = Start(BellcrabAtHalf, NoArt);
            BoardView board = rig.Board;
            int boss = WildOf(rig, "bellcrab");
            Creature c = rig.Session.World.Get(boss);
            Assert.AreEqual(1, c.BossPhase, "premise: phase 1");
            Assert.AreEqual("electric", c.ElementId, "premise: the phase-1 element");
            Assert.AreSame(BossPlaceholder(rig, "electric"), board.CreatureSprite(boss), "the phase-1 placeholder");

            rig.Press(GameKey.Up);
            BossPhaseChangedEvent changed = FxRig.First<BossPhaseChangedEvent>(rig.Session.LastResult, e => e.BossId == boss);
            Assert.IsNotNull(changed, "premise: the hit turned the boss to phase 2");
            Assert.AreEqual("fire", changed.ElementId, "premise: the phase-2 element");
            rig.Settle();
            c = rig.Session.World.Get(boss);
            Assert.IsNotNull(c, "premise: the boss is still there");
            Assert.Greater(c.Hp, 0, "premise: the boss did not faint");
            Assert.AreEqual(2, c.BossPhase, "premise: phase 2 in the World");
            Assert.AreEqual("fire", c.ElementId, "premise: the World's element changed");
            Assert.IsTrue(board.IsCreatureShown(boss), "premise: the boss is shown");
            Assert.AreSame(rig.Session.World, board.World, "premise: the same World is drawn");
            board.Tick(Dt);
            Assert.AreSame(BossPlaceholder(rig, "fire"), board.CreatureSprite(boss), "the phase-2 (fire) placeholder");
            rig.AssertRulesUnchanged();
        }

        private static Sprite BossPlaceholder(FxRig rig, string element)
        {
            Assert.IsTrue(rig.Session.World.Content.TryGetElement(element, out ElementDef e), "premise: element " + element);
            return rig.App.Services.Sprites.Placeholder(32, SpriteBank.ColorOf(e.ColorHex), 'B', null);
        }

        private static Sprite Placeholder(FxRig rig, string element, char letter, bool party)
        {
            Assert.IsTrue(rig.Session.World.Content.TryGetElement(element, out ElementDef e), "premise: element " + element);
            return rig.App.Services.Sprites.Placeholder(14, SpriteBank.ColorOf(e.ColorHex), letter, party ? PartyOutline : (Color32?)null);
        }


        // ------------------------------------------------------------------ helpers

        /// <summary>GC.Alloc samples recorded on this thread while <paramref name="body"/> runs (the BoardTickAllocTests way).</summary>
        private static int AllocSamples(Action body)
        {
            UnityEngine.Profiling.Recorder rec = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
            rec.enabled = false;
            rec.FilterToCurrentThread();
            rec.enabled = true;
            body();
            rec.enabled = false;
            rec.CollectFromAllThreads();
            return rec.sampleBlockCount;
        }
    }
}
