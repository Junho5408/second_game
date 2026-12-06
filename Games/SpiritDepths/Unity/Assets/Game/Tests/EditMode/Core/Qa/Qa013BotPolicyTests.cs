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
            Assert.LessOrEqual(t.MaxSearchStreak, 2, who);
            Assert.LessOrEqual(t.MaxNoTimeStreak, 10, who);
            Assert.AreNotEqual(RunResult.None, t.Result, who);
        }

        [Test]
        public void ASparknutVictory_EveryDecisionFollowsTheRuleOrder()
        {
            Qa013.Trace t = Qa013.Play(11, "sparknut");
            Assert.AreEqual(RunResult.Victory, t.Result, "premise");
            Assert.Greater(t.Decisions, 500, "premise: a long run");
            Assert.Greater(t.ActualRuleCounts.Count, 8, "premise: many rules fired: " + Qa013.Counts(t.ActualRuleCounts));
            AssertFaithful(t);
        }

        [Test]
        public void ALongRule9Walk_frostbun75_MakesProgressAndEnds()
        {
            Qa013.Trace t = Qa013.Play(75, "frostbun");
            Assert.GreaterOrEqual(t.MaxFallbackStreak, 20, "premise: rule 9 walks a long way (a revealed trap / spring cuts the Travel path)");
            AssertFaithful(t);
        }

        [Test]
        public void TheLongestWaitStreakOf900Runs_puddlit18()
        {
            Qa013.Trace t = Qa013.Play(18, "puddlit");
            Assert.GreaterOrEqual(t.MaxWaitStreak, 10, "premise: a visible wild the bot cannot reach for a while (rule 5)");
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
