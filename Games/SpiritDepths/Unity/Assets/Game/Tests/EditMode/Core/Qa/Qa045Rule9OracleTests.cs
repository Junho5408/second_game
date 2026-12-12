using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Bot;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 045 — review 045 W-2/W-3/W-4: the QA 013 oracle (<see cref="Qa013.PlanRule9"/> / <see cref="Qa013.Rule9Mismatch"/>)
    /// and the F-025 AC-08 checker (<c>Qa013.Ac08*</c>) are not vacuous.
    /// <list type="bullet">
    /// <item>W-2: a rule-9 decision with a target (frontier / stairs) is checked — the Move must be the "한 칸 다가가기" first
    /// step toward that target; Search / Wait only when no such Move would be accepted.</item>
    /// <item>W-3: the first step's tie-break (smallest d² to the goal, then the fixed direction order N, NE, E, SE, S, SW, W, NW)
    /// is checked for the target and for the sealed goal spot.</item>
    /// <item>W-4: crafted violations of AC-08 (a), (b), (c), fed through the same <see cref="Qa013.PlaySession"/> loop the Sims use
    /// (stub bots) or straight into the state machine, are each reported; every exemption (boss floor, hasted bound,
    /// icebound, slowed, teleport cut, goal change) suppresses only what AC-08 says it suppresses.</item>
    /// </list>
    /// </summary>
    public sealed class Qa045Rule9OracleTests
    {
        private static ScenarioBuilder B() => new ScenarioBuilder(Qa013.Db);

        // ---- W-2 / W-3: the rule-9 target and the first step ----

        [Test]
        public void W2_StairsTargetBehindARevealedTrap_OnlyTheStepTowardTheStairsFits()
        {
            ScenarioBuilder b = B().RoomKnown(9, 1).Trap("trap_spike", 7, 1, hidden: false).Stairs(9, 1);
            b.Hero("sparknut", 1, 6, 1);
            World w = b.Build().World;

            Qa013.SealedPlan plan = Qa013.PlanRule9(w);
            Assert.IsFalse(plan.Sealed);
            Assert.IsTrue(plan.HasTarget && plan.TargetIsStairs, "the target is the stairs (no frontier)");
            Assert.AreEqual(new Pos(9, 1), plan.Goal);

            Assert.IsNull(Qa013.Rule9Mismatch(w, Command.Move(Dir.E), plan));
            Assert.IsNotNull(Qa013.Rule9Mismatch(w, Command.Move(Dir.W), plan), "a step away from the stairs (the sealed-search answer)");
            Assert.IsNotNull(Qa013.Rule9Mismatch(w, Command.Search(), plan), "a Search although the step toward the stairs is valid");
            Assert.IsNotNull(Qa013.Rule9Mismatch(w, Command.Wait(), plan), "a Wait although the step toward the stairs is valid");
            Assert.AreEqual("Move(E)", new ReferenceBot().Decide(GameSession.FromWorld(w)).ToString());
        }

        /// <summary>The check is wired into the <see cref="Qa013.Play"/> loop the Sims use: a non-sealed rule-9 Move away from the
        /// stairs is a policy violation there; the reference bot's Moves are not.</summary>
        [Test]
        public void W2_ThePlayLoopChecksANonSealedRule9Move()
        {
            GameSession Room()
            {
                ScenarioBuilder b = B().RoomKnown(9, 1).Trap("trap_spike", 7, 1, hidden: false).Stairs(9, 1);
                b.Hero("sparknut", 1, 6, 1);
                return b.Build();
            }

            Qa013.Trace wrong = Run(Room(), s => Command.Move(Dir.W), maxCommands: 1);
            Assert.AreEqual(1, wrong.Violations.Count, string.Join("\n", wrong.Violations));
            StringAssert.Contains("rule 9 toward the stairs (9,1)", wrong.Violations[0]);
            Assert.AreEqual(1, wrong.Rule9TargetDecisions);

            Qa013.Trace bot = Run(Room(), null, maxCommands: 3);
            CollectionAssert.IsEmpty(bot.Violations, string.Join("\n", bot.Violations));
            Assert.GreaterOrEqual(bot.Rule9TargetDecisions, 1, "premise: rule 9 decided toward the stairs");
        }

        [Test]
        public void W2_FrontierTarget_TheWalkNearestFrontierWithYXTies_IsTheGoal()
        {
            // Room(20, 1) (only the cells near the hero are remembered) with a revealed trap at (3,1): the nearest frontier is
            // east of the trap; QA 013 W-1's corridor (seed 37). A Move west is not toward it.
            ScenarioBuilder b = B().Room(20, 1).Trap("trap_spike", 3, 1, hidden: false);
            b.Hero("sparknut", 1, 1, 1);
            World w = b.Build().World;

            Qa013.SealedPlan plan = Qa013.PlanRule9(w);
            Assert.IsTrue(plan.HasTarget && !plan.TargetIsStairs, "premise: a frontier target");
            Assert.Greater(plan.Goal.X, 3, "the frontier lies beyond the trap");
            Assert.IsNull(Qa013.Rule9Mismatch(w, Command.Move(Dir.E), plan));
            Assert.IsNotNull(Qa013.Rule9Mismatch(w, Command.Move(Dir.W), plan));
            Assert.IsNotNull(Qa013.Rule9Mismatch(w, Command.Search(), plan));
            Assert.IsNull(Qa013.Rule9Mismatch(w, new ReferenceBot().Decide(GameSession.FromWorld(w)), plan));
        }

        [Test]
        public void W2_FrontierTie_TheFirstInYXOrderIsTheTarget()
        {
            // RoomKnown(29, 3), hero (15,2); columns x 1 and x 29 forgotten (out of sight: distance 14), so x 2 and x 28 are frontier
            // cells, all at rule-9 walking distance 13. Revealed traps fill x 14 and x 16, so Travel reaches none of them (rule 8
            // gives nothing). §13.2 9번 "가장 가까운(동률 (y, x))": (2,1) is first → one step toward it is Move(NW)
            // ((14,1): d² 144 < (14,2): 145). The last of the tie in (y, x) order, (28,3), would give Move(SE).
            ScenarioBuilder b = B().RoomKnown(29, 3);
            for (int y = 1; y <= 3; y++) b.Trap("trap_spike", 14, y, hidden: false).Trap("trap_spike", 16, y, hidden: false);
            b.Hero("sparknut", 1, 15, 2);
            World w = b.Build().World;
            for (int y = 1; y <= 3; y++)
            {
                w.Floor.SetRemembered(new Pos(1, y), false);
                w.Floor.SetRemembered(new Pos(29, y), false);
            }
            Assert.IsFalse(w.IsPartyVisible(new Pos(1, 2)) || w.IsPartyVisible(new Pos(29, 2)), "premise: the forgotten columns are out of sight");

            Qa013.SealedPlan plan = Qa013.PlanRule9(w);
            Assert.IsTrue(plan.HasTarget && !plan.TargetIsStairs);
            Assert.AreEqual(new Pos(2, 1), plan.Goal, "the first frontier cell in (y, x) order among the nearest");
            Assert.AreEqual("Move(NW)", Qa013.ExpectedRule9(w, plan, out _).ToString());
            Assert.IsNotNull(Qa013.Rule9Mismatch(w, Command.Move(Dir.SE), plan), "toward the last of the tie");
            Assert.AreEqual("Move(NW)", new ReferenceBot().Decide(GameSession.FromWorld(w)).ToString());
        }

        [Test]
        public void W2_W3_TargetTieBreak_SmallestDistanceSquaredWins()
        {
            // Revealed traps fill column x 5, so Travel cannot reach the stairs (9,2); rule 9 walks across. From (1,2) the
            // cells (2,1), (2,2), (2,3) are all one step closer; (2,2) has the smallest d² to (9,2) → Move(E), not NE (first in
            // the direction order) nor SE.
            ScenarioBuilder b = B().RoomKnown(9, 3).Trap("trap_spike", 5, 1, hidden: false).Trap("trap_spike", 5, 2, hidden: false)
                .Trap("trap_spike", 5, 3, hidden: false).Stairs(9, 2);
            b.Hero("sparknut", 1, 1, 2);
            World w = b.Build().World;

            Qa013.SealedPlan plan = Qa013.PlanRule9(w);
            Assert.IsTrue(plan.HasTarget && plan.TargetIsStairs);
            Assert.AreEqual("Move(E)", Qa013.ExpectedRule9(w, plan, out int candidates).ToString());
            Assert.AreEqual(3, candidates, "premise: three one-step-closer neighbours");
            Assert.IsNotNull(Qa013.Rule9Mismatch(w, Command.Move(Dir.NE), plan), "one step closer but a larger d²");
            Assert.IsNotNull(Qa013.Rule9Mismatch(w, Command.Move(Dir.SE), plan), "one step closer but a larger d²");
            Assert.AreEqual("Move(E)", new ReferenceBot().Decide(GameSession.FromWorld(w)).ToString());
        }

        [Test]
        public void W2_W3_TargetTieBreak_EqualDistanceSquared_TheFixedDirectionOrderWins()
        {
            // Wall (3,2) with revealed traps (3,1) and (3,3): Travel cannot pass, rule 9 can. From (2,2) to the stairs (4,2) the
            // candidates (3,1) and (3,3) are both one step closer with d² 2 → NE comes before SE in the fixed order.
            ScenarioBuilder b = B().RoomKnown(9, 3).Wall((3, 2)).Trap("trap_spike", 3, 1, hidden: false).Trap("trap_spike", 3, 3, hidden: false)
                .Stairs(4, 2);
            b.Hero("sparknut", 1, 2, 2);
            World w = b.Build().World;

            Qa013.SealedPlan plan = Qa013.PlanRule9(w);
            Assert.IsTrue(plan.HasTarget && plan.TargetIsStairs);
            Assert.AreEqual("Move(NE)", Qa013.ExpectedRule9(w, plan, out int candidates).ToString());
            Assert.AreEqual(2, candidates);
            Assert.IsNotNull(Qa013.Rule9Mismatch(w, Command.Move(Dir.SE), plan), "the later direction of an equal d² pair");
            Assert.AreEqual("Move(NE)", new ReferenceBot().Decide(GameSession.FromWorld(w)).ToString());
        }

        [Test]
        public void W2_TargetButTheStepWouldBeRejected_SearchIsExpected()
        {
            // Icebound (R-003): the Move toward the stairs would be rejected → Search (9번 "첫 걸음이 없으면 Search").
            ScenarioBuilder b = B().RoomKnown(9, 1).Trap("trap_spike", 7, 1, hidden: false).Stairs(9, 1);
            b.Hero("sparknut", 1, 6, 1).Status("icebound", 5);
            World w = b.Build().World;

            Qa013.SealedPlan plan = Qa013.PlanRule9(w);
            Assert.IsTrue(plan.HasTarget);
            Assert.IsNull(Qa013.Rule9Mismatch(w, Command.Search(), plan));
            Assert.IsNotNull(Qa013.Rule9Mismatch(w, Command.Move(Dir.E), plan), "a Move that would be rejected");
            Assert.AreEqual("Search()", new ReferenceBot().Decide(GameSession.FromWorld(w)).ToString());
        }

        [Test]
        public void W3_SealedTieBreak_SmallestDistanceSquaredToTheGoalSpot()
        {
            // AC-07 room, hero (1,1), goal S_0 = (3,2): (2,1) [E] and (2,2) [SE] are one step closer; d² 2 vs 1 → Move(SE).
            ScenarioBuilder b = B().RoomKnown(13, 4).Wall((9, 1), (9, 3), (9, 4)).SecretDoor((9, 2)).Stairs(12, 2).Light(500);
            b.Hero("sparknut", 1, 1, 1);
            World w = b.Build().World;

            Qa013.SealedPlan plan = Qa013.PlanRule9(w);
            Assert.IsTrue(plan.Sealed);
            Assert.AreEqual(new Pos(3, 2), plan.Goal);
            Assert.AreEqual("Move(SE)", Qa013.ExpectedRule9(w, plan, out int candidates).ToString());
            Assert.AreEqual(2, candidates);
            Assert.IsNotNull(Qa013.SealedMismatch(w, Command.Move(Dir.E), plan), "one step closer, larger d², first in the order");
            Assert.AreEqual("Move(SE)", new ReferenceBot().Decide(GameSession.FromWorld(w)).ToString());
        }

        // ---- W-4: the AC-08 checker reports crafted violations ----

        /// <summary>The AC-07 room with the secret door (9,2) walled up and no stairs: a sealed area with nothing to reveal
        /// (A 32, k 2, S_0 (3,2), S_1 (6,2), D 5, P 8 — generation never makes this on a normal floor, so every AC-08 bound can
        /// be exceeded here).</summary>
        private static GameSession NoDoorRoom(int floor = 1, string status = null, int amount = 0)
        {
            ScenarioBuilder b = B().RoomKnown(13, 4).Wall((9, 1), (9, 2), (9, 3), (9, 4)).Light(500);
            if (floor != 1) b.Floor(floor);
            PutSpec hero = b.Hero("sparknut", 1, 1, 2);
            if (status != null) hero.Status(status, amount);
            GameSession s = b.Build();
            Assert.AreEqual(floor, s.World.Floor.Number, "premise: floor");
            Qa013.SealedPlan plan = Qa013.PlanRule9(s.World);
            Assert.IsTrue(plan.Sealed, "premise: sealed");
            CollectionAssert.AreEqual(new[] { new Pos(3, 2), new Pos(6, 2) }, plan.Spots, "premise: k 2");
            Assert.AreEqual(8, plan.P, "premise: P 8");
            return s;
        }

        private static Qa013.Trace Run(GameSession s, Func<GameSession, Command> decide, int maxTime = 15000, int maxCommands = 60000) =>
            Qa013.PlaySession(s, 0, "sparknut", maxTime, maxCommands, null, true, null, decide);

        private static Command SearchForever(GameSession s) => Command.Search();

        /// <summary>(1,2) ↔ (2,2) in the no-door room: every Move is toward S_0 = (3,2)'s side and back.</summary>
        private static Command BackAndForth(GameSession s) => Command.Move(s.World.Hero.Pos.X == 1 ? Dir.E : Dir.W);

        private static List<string> Kinds(Qa013.Trace t)
        {
            var kinds = new List<string>();
            foreach (string v in t.Ac08Violations) kinds.Add(v.Substring(0, 3));
            return kinds;
        }

        [Test]
        public void W4_RealBotInASealedAreaWithoutADoor_OnlyTheSegmentBoundIsReported()
        {
            Qa013.Trace t = Run(NoDoorRoom(), null, maxTime: 100);

            CollectionAssert.IsEmpty(t.Violations, "the bot follows 봉인 탐색 here (the oracle agrees): " + string.Join("\n", t.Violations));
            CollectionAssert.AreEqual(new[] { "(b)" }, Kinds(t), string.Join("\n", t.Ac08Violations));
            Assert.LessOrEqual(t.MaxNormalSearchStreak, 4, "premise: ⌈P / 2⌉ Searches per phase");
            Assert.Greater(t.SealedGoalNotFirst, 0, "premise: the goal moved on to S_1");
            Assert.Greater(t.RevisitCheckedMoves, 0, "premise: sealed Moves went through the revisit check");
        }

        [TestCase(5)]
        [TestCase(10)]
        public void W4_BossFloors_AreExempt(int floor)
        {
            Qa013.Trace t = Run(NoDoorRoom(floor), null, maxTime: 100);

            CollectionAssert.IsEmpty(t.Ac08Violations, "boss floor " + floor + ": no AC-08 bound");
            Assert.Greater(t.SealedBossFloorDecisions, 0, "premise: sealed decisions on the boss floor");
        }

        [TestCase(4)]
        [TestCase(6)]
        [TestCase(9)]
        public void W4_NormalFloorsNextToTheBossFloors_AreChecked(int floor)
        {
            Qa013.Trace t = Run(NoDoorRoom(floor), null, maxTime: 100);

            CollectionAssert.AreEqual(new[] { "(b)" }, Kinds(t), "floor " + floor);
        }

        [Test]
        public void W4_a_SixSearchesInARow_AreReported_FiveAreNot()
        {
            Qa013.Trace five = Run(NoDoorRoom(), SearchForever, maxCommands: 5);
            Qa013.Trace six = Run(NoDoorRoom(), SearchForever, maxCommands: 6);

            CollectionAssert.IsEmpty(five.Ac08Violations, string.Join("\n", five.Ac08Violations));
            CollectionAssert.AreEqual(new[] { "(a)" }, Kinds(six), string.Join("\n", six.Ac08Violations));
            StringAssert.Contains("6 Searches", six.Ac08Violations[0]);
        }

        [Test]
        public void W4_a_Hasted_TheBoundIsTen()
        {
            Qa013.Trace ten = Run(NoDoorRoom(status: "hasted", amount: 50), SearchForever, maxCommands: 10);
            Qa013.Trace eleven = Run(NoDoorRoom(status: "hasted", amount: 50), SearchForever, maxCommands: 11);

            CollectionAssert.IsEmpty(ten.Ac08Violations, string.Join("\n", ten.Ac08Violations));
            CollectionAssert.AreEqual(new[] { "(a)" }, Kinds(eleven), string.Join("\n", eleven.Ac08Violations));
            StringAssert.Contains("> 10", eleven.Ac08Violations[0]);
        }

        [Test]
        public void W4_a_b_Icebound_ExemptsTheStreakAndTheSegment()
        {
            Qa013.Trace t = Run(NoDoorRoom(status: "icebound", amount: 5), SearchForever, maxTime: 100);

            Assert.Greater(t.MaxNormalSearchStreak, 5, "premise: a long Search streak");
            CollectionAssert.IsEmpty(t.Ac08Violations, "icebound during the streak and the segment");
        }

        [Test]
        public void W4_b_Slowed_ExemptsOnlyTheSegment_TheSearchStreakIsStillReported()
        {
            Qa013.Trace slowed = Run(NoDoorRoom(status: "slowed", amount: 5), SearchForever, maxTime: 100);
            Qa013.Trace plain = Run(NoDoorRoom(), SearchForever, maxTime: 100);

            CollectionAssert.AreEqual(new[] { "(a)" }, Kinds(slowed), "slowed exempts (b), not (a): " + string.Join("\n", slowed.Ac08Violations));
            CollectionAssert.AreEquivalent(new[] { "(a)", "(b)" }, Kinds(plain), string.Join("\n", plain.Ac08Violations));
        }

        [Test]
        public void W4_b_Slowed_RealBot_TheSegmentIsExempt()
        {
            Qa013.Trace t = Run(NoDoorRoom(status: "slowed", amount: 5), null, maxTime: 100);

            CollectionAssert.IsEmpty(t.Ac08Violations, string.Join("\n", t.Ac08Violations));
            Assert.Greater(t.SealedSegments, 0, "premise");
        }

        [Test]
        public void W4_c_AMoveBackOntoACellTowardTheSameGoalSpot_IsReported()
        {
            Qa013.Trace t = Run(NoDoorRoom(), BackAndForth, maxCommands: 2);

            CollectionAssert.AreEqual(new[] { "(c)" }, Kinds(t), string.Join("\n", t.Ac08Violations));
            StringAssert.Contains("(1,2)", t.Ac08Violations[0]);
            Assert.AreEqual(1, t.Violations.Count, "the oracle accepts Move(E) (the d² step toward S_0) and rejects the step back: "
                                                    + string.Join("\n", t.Violations));
        }

        [Test]
        public void W4_c_Slowed_DoesNotExemptTheRevisitCheck()
        {
            Qa013.Trace t = Run(NoDoorRoom(status: "slowed", amount: 20), BackAndForth, maxCommands: 2);

            CollectionAssert.AreEqual(new[] { "(c)" }, Kinds(t), string.Join("\n", t.Ac08Violations));
        }

        [Test]
        public void W4_c_AGoalChange_RestartsTheRevisitCheck()
        {
            // Search 0, 2, 4 → Move(E) at 6 → Search at 7 → Move(W) at 9: τ 9 → the goal is S_1, the check starts again, so
            // stepping back onto (1,2) is allowed (AC-08 (c) "목표 지점이 바뀌면 새로 센다").
            var script = new Queue<Command>(new[]
            {
                Command.Search(), Command.Search(), Command.Search(), Command.Move(Dir.E), Command.Search(), Command.Move(Dir.W),
            });
            Qa013.Trace t = Run(NoDoorRoom(), s => script.Dequeue(), maxCommands: 6);

            CollectionAssert.IsEmpty(t.Ac08Violations, string.Join("\n", t.Ac08Violations));

            // Control: the same steps inside one phase (no Search between them) are reported.
            var inPhase = new Queue<Command>(new[] { Command.Search(), Command.Search(), Command.Search(), Command.Move(Dir.E), Command.Move(Dir.W) });
            Qa013.Trace c = Run(NoDoorRoom(), s => inPhase.Dequeue(), maxCommands: 5);
            CollectionAssert.AreEqual(new[] { "(c)" }, Kinds(c), string.Join("\n", c.Ac08Violations));
        }

        // ---- W-4: the state machine directly (teleport cut, floor change) ----

        private sealed class Machine
        {
            internal readonly World W;
            internal readonly Qa013.SealedPlan Plan;
            internal readonly Qa013.Trace T = new Qa013.Trace();
            internal readonly Qa013.Ac08State Ac = new Qa013.Ac08State();

            internal Machine()
            {
                W = NoDoorRoom().World;
                Plan = Qa013.PlanRule9(W);
            }

            /// <summary>One sealed decision <paramref name="c"/> at <paramref name="at"/> turns on <paramref name="floor"/> whose step
            /// ends at <paramref name="end"/> with the hero on <paramref name="to"/> (teleported there if <paramref name="teleport"/>).</summary>
            internal void Step(Command c, double at, double end, int floor = 1, Pos? to = null, bool teleport = false)
            {
                W.SetNow(GameTime.FromDouble(at));
                Pos before = W.Hero.Pos;
                Qa013.Ac08Decide(W, T, Ac, c, true, Plan, W.Now, floor);
                if (to.HasValue) W.Hero.Pos = to.Value;
                W.SetNow(GameTime.FromDouble(end));
                Ac.StepTeleport = teleport;
                Qa013.Ac08AfterStep(W, T, Ac, c, true, Plan, before, floor);
            }

            internal void End(double at)
            {
                W.SetNow(GameTime.FromDouble(at));
                Qa013.Ac08End(W, T, Ac);
            }
        }

        [TestCase(false, 1)]
        [TestCase(true, 0)]
        public void W4_b_ATeleportCutsTheSegment(bool teleport, int expectedViolations)
        {
            // Sealed decisions (Wait: neither (a) nor (c)) every 2 turns from 0 to 88; the step of the decision at 40 teleports.
            // 0 → 42 and 42 → 90 are both ≤ 52 turns; uncut, 0 → 90 is not.
            var m = new Machine();
            for (int i = 0; i <= 88; i += 2) m.Step(Command.Wait(), i, i + 2, teleport: teleport && i == 40);
            m.End(90);

            Assert.AreEqual(expectedViolations, m.T.Ac08Violations.Count, string.Join("\n", m.T.Ac08Violations));
            Assert.AreEqual(teleport ? 2 : 1, m.T.SealedSegments);
        }

        [Test]
        public void W4_b_ASegmentDoesNotCrossAFloor_ButEachFloorIsChecked()
        {
            var cut = new Machine();
            for (int i = 0; i <= 38; i += 2) cut.Step(Command.Wait(), i, i + 2, floor: 2);
            for (int i = 40; i <= 88; i += 2) cut.Step(Command.Wait(), i, i + 2, floor: 3);
            cut.End(90);
            CollectionAssert.IsEmpty(cut.T.Ac08Violations, "40 turns on floor 2, 50 on floor 3");
            Assert.AreEqual(2, cut.T.SealedSegments);

            var longOnOne = new Machine();
            for (int i = 0; i <= 38; i += 2) longOnOne.Step(Command.Wait(), i, i + 2, floor: 2);
            for (int i = 40; i <= 98; i += 2) longOnOne.Step(Command.Wait(), i, i + 2, floor: 3);
            longOnOne.End(100);
            CollectionAssert.AreEqual(new[] { "(b)" }, Kinds(longOnOne.T), "60 turns on floor 3");
        }

        [Test]
        public void W4_c_ATeleportRestartsTheRevisitCheck()
        {
            // Move (1,2) → (2,2), then back onto (1,2) toward the same goal spot: reported — unless the first step teleported.
            var plain = new Machine();
            plain.Step(Command.Move(Dir.E), 0, 1, to: new Pos(2, 2));
            plain.Step(Command.Move(Dir.W), 1, 2, to: new Pos(1, 2));
            CollectionAssert.AreEqual(new[] { "(c)" }, Kinds(plain.T));

            var tp = new Machine();
            tp.Step(Command.Move(Dir.E), 0, 1, to: new Pos(2, 2), teleport: true);
            tp.Step(Command.Move(Dir.W), 1, 2, to: new Pos(1, 2));
            CollectionAssert.IsEmpty(tp.T.Ac08Violations);
        }

        [Test]
        public void W4_a_AStreakDoesNotCrossAFloor()
        {
            var m = new Machine();
            for (int i = 0; i < 4; i++) m.Step(Command.Search(), 2 * i, 2 * i + 2, floor: 2);
            for (int i = 4; i < 8; i++) m.Step(Command.Search(), 2 * i, 2 * i + 2, floor: 3);
            m.End(16);
            CollectionAssert.IsEmpty(m.T.Ac08Violations, "4 + 4 Searches on two floors");

            var one = new Machine();
            for (int i = 0; i < 8; i++) one.Step(Command.Search(), 2 * i, 2 * i + 2, floor: 3);
            one.End(16);
            CollectionAssert.AreEqual(new[] { "(a)" }, Kinds(one.T), "8 Searches on one floor");
        }

        // ---- SPIRITDEPTHS-054: the frozen-ally exemption of AC-08 (a)(b) — that case and nothing wider ----

        /// <summary>The no-door room (hero (1,2), S_0 (3,2): the "한 칸 다가가기" step is Move(E) onto (2,2)) with an ally at
        /// (<paramref name="allyX"/>, <paramref name="allyY"/>), icebound for <paramref name="iceTurns"/> (0 = not frozen).</summary>
        private static GameSession AllyRoom(int allyX, int allyY, int iceTurns, string heroStatus = null, int wildX = 0, int wildY = 0)
        {
            // Party mode Fight: the bot's MODE rule has nothing to do, so its decision here is rule 9's.
            ScenarioBuilder b = B().RoomKnown(13, 4).Wall((9, 1), (9, 2), (9, 3), (9, 4)).Light(500).Mode(PartyMode.Fight);
            PutSpec hero = b.Hero("sparknut", 1, 1, 2);
            if (heroStatus != null) hero.Status(heroStatus, 50);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, allyX, allyY);
            if (iceTurns > 0) ally.Status("icebound", iceTurns);
            if (wildX > 0) b.Put("clodpup", 1, Side.Wild, wildX, wildY).Ai(WildAiState.Sleeping).Next(1000);
            GameSession s = b.Build();
            Qa013.SealedPlan plan = Qa013.PlanRule9(s.World);
            Assert.IsTrue(plan.Sealed, "premise: sealed");
            Assert.AreEqual(new Pos(3, 2), plan.Goal, "premise: S_0 = (3,2)");
            if (wildX == 0) CollectionAssert.AreEqual(new[] { new Pos(3, 2), new Pos(6, 2) }, plan.Spots, "premise: k 2");
            return s;
        }

        /// <summary>The reviewer's 051 R-1 room: rule 9 toward the stairs (9,1) (no frontier), hero (6,1); the first step E enters
        /// (7,1) (a revealed trap, not blocking rule 9), where an ally stands — icebound for <paramref name="iceTurns"/> (0 = not).</summary>
        private static GameSession StairsAllyRoom(int iceTurns)
        {
            ScenarioBuilder b = B().RoomKnown(9, 1).Trap("trap_spike", 7, 1, hidden: false).Stairs(9, 1).Mode(PartyMode.Fight);
            b.Hero("sparknut", 1, 6, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 7, 1);
            if (iceTurns > 0) ally.Status("icebound", iceTurns);
            GameSession s = b.Build();
            Qa013.SealedPlan plan = Qa013.PlanRule9(s.World);
            Assert.IsTrue(plan.HasTarget && plan.TargetIsStairs && !plan.Sealed, "premise: a stairs target");
            return s;
        }

        private static bool AllySwap(GameSession s, Command c) => Qa013.IceboundAllySwapSearch(s.World, Qa013.PlanRule9(s.World), c);

        [Test]
        public void S054_TheCase_ASealedSearchBecauseTheSwapWithAFrozenAllyWouldBeRejected()
        {
            GameSession s = AllyRoom(2, 2, 20);
            Qa013.SealedPlan plan = Qa013.PlanRule9(s.World);
            Assert.IsFalse(Qa013.ValidNow(s.World, Command.Move(Dir.E)), "premise: the swap with the frozen ally is rejected");
            Assert.AreEqual("Search()", Qa013.ExpectedRule9(s.World, plan, out _).ToString(), "§13.2 봉인 탐색 6: Search instead of Move");
            Assert.AreEqual("Search()", new ReferenceBot().Decide(s).ToString(), "the reference bot issues that Search");
            Assert.IsTrue(AllySwap(s, Command.Search()));
        }

        [Test]
        public void S054_NotWider_OnlyThatSearchCounts()
        {
            Assert.IsFalse(AllySwap(AllyRoom(2, 2, 20), Command.Wait()), "a Wait is not a Search");
            Assert.IsFalse(AllySwap(AllyRoom(2, 2, 20), Command.Move(Dir.NE)), "a Move is not a Search");
            Assert.IsFalse(AllySwap(AllyRoom(2, 2, 0), Command.Search()), "the ally is not frozen: the swap would be accepted");
            Assert.IsFalse(AllySwap(AllyRoom(2, 1, 20), Command.Search()), "the frozen ally is not on the first step (2,2)");
            Assert.IsFalse(AllySwap(AllyRoom(2, 2, 20, heroStatus: "icebound"), Command.Search()),
                "the hero is icebound: R-003 rejects the Move because of the hero (the hero's own exemption)");

            // A Search with a wild in sight is not rule 9's (§13.2: rule 5 handles a visible wild), even with the frozen ally on
            // the first step; the same room with the wild behind the wall (out of sight) is the case.
            GameSession wildInSight = AllyRoom(2, 2, 20, wildX: 8, wildY: 4);
            Assert.AreEqual(1, Qa013.VisibleWilds(wildInSight.World).Count, "premise: the wild is in sight");
            Assert.AreEqual("Search-with-enemy", Qa013.Actual(wildInSight.World, Command.Search()), "premise: not rule 9's Search");
            Assert.IsFalse(AllySwap(wildInSight, Command.Search()), "a Search with a wild in sight");
            GameSession wildHidden = AllyRoom(2, 2, 20, wildX: 11, wildY: 2);
            Assert.AreEqual(0, Qa013.VisibleWilds(wildHidden.World).Count, "premise: the wild is out of sight");
            Assert.IsTrue(AllySwap(wildHidden, Command.Search()), "control: out of sight, the case again");

            // On the goal spot the Search is step 6's own Search, not one instead of a Move.
            GameSession onSpot = AllyRoom(4, 2, 20);
            onSpot.World.Hero.Pos = new Pos(3, 2);
            Qa013.SealedPlan spotPlan = Qa013.PlanRule9(onSpot.World);
            Assert.AreEqual(new Pos(3, 2), spotPlan.Goal, "premise: the hero stands on S_0");
            Assert.IsFalse(Qa013.IceboundAllySwapSearch(onSpot.World, spotPlan, Command.Search()));

            // Rule 9 with a target (not sealed) IS the case for AC-08 (a) "9번이" (Orchestrator ruling on the 051 review R-1);
            // the same target with a non-frozen ally on the first step is not (the swap would be accepted).
            World w = StairsAllyRoom(20).World;
            Qa013.SealedPlan target = Qa013.PlanRule9(w);
            Assert.AreEqual("Search()", Qa013.ExpectedRule9(w, target, out _).ToString(), "premise: Search instead of the rejected swap");
            Assert.IsTrue(Qa013.IceboundAllySwapSearch(w, target, Command.Search()), "rule 9 toward the stairs: the case for (a)");
            Assert.IsFalse(Qa013.IceboundAllySwapSearch(w, target, Command.Wait()), "a Wait toward the stairs is not a Search");
            World thawed = StairsAllyRoom(0).World;
            Qa013.SealedPlan thawedTarget = Qa013.PlanRule9(thawed);
            Assert.AreEqual("Move(E)", Qa013.ExpectedRule9(thawed, thawedTarget, out _).ToString(), "premise: the swap is accepted");
            Assert.IsFalse(Qa013.IceboundAllySwapSearch(thawed, thawedTarget, Command.Search()), "a non-frozen ally on the step");
        }

        [Test]
        public void S054_a_TargetMode_TheReferenceBotsSearchStreakIsExempt_AStreakWithoutTheCaseIsStillReported()
        {
            // 051 review R-1 probe: the reference bot faces the frozen ally on its first step toward the stairs and Searches (rule 9,
            // target branch) until the ice ends — a spec-compliant streak > 5, exempt from (a). Policy is checked on every decision.
            Qa013.Trace frozen = Run(StairsAllyRoom(50), null, maxTime: 30);
            Assert.Greater(frozen.IceboundAllySwapTargetSearches, 5, "premise: the case, in a streak > 5");
            Assert.AreEqual(0, frozen.IceboundAllySwapSearches, "premise: no sealed decision here");
            Assert.Greater(frozen.MaxNormalSearchStreak, 5, "premise: a long Search streak");
            CollectionAssert.IsEmpty(frozen.Violations, "the bot follows §13.2: " + string.Join("\n", frozen.Violations));
            CollectionAssert.IsEmpty(frozen.Ac08Violations, string.Join("\n", frozen.Ac08Violations));

            // The same room with the ally not frozen and crafted Searches: no case, the streak is reported as (a) (and only (a):
            // there is no sealed segment toward a target).
            Qa013.Trace plain = Run(StairsAllyRoom(0), SearchForever, maxTime: 30);
            Assert.AreEqual(0, plain.IceboundAllySwapTargetSearches + plain.IceboundAllySwapSearches);
            CollectionAssert.AreEqual(new[] { "(a)" }, Kinds(plain), string.Join("\n", plain.Ac08Violations));
        }

        [Test]
        public void S054_a_b_TheExemptionSuppressesTheStreakAndTheSegmentThatHoldIt()
        {
            // The same Search-forever run with and without the frozen ally on the first step (plain: (a) and (b) are reported).
            Qa013.Trace frozen = Run(AllyRoom(2, 2, 20), SearchForever, maxTime: 100);
            Qa013.Trace plain = Run(AllyRoom(2, 1, 20), SearchForever, maxTime: 100);

            Assert.Greater(frozen.IceboundAllySwapSearches, 0, "premise: the case occurred");
            Assert.Greater(frozen.MaxNormalSearchStreak, 5, "premise: a long Search streak");
            CollectionAssert.IsEmpty(frozen.Ac08Violations, string.Join("\n", frozen.Ac08Violations));
            Assert.AreEqual(0, plain.IceboundAllySwapSearches);
            CollectionAssert.AreEquivalent(new[] { "(a)", "(b)" }, Kinds(plain), string.Join("\n", plain.Ac08Violations));
        }

        [Test]
        public void S054_c_TheRevisitCheckIsNotExempt()
        {
            // Search (the frozen-ally case), then the step-back loop of W4_c: (c) is still reported.
            var script = new Queue<Command>(new[] { Command.Search(), Command.Move(Dir.NE), Command.Move(Dir.SW) });
            Qa013.Trace t = Run(AllyRoom(2, 2, 20), s => script.Count > 0 ? script.Dequeue() : Command.Wait(), maxCommands: 3);

            Assert.AreEqual(1, t.IceboundAllySwapSearches, "premise: the first decision is the case");
            CollectionAssert.AreEqual(new[] { "(c)" }, Kinds(t), string.Join("\n", t.Ac08Violations));
        }

        [Test]
        public void S054_a_AStreakWithoutTheCaseIsStillReported()
        {
            // Two Searches with the frozen ally on the first step (the case), Move(NE) to (2,1), then six Searches there (first
            // step SE onto the empty S_0: not the case). The first streak is exempt, the second is reported; the segment holds the
            // case, so (b) is exempt as a whole.
            var script = new Queue<Command>(new[] { Command.Search(), Command.Search(), Command.Move(Dir.NE) });
            Qa013.Trace t = Run(AllyRoom(2, 2, 40), s => script.Count > 0 ? script.Dequeue() : Command.Search(), maxCommands: 9);

            Assert.AreEqual(2, t.IceboundAllySwapSearches, "premise: only the first two Searches are the case");
            CollectionAssert.AreEqual(new[] { "(a)" }, Kinds(t), string.Join("\n", t.Ac08Violations));
            StringAssert.Contains("6 Searches", t.Ac08Violations[0]);
        }
    }
}
