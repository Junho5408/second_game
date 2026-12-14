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
using CursorMode = SpiritDepths.Runtime.UI.CursorMode;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// QA SPIRITDEPTHS-059 (review 059 W-1, W-3, W-8; IC-21m 059 row): the resume slot with an Approach (F-028 AC-25 Runtime half),
    /// the reasons that store nothing (TargetLost, NoStep, Rest, an Approach that ended with its attack), what keeps and what empties a
    /// stored Travel (basic attack, floor arrival, run end), the chosen target forgotten on run end and when it becomes an ally, a
    /// rejected resume that would otherwise be a quiet rejection, the router's skill path with the attack target, and the
    /// distance-1 click / Q mapping. State-only assertions (review 057 N-3).
    /// </summary>
    public class Qa059InputRuleRuntimeTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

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

        // ------------------------------------------------------------------ W-1 (a): F-028 AC-25, Runtime half

        /// <summary>AC-14 + a frostcap at (2,1) next to the hero from the start (F-028 AC-25).</summary>
        private static ScenarioBuilder Ac25(ContentDb db, out PutSpec pup)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            pup = b.Put("clodpup", 1, Side.Wild, 6, 2).Moves().Ai(WildAiState.Sleeping).Next(100);
            b.Put("frostcap", 1, Side.Wild, 2, 1).Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        /// <summary>
        /// F-028 AC-25 (Runtime half): a click on the far clodpup → Approach; it stops by condition 2 after the first step and the
        /// resume slot holds <c>Approach(clodpup)</c> (same command). R resends it (condition 2 again at (3,2) → stored again); the
        /// next R walks on and ends with the attack → nothing is stored (no stop event).
        /// </summary>
        [Test]
        public void F028_AC25_AnApproachStoppedByCondition2IsStoredAndRResendsIt()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac25(AppRig.Db(app), out PutSpec pup));
            InputRouter r = app.Services.Router;
            int hp = s.World.Get(pup.Id).Hp;

            AppRig.ClickCell(app, new Pos(6, 2));
            Command approach = r.LastIssued;
            Assert.AreEqual(CommandKind.Approach, approach.Kind, "premise: the click approaches");
            Drive(app);
            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos, "AC-25: first step to (2,2)");
            Assert.AreEqual(AutoStopReason.WildAdjacent, s.LastResult.AutoStop, "AC-25: condition 2");
            Assert.AreEqual(hp, s.World.Get(pup.Id).Hp);
            Assert.IsNotNull(r.Resume.Pending, "AC-25: stored");
            Assert.AreEqual(CommandKind.Approach, r.Resume.Pending.Kind);
            Assert.AreEqual(pup.Id, r.Resume.Pending.CreatureId, "Approach(clodpup)");
            Assert.AreSame(approach, r.Resume.Pending, "the same command");

            Key(app, GameKey.R);
            Assert.AreSame(approach, r.LastIssued, "R resends the stored Approach");
            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos);
            Assert.AreEqual(AutoStopReason.WildAdjacent, s.LastResult.AutoStop, "the frostcap is still next to the hero");
            Assert.AreSame(approach, r.Resume.Pending, "stored again");

            Key(app, GameKey.R);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "walked up to the clodpup");
            Assert.Less(s.World.Get(pup.Id).Hp, hp, "the one basic attack");
            Assert.IsNull(s.LastResult.AutoStop, "ended with the attack: no stop event");
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.IsNull(r.Resume.Pending, "an Approach that ended with its attack stores nothing");
            Assert.AreEqual(3, AppRig.Commands(app));
        }

        // ------------------------------------------------------------------ W-1 (b): reasons that store nothing

        /// <summary>F-028 "넣지 않음 — 대상 놓침": a scared (fleeing) staticfluff runs out of sight → TargetLost → nothing stored.</summary>
        [Test]
        public void F028_ATargetLostApproachStoresNothing()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec fluff = b.Put("staticfluff", 1, Side.Wild, 8, 1).Moves().Status("scared", 50);
            GameSession s = AppRig.Attach(app, b);
            InputRouter r = app.Services.Router;

            AppRig.ClickCell(app, new Pos(8, 1));
            Assert.AreEqual(CommandKind.Approach, r.LastIssued.Kind, "premise: Approach");
            Assert.AreEqual(fluff.Id, r.LastIssued.CreatureId);
            Drive(app);
            Assert.AreEqual(AutoStopReason.TargetLost, s.LastResult.AutoStop, "premise: the target fled out of sight");
            Assert.IsNull(r.Resume.Pending, "TargetLost stores nothing");
        }

        /// <summary>F-028 "넣지 않음 — 조건 7": an icebound ally in a one-cell corridor blocks the Travel after one step → NoStep →
        /// nothing stored.</summary>
        [Test]
        public void F028_ANoStepTravelStoresNothing()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(5, 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Ally, 3, 1).Next(100).Status("icebound", 50);
            GameSession s = AppRig.Attach(app, b);
            InputRouter r = app.Services.Router;

            AppRig.ClickCell(app, new Pos(5, 1));
            Assert.AreEqual(CommandKind.Travel, r.LastIssued.Kind, "premise: Travel");
            Drive(app);
            Assert.AreEqual(AutoStopReason.NoStep, s.LastResult.AutoStop, "premise: condition 7");
            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            Assert.IsNull(r.Resume.Pending, "NoStep stores nothing");
        }

        /// <summary>AC-22 setup (F-028): Room*(15,3), hero (1,2), frostcap (13,2) asleep; optional down stairs at (5,2), where the
        /// Travel((15,2)) stops by condition 1.</summary>
        private static ScenarioBuilder Ac22(ContentDb db, out PutSpec cap, bool stairsAtStop = false, int heroHp = 0)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(15, 3);
            if (stairsAtStop) b.Stairs(5, 2);
            PutSpec hero = b.Hero("sparknut", 1, 1, 2);
            if (heroHp > 0) hero.Hp(heroHp);
            cap = b.Put("frostcap", 1, Side.Wild, 13, 2).Ai(WildAiState.Sleeping).Next(100);
            return b;
        }

        /// <summary>Click (15,2) → the Travel stops at (5,2) by condition 1 → stored. Returns the Travel.</summary>
        private static Command StoreTravel(GameApp app, GameSession s)
        {
            AppRig.ClickCell(app, new Pos(15, 2));
            Command travel = app.Services.Router.LastIssued;
            Assert.AreEqual(CommandKind.Travel, travel.Kind, "premise: Travel");
            Drive(app);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "premise: condition 1 at (5,2)");
            Assert.AreSame(travel, app.Services.Router.Resume.Pending, "premise: stored");
            return travel;
        }

        /// <summary>F-028 "쉬기는 이어 가기가 없다" + "비우지 않는 것: 쉬기": a Rest stopped by a key (Interrupted — a resumable reason
        /// for Travel) stores nothing and keeps the stored Travel; a Rest that runs to its end keeps it too.</summary>
        [Test]
        public void F028_ARestNeitherStoresNorClearsTheSlot()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac22(AppRig.Db(app), out _, heroHp: 10));
            InputRouter r = app.Services.Router;
            Command travel = StoreTravel(app, s);

            app.ProcessFrame(InputFrame.Key(GameKey.Z), 0f);
            Assert.AreEqual(CommandKind.Rest, r.LastIssued.Kind, "premise: Rest (only a sleeping wild at distance 8 in sight)");
            Assert.AreEqual(SessionState.AutoActive, s.State, "premise: the rest runs");
            Drive(app, 0.05f, 3);
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            Assert.AreEqual(AutoStopReason.Interrupted, s.LastResult.AutoStop, "premise: stopped by the key");
            Assert.AreSame(travel, r.Resume.Pending, "an interrupted Rest is not stored and does not clear the Travel");
            Drive(app);

            Key(app, GameKey.Z);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.IsNotNull(s.LastResult.AutoStop, "premise: the rest ended");
            Assert.AreSame(travel, r.Resume.Pending, "a finished Rest keeps the Travel");
        }

        // ------------------------------------------------------------------ W-1 (b): keep / clear a stored Travel

        /// <summary>F-028 "비우지 않는 것: 기본 공격": AC-22's R stops next to the frostcap (condition 2); D bumps it (the hero stays)
        /// → the stored Travel stays; R still sends it.</summary>
        [Test]
        public void F028_AStoredTravelSurvivesABasicAttack()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac22(AppRig.Db(app), out PutSpec cap));
            InputRouter r = app.Services.Router;
            Command travel = StoreTravel(app, s);
            Key(app, GameKey.R);
            Assert.AreEqual(new Pos(12, 2), s.World.Hero.Pos, "premise: condition 2 next to the frostcap");
            Assert.AreSame(travel, r.Resume.Pending);
            int capHp = s.World.Get(cap.Id).Hp;

            Key(app, GameKey.D);
            Assert.AreEqual(CommandKind.Move, r.LastIssued.Kind);
            Assert.AreEqual(new Pos(12, 2), s.World.Hero.Pos, "premise: a basic attack (the hero stays)");
            Assert.Less(s.World.Get(cap.Id).Hp, capHp, "premise: the frostcap was hit");
            Assert.AreSame(travel, r.Resume.Pending, "a basic attack keeps the stored Travel");
        }

        /// <summary>F-028 "비우는 때: 층 도착": the Travel stops on the down stairs at (5,2) (condition 1) → stored; Enter descends →
        /// the slot is empty and R sends nothing.</summary>
        [Test]
        public void F028_AStoredTravelIsClearedByAFloorArrival()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac22(AppRig.Db(app), out _, stairsAtStop: true));
            InputRouter r = app.Services.Router;
            StoreTravel(app, s);
            Assert.IsTrue(InputMapper.OnStairs(s.World, s.World.Hero.Pos), "premise: on the stairs");

            Key(app, GameKey.Enter);
            Assert.AreEqual(2, s.World.Floor.Number, "premise: descended");
            Assert.IsNull(r.Resume.Pending, "a floor arrival empties the slot");
            int c0 = AppRig.Commands(app);
            Key(app, GameKey.R);
            Assert.AreEqual(c0, AppRig.Commands(app), "R sends nothing");
        }

        /// <summary>F-028 "비우는 때: 런 종료" and "공격 대상 — 런 종료에도 잊는다": a stored Travel and a chosen target (Tab), then a
        /// hunting wild knocks the hero (HP 1, no revive lamp) out during a wait → the slot is empty and the choice is forgotten.</summary>
        [Test]
        public void F028_ARunEndClearsTheStoredTravelAndForgetsTheChosenTarget()
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac22(AppRig.Db(app), out PutSpec cap));
            InputRouter r = app.Services.Router;
            StoreTravel(app, s);
            Key(app, GameKey.Tab);
            Assert.AreEqual(cap.Id, r.Target.ChosenId, "premise: the frostcap chosen");

            s.Testing.SetHp(s.World.Hero.Id, 1);
            s.Testing.Spawn("clodpup", 5, Side.Wild, 6, 2).Moves().Hunting(5, 2);
            s.Testing.Roll(1, 100, 1, 100, 1, 100);
            for (int i = 0; i < 4 && s.State != SessionState.RunEnded; i++) Key(app, GameKey.Space);
            Assert.AreEqual(SessionState.RunEnded, s.State, "premise: the run ended");
            Assert.AreEqual(cap.Id, s.World.Get(cap.Id)?.Id, "premise: the chosen frostcap is still there");
            Assert.IsNull(r.Resume.Pending, "a run end empties the slot");
            Assert.IsNull(r.Target.ChosenId, "a run end forgets the chosen target");
        }

        // ------------------------------------------------------------------ W-1 (c): the chosen target becomes an ally

        /// <summary>F-028 "공격 대상 — 동료가 되면 잊는다": B (next to the hero) chosen with Tab, then recruited with the ribbon from the
        /// bag (window path, Roll 1) → the choice is forgotten and the attack target falls back to the default (A).</summary>
        [Test]
        public void F028_TheChosenTargetIsForgottenWhenItBecomesAnAlly()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 5);
            b.Hero("sparknut", 3, 2, 2);
            b.Bag("bond_ribbon", 1);
            PutSpec wb = b.Put("clodpup", 1, Side.Wild, 3, 2).Hp(1).Ai(WildAiState.Sleeping).Next(100);
            PutSpec wa = b.Put("clodpup", 1, Side.Wild, 6, 2).Ai(WildAiState.Sleeping).Next(100);
            b.Roll(1);
            GameSession s = AppRig.Attach(app, b);
            InputRouter r = app.Services.Router;
            app.ProcessFrame(InputFrame.None, 0f);
            Assert.AreEqual(wb.Id, r.Target.Id, "premise: B (distance 1) is the default");
            Key(app, GameKey.Tab);
            Key(app, GameKey.Tab);
            Assert.AreEqual(wb.Id, r.Target.ChosenId, "premise: B chosen (Tab → A → B)");

            int slot = -1;
            for (int i = 0; i < Bag.Slots; i++)
            {
                if (s.World.Bag[i] != null && s.World.Bag[i].ItemId == "bond_ribbon") slot = i;
            }
            WindowContext ctx = ((WindowBase)app.Services.Windows.Get(WindowId.Bag)).Context;
            StepResult res = ctx.Submit(Command.UseItem(slot, TargetRef.Creature(wb.Id)));
            Assert.IsTrue(res.Accepted);
            Assert.AreEqual(Side.Ally, s.World.Get(wb.Id).Side, "premise: recruited");
            Assert.IsNull(r.Target.ChosenId, "an ally is no longer the chosen target");
            Assert.AreEqual(wa.Id, r.Target.Id, "the default (A) again");
            Drive(app);
            Assert.IsNull(r.Target.ChosenId);
            Assert.AreEqual(wa.Id, r.Target.Id);
        }

        // ------------------------------------------------------------------ W-3: a rejected resume is never quiet

        /// <summary>
        /// F-028 R / IC-21d: a stored command whose rejection the click path would treat as quiet (a Travel to a known wall,
        /// F-027 4) still shows its reason line with the reject sound when R sends it, and the slot is empty afterwards. In play a
        /// stored Travel always points at a known non-wall cell (memory never shrinks, a new floor empties the slot), so the
        /// stored command is put in through <see cref="ResumeSlot.OnResult"/> with a real Interrupted result.
        /// </summary>
        [Test]
        public void F028_ARejectedResumeIsNeverQuietEvenForAWallTravel()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            InputRouter r = app.Services.Router;
            AppRig.ClickCell(app, new Pos(15, 2));
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            StepResult stop = s.LastResult;
            Assert.AreEqual(AutoStopReason.Interrupted, stop.AutoStop, "premise: interrupted");
            Drive(app);

            Command wall = Command.Travel(new Pos(0, 2));
            r.Resume.Clear();
            r.Resume.OnResult(wall, null, stop, s.World.Hero.Pos, s.World);
            Assert.AreSame(wall, r.Resume.Pending, "premise: stored");
            int rejects = app.Services.Sound.PlayCount("sfx_reject");
            string before = s.Fingerprint();

            Key(app, GameKey.R);

            Assert.AreSame(wall, r.LastIssued, "R sent it");
            Assert.IsFalse(s.LastResult.Accepted);
            Assert.IsTrue(InputMapper.IsSilentReject(wall, s.LastResult.Reject, s.World),
                "premise: outside R this rejection is quiet (F-027 4)");
            Assert.IsNotNull(app.Services.Notices.Current, "R: the reason line is shown");
            Assert.AreEqual(HudTexts.RejectLine(s.LastResult), app.Services.Notices.Current);
            Assert.IsTrue(app.Services.Notices.IsReject);
            Assert.AreEqual(rejects + 1, app.Services.Sound.PlayCount("sfx_reject"), "the reject sound");
            Assert.IsNull(r.Resume.Pending, "the slot stays empty");
            Assert.AreEqual(before, s.Fingerprint(), "a rejection changes nothing");
        }

        // ------------------------------------------------------------------ W-8: the router's skill path

        private static ScenarioBuilder Ac21(ContentDb db, out PutSpec a, out PutSpec b)
        {
            var sb = new ScenarioBuilder(db);
            sb.RoomKnown(9, 9);
            sb.Hero("sparknut", 1, 1, 1);
            a = sb.Put("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Sleeping).Next(100);
            b = sb.Put("clodpup", 1, Side.Wild, 1, 5).Ai(WildAiState.Sleeping).Next(100);
            return sb;
        }

        /// <summary>F-028 AC-21 (d) through the router (IC-21d Execute: <c>TrySkill(slot, Target.Id)</c>): after Tab → B, the
        /// Skill1 action through SubmitRaw and the HUD skill button "hud-move-1" both open the aim on B; with no Tab on A.</summary>
        [TestCase("action", true)]
        [TestCase("button", true)]
        [TestCase("action", false)]
        public void F028_AC21_d_TheRouterSkillPathAimsAtTheAttackTarget(string how, bool tab)
        {
            GameApp app = AppRig.Boot();
            GameSession s = AppRig.Attach(app, Ac21(AppRig.Db(app), out PutSpec a, out PutSpec b));
            CursorWindow cursor = (CursorWindow)app.Services.Windows.Get(WindowId.Cursor);
            if (cursor == null) Assert.Ignore("windows not installed");
            InputRouter r = app.Services.Router;
            app.ProcessFrame(InputFrame.None, 0f);
            if (tab) Key(app, GameKey.Tab);
            Assert.AreEqual(tab ? b.Id : a.Id, r.Target.Id, "premise: the attack target");
            string before = s.Fingerprint();

            RawInput raw = how == "button" ? RawInput.OfButton("hud-move-1") : RawInput.OfAction(KeyAction.Skill1);
            Assert.IsTrue(r.SubmitRaw(raw), "executed at the input-ready moment");

            Assert.AreEqual(CursorMode.Aim, cursor.Mode, "the aim opened");
            Assert.AreEqual(s.World.Get(tab ? b.Id : a.Id).Pos, cursor.Cell, "the first aim target = the attack target");
            Assert.AreEqual(before, s.Fingerprint(), "opening the aim changes nothing");
        }

        // ------------------------------------------------------------------ optional: distance-1 click / Q

        /// <summary>F-028 click rule 3 / Q: a visible wild at distance 1 (also diagonal) → <c>Move(dir, pickup: true)</c> (the basic
        /// attack), not Approach.</summary>
        [Test]
        public void F028_ADistance1WildClickAndQGiveMoveWithPickUp()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 5);
            b.Hero("sparknut", 1, 3, 3);
            PutSpec ne = b.Put("clodpup", 1, Side.Wild, 4, 2).Ai(WildAiState.Sleeping).Next(100);
            b.Put("clodpup", 1, Side.Wild, 8, 3).Ai(WildAiState.Sleeping).Next(100);
            World w = AppRig.Attach(app, b).World;

            Command click = InputMapper.Resolve(RawInput.OfClick(new Pos(4, 2)), new MapContext { World = w, Keys = KeyMap.Default() });
            Assert.AreEqual(CommandKind.Move, click.Kind, "click on the wild at distance 1");
            Assert.AreEqual(Dir.NE, click.Dir);
            Assert.IsTrue(click.Pickup);

            var target = new AttackTarget();
            target.Refresh(w);
            Assert.AreEqual(ne.Id, target.Id, "premise: the nearest wild is the attack target");
            Command q = InputMapper.Resolve(RawInput.OfAction(KeyAction.Approach), new MapContext { World = w, Keys = KeyMap.Default(), Target = target });
            Assert.AreEqual(CommandKind.Move, q.Kind, "Q with the target at distance 1");
            Assert.AreEqual(Dir.NE, q.Dir);
            Assert.IsTrue(q.Pickup);
        }
    }
}
