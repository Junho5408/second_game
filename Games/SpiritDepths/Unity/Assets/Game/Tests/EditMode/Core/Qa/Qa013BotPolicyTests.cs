using NUnit.Framework;
using SpiritDepths.Core.Bot;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 013 — the reference bot against CONTENT §13.2 (+ DECISIONS 2026-12-06: knot order sturdy → nimble → resonance,
    /// rule 9 fallback), light companion of <c>Qa013BotPolicySimTests</c> (AD-22). Every decision of a real run is checked
    /// against QA's own reading of the rule order (<see cref="Qa013.Expected"/> / <see cref="Qa013.Actual"/>, the learn-score
    /// formula, the first-candidate / first-unidentified / small-fruit-first details, the nearest wild in rule 5, the 500-turn
    /// stairs rule), and the run is watched for stalls.
    /// </summary>
    public sealed class Qa013BotPolicyTests
    {
        private static void AssertFaithful(Qa013.Trace t)
        {
            string who = t.Summary();
            CollectionAssert.IsEmpty(t.Violations, who);
            Assert.AreEqual(0, t.LateFloorDecisionsNotHeadingDown, who + " — " + t.FirstLateExample);
            Assert.AreEqual(0, t.Rejected, who);
            Assert.AreEqual(0, t.FallbackRevisits, who + ": rule 9 walked in a loop");
            Assert.LessOrEqual(t.MaxWaitStreak, 30, who);
            CollectionAssert.IsEmpty(t.Ac08Violations, who + ": F-025 AC-08 (a)(b)(c)");
            Assert.LessOrEqual(t.MaxNoTimeStreak, 10, who);
            Assert.AreNotEqual(RunResult.None, t.Result, who);
        }

        [Test]
        public void ASparknutVictory_EveryDecisionFollowsTheRuleOrder()
        {
            Qa013.Trace t = Qa013.Play(1, "sparknut"); // re-chosen in SPIRITDEPTHS-045 (sparknut#11 is a defeat with the 043 data)
            Assert.AreEqual(RunResult.Victory, t.Result, "premise");
            Assert.Greater(t.Decisions, 500, "premise: a long run");
            Assert.Greater(t.ActualRuleCounts.Count, 8, "premise: many rules fired: " + Qa013.Counts(t.ActualRuleCounts));
            AssertFaithful(t);
        }

        [Test]
        public void ALongRule9Walk_frostbun110_MakesProgressAndEnds()
        {
            // the longest rule-9 streak of the 900 runs since SPIRITDEPTHS-045 (52 moves; frostbun#75 no longer walks by rule 9)
            Qa013.Trace t = Qa013.Play(110, "frostbun");
            Assert.GreaterOrEqual(t.MaxFallbackStreak, 20, "premise: rule 9 walks a long way (a revealed trap / spring cuts the Travel path)");
            AssertFaithful(t);
        }

        [Test]
        public void TheLongestWaitStreakOf900Runs_frostbun120()
        {
            // the longest wait streak of the 900 runs since SPIRITDEPTHS-045 (23; puddlit#18 no longer waits)
            Qa013.Trace t = Qa013.Play(120, "frostbun");
            Assert.GreaterOrEqual(t.MaxWaitStreak, 10, "premise: a visible wild the bot cannot reach for a while (rule 5)");
            AssertFaithful(t);
        }

        [Test]
        public void ASealedSecretRoom_puddlit196_IsSearchedOutWithinTheAc08Bounds()
        {
            // SPIRITDEPTHS-045: one of the 14 runs that searched in place until light 0 before 봉인 탐색 (§13.2 9번, 049);
            // floor 2, teleported into a sealed secret room (CONTENT §13.4 049 "퐁당이 #196 … 9턴 만에 나옴").
            Qa013.Trace t = Qa013.Play(196, "puddlit");
            Assert.Greater(t.SealedSegments, 0, "premise: a sealed-search segment on a normal floor");
            Assert.LessOrEqual(t.MaxSealedSegmentTurns, Qa013.SealedSegmentLimitTurns);
            AssertFaithful(t);
        }

        // ---- the oracle itself is not vacuous ----

        [Test]
        public void Oracle_DimLightWithFruit_ExpectsRule3AndRejectsAnythingElse()
        {
            ScenarioBuilder b = new ScenarioBuilder(Qa013.Db).Room(5, 3).Light(90).Bag("glow_fruit", 1).Bag("small_glow_fruit", 1);
            b.Hero("sparknut", 1, 1, 1);
            World w = b.Build().World;

            Assert.AreEqual("R3", Qa013.Expected(w));
            Assert.IsNotNull(Qa013.Mismatch(w, Command.Wait(), "R3", Qa013.Actual(w, Command.Wait())), "a wait instead of the fruit");
            int fruit = w.Bag[0].ItemId == "glow_fruit" ? 0 : 1;
            Assert.IsNotNull(Qa013.Mismatch(w, Command.UseItem(fruit), "R3", Qa013.Actual(w, Command.UseItem(fruit))),
                "the glow fruit before the small one");
            Assert.IsNull(Qa013.Mismatch(w, Command.UseItem(1 - fruit), "R3", Qa013.Actual(w, Command.UseItem(1 - fruit))));
            Assert.AreEqual(new ReferenceBot().Decide(GameSession.FromWorld(w)).ToString(), Command.UseItem(1 - fruit).ToString());
        }

        /// <summary>§13.2 "희미할 때 쉬지 않음" (SPIRITDEPTHS-043/045): dim light, no fruit, no spring, hp% 50 → rule 6 does not
        /// rest, so a Rest is caught; with a fruit in the bag, or light above lightDim, the rest is expected again.</summary>
        [Test]
        public void Oracle_DimWithoutFruit_ExpectsNoRest_AndARestIsCaught()
        {
            ScenarioBuilder b = new ScenarioBuilder(Qa013.Db).RoomKnown(9, 3).Stairs(9, 2).Light(150);
            b.Hero("sparknut", 1, 1, 2).Hp(12);
            World w = b.Build().World;

            Assert.AreEqual("R7-9", Qa013.Expected(w));
            Command rest = Command.Rest();
            Assert.IsNotNull(Qa013.Mismatch(w, rest, "R7-9", Qa013.Actual(w, rest)), "a rest at dim light without fruit");
            Assert.AreEqual("Travel((9,2))", new ReferenceBot().Decide(GameSession.FromWorld(w)).ToString());

            w.SetLight(151);
            Assert.AreEqual("REST", Qa013.Expected(w), "above lightDim the rest is expected");
            w.SetLight(150);
            w.Bag.Add("glow_fruit", 1, 20);
            Assert.AreEqual("R3", Qa013.Expected(w), "a fruit: rule 3 eats it first");
        }

        /// <summary>F-025 AC-07 room: QA's own 봉인 탐색 reading gives A 32, B 28, S_0 (3,2), S_1 (6,2), D 5, P 8, and catches a
        /// Search off the goal spot, a step away from it, and a Move on it.</summary>
        [Test]
        public void Oracle_SealedSearch_Ac07Room_PlanAndWrongCommandsAreCaught()
        {
            ScenarioBuilder b = new ScenarioBuilder(Qa013.Db).RoomKnown(13, 4).Wall((9, 1), (9, 3), (9, 4)).SecretDoor((9, 2)).Stairs(12, 2).Light(500);
            b.Hero("sparknut", 1, 1, 2);
            World w = b.Build().World;

            Qa013.SealedPlan plan = Qa013.PlanRule9(w);
            Assert.IsTrue(plan.Sealed);
            Assert.AreEqual(32, plan.AreaCells);
            Assert.AreEqual(28, plan.WallCells);
            CollectionAssert.AreEqual(new[] { new Core.Util.Pos(3, 2), new Core.Util.Pos(6, 2) }, plan.Spots);
            Assert.AreEqual(5, plan.D);
            Assert.AreEqual(8, plan.P);
            Assert.AreEqual(new Core.Util.Pos(3, 2), plan.Goal, "τ 0 → S_0");

            Assert.IsNull(Qa013.SealedMismatch(w, Command.Move(Core.Util.Dir.E), plan));
            Assert.IsNotNull(Qa013.SealedMismatch(w, Command.Search(), plan), "a Search off the goal spot");
            Assert.IsNotNull(Qa013.SealedMismatch(w, Command.Move(Core.Util.Dir.W), plan), "a step away from the goal spot");
            Assert.AreEqual(new ReferenceBot().Decide(GameSession.FromWorld(w)).ToString(), "Move(E)");

            ScenarioBuilder on = new ScenarioBuilder(Qa013.Db).RoomKnown(13, 4).Wall((9, 1), (9, 3), (9, 4)).SecretDoor((9, 2)).Stairs(12, 2).Light(500);
            on.Hero("sparknut", 1, 3, 2);
            World w2 = on.Build().World;
            Qa013.SealedPlan plan2 = Qa013.PlanRule9(w2);
            Assert.IsNull(Qa013.SealedMismatch(w2, Command.Search(), plan2));
            Assert.IsNotNull(Qa013.SealedMismatch(w2, Command.Move(Core.Util.Dir.E), plan2), "a Move on the goal spot");
        }

        [Test]
        public void Oracle_AVisibleWild_ExpectsRule5_AndAStepAwayIsCaught()
        {
            ScenarioBuilder b = new ScenarioBuilder(Qa013.Db).RoomKnown(9, 3);
            b.Hero("sparknut", 1, 3, 2);
            b.Put("clodpup", 1, Side.Wild, 8, 2).Ai(WildAiState.Sleeping).Next(1000);
            World w = b.Build().World;

            Assert.AreEqual("R5", Qa013.Expected(w));
            Command away = Command.Move(Core.Util.Dir.W);
            Assert.IsNotNull(Qa013.Mismatch(w, away, "R5", Qa013.Actual(w, away)), "a step away from the nearest wild");
            Command rest = Command.Rest();
            Assert.IsNotNull(Qa013.Mismatch(w, rest, "R5", Qa013.Actual(w, rest)), "rest with a wild in sight");
        }
    }
}
