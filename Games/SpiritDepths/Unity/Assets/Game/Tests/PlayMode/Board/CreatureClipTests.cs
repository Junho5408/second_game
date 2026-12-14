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
        private static PixelArtLibrary Art() => PixelArtLibrary.Parse(
            "{\"version\": 1, \"palette\": {\".\": null, \"a\": \"#FF0000\", \"b\": \"#00FF00\", \"c\": \"#0000FF\", \"d\": \"#FFFF00\"}, \"sprites\": [" +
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

        private Stage Build(ScenarioBuilder b, bool fast = false)
        {
            _root = new GameObject("clip-test");
            _bank = new SpriteBank(Art());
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

        /// <summary>P-17 AC-02: the shipped creatures.json (two idle frames, no clips) loads without error and the attack and move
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
            });
            SpriteBank bank = rig.App.Services.Sprites;
            Assert.IsNull(bank.LoadError, "the art loads");
            Assert.AreEqual(2, bank.FrameCount("creature_sparknut"), "premise: the shipped two-frame idle");
            Assert.IsFalse(bank.Has("creature_sparknut_attack"), "premise: no attack clip yet (063)");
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
        /// cast and faint.</summary>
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
            pose.Prepare(app);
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
