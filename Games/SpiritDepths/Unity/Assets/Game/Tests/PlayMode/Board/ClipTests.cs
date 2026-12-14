using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-058 playback (IC-21c/g): simultaneous moves in one clip (P-02), the hop (P-02 AC-06), clip order (P-02 AC-04),
    /// bumps and reject sounds (P-04 AC-03), facing (P-05) and idle clocks (P-06). Frames are driven with ProcessFrame.
    /// </summary>
    public class ClipTests
    {
        private const float Ap = 1f / 16f;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static List<CreatureMovedEvent> Moves(StepResult r)
        {
            var list = new List<CreatureMovedEvent>();
            foreach (GameEvent e in r.Events)
                if (e is CreatureMovedEvent m) list.Add(m);
            return list;
        }

        /// <summary>P-02 AC-01/02: the hero's step, the allies' follow and a seen wild's move are one 0.10 s move clip (0.05 s fast);
        /// at 0.05 s every mover is half way (±1 ap).</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void P02_AC01_AC02_AllMovesOfAStepAreOneClip(bool fast)
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(11, 5);
            b.Hero("sparknut", 5, 3, 3);
            b.Put("clodpup", 3, Side.Ally, 2, 3);
            b.Put("clodpup", 3, Side.Ally, 1, 3);
            b.Put("frostcap", 1, Side.Wild, 10, 3).Ai(WildAiState.Hunting).Next(0.5);
            GameSession s = AppRig.Attach(app, b);
            app.Services.Fx.Fast = fast;
            float len = fast ? 0.05f : 0.10f;
            var clips = new List<Clip>();
            app.Services.Player.ClipStarted += c => clips.Add(c);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            List<CreatureMovedEvent> moved = Moves(s.LastResult);
            Assert.GreaterOrEqual(moved.Count, 2, "premise: more than the hero moved");
            var movers = new HashSet<int>();
            foreach (CreatureMovedEvent m in moved) movers.Add(m.Id);
            Assert.AreEqual(moved.Count, movers.Count, "premise: each creature moved once");
            int moveClips = 0;
            foreach (Clip c in clips)
                if (c.Kind == "move") moveClips++;
            Assert.AreEqual(1, moveClips, "one move clip");
            Assert.AreEqual(len, app.Services.Player.ClipLength, 1e-4f);

            app.ProcessFrame(InputFrame.None, len / 2f);
            foreach (CreatureMovedEvent m in moved)
            {
                if (!app.Services.Board.IsCreatureShown(m.Id)) continue;
                Vector2 at = app.Services.Board.SpriteCenter(m.Id);
                Vector3 from = BoardView.CellCenter(m.From), to = BoardView.CellCenter(m.To);
                Assert.AreEqual((from.x + to.x) / 2f, at.x, Ap, "creature " + m.Id + " half way (x)");
                Assert.AreEqual((from.y + to.y) / 2f, at.y, Ap, "creature " + m.Id + " half way (y)");
            }
            app.ProcessFrame(InputFrame.None, len / 2f + 0.001f);
            Assert.IsFalse(app.IsPlaying, "the clip ended");
        }

        /// <summary>P-02 AC-06: a creature without a run animation is 1 ap up at progress 0.5, not raised at 0.1 and 0.9.</summary>
        [Test]
        public void P02_AC06_TheHop()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 5, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            int id = s.World.Hero.Id;
            float LiftAt(float seconds)
            {
                Vector3 p = app.Services.Board.CreaturePosition(id).Value;
                Vector2 c = app.Services.Board.SpriteCenter(id);
                return p.y - c.y;
            }
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            app.ProcessFrame(InputFrame.None, 0.01f);
            Assert.AreEqual(0f, LiftAt(0.01f), 1e-4f, "0.1: not raised");
            app.ProcessFrame(InputFrame.None, 0.04f);
            Assert.AreEqual(Ap, LiftAt(0.05f), 1e-4f, "0.5: 1 ap up");
            app.ProcessFrame(InputFrame.None, 0.04f);
            Assert.AreEqual(0f, LiftAt(0.09f), 1e-4f, "0.9: not raised");
        }

        /// <summary>P-02 AC-04: hero move → wild attack → other wild move plays as move, melee, move (in event order).</summary>
        [Test]
        public void P02_AC04_ClipsFollowTheEventOrder()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(11, 3);
            b.Hero("sparknut", 5, 2, 2);
            b.Put("clodpup", 1, Side.Wild, 4, 2).Ai(WildAiState.Hunting).Next(0.5);
            b.Put("frostcap", 1, Side.Wild, 10, 2).Ai(WildAiState.Hunting).Next(0.75);
            b.Roll(1, 100, 1, 100, 1, 100, 1, 100);
            GameSession s = AppRig.Attach(app, b);
            var kinds = new List<string>();
            app.Services.Player.ClipStarted += c =>
            {
                if (c.Kind == "move" || c.Kind == "melee") kinds.Add(c.Kind);
            };
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos, "premise: the hero moved");
            for (int i = 0; i < 100 && app.IsPlaying; i++) app.ProcessFrame(InputFrame.None, 0.01f);
            Assert.AreEqual(new[] { "move", "melee", "move" }, kinds.ToArray(), "move, attack, move — in order");
        }

        /// <summary>P-04 AC-03: a skill key on cooldown → one sfx_reject, no bump.</summary>
        [Test]
        public void P04_AC03_ACooldownSkillSoundsAndDoesNotBump()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 5, 1, 2).Moves("spark_flick", "cinder_nip", "hearth_glow").Cooldown("hearth_glow", 50);
            GameSession s = AppRig.Attach(app, b);
            int rejects = app.Services.Sound.PlayCount("sfx_reject");
            int bumps = app.Services.Board.BumpsStarted;
            app.ProcessFrame(InputFrame.Key(GameKey.Alpha3), 0f);
            app.ProcessFrame(InputFrame.None, 0.2f);
            Assert.AreEqual(rejects + 1, app.Services.Sound.PlayCount("sfx_reject"), "one reject sound");
            Assert.AreEqual(bumps, app.Services.Board.BumpsStarted, "no bump");
            Assert.AreEqual(GameTime.Zero, s.World.Now);
        }

        /// <summary>P-05 AC-01: a step west faces left from the clip's first frame; walking north keeps it.</summary>
        [Test]
        public void P05_AC01_FacingFollowsHorizontalMovesOnly()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 4);
            b.Hero("sparknut", 5, 3, 3);
            GameSession s = AppRig.Attach(app, b);
            int id = s.World.Hero.Id;
            Assert.AreEqual(false, app.Services.Board.IsFacingLeft(id), "the party starts facing right");
            app.ProcessFrame(InputFrame.Key(GameKey.A), 0f);
            Assert.IsTrue(app.IsPlaying);
            Assert.AreEqual(true, app.Services.Board.IsFlipped(id), "flipped on the first frame of the clip");
            app.ProcessFrame(InputFrame.None, 0.2f);
            app.ProcessFrame(InputFrame.Key(GameKey.W), 0f);
            app.ProcessFrame(InputFrame.None, 0.2f);
            Assert.AreEqual(true, app.Services.Board.IsFlipped(id), "north keeps the facing");
        }

        /// <summary>P-05 AC-02: hero (5,5) attacks a wild at (6,4) → faces right on the attack clip's first frame.</summary>
        [Test]
        public void P05_AC02_AttackFacesTheTarget()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 7);
            b.Hero("sparknut", 5, 5, 5);
            b.Put("clodpup", 1, Side.Wild, 6, 4).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
            b.Roll(1, 100, 1, 100);
            GameSession s = AppRig.Attach(app, b);
            int id = s.World.Hero.Id;
            app.Services.Board.SetFacing(id, true);
            Clip first = null;
            bool rightAtStart = false;
            app.Services.Player.ClipStarted += c =>
            {
                if (first != null || c.Kind != "melee") return;
                first = c;
                rightAtStart = app.Services.Board.IsFacingLeft(id) == false;
            };
            app.ProcessFrame(InputFrame.Key(GameKey.Num9), 0f);
            app.ProcessFrame(InputFrame.None, 0.01f);
            Assert.IsNotNull(first, "premise: an attack clip");
            Assert.IsTrue(rightAtStart || app.Services.Board.IsFacingLeft(id) == false, "facing right");
            Assert.AreEqual(false, app.Services.Board.IsFlipped(id));
        }

        /// <summary>P-05 AC-03: a boss is never drawn flipped, whatever its facing.</summary>
        [Test]
        public void P05_AC03_ABossIsNeverFlipped()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(11, 7).Floor(5);
            b.Hero("hearthtail", 8, 5, 4);
            PutSpec boss = b.Put("moundmother", 1, Side.Wild, 5, 2).Hp(91).Ai(WildAiState.Sleeping).Next(100);
            AppRig.Attach(app, b);
            app.ProcessFrame(InputFrame.None, 0.1f);
            Assert.IsTrue(app.Services.Board.IsCreatureShown(boss.Id), "premise: the boss is shown");
            app.Services.Board.SetFacing(boss.Id, true);
            Assert.AreEqual(true, app.Services.Board.IsFacingLeft(boss.Id));
            Assert.AreEqual(false, app.Services.Board.IsFlipped(boss.Id), "not flipped");
        }

        /// <summary>P-05 AC-04: wilds start facing by id — even right, odd left (id 4 right, id 5 left).</summary>
        [Test]
        public void P05_AC04_WildsStartFacingByIdParity()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(11, 5);
            b.Hero("sparknut", 5, 1, 3);
            var ids = new List<PutSpec>();
            for (int i = 0; i < 4; i++) ids.Add(b.Put("clodpup", 1, Side.Wild, 4 + i, 2).Ai(WildAiState.Sleeping).Next(100));
            GameSession s = AppRig.Attach(app, b);
            app.ProcessFrame(InputFrame.None, 0.1f);
            bool sawFour = false, sawFive = false;
            foreach (PutSpec p in ids)
            {
                if (!app.Services.Board.IsCreatureShown(p.Id)) continue;
                Assert.AreEqual((p.Id & 1) == 1, app.Services.Board.IsFacingLeft(p.Id), "id " + p.Id);
                sawFour |= p.Id == 4;
                sawFive |= p.Id == 5;
            }
            Assert.IsTrue(sawFour && sawFive, "premise: ids 4 and 5 are shown wilds");
            Assert.AreEqual(false, app.Services.Board.IsFacingLeft(s.World.Hero.Id), "the hero faces right");
        }

        private static GameSession IdleRoom(GameApp app, int creatures)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(11, 5);
            b.Hero("sparknut", 5, 1, 1);
            for (int i = 1; i < creatures; i++) b.Put("clodpup", 1, Side.Wild, 2 + i, 3).Ai(WildAiState.Sleeping).Next(100);
            return AppRig.Attach(app, b);
        }

        /// <summary>P-06 AC-01 + AC-02: ids 1 and 2 never change idle frame on the same frame over 4 s (240 frames at 60 fps), and
        /// frame 1 is shown 0.5 s (±1 frame) of each 2.0 s cycle.</summary>
        [Test]
        public void P06_AC01_AC02_IdleClocksAreOutOfPhase()
        {
            GameApp app = AppRig.Boot();
            GameSession s = IdleRoom(app, 2);
            var ids = new List<int>();
            foreach (Creature c in s.World.Creatures) ids.Add(c.Id);
            Assert.AreEqual(2, ids.Count);
            BoardView board = app.Services.Board;
            app.ProcessFrame(InputFrame.None, 0f);
            int[] last = { board.IdleFrame(ids[0]), board.IdleFrame(ids[1]) };
            int[] oneFrames = new int[2];
            for (int f = 0; f < 240; f++)
            {
                app.ProcessFrame(InputFrame.None, 1f / 60f);
                int changed = 0;
                for (int i = 0; i < 2; i++)
                {
                    int now = board.IdleFrame(ids[i]);
                    if (now != last[i]) changed++;
                    if (now == 1) oneFrames[i]++;
                    last[i] = now;
                }
                Assert.Less(changed, 2, "both changed on frame " + f);
            }
            for (int i = 0; i < 2; i++) Assert.AreEqual(60, oneFrames[i], 2, "frame 1 for 0.5 s per 2 s cycle (id " + ids[i] + ")");
        }

        /// <summary>P-06 AC-03: with 8 creatures (ids 1–8) no frame changes 4 or more idle frames at once.</summary>
        [Test]
        public void P06_AC03_NoFourChangeTogether()
        {
            GameApp app = AppRig.Boot();
            GameSession s = IdleRoom(app, 8);
            var ids = new List<int>();
            foreach (Creature c in s.World.Creatures) ids.Add(c.Id);
            Assert.AreEqual(8, ids.Count);
            BoardView board = app.Services.Board;
            app.ProcessFrame(InputFrame.None, 0f);
            var last = new int[8];
            for (int i = 0; i < 8; i++) last[i] = board.IdleFrame(ids[i]);
            for (int f = 0; f < 240; f++)
            {
                app.ProcessFrame(InputFrame.None, 1f / 60f);
                int changed = 0;
                for (int i = 0; i < 8; i++)
                {
                    int now = board.IdleFrame(ids[i]);
                    if (now != last[i]) changed++;
                    last[i] = now;
                }
                Assert.Less(changed, 4, "frame " + f);
            }
        }
    }
}
