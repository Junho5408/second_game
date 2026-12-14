using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-060 P-17 creature clips: the shipped two-frame creatures.json draws with the fallbacks (AC-02), an attack clip
    /// shows its thrust frame at the impact (AC-03), a cast clip holds its release frame until the launch (AC-04), the
    /// "creature_clips" ShotTour scene (AC-05 set-up) and IC-21l ③ (no texture per frame in a steady state).
    /// </summary>
    public class CreatureClipTests
    {
        private GameObject _root;
        private SpriteBank _bank;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _bank?.Destroy();
            _bank = null;
            GameApp.Shutdown();
        }

        private static bool SamePixels(Sprite a, Sprite b)
        {
            uint[] pa = SpriteBank.PixelsOf(a, out int wa, out int ha), pb = SpriteBank.PixelsOf(b, out int wb, out int hb);
            if (pa == null || pb == null || wa != wb || ha != hb) return false;
            for (int i = 0; i < pa.Length; i++)
            {
                if (pa[i] != pb[i]) return false;
            }
            return true;
        }

        /// <summary>A 16×16 frame: row <paramref name="mark"/> painted with <paramref name="c"/> (each frame is told apart by it).</summary>
        private static string Frame(int mark, char c)
        {
            var sb = new StringBuilder("[");
            for (int y = 0; y < 16; y++)
            {
                if (y > 0) sb.Append(',');
                sb.Append('"').Append(y == mark || y == 15 ? new string(c, 16) : "................").Append('"');
            }
            return sb.Append(']').ToString();
        }

        private static string SpriteJson(string id, int fps, params string[] frames) =>
            "{\"id\": \"" + id + "\", \"w\": 16, \"h\": 16" + (fps > 0 ? ", \"fps\": " + fps : "") + ", \"frames\": [" + string.Join(",", frames) + "]}";

        /// <summary>Test art: sparknut idle (2 frames), attack (3 frames, 15 fps), cast (2 frames, 10 fps); clodpup idle.</summary>
        private static PixelArtLibrary Art(string extra = null) => PixelArtLibrary.Parse(
            "{\"version\": 1, \"palette\": {\".\": null, \"a\": \"#FF0000\", \"b\": \"#00FF00\", \"c\": \"#0000FF\", \"d\": \"#FFFF00\", \"e\": \"#FF00FF\"}, \"sprites\": [" +
            (extra != null ? extra + "," : "") +
            SpriteJson("creature_sparknut", 0, Frame(0, 'a'), Frame(1, 'a')) + "," +
            SpriteJson("creature_sparknut_attack", 15, Frame(2, 'b'), Frame(3, 'b'), Frame(4, 'b')) + "," +
            SpriteJson("creature_sparknut_cast", 10, Frame(5, 'c'), Frame(6, 'c')) + "," +
            SpriteJson("creature_clodpup", 0, Frame(7, 'd'), Frame(8, 'd')) + "]}");

        private sealed class Stage
        {
            public GameSession Session;
            public BoardView Board;
            public EventPlayer Player;
            public int Hero, Wild;

            public void Frame(float dt)
            {
                Player.Tick(dt);
                Board.Tick(dt);
            }
        }

        private Stage Build(ScenarioBuilder b, bool fast = false, string extraArt = null)
        {
            _root = new GameObject("clip-test");
            _bank = new SpriteBank(Art(extraArt));
            var st = new Stage { Session = b.Build() };
            st.Board = new BoardView(_root.transform, _bank, new FxRandom(7UL));
            st.Board.SyncFromWorld(st.Session.World);
            st.Player = new EventPlayer(st.Board, new FxSettings { Fast = fast });
            st.Player.WorldSource = () => st.Session.World;
            st.Hero = st.Session.World.Hero.Id;
            foreach (Creature c in st.Session.World.Creatures)
            {
                if (c.Side == Side.Wild) st.Wild = c.Id;
            }
            return st;
        }

        /// <summary>P-17 AC-03: with an attack clip (3 frames, 15 fps) the attacker shows attack frame 1 (the thrust) on the impact
        /// frame — 0.10 s, and 0.05 s at fast speed (fps doubled).</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void P17_AC03_TheThrustFrameAtTheImpact(bool fast)
        {
            var b = new ScenarioBuilder(AppRig.Db(AppRig.Boot()));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 4, 2);
            b.Put("clodpup", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100);
            Stage st = Build(b, fast);
            int impacts = 0;
            Sprite atImpact = null;
            st.Player.Impact += c => impacts++;
            st.Player.Enqueue(st.Session.Submit(Command.Move(Dir.E, true)));
            st.Frame(0f);
            Assert.AreEqual("melee", st.Player.Current?.Kind, "premise: the attack clip");
            Assert.AreEqual("attack", st.Board.CurrentClip(st.Hero));
            Assert.IsTrue(SamePixels(_bank.Get("creature_sparknut_attack", 0), st.Board.CreatureSprite(st.Hero)), "frame 0 (pull) at 0 s");
            float step = fast ? 0.01f : 0.02f;
            for (int i = 0; i < 40 && impacts == 0; i++) st.Frame(step);
            atImpact = st.Board.CreatureSprite(st.Hero);
            Assert.AreEqual(fast ? 0.05f : 0.10f, st.Player.ClipTime, 1e-3f, "premise: the impact frame");
            Assert.IsTrue(SamePixels(_bank.Get("creature_sparknut_attack", 1), atImpact), "attack frame 1 (thrust) at the impact");
            Assert.AreEqual(0, st.Board.LungeOffsetAp(st.Hero).y);
            Assert.LessOrEqual(st.Board.LungeOffsetAp(st.Hero).x, 2, "with an attack picture the body moves only 0 → +2 ap → 0");
        }

        /// <summary>P-17 AC-04: a bolt user (spark_flick) holds cast frame 1 (the release) until the launch (cast 0.08 s); after the
        /// launch the cast picture is still frame 1 while the clip lasts.</summary>
        [Test]
        public void P17_AC04_TheCastFrameIsHeldUntilTheLaunch()
        {
            var b = new ScenarioBuilder(AppRig.Db(AppRig.Boot()));
            b.RoomKnown(11, 3);
            b.Hero("sparknut", 5, 2, 2).Moves("spark_flick");
            b.Put("clodpup", 1, Side.Wild, 6, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100, 100);
            Stage st = Build(b);
            st.Player.Enqueue(st.Session.Submit(Command.UseMove(1, new Pos(6, 2))));
            st.Frame(0f);
            Assert.AreEqual("bolt", st.Player.Current?.Kind, "premise: the bolt clip");
            Assert.AreEqual("cast", st.Board.CurrentClip(st.Hero));
            Assert.IsTrue(SamePixels(_bank.Get("creature_sparknut_cast", 0), st.Board.CreatureSprite(st.Hero)), "frame 0 (gather) at 0 s");
            float t = 0f;
            bool sawRelease = false;
            while (t < ClipPlanner.BoltCast - 1e-4f)
            {
                st.Frame(0.01f);
                t += 0.01f;
                if (SamePixels(_bank.Get("creature_sparknut_cast", 1), st.Board.CreatureSprite(st.Hero))) sawRelease = true;
                else Assert.IsFalse(sawRelease, "once shown, the release frame is held (" + t + ")");
            }
            Assert.IsTrue(SamePixels(_bank.Get("creature_sparknut_cast", 1), st.Board.CreatureSprite(st.Hero)), "cast frame 1 at the launch (0.08 s)");
            st.Frame(0.01f);
            Assert.IsTrue(SamePixels(_bank.Get("creature_sparknut_cast", 1), st.Board.CreatureSprite(st.Hero)), "still frame 1 after the launch");
        }

        // ------------------------------------------------------------------ P-17 run (review 060 H-2), P-02 AC-07

        /// <summary>A run picture with <paramref name="frames"/> frames (frame k marked on row 9 + k), fps 0 = absent.</summary>
        private static string RunArt(int frames, int fps)
        {
            var list = new string[frames];
            for (int i = 0; i < frames; i++) list[i] = Frame(9 + i, 'e');
            return SpriteJson("creature_sparknut_run", fps, list);
        }

        private int RunFrameShown(Stage st)
        {
            for (int i = 0; i < _bank.FrameCount("creature_sparknut_run"); i++)
            {
                if (SamePixels(_bank.Get("creature_sparknut_run", i), st.Board.CreatureSprite(st.Hero))) return i;
            }
            return -1;
        }

        private static ScenarioBuilder Walk()
        {
            var b = new ScenarioBuilder(AppRig.Db(AppRig.Boot()));
            b.RoomKnown(12, 3);
            b.Hero("sparknut", 5, 2, 2);
            return b;
        }

        /// <summary>P-17 run (H-2): a 2-frame run at 12 fps and a 4-frame run without fps (table 12 fps) both show frame 1 inside one
        /// 0.10 s move clip (from 1/12 s), and frame 0 before.</summary>
        [TestCase(2, 12)]
        [TestCase(4, 0)]
        public void P17_RunFramesAnimateWithinAMoveClip(int frames, int fps)
        {
            Stage st = Build(Walk(), false, RunArt(frames, fps));
            st.Player.Enqueue(st.Session.Submit(Command.Move(Dir.E, true)));
            st.Frame(0f);
            Assert.AreEqual("move", st.Player.Current?.Kind, "premise: the move clip");
            Assert.AreEqual("run", st.Board.CurrentClip(st.Hero));
            Assert.AreEqual(0, RunFrameShown(st), "frame 0 at 0 s");
            st.Frame(0.07f);
            Assert.AreEqual(0, RunFrameShown(st), "frame 0 at 0.07 s");
            st.Frame(0.02f);
            Assert.AreEqual("move", st.Player.Current?.Kind, "premise: still in the move clip (0.09 s)");
            Assert.AreEqual(1, RunFrameShown(st), "frame 1 at 0.09 s (12 fps)");
        }

        /// <summary>
        /// P-02 hop rule (062, from 063): the code's 1 ap hop (0.25 ≤ t &lt; 0.75 of the move) is for a creature without a run picture;
        /// with one, the run clip's own frames carry the motion and the body is never raised. Both cases at 0.05 s (t = 0.5).
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void P02_TheHopOnlyWithoutARunPicture(bool runPicture)
        {
            Stage st = Build(Walk(), false, runPicture ? RunArt(3, 12) : null);
            Assert.AreEqual(runPicture, _bank.Has("creature_sparknut_run"), "premise: the run picture");
            Command move = Command.Move(Dir.E, true);
            st.Player.Enqueue(st.Session.Submit(move));
            st.Frame(0f);
            Assert.AreEqual("move", st.Player.Current?.Kind, "premise: the move clip");
            st.Frame(0.05f);
            float lift = st.Board.CreaturePosition(st.Hero).Value.y - st.Board.SpriteCenter(st.Hero).y - st.Board.LiftOf(st.Hero) / 16f; // above the P-49 rest
            Assert.AreEqual(runPicture ? 0f : 1f / 16f, lift, 1e-4f, runPicture ? "no code hop over a run picture" : "1 ap hop without one");
            st.Frame(1f);
            GameSession bare = Walk().Build();
            bare.Submit(move);
            Assert.AreEqual(bare.Fingerprint(), st.Session.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>P-17 run table: fps absent → 12 (boss 8); steps 0..n−1 (not the idle [0, 0, 0, 1]); a given "seq" is used.</summary>
        [Test]
        public void P17_RunFrameUsesTheRunTable()
        {
            PixelArtLibrary lib = Art(RunArt(2, 0) + "," + SpriteJson("creature_bellcrab_run", 0, Frame(1, 'e'), Frame(2, 'e')) + "," +
                                      "{\"id\": \"creature_x_run\", \"w\": 16, \"h\": 16, \"fps\": 10, \"seq\": [1, 1, 0], \"frames\": [" + Frame(1, 'e') + "," + Frame(2, 'e') + "]}");
            Assert.IsTrue(lib.TryGet("creature_sparknut_run", out PixelSprite run));
            Assert.IsTrue(lib.TryGet("creature_bellcrab_run", out PixelSprite boss));
            Assert.IsTrue(lib.TryGet("creature_x_run", out PixelSprite seq));
            Assert.AreEqual(0, BoardView.RunFrame(run, 0.08f, false));
            Assert.AreEqual(1, BoardView.RunFrame(run, 0.09f, false), "12 fps: step 1 from 1/12 s (not [0, 0, 0, 1])");
            Assert.AreEqual(0, BoardView.RunFrame(run, 0.17f, false), "loops");
            Assert.AreEqual(0, BoardView.RunFrame(boss, 0.12f, true), "boss 2 frames at 8 fps: frame 0 until 0.125 s");
            Assert.AreEqual(1, BoardView.RunFrame(boss, 0.13f, true), "boss: frame 1 from 0.125 s");
            Assert.AreEqual(0, BoardView.RunFrame(boss, 0.26f, true), "boss loops after 0.25 s");
            Assert.AreEqual(1, BoardView.RunFrame(seq, 0.05f, false), "seq step 0 = frame 1");
            Assert.AreEqual(0, BoardView.RunFrame(seq, 0.25f, false), "seq step 2 = frame 0");
            Assert.AreEqual(1, BoardView.RunFrame(seq, 0.31f, false), "seq wraps");
        }

        /// <summary>
        /// P-02 AC-07 (H-2): a 3-step hold-walk with a 4-frame run (12 fps) — each next move clip starts on the frame after the
        /// previous one ended, so the run continues: at the start frame of steps 2 and 3 the run clock is ≥ 0.10 / 0.20 s and the
        /// frame is not 0. A step that starts more than 0.05 s later restarts the run at frame 0.
        /// </summary>
        [Test]
        public void P02_AC07_TheRunContinuesAcrossConsecutiveSteps()
        {
            Stage st = Build(Walk(), false, RunArt(4, 12));
            const float dt = 0.02f;
            for (int stepNo = 1; stepNo <= 3; stepNo++)
            {
                st.Player.Enqueue(st.Session.Submit(Command.Move(Dir.E, true)));
                st.Frame(dt);
                Assert.AreEqual("move", st.Player.Current?.Kind, "step " + stepNo + ": the move clip");
                if (stepNo > 1)
                {
                    float clock = st.Board.RunClock(st.Hero).Value;
                    Assert.GreaterOrEqual(clock, 0.10f * (stepNo - 1), "step " + stepNo + ": the run clock carried on");
                    Assert.AreNotEqual(0, RunFrameShown(st), "step " + stepNo + ": not back on frame 0");
                }
                for (int i = 0; i < 20 && st.Player.Blocking; i++) st.Frame(dt);
                Assert.IsFalse(st.Player.Blocking);
            }
            Assert.AreEqual("run", st.Board.CurrentClip(st.Hero), "lingering for 0.05 s after the last move clip");
            st.Frame(0.03f);
            st.Frame(0.03f);
            Assert.AreEqual("idle", st.Board.CurrentClip(st.Hero), "idle when no move clip followed within 0.05 s");
            st.Player.Enqueue(st.Session.Submit(Command.Move(Dir.E, true)));
            st.Frame(dt);
            Assert.Less(st.Board.RunClock(st.Hero).Value, 0.05f, "a later step restarts the run");
            Assert.AreEqual(0, RunFrameShown(st), "from frame 0");
        }

        /// <summary>P-17 AC-02: the shipped art without the DS-33 clips (two idle frames, no clips — <see cref="ShippedArt.ClipLess"/>, 062) loads without error and the attack and move
        /// clips draw the fallback — idle frame 0 — with the lunge / hop moving the body; the rules are unchanged.</summary>
        [Test]
        public void P17_AC02_TheShippedTwoFrameArtUsesTheFallbacks()
        {
            FxRig rig = FxRig.Start(db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 3);
                b.Hero("sparknut", 5, 4, 2);
                b.Put("clodpup", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(100);
                b.Roll(1, 100);
                return b;
            }, clipLessArt: true);
            SpriteBank bank = rig.App.Services.Sprites;
            Assert.IsNull(bank.LoadError, "the art loads");
            Assert.AreEqual(2, bank.FrameCount("creature_sparknut"), "premise: the shipped two-frame idle");
            Assert.IsFalse(bank.Has("creature_sparknut_attack"), "premise: the clip-less art (shipped art without the DS-33 clips)");
            int hero = rig.Session.World.Hero.Id;
            rig.Press(GameKey.D);
            Assert.AreEqual("attack", rig.Board.CurrentClip(hero));
            rig.Frame(0.05f);
            Assert.IsTrue(SamePixels(bank.Get("creature_sparknut", 0), rig.Board.CreatureSprite(hero)), "attack fallback = idle frame 0");
            Assert.AreEqual(new Vector2Int(-2, 0), rig.Board.LungeOffsetAp(hero), "the P-08 lunge moves the body");
            rig.Settle();
            rig.Frame(1f);
            rig.Press(GameKey.A);
            Assert.AreEqual("run", rig.Board.CurrentClip(hero));
            Assert.IsTrue(SamePixels(bank.Get("creature_sparknut", 0), rig.Board.CreatureSprite(hero)), "run fallback = idle frame 0");
            rig.Settle();
            Assert.AreEqual(0, bank.MissingKeys.Count, "no missing picture");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-17 AC-05 set-up (the eye check is 063's): the "creature_clips" scene holds five sparknut at idle, run, attack,
        /// cast and faint. 073: set up through the tour's own steps (<see cref="ShotTour.PreparePose"/>) — its FinishAll used to end
        /// the held clips, so the CI shot showed five idles (<see cref="ShotPose.HoldsClips"/>).</summary>
        [Test]
        public void P17_AC05_TheCreatureClipsScene()
        {
            GameApp app = AppRig.Boot();
            ShotPose pose = null;
            foreach (ShotPose p in app.Services.ShotPoses)
            {
                if (p.Name == "creature_clips") pose = p;
            }
            Assert.IsNotNull(pose, "the scene is registered");
            Assert.IsTrue(pose.HoldsClips, "the tour keeps the held clips");
            ShotTour.PreparePose(app, pose);
            GameSession s = app.Services.Host.Session;
            var clips = new List<string>();
            foreach (Creature c in s.World.Creatures)
            {
                if (c.Side == Side.Wild) clips.Add(app.Services.Board.CurrentClip(c.Id));
            }
            CollectionAssert.AreEqual(new[] { "idle", "run", "attack", "cast", "faint" }, clips);
            app.ProcessFrame(InputFrame.None, 0.5f);
            clips.Clear();
            foreach (Creature c in s.World.Creatures)
            {
                if (c.Side == Side.Wild) clips.Add(app.Services.Board.CurrentClip(c.Id));
            }
            CollectionAssert.AreEqual(new[] { "idle", "run", "attack", "cast", "faint" }, clips, "held across frames");
        }

        /// <summary>
        /// P-17 AC-05 / 063 AC-2 for every picture (073, review 063 W-1 — the eye check of the CI screenshot is the reviewer's): the
        /// "creature_clips_all" scene draws each of the 17 creature pictures (16 species + 벼락종게 2페이즈) twice — once on its attack
        /// strike frame (attack frame 1) and once on its faint last frame — facing right, held after the tour's set-up
        /// (<see cref="ShotTour.PreparePose"/>) and across frames — and every picture lies inside the 1280×720 board safe area
        /// around the hero (P-60, Z = 2), so the CI shot shows all of them. Holding still changes no rule state.
        /// </summary>
        [Test]
        public void P17_AC05_EveryPictureOnItsStrikeAndFaintFrames()
        {
            GameApp app = AppRig.Boot();
            ShotPose pose = null;
            foreach (ShotPose p in app.Services.ShotPoses)
            {
                if (p.Name == "creature_clips_all") pose = p;
            }
            Assert.IsNotNull(pose, "the scene is registered");
            ShotTour.PreparePose(app, pose);   // the tour's set-up, then frames while it waits for the shot
            GameSession s = app.Services.Host.Session;
            string before = s.Fingerprint();
            for (int i = 0; i < 10; i++) app.ProcessFrame(InputFrame.None, 0.1f);

            SpriteBank bank = app.Services.Sprites;
            BoardView board = app.Services.Board;
            var expected = new List<string>();
            foreach (SpeciesDef sp in AppRig.Db(app).SpeciesList) expected.Add(SpriteKeys.Creature(sp.Id));
            expected.Add(SpriteKeys.CreaturePhase2("bellcrab"));
            Assert.AreEqual(17, expected.Count, "premise: 16 species + the bell crab's phase 2");

            int zoom = CameraRig.ZoomFor(720);
            Rect safe = UiZoom.BoardSafeArea(1280, 720);
            Pos hero = s.World.Hero.Pos;
            var strikes = new List<string>();
            var faints = new List<string>();
            foreach (Creature c in s.World.Creatures)
            {
                if (c.Side != Side.Wild) continue;
                string key = board.ShownPictureKey(c.Id);
                Assert.IsNotNull(key, c.SpeciesId + " #" + c.Id + " is drawn (in sight)");
                string clip = board.CurrentClip(c.Id);
                string clipKey = SpriteKeys.CreatureClip(key, clip);
                Assert.IsTrue(bank.Library.TryGet(clipKey, out PixelSprite picture), "premise: the shipped art has " + clipKey);
                int frame;
                if (clip == "attack")
                {
                    frame = 1;
                    strikes.Add(key);
                }
                else
                {
                    Assert.AreEqual("faint", clip, key + " #" + c.Id + " plays attack or faint");
                    frame = picture.Frames.Count - 1;
                    faints.Add(key);
                }
                Assert.IsTrue(SamePixels(bank.Get(clipKey, frame), board.CreatureSprite(c.Id)), clipKey + " frame " + frame + " is drawn (#" + c.Id + ")");
                Assert.AreEqual(false, board.IsFacingLeft(c.Id), key + " faces right");

                // The picture's screen rectangle (camera on the hero at the safe-area centre) stays in the safe area.
                float half = picture.Width * zoom / 2f;
                float cx = safe.center.x + (c.Pos.X - hero.X) * BoardView.CellPixels * zoom;
                float cy = safe.center.y + (c.Pos.Y - hero.Y) * BoardView.CellPixels * zoom;
                Assert.IsTrue(cx - half >= safe.xMin && cx + half <= safe.xMax && cy - half >= safe.yMin && cy + half <= safe.yMax,
                    key + " " + clip + " at " + c.Pos + " is inside the 1280×720 safe area");
            }
            CollectionAssert.AreEquivalent(expected, strikes, "each picture once on its strike frame");
            CollectionAssert.AreEquivalent(expected, faints, "each picture once on its faint last frame");
            Assert.AreEqual(before, s.Fingerprint(), "holding the clips changed no rule state");
        }

        /// <summary>IC-21l ③: 300 frames of moving only (no new art) create no texture; IC-21l ① particles stay within 96 + 48.</summary>
        [Test]
        public void IC21l_NoTexturePerFrameInASteadyState()
        {
            FxRig rig = FxRig.Start(db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(15, 3);
                b.Hero("sparknut", 5, 2, 2);
                return b;
            });
            for (int i = 0; i < 4; i++)
            {
                rig.Press(GameKey.D);
                rig.Settle(0.016f);
            }
            for (int i = 0; i < 4; i++)
            {
                rig.Press(GameKey.A);
                rig.Settle(0.016f);
            }
            int textures = rig.App.Services.Sprites.TextureCount;
            int frames = 0;
            for (int round = 0; frames < 300; round++)
            {
                rig.Press(round % 8 < 4 ? GameKey.D : GameKey.A, 0.016f);
                frames++;
                for (int i = 0; i < 9 && frames < 300; i++, frames++)
                {
                    rig.Frame(0.016f);
                    Assert.LessOrEqual(rig.Board.Particles.CombatCount, ParticlePool.CombatCap);
                    Assert.LessOrEqual(rig.Board.Particles.AmbientCount, ParticlePool.AmbientCap);
                }
            }
            Assert.AreEqual(textures, rig.App.Services.Sprites.TextureCount, "no texture created by 300 move-only frames");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }
    }
}
