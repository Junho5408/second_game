using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Media;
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

        /// <summary>
        /// CODING_CONVENTION §4 "연출이 규칙을 바꾸지 않음" (review 058 W-3): the same scenario built without the app, the same commands
        /// submitted straight to Core → the same fingerprint as the played session.
        /// </summary>
        private static void AssertRulesUnchanged(GameSession played, Func<ContentDb, ScenarioBuilder> scenario, ContentDb db, params Command[] commands)
        {
            GameSession bare = scenario(db).Build();
            foreach (Command c in commands) bare.Submit(c);
            Assert.AreEqual(bare.Fingerprint(), played.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>P-02 AC-01/02: the hero's step, the allies' follow and a seen wild's move are one 0.10 s move clip (0.05 s fast);
        /// at 0.05 s every mover is half way (±1 ap).</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void P02_AC01_AC02_AllMovesOfAStepAreOneClip(bool fast)
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(11, 5);
                b.Hero("sparknut", 5, 3, 3);
                b.Put("clodpup", 3, Side.Ally, 1, 2);   // distance 3 after the hero's step → follows (R-016 ⑤)
                b.Put("clodpup", 3, Side.Ally, 1, 4);
                b.Put("frostcap", 1, Side.Wild, 10, 3).Ai(WildAiState.Hunting).Next(0.5);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            app.Services.Fx.Fast = fast;
            float len = fast ? 0.05f : 0.10f;
            var clips = new List<Clip>();
            app.Services.Player.ClipStarted += c => clips.Add(c);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            List<CreatureMovedEvent> moved = Moves(s.LastResult);
            var movers = new HashSet<int>();
            foreach (CreatureMovedEvent m in moved) movers.Add(m.Id);
            Assert.AreEqual(4, moved.Count, "premise: hero + 2 allies + the wild moved");
            Assert.AreEqual(4, movers.Count, "premise: each once");
            foreach (int id in movers) Assert.IsTrue(app.Services.Board.IsCreatureShown(id), "premise: creature " + id + " is shown");
            int moveClips = 0;
            foreach (Clip c in clips)
                if (c.Kind == "move") moveClips++;
            Assert.AreEqual(1, moveClips, "one move clip");
            Assert.AreEqual("move", app.Services.Player.Current?.Kind);
            Assert.AreEqual(len, app.Services.Player.ClipLength, 1e-4f);

            app.ProcessFrame(InputFrame.None, len / 2f);
            foreach (CreatureMovedEvent m in moved)
            {
                Vector2 at = app.Services.Board.SpriteCenter(m.Id);
                Vector3 from = BoardView.CellCenter(m.From), to = BoardView.CellCenter(m.To);
                Assert.AreEqual((from.x + to.x) / 2f, at.x, Ap, "creature " + m.Id + " half way (x)");
                Assert.AreEqual((from.y + to.y) / 2f, at.y, Ap, "creature " + m.Id + " half way (y)");
            }
            app.ProcessFrame(InputFrame.None, len / 2f + 0.001f);
            Assert.IsFalse(app.IsPlaying, "the clip ended");
            AssertRulesUnchanged(s, Scenario, AppRig.Db(app), Command.Move(Dir.E, true));
        }

        /// <summary>P-02 AC-03: a hasted wild that moves twice in one step gives two move clips of 0.10 s, one after the other.</summary>
        [Test]
        public void P02_AC03_ASecondMoveOfTheSameCreatureIsANewClip()
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(13, 3);
                b.Hero("sparknut", 5, 1, 2);
                b.Put("clodpup", 1, Side.Wild, 8, 2).Ai(WildAiState.Hunting).Status("hasted", 10).Next(0.25);   // in sight (d 7)
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            var starts = new List<(string kind, float seconds, int frame)>();
            int frame = 0;
            app.Services.Player.ClipStarted += c => starts.Add((c.Kind, c.Seconds, frame));
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            int wildMoves = 0, wildId = 0;
            foreach (CreatureMovedEvent m in Moves(s.LastResult))
            {
                if (m.Id == s.World.Hero.Id) continue;
                wildId = m.Id;
                wildMoves++;
            }
            Assert.AreEqual(2, wildMoves, "premise: the hasted wild moved twice in the step");
            for (frame = 1; frame <= 40 && app.IsPlaying; frame++) app.ProcessFrame(InputFrame.None, 0.01f);
            var moves = starts.FindAll(x => x.kind == "move");
            Assert.AreEqual(2, moves.Count, "two move clips");
            Assert.AreEqual(0.10f, moves[0].seconds, 1e-4f);
            Assert.AreEqual(0.10f, moves[1].seconds, 1e-4f);
            Assert.GreaterOrEqual(moves[1].frame - moves[0].frame, 10, "the second starts when the first ended (0.10 s later)");
            Assert.LessOrEqual(moves[1].frame - moves[0].frame, 11);
            AssertRulesUnchanged(s, Scenario, AppRig.Db(app), Command.Wait());
        }

        /// <summary>P-02 AC-05: a step with only a burn tick HpChanged is not blocking (0 s Busy); its number shows for 1.0 s after.</summary>
        [Test]
        public void P02_AC05_ABurnTickIsAZeroSecondOverlay()
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 5, 2, 2).Status("burn", 3);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            BoardView board = app.Services.Board;
            int shown = board.NumbersShown;
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            bool burn = false;
            foreach (GameEvent e in s.LastResult.Events)
            {
                if (e is HpChangedEvent h && h.Delta < 0) burn = true;
                Assert.IsFalse(e is CreatureMovedEvent || e is AttackResolvedEvent, "premise: nothing else blocking (" + e.Kind + ")");
            }
            Assert.IsTrue(burn, "premise: the burn ticked");
            Assert.IsFalse(app.IsPlaying, "0 s Busy: input ready on the same frame");
            // 060 rewrite: the accepted wait also shows the hero's "..." (P-13), so two texts — the burn number is one of them.
            Assert.AreEqual(shown + 2, board.NumbersShown, "the wait dots and the burn number appeared");
            bool burnNumber = false;
            foreach (FloatingText t in board.Text.Items)
            {
                if (t.Text != "..." && t.Color.Equals(FxColors.Burn)) burnNumber = true;
            }
            Assert.IsTrue(burnNumber, "the burn number (#FF9A3C, P-13)");
            app.ProcessFrame(InputFrame.None, 0.98f);
            Assert.Greater(board.FloatingNumberCount, 0, "still shown at 0.98 s");
            app.ProcessFrame(InputFrame.None, 0.04f);
            Assert.AreEqual(0, board.FloatingNumberCount, "gone after 1.0 s");
            AssertRulesUnchanged(s, Scenario, AppRig.Db(app), Command.Wait());
        }

        private static ScenarioBuilder Duel(ContentDb db, int wildHp, int wildX)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 4, 2);
            PutSpec w = b.Put("clodpup", 1, Side.Wild, wildX, 2).Ai(WildAiState.Hunting).Next(100);
            if (wildHp > 0) w.Hp(wildHp);
            else w.Stats(200, null, null, null);
            b.Roll(1, 100, 1, 100, 1, 100);
            return b;
        }

        /// <summary>P-03 AC-02: a key pressed during the attack clip does not bring the damage number forward — it appears on the
        /// frame the clip time first reaches the 0.10 s impact.</summary>
        [Test]
        public void P03_AC02_TheNumberWaitsForTheImpact()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Duel(AppRig.Db(app), 0, 5));
            BoardView board = app.Services.Board;
            int shown = board.NumbersShown;
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            Assert.AreEqual("melee", app.Services.Player.Current?.Kind, "premise: the attack clip");
            app.ProcessFrame(InputFrame.None, 0.05f);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);   // a key during the clip (buffered)
            Assert.AreEqual(shown, board.NumbersShown, "no number at the key press");
            app.ProcessFrame(InputFrame.None, 0.04f);
            Assert.AreEqual(shown, board.NumbersShown, "none at 0.09 s");
            Assert.AreEqual("melee", app.Services.Player.Current?.Kind);
            app.ProcessFrame(InputFrame.None, 0.01f);
            Assert.AreEqual(shown + 1, board.NumbersShown, "the number at 0.10 s");
            Assert.AreEqual(new Pos(5, 2), board.LastNumberCell, "on the target's cell");
            // Review 058 W-1r: play out (the buffered D attacks again) and compare with the same commands straight to Core.
            for (int i = 0; i < 200 && (app.IsPlaying || app.Services.Router.Buffer.HasValue); i++) app.ProcessFrame(InputFrame.None, 0.05f);
            AssertRulesUnchanged(s, db => Duel(db, 0, 5), AppRig.Db(app), Command.Move(Dir.E, true), Command.Move(Dir.E, true));
        }

        /// <summary>P-03 AC-04 (F-027 AC-05 for an attack clip): the bag key ends the playback on that frame (Busy false) and the
        /// board equals the rules state.</summary>
        [Test]
        public void P03_AC04_TheBagKeyDuringAnAttackFinishesItAndTheBoardIsTheState()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Duel(AppRig.Db(app), 0, 5));
            int shown = app.Services.Board.NumbersShown;
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            app.ProcessFrame(InputFrame.None, 0.05f);
            Assert.AreEqual("melee", app.Services.Player.Current?.Kind, "premise: in the attack clip");
            app.ProcessFrame(InputFrame.Key(GameKey.I), 0f);
            Assert.IsFalse(app.IsPlaying, "Busy false on that frame");
            Assert.IsTrue(app.Services.Windows.Get(WindowId.Bag).IsOpen, "the bag opened");
            foreach (Creature c in s.World.Creatures)
            {
                if (!app.Services.Board.IsCreatureShown(c.Id)) continue;
                Vector3 cell = BoardView.CellCenter(c.Pos);
                Vector3 at = app.Services.Board.CreaturePosition(c.Id).Value;
                Assert.AreEqual(cell.x, at.x, 1e-4f, "creature " + c.Id + " drawn on its rules cell (x)");
                Assert.AreEqual(cell.y, at.y, 1e-4f, "creature " + c.Id + " drawn on its rules cell (y)");
            }
            Assert.AreEqual(shown + 1, app.Services.Board.NumbersShown, "the hit was played out (its number shown) when the playback ended");
            AssertRulesUnchanged(s, db => Duel(db, 0, 5), AppRig.Db(app), Command.Move(Dir.E, true));
        }

        /// <summary>P-02 AC-06: a creature without a run animation is 1 ap up at progress 0.5, not raised at 0.1 and 0.9.</summary>
        [Test]
        public void P02_AC06_TheHop()
        {
            GameApp app = ShippedArt.BootClipLess();   // a creature without a run picture, whatever the shipped art has (063)
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 5, 1, 2);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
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
            app.ProcessFrame(InputFrame.None, 0.5f);
            AssertRulesUnchanged(s, Scenario, AppRig.Db(app), Command.Move(Dir.E, true));
        }

        /// <summary>P-02 AC-04: hero move → wild attack → other wild move plays as move, melee, move (in event order).</summary>
        [Test]
        public void P02_AC04_ClipsFollowTheEventOrder()
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(11, 3);
                b.Hero("sparknut", 5, 2, 2);
                b.Put("clodpup", 1, Side.Wild, 4, 2).Ai(WildAiState.Hunting).Next(0.5);
                b.Put("frostcap", 1, Side.Wild, 10, 2).Ai(WildAiState.Hunting).Next(0.75);
                b.Roll(1, 100, 1, 100, 1, 100, 1, 100);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            var kinds = new List<string>();
            // 060 rewrite: an attack clip's kind follows the move shape (melee, bolt, …) — any combat clip counts as "attack".
            app.Services.Player.ClipStarted += c =>
            {
                if (c.Kind == "move") kinds.Add(c.Kind);
                else if (ClipPlanner.IsCombat(c.Kind)) kinds.Add("attack");
            };
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos, "premise: the hero moved");
            for (int i = 0; i < 100 && app.IsPlaying; i++) app.ProcessFrame(InputFrame.None, 0.01f);
            Assert.AreEqual(new[] { "move", "attack", "move" }, kinds.ToArray(), "move, attack, move — in order");
            AssertRulesUnchanged(s, Scenario, AppRig.Db(app), Command.Move(Dir.E, true));   // review 058 W-1r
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
            string before = s.Fingerprint();
            int rejects = app.Services.Sound.PlayCount("sfx_reject");
            int bumps = app.Services.Board.BumpsStarted;
            app.ProcessFrame(InputFrame.Key(GameKey.Alpha3), 0f);
            app.ProcessFrame(InputFrame.None, 0.2f);
            Assert.AreEqual(rejects + 1, app.Services.Sound.PlayCount("sfx_reject"), "one reject sound");
            Assert.AreEqual(bumps, app.Services.Board.BumpsStarted, "no bump");
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            Assert.AreEqual(before, s.Fingerprint(), "review 058 W-1r: the rejected skill and its playback changed no rule state");
        }

        /// <summary>P-05 AC-01: a step west faces left from the clip's first frame; walking north keeps it.</summary>
        [Test]
        public void P05_AC01_FacingFollowsHorizontalMovesOnly()
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 4);
                b.Hero("sparknut", 5, 3, 3);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            int id = s.World.Hero.Id;
            Assert.AreEqual(false, app.Services.Board.IsFacingLeft(id), "the party starts facing right");
            app.ProcessFrame(InputFrame.Key(GameKey.A), 0f);
            Assert.IsTrue(app.IsPlaying);
            Assert.AreEqual(true, app.Services.Board.IsFlipped(id), "flipped on the first frame of the clip");
            app.ProcessFrame(InputFrame.None, 0.2f);
            app.ProcessFrame(InputFrame.Key(GameKey.W), 0f);
            app.ProcessFrame(InputFrame.None, 0.2f);
            Assert.AreEqual(true, app.Services.Board.IsFlipped(id), "north keeps the facing");
            AssertRulesUnchanged(s, Scenario, AppRig.Db(app), Command.Move(Dir.W, true), Command.Move(Dir.N, true));
        }

        /// <summary>P-05 AC-02: hero (5,5) attacks a wild at (6,4) → faces right on the attack clip's first frame.</summary>
        [Test]
        public void P05_AC02_AttackFacesTheTarget()
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 7);
                b.Hero("sparknut", 5, 5, 5);
                b.Put("clodpup", 1, Side.Wild, 6, 4).Stats(200, null, null, null).Ai(WildAiState.Hunting).Next(100);
                b.Roll(1, 100, 1, 100);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            int id = s.World.Hero.Id;
            app.Services.Board.SetFacing(id, true);
            app.ProcessFrame(InputFrame.Key(GameKey.Num9), 0f);   // the attack clip begins on this frame (clip time 0)
            Assert.AreEqual("melee", app.Services.Player.Current?.Kind, "premise: the attack clip");
            Assert.AreEqual(0f, app.Services.Player.ClipTime, 1e-5f, "its first frame");
            Assert.AreEqual(false, app.Services.Board.IsFacingLeft(id), "facing right on the first frame");
            Assert.AreEqual(false, app.Services.Board.IsFlipped(id));
            app.ProcessFrame(InputFrame.None, 0.5f);
            AssertRulesUnchanged(s, Scenario, AppRig.Db(app), Command.Move(Dir.NE, true));
        }

        /// <summary>Review 058 R-6 (P-05 with a killing blow): the hero kills a wild to its west — it turns left on the first frame,
        /// the lunge goes west and the damage number appears on the wild's cell (the post-step World no longer has the wild).</summary>
        [Test]
        public void R6_AKillingBlowFacesLungesAndNumbersAtTheTarget()
        {
            GameApp app = ShippedArt.BootClipLess();   // the no-attack-picture lunge curve, whatever the shipped art has (063)
            GameSession s = AppRig.Attach(app, Duel(AppRig.Db(app), 1, 3));
            int id = s.World.Hero.Id;
            BoardView board = app.Services.Board;
            Assert.AreEqual(false, board.IsFacingLeft(id), "premise: the hero faces right");
            app.ProcessFrame(InputFrame.Key(GameKey.A), 0f);
            Assert.AreEqual(1, s.World.Creatures.Count, "premise: the wild fell in this step (only the hero is left)");
            Assert.AreEqual("melee", app.Services.Player.Current?.Kind, "premise: the attack clip");
            Assert.AreEqual(true, board.IsFacingLeft(id), "faces the target (west)");
            // 060 rewrite (P-08 AC-02 curve): at 0.05 s the attacker is pulled back 2 ap (east), at the 0.10 s impact 5 ap west.
            app.ProcessFrame(InputFrame.None, 0.05f);
            Vector3 drawn = board.CreaturePosition(id).Value;
            Vector2 rest = board.SpriteCenter(id);
            Assert.Greater(drawn.x, rest.x + 1e-4f, "pulled back away from the target first");
            app.ProcessFrame(InputFrame.None, 0.05f);
            drawn = board.CreaturePosition(id).Value;
            Assert.Less(drawn.x, rest.x - 1e-4f, "the lunge points west");
            Assert.AreEqual(new Pos(3, 2), board.LastNumberCell, "the number on the target's cell");
            app.ProcessFrame(InputFrame.None, 1f);
            AssertRulesUnchanged(s, db => Duel(db, 1, 3), AppRig.Db(app), Command.Move(Dir.W, true));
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
            GameSession s = AppRig.Attach(app, b);
            string before = s.Fingerprint();
            app.ProcessFrame(InputFrame.None, 0.1f);
            Assert.IsTrue(app.Services.Board.IsCreatureShown(boss.Id), "premise: the boss is shown");
            app.Services.Board.SetFacing(boss.Id, true);
            Assert.AreEqual(true, app.Services.Board.IsFacingLeft(boss.Id));
            Assert.AreEqual(false, app.Services.Board.IsFlipped(boss.Id), "not flipped");
            Assert.AreEqual(before, s.Fingerprint(), "review 058 W-1r: facing changed no rule state");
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
            string before = s.Fingerprint();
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
            Assert.AreEqual(before, s.Fingerprint(), "review 058 W-1r: the start facing changed no rule state");
        }

        private static GameSession IdleRoom(GameApp app, int creatures)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(11, 5);
            b.Hero("sparknut", 5, 1, 1);
            for (int i = 1; i < creatures; i++) b.Put("clodpup", 1, Side.Wild, 2 + i, 3).Ai(WildAiState.Sleeping).Next(100);
            return AppRig.Attach(app, b);
        }

        /// <summary>
        /// The shipped art with the P-06 <b>default idle</b> (073, review 063): every creature picture loses its "fps" and "seq"
        /// (two frames → steps [0, 0, 0, 1] at 2 fps, IC-20a), and the DS-33 clip ids are dropped as in <see cref="ShippedArt.ClipLess"/>.
        /// The shipped 063 idles have their own fps and seq (P-17 table), so P-06's default-idle ACs need this art whatever the data has.
        /// </summary>
        private static PixelArtLibrary DefaultIdleArt(ContentDb db)
        {
            var pictures = new HashSet<string>(StringComparer.Ordinal);
            foreach (SpeciesDef sp in db.SpeciesList)
            {
                pictures.Add(SpriteKeys.Creature(sp.Id));
                pictures.Add(SpriteKeys.CreaturePhase2(sp.Id));
            }
            var drop = new HashSet<string>(StringComparer.Ordinal);
            foreach (MediaSet set in MediaValidator.Sets(db))
            {
                foreach (string id in set.Ids) drop.Add(id);
            }
            var files = new List<KeyValuePair<string, string>>();
            foreach (string name in SpriteBank.ArtFiles)
            {
                var asset = Resources.Load<TextAsset>(SpriteBank.ResourcesFolder + name);
                if (asset == null) continue;
                JsonValue root = JsonReader.Parse(asset.text);
                var members = new List<KeyValuePair<string, JsonValue>>();
                foreach (KeyValuePair<string, JsonValue> m in root.Members)
                {
                    if (m.Key != "sprites")
                    {
                        members.Add(m);
                        continue;
                    }
                    var kept = new List<JsonValue>();
                    foreach (JsonValue sprite in m.Value.Items)
                    {
                        string id = sprite["id"].AsString;
                        if (drop.Contains(id)) continue;
                        if (!pictures.Contains(id))
                        {
                            kept.Add(sprite);
                            continue;
                        }
                        var fields = new List<KeyValuePair<string, JsonValue>>();
                        foreach (KeyValuePair<string, JsonValue> f in sprite.Members)
                        {
                            if (f.Key != "fps" && f.Key != "seq") fields.Add(f);
                        }
                        kept.Add(JsonValue.MakeObject(fields));
                    }
                    members.Add(new KeyValuePair<string, JsonValue>(m.Key, JsonValue.MakeArray(kept)));
                }
                files.Add(new KeyValuePair<string, string>(name + ".json", JsonWriter.Write(JsonValue.MakeObject(members))));
            }
            return PixelArtLibrary.ParseNamed(files);
        }

        /// <summary>An app booted (boot fade settled) with <see cref="DefaultIdleArt"/>.</summary>
        private static GameApp BootDefaultIdle()
        {
            GameApp probe = AppRig.Boot();
            PixelArtLibrary art = DefaultIdleArt(AppRig.Db(probe));
            GameApp.Shutdown();
            AppOptions options = AppOptions.ForTests();
            options.Art = art;
            GameApp app = GameApp.Boot(options);
            AppRig.Settle(app);
            return app;
        }

        /// <summary>P-06 AC-01 + AC-02: ids 1 and 2 never change idle frame on the same frame over 4 s (240 frames at 60 fps), and
        /// frame 1 is shown 0.5 s (±1 frame) of each 2.0 s cycle. Both ACs are about the default idle: 073 runs the test on
        /// <see cref="DefaultIdleArt"/> with a premise that both pictures are two frames without fps/seq (cycle 2.0 s).</summary>
        [Test]
        public void P06_AC01_AC02_IdleClocksAreOutOfPhase()
        {
            GameApp app = BootDefaultIdle();
            GameSession s = IdleRoom(app, 2);
            string before = s.Fingerprint();
            var ids = new List<int>();
            foreach (Creature c in s.World.Creatures) ids.Add(c.Id);
            Assert.AreEqual(2, ids.Count);
            BoardView board = app.Services.Board;
            app.ProcessFrame(InputFrame.None, 0f);
            foreach (int id in ids)
            {
                string key = board.ShownPictureKey(id);
                Assert.IsNotNull(key, "premise: #" + id + " is shown");
                Assert.IsTrue(app.Services.Sprites.Library.TryGet(key, out PixelSprite idle), "premise: " + key + " has a picture");
                Assert.AreEqual(2, idle.Frames.Count, "premise: " + key + " has two frames");
                Assert.AreEqual(0, idle.Fps, "premise: " + key + " has no fps (default 2)");
                Assert.IsNull(idle.Sequence, "premise: " + key + " has no seq (default [0, 0, 0, 1])");
                Assert.AreEqual(2.0f, board.IdleCycle(id), 1e-4f, "premise: the default idle cycle (#" + id + ")");
            }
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
            Assert.AreEqual(before, s.Fingerprint(), "review 058 W-1r: 4 s of idle frames changed no rule state");
        }

        /// <summary>P-06 AC-03: with 8 creatures (ids 1–8) no frame changes 4 or more idle frames at once.</summary>
        [Test]
        public void P06_AC03_NoFourChangeTogether()
        {
            GameApp app = AppRig.Boot();
            GameSession s = IdleRoom(app, 8);
            string before = s.Fingerprint();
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
            Assert.AreEqual(before, s.Fingerprint(), "review 058 W-1r: 4 s of idle frames changed no rule state");
        }
    }
}
