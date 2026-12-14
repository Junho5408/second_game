using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;
using CursorMode = SpiritDepths.Runtime.UI.CursorMode;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-059 Runtime input rules (IC-21d/g, IC-21m 059 row): F-028 click rules (AC-19), the attack target with Tab / Q /
    /// the board marker and the aim / F4 preferred target (AC-21), resume (AC-22, review 057 N-8), the stairs hint (AC-23, AC-26),
    /// the icebound-ally line (F-027 AC-10 (c), AC-11), NextTarget at once (review 057 N-2), the Tab camera (P-57 AC-02), and
    /// the key placeholders (W-9). Per review 057 N-3 these assert the underlying state (Router.Target, Router.Resume, Notices,
    /// CameraRig.Looking, BoardView.TargetMarkerId) — the tags themselves are 067's. Every test that plays commands ends with the
    /// CODING_CONVENTION §4 rules-unchanged check.
    /// </summary>
    public class InputRuleRuntimeTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static Command MapClick(Pos cell, World w) =>
            InputMapper.Resolve(RawInput.OfClick(cell), new MapContext { World = w, Keys = KeyMap.Default() });

        /// <summary>Same scenario straight to Core with the same commands → same fingerprint (CODING_CONVENTION §4).</summary>
        private static void AssertRulesUnchanged(GameSession played, ScenarioBuilder bare, params Command[] commands)
        {
            GameSession core = bare.Build();
            foreach (Command c in commands)
            {
                core.Submit(c);
                if (core.State == SessionState.AutoActive) core.RunAuto();
            }
            Assert.AreEqual(core.Fingerprint(), played.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>Frames until the playback, the buffer and any automatic action are over.</summary>
        private static void Drive(GameApp app, float dt = 0.05f, int max = 2000)
        {
            GameSession s = app.Services.Host?.Session;
            for (int i = 0; i < max; i++)
            {
                bool busy = app.IsPlaying || app.Services.Router.Buffer.HasValue || app.Services.Router.AutoPhase ||
                            (s != null && s.State == SessionState.AutoActive);
                if (!busy) return;
                app.ProcessFrame(InputFrame.None, dt);
            }
        }

        private static void Key(GameApp app, GameKey k)
        {
            app.ProcessFrame(InputFrame.Key(k), 0f);
            Drive(app);
        }

        // ------------------------------------------------------------------ AC-19 click rules

        private static ScenarioBuilder Ac14(ContentDb db, out PutSpec pup)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            pup = b.Put("clodpup", 1, Side.Wild, 6, 2).Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        /// <summary>F-028 AC-19: the wild → Approach; an empty neighbour → Move(E, pickup); a far empty cell → Travel; the stairs →
        /// Travel(cell, descend); the own cell (nothing there) → nothing; Space → PickUp with room in the bag, Wait when it is full.
        /// Rule 1: an unknown cell or a wall → nothing.</summary>
        [Test]
        public void F028_AC19_ClickRules()
        {
            GameApp app = AppRig.Boot();
            World w = AppRig.Attach(app, Ac14(AppRig.Db(app), out PutSpec pup)).World;

            Command c = MapClick(new Pos(6, 2), w);
            Assert.AreEqual(CommandKind.Approach, c.Kind, "far visible wild → Approach");
            Assert.AreEqual(pup.Id, c.CreatureId);
            c = MapClick(new Pos(2, 2), w);
            Assert.AreEqual(CommandKind.Move, c.Kind, "empty neighbour → Move");
            Assert.AreEqual(Dir.E, c.Dir);
            Assert.IsTrue(c.Pickup);
            c = MapClick(new Pos(8, 2), w);
            Assert.AreEqual(CommandKind.Travel, c.Kind, "far empty cell → Travel");
            Assert.AreEqual(new Pos(8, 2), c.Cell);
            Assert.IsFalse(c.ThenDescend);
            Assert.IsNull(MapClick(new Pos(1, 2), w), "own cell without items or stairs → nothing");
            Assert.IsNull(MapClick(new Pos(0, 2), w), "a wall → nothing (rule 1)");

            var sb = new ScenarioBuilder(AppRig.Db(app));
            sb.RoomKnown(9, 3);
            sb.Stairs(9, 2);
            sb.Hero("sparknut", 1, 1, 2);
            sb.Put("clodpup", 1, Side.Ally, 1, 1);
            World w2 = AppRig.Attach(app, sb).World;
            c = MapClick(new Pos(9, 2), w2);
            Assert.AreEqual(CommandKind.Travel, c.Kind, "stairs → Travel(cell, descend)");
            Assert.AreEqual(new Pos(9, 2), c.Cell);
            Assert.IsTrue(c.ThenDescend);
            c = MapClick(new Pos(1, 1), w2);
            Assert.AreEqual(CommandKind.Move, c.Kind, "the ally next to the hero → Move (swap)");
            Assert.AreEqual(Dir.N, c.Dir);

            // Rule 1: a cell the party neither sees nor remembers.
            var unknown = new ScenarioBuilder(AppRig.Db(app));
            unknown.Room(30, 3);
            unknown.Hero("sparknut", 1, 1, 2);
            World w3 = AppRig.Attach(app, unknown).World;
            Assert.IsFalse(w3.IsPartyVisible(new Pos(28, 2)) || w3.Floor.IsRemembered(new Pos(28, 2)), "premise: unknown");
            Assert.IsNull(MapClick(new Pos(28, 2), w3), "unknown cell → nothing");

            // Space: an item underfoot that fits → PickUp; a full bag → Wait (F-028 AC-19 last sentence).
            var item = new ScenarioBuilder(AppRig.Db(app));
            item.RoomKnown(5, 5);
            item.Item(1, 1, "dew_heal");
            item.Hero("sparknut", 1, 1, 1);
            World w4 = AppRig.Attach(app, item).World;
            Assert.AreEqual(CommandKind.PickUp, BoardInputTests.Map(GameKey.Space, w4).Kind);
            Assert.AreEqual(CommandKind.PickUp, MapClick(new Pos(1, 1), w4).Kind, "own cell with an item → PickUp");
            var full = new ScenarioBuilder(AppRig.Db(app));
            full.RoomKnown(5, 5);
            full.Item(1, 1, "dew_heal");
            full.FillBag("glow_fruit");
            full.Hero("sparknut", 1, 1, 1);
            World w5 = AppRig.Attach(app, full).World;
            Assert.AreEqual(CommandKind.Wait, BoardInputTests.Map(GameKey.Space, w5).Kind);
        }

        /// <summary>F-028 AC-19 through the router: a click on the far wild sends Approach and the hero walks and attacks (AC-14).</summary>
        [Test]
        public void F028_AC19_AClickOnAFarWildApproachesIt()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac14(AppRig.Db(app), out PutSpec pup));
            AppRig.ClickCell(app, new Pos(6, 2));
            Assert.AreEqual(CommandKind.Approach, app.Services.Router.LastIssued.Kind);
            Drive(app);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(5), s.World.Now, "4 steps + the attack");
            Assert.AreEqual(WildAiState.Hunting, s.World.Get(pup.Id).Ai, "the hit woke it");
            Assert.AreEqual(1, AppRig.Commands(app), "one command");
            AssertRulesUnchanged(s, Ac14(AppRig.Db(app), out _), Command.Approach(pup.Id));
        }

        // ------------------------------------------------------------------ AC-21 attack target

        /// <summary>F-028 AC-21 base: Room*(9,9), hero (1,1) (skill 1 = spark_flick), wild A (4,1), wild B (1,5) — both asleep, Next 100.
        /// (c2): A hunting, Next 0.5, melee only (Moves[] — it walks up instead of using a ranged move).</summary>
        private static ScenarioBuilder Ac21(ContentDb db, out PutSpec a, out PutSpec b, bool aHunting = false, int bX = 1, int bY = 5)
        {
            var sb = new ScenarioBuilder(db);
            sb.RoomKnown(9, 9);
            sb.Hero("sparknut", 1, 1, 1);
            a = aHunting ? sb.Put("clodpup", 1, Side.Wild, 4, 1).Moves().Hunting(1, 1).Next(0.5)
                         : sb.Put("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Sleeping).Next(100);
            b = sb.Put("clodpup", 1, Side.Wild, bX, bY).Ai(WildAiState.Sleeping).Next(100);
            return sb;
        }

        /// <summary>F-028 AC-21 (a): the attack target is the nearest wild (A) and the board marker is on A; (b) Tab → B in that
        /// frame (marker too), Tab again → A (wraps).</summary>
        [Test]
        public void F028_AC21_ab_DefaultTargetAndTab()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac21(AppRig.Db(app), out PutSpec a, out PutSpec b));
            string before = s.Fingerprint();
            app.ProcessFrame(InputFrame.None, 0f);
            InputRouter r = app.Services.Router;
            Assert.AreEqual(a.Id, r.Target.Id, "(a) the nearest wild");
            Assert.IsNull(r.Target.ChosenId);
            Assert.AreEqual(a.Id, app.Services.Board.TargetMarkerId, "(a) the marker on A");

            app.ProcessFrame(InputFrame.Key(GameKey.Tab), 0f);
            Assert.AreEqual(b.Id, r.Target.Id, "(b) Tab → B");
            Assert.AreEqual(b.Id, r.Target.ChosenId);
            Assert.AreEqual(b.Id, app.Services.Board.TargetMarkerId, "(b) the marker moved in that frame");
            app.ProcessFrame(InputFrame.Key(GameKey.Tab), 0f);
            Assert.AreEqual(a.Id, r.Target.Id, "(b) Tab again → A (wraps)");
            Assert.AreEqual(a.Id, app.Services.Board.TargetMarkerId);
            Assert.AreEqual(0, AppRig.Commands(app), "Tab is not a command");
            Assert.AreEqual(before, s.Fingerprint(), "Tab changed no rule state");
        }

        /// <summary>F-028 AC-21 (c): Q (A at distance 3) → Approach(A): two steps, the surprise attack at 2, next request at 3; A
        /// wakes (hunting). The attack target and the marker stay A the whole time.</summary>
        [Test]
        public void F028_AC21_c_QApproachesTheAttackTarget()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac21(AppRig.Db(app), out PutSpec a, out _));
            app.ProcessFrame(InputFrame.None, 0f);
            app.ProcessFrame(InputFrame.Key(GameKey.Q), 0f);
            Assert.AreEqual(CommandKind.Approach, app.Services.Router.LastIssued.Kind);
            Assert.AreEqual(a.Id, app.Services.Router.LastIssued.CreatureId);
            for (int i = 0; i < 400; i++)
            {
                bool busy = app.IsPlaying || app.Services.Router.AutoPhase || s.State == SessionState.AutoActive;
                if (!busy) break;
                app.ProcessFrame(InputFrame.None, 0.02f);
                Assert.AreEqual(a.Id, app.Services.Router.Target.Id, "the attack target stays A");
                Assert.AreEqual(a.Id, app.Services.Board.TargetMarkerId, "the marker stays on A");
            }
            Assert.AreEqual(new Pos(3, 1), s.World.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(3), s.World.Now, "attack at 2, next request at 3");
            Assert.AreEqual(WildAiState.Hunting, s.World.Get(a.Id).Ai, "A woke up");
            Assert.Less(s.World.Get(a.Id).Hp, s.World.Get(a.Id).MaxHp, "A was hit");
            AssertRulesUnchanged(s, Ac21(AppRig.Db(app), out _, out _), Command.Approach(a.Id));
        }

        /// <summary>F-028 AC-21 (c2): A hunting with Next 0.5 → Space (Wait) → A walks to (3,1) at 0.5; during that move clip the
        /// marker follows A's picture (half way, not the end cell). 066 (review R-1): the picture is drawn with its P-49 lift.</summary>
        [Test]
        public void F028_AC21_c2_TheMarkerFollowsThePictureDuringAMove()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac21(AppRig.Db(app), out PutSpec a, out _, aHunting: true));
            app.ProcessFrame(InputFrame.None, 0f);
            BoardView board = app.Services.Board;
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            Assert.AreEqual(new Pos(3, 1), s.World.Get(a.Id).Pos, "premise: A walked to (3,1)");
            bool sawMid = false;
            for (int i = 0; i < 40 && app.IsPlaying; i++)
            {
                app.ProcessFrame(InputFrame.None, 0.01f);
                Assert.AreEqual(a.Id, board.TargetMarkerId);
                Vector2 pic = board.SpriteCenter(a.Id);
                Assert.AreEqual(pic.x, board.TargetMarkerCenter.Value.x, 1e-4f, "the marker is on A's picture (x)");
                // 066 review R-1: the marker frames the drawn picture — SpriteCenter raised by the P-49 lift (3 ap for this walker).
                Assert.AreEqual(pic.y + board.LiftOf(a.Id) / 16f, board.TargetMarkerCenter.Value.y, 1e-4f, "the marker is on A's drawn (lifted) picture (y)");
                if (pic.x > 3.55f && pic.x < 4.45f) sawMid = true;
            }
            Assert.IsTrue(sawMid, "the marker was seen between the cells (no jump to the end)");
            AssertRulesUnchanged(s, Ac21(AppRig.Db(app), out _, out _, aHunting: true), Command.Wait());
        }

        /// <summary>F-028 AC-21 (d): Tab → B, 1 → the aim starts on B, 1 again → spark_flick at B. Without Tab, 1 → the aim starts on A.</summary>
        [Test]
        public void F028_AC21_d_TheAimStartsOnTheAttackTarget()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac21(AppRig.Db(app), out PutSpec a, out PutSpec b));
            CursorWindow cursor = (CursorWindow)app.Services.Windows.Get(WindowId.Cursor);
            if (cursor == null) Assert.Ignore("windows not installed");
            app.ProcessFrame(InputFrame.None, 0f);
            Key(app, GameKey.Tab);
            Key(app, GameKey.Alpha1);
            Assert.AreEqual(CursorMode.Aim, cursor.Mode);
            Assert.AreEqual(s.World.Get(b.Id).Pos, cursor.Cell, "the first aim target = the chosen B");
            Key(app, GameKey.Alpha1);
            Assert.AreEqual(b.Id, s.World.LastHeroTargetId, "spark_flick at B");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Command used = app.Services.Router.LastIssued;
            Assert.AreEqual(CommandKind.UseMove, used.Kind);
            AssertRulesUnchanged(s, Ac21(AppRig.Db(app), out _, out _), used);

            GameApp app2 = AppRig.Boot();
            GameSession s2 = AppRig.Attach(app2, Ac21(AppRig.Db(app2), out PutSpec a2, out _));
            CursorWindow cursor2 = (CursorWindow)app2.Services.Windows.Get(WindowId.Cursor);
            app2.ProcessFrame(InputFrame.None, 0f);
            Key(app2, GameKey.Alpha1);
            Assert.AreEqual(CursorMode.Aim, cursor2.Mode);
            Assert.AreEqual(s2.World.Get(a2.Id).Pos, cursor2.Cell, "no Tab: the first aim target = A (the default)");
            Assert.AreEqual(a.Id, a2.Id, "premise: same scenario");
        }

        /// <summary>F-028 AC-21 (e): an ally present, F4 → the ally focuses A (the attack target); after Tab → B, F4 → B.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void F028_AC21_e_F4FocusesTheAttackTarget(bool tab)
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db, out PutSpec a, out PutSpec b)
            {
                ScenarioBuilder sb = Ac21(db, out a, out b);
                sb.Put("clodpup", 1, Side.Ally, 2, 2);
                return sb;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app), out PutSpec wa, out PutSpec wb));
            app.ProcessFrame(InputFrame.None, 0f);
            if (tab) Key(app, GameKey.Tab);
            Key(app, GameKey.F4);
            Assert.AreEqual(tab ? wb.Id : wa.Id, s.World.Party.FocusId);
            Assert.AreEqual(GameTime.Zero, s.World.Now, "focus takes no time");
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app), out _, out _), Command.Focus(tab ? wb.Id : wa.Id));
        }

        /// <summary>F-028 AC-21 (f): during the aim cursor the marker hides, after Esc it is back on A; with no wild there is no
        /// attack target and no marker.</summary>
        [Test]
        public void F028_AC21_f_TheMarkerHidesInTheAimCursorAndWithoutWilds()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac21(AppRig.Db(app), out PutSpec a, out _));
            if (app.Services.Windows.Get(WindowId.Cursor) == null) Assert.Ignore("windows not installed");
            string before = s.Fingerprint();
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.AreEqual(a.Id, app.Services.Board.TargetMarkerId);
            app.ProcessFrame(InputFrame.Key(GameKey.Alpha1), 0f);
            Assert.IsNull(app.Services.Board.TargetMarkerId, "hidden in the aim cursor (that frame)");
            app.ProcessFrame(InputFrame.Key(GameKey.Escape), 0f);
            Assert.AreEqual(a.Id, app.Services.Board.TargetMarkerId, "back on A the frame the cursor ended");
            Assert.AreEqual(before, s.Fingerprint());

            var empty = new ScenarioBuilder(AppRig.Db(app));
            empty.RoomKnown(9, 9);
            empty.Hero("sparknut", 1, 1, 1);
            AppRig.Attach(app, empty);
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.IsNull(app.Services.Router.Target.Id, "no wild → no attack target");
            Assert.IsNull(app.Services.Board.TargetMarkerId, "no marker");
            app.ProcessFrame(InputFrame.Key(GameKey.Tab), 0f);
            Assert.IsNull(app.Services.Router.Target.Id, "Tab with no wild does nothing");
        }

        /// <summary>F-028 "공격 대상": a chosen wild that leaves the sight is forgotten (the default comes back); a floor arrival
        /// forgets the choice too.</summary>
        [Test]
        public void F028_TheChosenTargetIsForgottenOutOfSightAndOnANewFloor()
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db, out PutSpec a, out PutSpec b)
            {
                var sb = new ScenarioBuilder(db);
                sb.RoomKnown(14, 3);
                sb.Stairs(14, 2);
                sb.Hero("sparknut", 1, 8, 2);
                a = sb.Put("clodpup", 1, Side.Wild, 11, 1).Ai(WildAiState.Sleeping).Next(100);   // distance 3
                b = sb.Put("clodpup", 1, Side.Wild, 2, 2).Ai(WildAiState.Sleeping).Next(100);    // distance 6, d² 36
                return sb;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app), out PutSpec wa, out PutSpec wb));
            InputRouter r = app.Services.Router;
            app.ProcessFrame(InputFrame.None, 0f);
            Key(app, GameKey.Tab);
            Assert.AreEqual(wb.Id, r.Target.ChosenId, "premise: B chosen");
            for (int i = 0; i < 3; i++) Key(app, GameKey.D);   // (11,2): B at distance 9, d² 81 > 72
            Assert.AreEqual(new Pos(11, 2), s.World.Hero.Pos);
            Assert.IsFalse(s.World.IsPartyVisible(s.World.Get(wb.Id).Pos), "premise: B out of sight");
            Assert.IsNull(r.Target.ChosenId, "the chosen B is forgotten");
            Assert.AreEqual(wa.Id, r.Target.Id, "the default (A) again");

            Key(app, GameKey.Tab);   // only A is visible → A chosen
            Assert.AreEqual(wa.Id, r.Target.ChosenId);
            for (int i = 0; i < 3; i++) Key(app, GameKey.D);   // (14,2) = the stairs (A is next to the path but asleep)
            Key(app, GameKey.Enter);
            Assert.AreEqual(2, s.World.Floor.Number, "premise: went down");
            Assert.IsNull(r.Target.ChosenId, "a floor arrival forgets the choice");
        }

        // ------------------------------------------------------------------ AC-22 resume, review 057 N-8

        private static ScenarioBuilder Ac22(ContentDb db, out PutSpec cap)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            cap = b.Put("frostcap", 1, Side.Wild, 13, 2).Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        /// <summary>F-028 AC-22: Travel((15,2)) stops at (5,2) (condition 1) → stored; a right click and Space keep it; R sends the
        /// same Travel → stops by condition 2 at x = 12 → stored again; a step west clears it and R then sends nothing.</summary>
        [Test]
        public void F028_AC22_ResumeStoresKeepsAndClears()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac22(AppRig.Db(app), out PutSpec cap));
            InputRouter r = app.Services.Router;
            AppRig.ClickCell(app, new Pos(15, 2));
            Command travel = r.LastIssued;
            Assert.AreEqual(CommandKind.Travel, travel.Kind);
            Drive(app);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "condition 1 at (5,2)");
            Assert.AreSame(travel, r.Resume.Pending, "stored");

            app.ProcessFrame(InputFrame.RightClickAt(new Pos(8, 2)), 0f);
            app.ProcessFrame(InputFrame.Key(GameKey.Escape), 0f);
            Assert.AreSame(travel, r.Resume.Pending, "a right click keeps it");
            Key(app, GameKey.Space);
            Assert.AreSame(travel, r.Resume.Pending, "a wait keeps it");

            Key(app, GameKey.R);
            Assert.AreSame(travel, r.LastIssued, "R sends the same Travel");
            Assert.AreEqual(12, s.World.Hero.Pos.X, "condition 2 next to the frostcap");
            Assert.AreEqual(AutoStopReason.WildAdjacent, s.LastResult.AutoStop);
            Assert.AreSame(travel, r.Resume.Pending, "stored again");

            Key(app, GameKey.A);
            Assert.AreEqual(11, s.World.Hero.Pos.X);
            Assert.IsNull(r.Resume.Pending, "a step clears it");
            int c0 = AppRig.Commands(app);
            Key(app, GameKey.R);
            Assert.AreEqual(c0, AppRig.Commands(app), "R with nothing stored sends nothing");
            Assert.IsNull(app.Services.Notices.Current, "and shows nothing");
            AssertRulesUnchanged(s, Ac22(AppRig.Db(app), out _), travel, Command.Wait(), travel, Command.Move(Dir.W, true));
        }

        /// <summary>Review 057 N-8 / F-028 AC-23(a) "입력으로 멈춤": a key during the automatic Travel stops it as Interrupted, the
        /// running command is passed to OnSubmitted and stored; the stop is not counted as a new command. The window path
        /// (WindowContext.Submit) stores it the same way.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void N8_AnInterruptedTravelIsStored(bool windowPath)
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            InputRouter r = app.Services.Router;
            AppRig.ClickCell(app, new Pos(15, 2));
            Command travel = r.LastIssued;
            Assert.AreEqual(SessionState.AutoActive, s.State, "premise: the travel runs");
            Assert.AreSame(travel, r.AutoCommand);
            int c0 = AppRig.Commands(app);
            if (windowPath)
            {
                WindowContext ctx = ((WindowBase)app.Services.Windows.Get(WindowId.Bag)).Context;
                Assert.IsNull(ctx.Submit(Command.Wait()), "the window path only stops the travel");
            }
            else app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.AreEqual(AutoStopReason.Interrupted, s.LastResult.AutoStop);
            Assert.AreSame(travel, r.Resume.Pending, "Interrupted is stored");
            Assert.AreEqual(c0, AppRig.Commands(app), "the stop is no new command");
            Assert.IsNull(r.AutoCommand);
            Drive(app);
            Pos stopped = s.World.Hero.Pos;
            Key(app, GameKey.R);
            Assert.AreEqual(new Pos(15, 2), s.World.Hero.Pos, "R goes on to the destination");
            Assert.IsNull(r.Resume.Pending, "arrived: nothing stored");
            Assert.AreNotEqual(stopped, s.World.Hero.Pos);
        }

        /// <summary>Review 057 N-8: notices are cleared inside OnSubmitted — a reason line goes when the next command comes from a
        /// window (WindowContext.Submit), not only from the router.</summary>
        [Test]
        public void N8_TheWindowPathClearsAStaleNotice()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            Key(app, GameKey.Enter);   // off the stairs → NotOnStairs (not quiet)
            Assert.AreEqual(Texts.Reject(RejectReason.NotOnStairs), app.Services.Notices.Current);
            Assert.IsTrue(app.Services.Notices.IsReject);
            WindowContext ctx = ((WindowBase)app.Services.Windows.Get(WindowId.Bag)).Context;
            StepResult r = ctx.Submit(Command.Wait());
            Assert.IsTrue(r.Accepted);
            Assert.IsNull(app.Services.Notices.Current, "the window path cleared the stale line");
            AssertRulesUnchanged(s, Rebuild(app), Command.Descend(), Command.Wait());

            ScenarioBuilder Rebuild(GameApp a)
            {
                var x = new ScenarioBuilder(AppRig.Db(a));
                x.RoomKnown(6, 3);
                x.Hero("sparknut", 1, 1, 2);
                return x;
            }
        }

        /// <summary>F-028 R: a stored command that Core now rejects shows its reason line (never quiet — here a travel to the hero's
        /// own cell, NoPath) with the reject sound, and the slot stays empty.</summary>
        [Test]
        public void F028_ARejectedResumeShowsItsReasonAndEmptiesTheSlot()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            InputRouter r = app.Services.Router;
            AppRig.ClickCell(app, new Pos(15, 2));
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);   // Interrupted → stored
            StepResult stop = s.LastResult;
            Assert.AreEqual(AutoStopReason.Interrupted, stop.AutoStop);
            Drive(app);
            Assert.IsNotNull(r.Resume.Pending, "premise: stored");
            // The stored command becomes one Core rejects (its way is gone): a travel to the hero's own cell.
            Command own = Command.Travel(s.World.Hero.Pos);
            r.Resume.Clear();
            r.Resume.OnResult(own, null, stop, s.World.Hero.Pos, s.World);
            Assert.AreSame(own, r.Resume.Pending, "premise: stored");
            int rejects = app.Services.Sound.PlayCount("sfx_reject");
            string before = s.Fingerprint();
            Key(app, GameKey.R);
            Assert.AreSame(own, r.LastIssued);
            Assert.IsFalse(s.LastResult.Accepted);
            Assert.AreEqual(RejectReason.NoPath, s.LastResult.Reject);
            Assert.AreEqual(Texts.Reject(RejectReason.NoPath), app.Services.Notices.Current, "the reason line (not quiet)");
            Assert.IsNull(r.Resume.Pending, "the slot stays empty");
            Assert.AreEqual(rejects + 1, app.Services.Sound.PlayCount("sfx_reject"), "the reject sound");
            Assert.AreEqual(before, s.Fingerprint(), "a rejection changes nothing");
        }

        // ------------------------------------------------------------------ AC-23, AC-26 stairs hint

        private static string StairsHint(GameApp app) => app.Services.Keys.Format(InputRouter.StairsHintText);

        /// <summary>F-028 AC-23 (state part, N-3): AC-10 by click — the travel stops as Arrived on the stairs (a wild was in sight
        /// from the start), the stairs hint is the notice line, no reject sound; Enter then goes down.</summary>
        [Test]
        public void F028_AC23_TheStairsHintAfterAStairsClickThatDidNotGoDown()
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Stairs(9, 3);
                b.Hero("sparknut", 1, 1, 3);
                b.Put("clodpup", 1, Side.Wild, 5, 1).Ai(WildAiState.Sleeping).Next(100);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            int rejects = app.Services.Sound.PlayCount("sfx_reject");
            AppRig.ClickCell(app, new Pos(9, 3));
            Assert.IsTrue(app.Services.Router.LastIssued.ThenDescend);
            Drive(app);
            Assert.AreEqual(new Pos(9, 3), s.World.Hero.Pos);
            Assert.AreEqual(1, s.World.Floor.Number, "did not go down");
            Assert.AreEqual(GameTime.FromTurns(8), s.World.Now);
            Assert.AreEqual(StairsHint(app), app.Services.Notices.Current, "the stairs hint");
            Assert.IsFalse(app.Services.Notices.IsReject);
            StringAssert.DoesNotContain("{키:", app.Services.Notices.Current);
            Assert.AreEqual(rejects, app.Services.Sound.PlayCount("sfx_reject"), "no reject sound");
            if (AppRig.ScreensInstalled(app))
            {
                string[] log = app.Services.Ui.Find("hud-log").Text.Split('\n');
                Assert.AreEqual(StairsHint(app), log[log.Length - 1], "the newest line in the log's place");
            }
            Command travel = app.Services.Router.LastIssued;
            Key(app, GameKey.Enter);
            Assert.AreEqual(2, s.World.Floor.Number, "Enter goes down");
            Assert.IsNull(app.Services.Notices.Current, "the hint is gone");
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), travel, Command.Descend());
        }

        /// <summary>F-028 AC-26: holding D stops on the stairs at (5,2) after 4 moves with one stairs hint and no reject sound; D
        /// again → (6,2) without the hint; A → (5,2) with the hint again. A Travel through (5,2) shows none.</summary>
        [Test]
        public void F028_AC26_KeysOntoTheStairsShowTheHintEveryTime()
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 3);
                b.Stairs(5, 2);
                b.Hero("sparknut", 1, 1, 2);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            var d = new KeyDriver(app, true);
            int rejects = app.Services.Sound.PlayCount("sfx_reject");
            int shown = 0;
            int lastVersion = app.Services.Notices.Version;
            void Watch()
            {
                NoticeBoard n = app.Services.Notices;
                if (n.Version != lastVersion && n.Current == StairsHint(app)) shown++;
                lastVersion = n.Version;
            }
            d.Down(GameKey.D);
            for (int i = 0; i < 200; i++)
            {
                d.Idle(0.01f);
                Watch();
            }
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "the repeat stopped on the stairs");
            Assert.AreEqual(GameTime.FromTurns(4), s.World.Now, "4 accepted moves");
            Assert.AreEqual(1, s.World.Floor.Number);
            Assert.AreEqual(1, shown, "one stairs hint");
            Assert.AreEqual(rejects, app.Services.Sound.PlayCount("sfx_reject"), "no reject sound");
            d.Up(GameKey.D);
            d.Tap(GameKey.D);
            d.Settle();
            Watch();
            Assert.AreEqual(new Pos(6, 2), s.World.Hero.Pos);
            Assert.IsNull(app.Services.Notices.Current, "off the stairs: no hint");
            d.Tap(GameKey.A);
            d.Settle();
            Watch();
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos);
            Assert.AreEqual(2, shown, "the hint again");
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.Move(Dir.E, true), Command.Move(Dir.E, true),
                Command.Move(Dir.E, true), Command.Move(Dir.E, true), Command.Move(Dir.E, true), Command.Move(Dir.W, true));

            // A Travel that passes the stairs shows no hint.
            GameApp app2 = AppRig.Boot();
            GameSession s2 = AppRig.Attach(app2, Scenario(AppRig.Db(app2)));
            int hints = 0;
            AppRig.ClickCell(app2, new Pos(9, 2));
            for (int i = 0; i < 400 && (app2.IsPlaying || app2.Services.Router.AutoPhase || s2.State == SessionState.AutoActive); i++)
            {
                app2.ProcessFrame(InputFrame.None, 0.02f);
                if (app2.Services.Notices.Current == StairsHint(app2)) hints++;
            }
            Assert.AreEqual(new Pos(9, 2), s2.World.Hero.Pos);
            Assert.AreEqual(0, hints, "no hint for a Travel passing the stairs");
        }

        // ------------------------------------------------------------------ F-027 AC-10 (c), AC-11

        /// <summary>F-027 AC-10 (c): an icebound hero's D → Icebound with one reject sound and the reason line; AC-11: D into an
        /// icebound ally → Blocked with one reject sound and the CONTENT §16.7 line (≤ 27 characters).</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void F027_AC10c_AC11_IceboundLines(bool ally)
        {
            GameApp app = AppRig.Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(3, 3);
                if (ally)
                {
                    b.Hero("sparknut", 1, 1, 1);
                    b.Put("clodpup", 1, Side.Ally, 2, 1).Status("icebound", 3);
                }
                else b.Hero("sparknut", 1, 1, 1).Status("icebound", 3);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            int rejects = app.Services.Sound.PlayCount("sfx_reject");
            Key(app, GameKey.D);
            Assert.IsFalse(s.LastResult.Accepted);
            Assert.AreEqual(ally ? RejectReason.Blocked : RejectReason.Icebound, s.LastResult.Reject);
            string line = ally ? InputRouter.IceboundAllyLine : "꽁꽁 얼어서 움직일 수 없다.";
            Assert.AreEqual(line, app.Services.Notices.Current);
            Assert.IsTrue(app.Services.Notices.IsReject);
            Assert.LessOrEqual(line.Length, Texts.RejectMaxLength, "IC-19e: ≤ 27 characters");
            Assert.AreEqual(rejects + 1, app.Services.Sound.PlayCount("sfx_reject"), "one reject sound");
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            if (AppRig.ScreensInstalled(app))
            {
                string[] log = app.Services.Ui.Find("hud-log").Text.Split('\n');
                Assert.AreEqual(line, log[log.Length - 1], "the newest line in the log's place");
            }
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), Command.Move(Dir.E, true));
        }

        // ------------------------------------------------------------------ review 057 N-2, P-57 AC-02

        /// <summary>Review 057 N-2: NextTarget through SubmitRaw (the danger tag) is applied at once — at the input-ready moment
        /// and during a playback alike — and never buffered.</summary>
        [Test]
        public void N2_NextTargetThroughSubmitRawIsImmediateAndNeverBuffered()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac21(AppRig.Db(app), out PutSpec a, out PutSpec b));
            InputRouter r = app.Services.Router;
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.IsTrue(app.Services.Player.InputReady, "premise: input ready");
            Assert.IsTrue(r.SubmitRaw(RawInput.OfAction(KeyAction.NextTarget)), "applied");
            Assert.AreEqual(b.Id, r.Target.Id, "at once");
            Assert.IsFalse(r.Buffer.HasValue);
            Assert.AreEqual(0, AppRig.Commands(app), "not a command");

            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);   // a wait → its playback (wilds asleep: a short clip at most)
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);      // something in the playback to wait behind
            Assert.IsTrue(app.IsPlaying, "premise: a playback runs (QA 059 — review 059 W-6: the playback half always runs)");
            Assert.IsFalse(app.Services.Player.InputReady, "premise: not the input-ready moment");
            Assert.IsTrue(r.SubmitRaw(RawInput.OfAction(KeyAction.NextTarget)), "applied during a playback too");
            Assert.AreEqual(a.Id, r.Target.Id, "at once (wrapped to A)");
            Assert.IsFalse(r.Buffer.HasValue && r.Buffer.Value.Kind == RawKind.Action && r.Buffer.Value.Action == KeyAction.NextTarget,
                "never buffered");
            Drive(app);
            Assert.AreEqual(a.Id, r.Target.Id);
        }

        /// <summary>P-57 AC-02 (state part, N-3) and F-028 "카메라": at 1280×720 (zoom 2) B (1,5) is inside the safe area → Tab moves
        /// no camera. A target outside the safe area → Tab looks at B's picture; Space (Wait) returns to the hero (P-65 return k).
        /// The AC's own outside case needs zoom step 3 at 1280×720 (Settings.ZoomOffset, 068 — review 057 N-3); here the same
        /// rule is driven with a narrow 720×1080 screen (U 1, zoom 3: the safe area is 686 up wide, B at (9,1) is 8.5 cells =
        /// 408 up right of the hero's centre).</summary>
        [Test]
        public void P57_AC02_TabCamera()
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(1280, 720);
            GameSession s = AppRig.Attach(app, Ac21(AppRig.Db(app), out _, out PutSpec b));
            CameraRig cam = app.Services.Camera;
            app.ProcessFrame(InputFrame.None, 0.5f);
            Assert.AreEqual(2, cam.Zoom, "premise: zoom 2");
            Vector2 target = cam.Target;
            Assert.IsTrue(cam.CellInSafeArea(new Pos(1, 5)), "premise: B inside");
            app.ProcessFrame(InputFrame.Key(GameKey.Tab), 0f);
            Assert.AreEqual(b.Id, app.Services.Router.Target.Id);
            Assert.IsFalse(cam.Looking, "inside: the camera does not move");
            Assert.AreEqual(target, cam.Target);

            GameApp app2 = AppRig.Boot();
            app2.Services.Ui.ScreenSize = new Vector2Int(720, 1080);
            GameSession s2 = AppRig.Attach(app2, Ac21(AppRig.Db(app2), out _, out PutSpec b2, bX: 9, bY: 1));
            CameraRig cam2 = app2.Services.Camera;
            app2.ProcessFrame(InputFrame.None, 0.5f);
            Assert.AreEqual(3, cam2.Zoom, "premise: zoom 3");
            Assert.IsTrue(s2.World.IsPartyVisible(new Pos(9, 1)), "premise: B (9,1) visible");
            Assert.IsFalse(cam2.CellInSafeArea(new Pos(9, 1)), "premise: B's cell is outside the safe area");
            Assert.IsTrue(cam2.CellInSafeArea(new Pos(4, 1)), "premise: A's cell is inside");
            app2.ProcessFrame(InputFrame.Key(GameKey.Tab), 0f);
            Assert.AreEqual(b2.Id, app2.Services.Router.Target.Id);
            Assert.IsTrue(cam2.Looking, "outside: the camera looks at B");
            Vector2 bPic = app2.Services.Board.SpriteCenter(b2.Id);
            Assert.AreEqual(cam2.CentreFor(bPic).x, cam2.Target.x, 1e-4f);
            Assert.AreEqual(cam2.CentreFor(bPic).y, cam2.Target.y, 1e-4f);
            app2.ProcessFrame(InputFrame.None, 0.2f);
            Assert.AreEqual(cam2.CentreFor(bPic).x, cam2.Target.x, 1e-4f, "following the hero does not undo the look");

            app2.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            Assert.IsFalse(cam2.Looking, "a command went to Core: back to the hero");
            Vector2 heroPic = app2.Services.Board.SpriteCenter(s2.World.Hero.Id);
            Assert.AreEqual(cam2.CentreFor(heroPic).x, cam2.Target.x, 1e-4f, "the target is the hero again");
            Assert.AreEqual(CameraRig.ReturnK, cam2.CurrentK, 1e-4f, "the P-65 return speed");
            Assert.AreEqual(s.World.Now, GameTime.Zero);
        }

        // ------------------------------------------------------------------ W-9 key placeholders

        /// <summary>Review 057 W-9 / IC-21e: guides.json formatted with the default key table has no "{키:" left, the guide toast
        /// text is formatted, and the cursor hint shows key names.</summary>
        [Test]
        public void W9_NoKeyPlaceholderReachesTheScreen()
        {
            GameApp app = AppRig.Boot();
            KeyMap keys = KeyMap.Default();
            IReadOnlyList<GuideDef> guides = AppRig.Db(app).Guides;
            Assert.Greater(guides.Count, 0);
            bool any = false;
            foreach (GuideDef g in guides)
            {
                any |= g.Text.Contains("{키:");
                StringAssert.DoesNotContain("{키:", keys.Format(g.Text), g.Id);
            }
            Assert.IsTrue(any, "premise: guides.json uses placeholders (CONTENT §12)");
            StringAssert.DoesNotContain("{키:", keys.Format(InputRouter.StairsHintText));
            Assert.AreEqual("계단이에요. " + keys.KeyLabel(KeyAction.Descend) + " 키로 내려가요.", keys.Format(InputRouter.StairsHintText));

            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 9);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Sleeping).Next(100);
            AppRig.Attach(app, b);
            WindowContext ctx = ((WindowBase)app.Services.Windows.Get(WindowId.Bag)).Context;
            if (ctx.Toast != null)
            {
                foreach (GuideDef g in guides) StringAssert.DoesNotContain("{키:", ctx.Toast.TextOf(g.Id), g.Id);
                StringAssert.Contains(keys.KeyLabel(KeyAction.Rest), ctx.Toast.TextOf("G12"));
            }
            app.ProcessFrame(InputFrame.Key(GameKey.Alpha1), 0f);
            UiItem hint = app.Services.Ui.Find(CursorWindow.HintName);
            if (hint != null)
            {
                StringAssert.DoesNotContain("{키:", hint.Text);
                StringAssert.Contains(keys.KeyLabel(KeyAction.NextTarget) + " 다음 대상", hint.Text);
            }
        }
    }
}
