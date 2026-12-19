using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-088 (085 report, review 085 W-1, CODING_CONVENTION §3 "프레임마다 할당하지 않는다"): a steady idle board frame —
    /// <see cref="BoardView.Tick"/> with idle creatures, a dazed creature's dots, tall-grass front leaves and a lamp glow — allocates
    /// nothing after warm-up. Guards the 088 fixes (TickTerrainFx reuses its cell lists; the creature picture's key, frames and
    /// placeholder are kept, not looked up through key strings every frame; the front-leaf pictures are kept per variant and frame)
    /// and the 085 dot pixel (<c>DotPixel</c>: the dazed wild has no particle status, so its dots are drawn every frame without
    /// particles). The rooms are on a kiln floor (7) with no ambient emitter: ambient particles (moss grass and water spores, wall
    /// drips and vents) are new ParticlePool particles by design — outside this test, checked as a premise.
    /// Measured with the Unity profiler's GC.Alloc recorder on this thread (the HudFollowUpTests W-8 way); the recorder is first
    /// checked with a known allocation and the test is ignored only when this player records none. 1280×720; no command is played
    /// (the rules check still closes each test). Two more tests check that the kept pictures follow what they were made from (the
    /// boss phase, the floor's palette), so the caches do not change what is drawn.
    /// </summary>
    public class BoardTickAllocTests
    {
        private const int W = 1280, H = 720;
        private const float Dt = 1f / 60f;

        /// <summary>Warm-up: 4 s of board frames — more than one idle cycle of every creature (dazed halves the tempo), two leaf
        /// sways and a lamp pulse, so every picture frame has been made once before the measurement.</summary>
        private const int WarmUpFrames = 240;

        /// <summary>Measured: 1.5 s of board frames (idle frames and leaf frames change inside it).</summary>
        private const int MeasuredFrames = 90;

        private static object _sink;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>A known 11×7 room on floor 7 (kiln): the hero sparknut at (2, 3); a waiting wild clodpup at (5, 3), dazed and
        /// empowered (no particle status — asleep is not used, it makes its "Z" icons as new objects every 0.9 s by design); a second
        /// waiting wild clodpup at (7, 4) without statuses; tall grass at (3, 1) and (4, 1); a revival lamp on (8, 2).</summary>
        private static ScenarioBuilder Room(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(11, 7);
            b.Floor(7);
            b.Grass((3, 1), (4, 1));
            b.Item(8, 2, "revival_lamp");
            b.Hero("sparknut", 5, 2, 3);
            b.Put("clodpup", 3, Side.Wild, 5, 3).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100)
                .Status("dazed", 5).Status("empowered", 5);
            b.Put("clodpup", 3, Side.Wild, 7, 4).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
            return b;
        }

        /// <summary>A known 11×7 room on floor 7 (kiln): the hero sparknut at (2, 3) and the bellcrab boss in phase 2 at (6, 3) (drawn
        /// with its phase picture, <c>creature_bellcrab_p2</c>), waiting; tall grass at (3, 1).</summary>
        private static ScenarioBuilder BossRoom(ContentDb db) => BossRoom(db, 2);

        private static ScenarioBuilder BossRoom(ContentDb db, int phase)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(11, 7);
            b.Floor(7);
            b.Grass((3, 1));
            b.Hero("sparknut", 5, 2, 3);
            b.Put("bellcrab", 1, Side.Wild, 6, 3).Phase(phase).Ai(WildAiState.Hunting).Next(100);
            return b;
        }

        /// <summary>A known 11×7 room on floor <paramref name="floor"/>: the hero sparknut at (2, 3), tall grass along row 1 (x 1–9).</summary>
        private static ScenarioBuilder GrassRow(ContentDb db, int floor)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(11, 7);
            b.Floor(floor);
            for (int x = 1; x <= 9; x++) b.Grass((x, 1));
            b.Hero("sparknut", 5, 2, 3);
            return b;
        }

        private static FxRig Start(Func<ContentDb, ScenarioBuilder> scenario, Func<ContentDb, PixelArtLibrary> art = null)
        {
            FxRig rig = FxRig.Start(scenario, art: art);
            rig.App.Services.Ui.ScreenSize = new Vector2Int(W, H);
            for (int i = 0; i < 6; i++) rig.Frame(Dt);
            return rig;
        }

        private static int WildOf(FxRig rig, string speciesId, int x)
        {
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side == Side.Wild && c.SpeciesId == speciesId && c.Pos.X == x) return c.Id;
            }
            Assert.Fail("premise: the wild " + speciesId + " at x = " + x);
            return 0;
        }

        /// <summary>
        /// The steady board of <see cref="Room"/> (shipped art, or no art at all → every creature is a placeholder and the leaves
        /// use the code-drawn fallback): after warm-up, <see cref="MeasuredFrames"/> calls of <see cref="BoardView.Tick"/> record no GC
        /// allocation. Premises: three creatures shown, the dazed wild draws its 3 dots, two front leaves and the lamp glow are drawn,
        /// no ambient particle is made; the idle frames and the leaf sway frame change inside the measurement.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void A088_ASteadyBoardTickAllocatesNothing(bool noArt)
        {
            FxRig rig = Start(Room, noArt ? db => PixelArtLibrary.Parse() : (Func<ContentDb, PixelArtLibrary>)null);
            BoardView board = rig.Board;
            int dazed = WildOf(rig, "clodpup", 5);
            Assert.AreEqual(3, board.ShownCreatureCount, "premise: the hero and both wilds are shown");
            CollectionAssert.AreEqual(new[] { "dazed", "empowered" }, board.StatusDisplays(dazed), "premise: dazed and empowered are displayed");
            Assert.AreEqual(3, board.DazeDotsShown(dazed), "premise: the dazed dots are drawn");
            Assert.AreEqual(2, board.FrontLeafCount, "premise: the two front leaves are drawn");
            Assert.Greater(board.ItemGlowAt(new Pos(8, 2)), 0f, "premise: the lamp glows");

            var idle = new IdleWatch(rig, new Pos(3, 1));
            Action warmUp = () => idle.Tick(WarmUpFrames);
            Action frames = () => idle.Tick(MeasuredFrames);
            int ambient = board.Particles.AmbientSpawned;
            warmUp();
            Assert.AreEqual(ambient, board.Particles.AmbientSpawned, "premise: no ambient emitter in the room");
            int changes = idle.Changes, sways = idle.LeafChanges;
            if (AllocSamples(() => _sink = new object[4]) == 0)
                Assert.Ignore("the GC.Alloc recorder records nothing in this player — the allocation cannot be measured here");
            Assert.AreEqual(0, AllocSamples(frames), "a steady board frame (BoardView.Tick) allocates nothing");
            Assert.Greater(idle.Changes, changes, "the idle frames changed inside the measurement");
            Assert.Greater(idle.LeafChanges, sways, "the leaves swayed inside the measurement");
            Assert.AreEqual(3, board.DazeDotsShown(dazed), "the dazed dots were drawn throughout");
            Assert.AreEqual(2, board.FrontLeafCount, "the front leaves were drawn throughout");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// A phase-2 boss (its picture key is the phase picture, which the board looked up as a string every frame before 088): after
        /// warm-up, board frames with the boss and the hero idle record no GC allocation, and the boss is drawn with
        /// <c>creature_bellcrab_p2</c>.
        /// </summary>
        [Test]
        public void A088_APhaseTwoBossTickAllocatesNothing()
        {
            FxRig rig = Start(BossRoom);
            BoardView board = rig.Board;
            int boss = WildOf(rig, "bellcrab", 6);
            Assert.AreEqual(2, board.ShownCreatureCount, "premise: the hero and the boss are shown");
            Assert.AreEqual(2, board.ShownPhase(boss), "premise: the boss is drawn in phase 2");
            Assert.AreEqual(SpriteKeys.CreaturePhase2("bellcrab"), board.ShownPictureKey(boss), "premise: the phase picture");

            var idle = new IdleWatch(rig, new Pos(3, 1));
            Action warmUp = () => idle.Tick(WarmUpFrames);
            Action frames = () => idle.Tick(MeasuredFrames);
            int ambient = board.Particles.AmbientSpawned;
            warmUp();
            Assert.AreEqual(ambient, board.Particles.AmbientSpawned, "premise: no ambient emitter in the room");
            int changes = idle.Changes;
            if (AllocSamples(() => _sink = new object[4]) == 0)
                Assert.Ignore("the GC.Alloc recorder records nothing in this player — the allocation cannot be measured here");
            Assert.AreEqual(0, AllocSamples(frames), "a steady board frame with a phase-2 boss allocates nothing");
            Assert.Greater(idle.Changes, changes, "the idle frames changed inside the measurement");
            Assert.AreEqual(SpriteKeys.CreaturePhase2("bellcrab"), board.ShownPictureKey(boss), "still the phase picture");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// 088: the picture key kept on the actor follows the boss phase (P-24 — the EventPlayer switches the picture with
        /// <see cref="BoardView.SetBossPhase"/> at the phase clip's 0.30 s): a phase-1 bellcrab is drawn with the bank's frame of
        /// <c>creature_bellcrab</c>; phase 2 and one board frame → <c>creature_bellcrab_p2</c>; phase 1 again → <c>creature_bellcrab</c>.
        /// </summary>
        [Test]
        public void A088_TheKeptPictureFollowsTheBossPhase()
        {
            FxRig rig = Start(db => BossRoom(db, 1));
            BoardView board = rig.Board;
            int boss = WildOf(rig, "bellcrab", 6);
            Assert.AreEqual(1, board.ShownPhase(boss), "premise: phase 1");
            AssertDrawn(rig, boss, SpriteKeys.Creature("bellcrab"));
            board.SetBossPhase(boss, 2);
            board.Tick(Dt);
            AssertDrawn(rig, boss, SpriteKeys.CreaturePhase2("bellcrab"));
            board.SetBossPhase(boss, 1);
            board.Tick(Dt);
            AssertDrawn(rig, boss, SpriteKeys.Creature("bellcrab"));
            rig.AssertRulesUnchanged();
        }

        private static void AssertDrawn(FxRig rig, int id, string key)
        {
            Assert.AreEqual(key, rig.Board.ShownPictureKey(id), "the picture key");
            Assert.AreSame(rig.App.Services.Sprites.Get(key, rig.Board.IdleFrame(id)), rig.Board.CreatureSprite(id), "the bank's idle frame of " + key);
        }

        /// <summary>
        /// 088: the front-leaf pictures kept by the board follow the palette — a row of tall grass on the kiln floor (7) is drawn with
        /// both grass variants and both sway frames (every kept picture made), then the board is synced to a moss floor (1) world with
        /// the same row: every new front leaf is drawn with a moss picture, none with a kiln one.
        /// </summary>
        [Test]
        public void A088_TheKeptLeafPicturesFollowThePalette()
        {
            FxRig rig = Start(db => GrassRow(db, 7));
            BoardView board = rig.Board;
            bool v0 = false, v1 = false;
            for (int x = 1; x <= 9; x++)
            {
                int v = board.FrontLeafVariant(new Pos(x, 1));
                v0 |= v == 0;
                v1 |= v == 1;
            }
            Assert.IsTrue(v0 && v1, "premise: both grass variants on the kiln row");
            for (int i = 0; i < 90; i++) board.Tick(Dt);   // 1.5 s: both sway frames
            var kiln = new HashSet<SpriteRenderer>();
            foreach (SpriteRenderer r in Leaves(board))
            {
                kiln.Add(r);
                Assert.IsNotNull(r.sprite, "premise: a kiln leaf picture");
                StringAssert.Contains("kiln", r.sprite.name, "premise: the kiln leaves");
            }
            Assert.AreEqual(9, kiln.Count, "premise: nine kiln front leaves");

            World moss = GrassRow(rig.Db, 1).Build().World;
            board.SyncFromWorld(moss);
            board.Tick(Dt);
            int fresh = 0;
            foreach (SpriteRenderer r in Leaves(board))
            {
                if (kiln.Contains(r)) continue;
                fresh++;
                Assert.IsNotNull(r.sprite, "a moss leaf picture");
                StringAssert.Contains("moss", r.sprite.name, "the moss floor's leaves use the moss picture");
                Assert.IsFalse(r.sprite.name.Contains("kiln"), "no kept kiln picture on the moss floor: " + r.sprite.name);
            }
            Assert.AreEqual(9, fresh, "nine moss front leaves");
            board.SyncFromWorld(rig.Session.World);
            rig.AssertRulesUnchanged();
        }

        /// <summary>The board's front-leaf renderers that are drawn now (P-37, named "FrontLeaves").</summary>
        private static List<SpriteRenderer> Leaves(BoardView board)
        {
            var list = new List<SpriteRenderer>();
            foreach (SpriteRenderer r in board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.enabled && r.gameObject.name == "FrontLeaves") list.Add(r);
            }
            return list;
        }

        /// <summary>Ticks the board with <see cref="Dt"/> and counts the changes of the shown creatures' idle frames
        /// (<see cref="BoardView.IdleFrame"/>, P-06) and of one leaf cell's sway frame (<see cref="BoardView.FrontLeafFrame"/>, P-37) —
        /// ints only, nothing allocated while it ticks.</summary>
        private sealed class IdleWatch
        {
            private readonly BoardView _board;
            private readonly int[] _ids, _last;
            private readonly Pos _leaf;
            private int _leafLast;

            public IdleWatch(FxRig rig, Pos leaf)
            {
                _board = rig.Board;
                _leaf = leaf;
                _leafLast = _board.FrontLeafFrame(leaf);
                int n = 0;
                foreach (Creature c in rig.Session.World.Creatures)
                {
                    if (_board.IsCreatureShown(c.Id)) n++;
                }
                _ids = new int[n];
                _last = new int[n];
                n = 0;
                foreach (Creature c in rig.Session.World.Creatures)
                {
                    if (!_board.IsCreatureShown(c.Id)) continue;
                    _ids[n] = c.Id;
                    _last[n] = _board.IdleFrame(c.Id);
                    n++;
                }
            }

            public int Changes { get; private set; }

            public int LeafChanges { get; private set; }

            public void Tick(int frames)
            {
                for (int i = 0; i < frames; i++)
                {
                    _board.Tick(Dt);
                    for (int k = 0; k < _ids.Length; k++)
                    {
                        int f = _board.IdleFrame(_ids[k]);
                        if (f == _last[k]) continue;
                        _last[k] = f;
                        Changes++;
                    }
                    int leaf = _board.FrontLeafFrame(_leaf);
                    if (leaf == _leafLast) continue;
                    _leafLast = leaf;
                    LeafChanges++;
                }
            }
        }

        /// <summary>GC.Alloc samples recorded on this thread while <paramref name="body"/> runs (the Unity Test Framework's
        /// AllocatingGCMemory way: disabling the recorder flushes its data).</summary>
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
