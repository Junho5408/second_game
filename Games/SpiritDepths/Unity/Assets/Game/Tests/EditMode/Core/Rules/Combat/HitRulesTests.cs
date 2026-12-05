using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;

namespace SpiritDepths.Tests.Rules.Combat
{
    /// <summary>R-006 / R-007 arithmetic (HitRules, IC-10a): the GAME_RULES worked examples and the clamps.</summary>
    public class HitRulesTests
    {
        // R-007 "계산 예(시험 기준값)"
        [TestCase(4, 7, 6, 100, 100, 100, ExpectedResult = 6)]
        [TestCase(4, 7, 6, 110, 100, 100, ExpectedResult = 7)]
        [TestCase(4, 7, 6, 90, 100, 100, ExpectedResult = 6)]
        [TestCase(6, 7, 5, 100, 150, 125, ExpectedResult = 16)]
        [TestCase(6, 7, 6, 100, 67, 125, ExpectedResult = 6)]
        [TestCase(3, 1, 40, 90, 67, 100, ExpectedResult = 1)]
        public int R007_DamageExamples(int power, int atk, int def, int v, int e, int s) => HitRules.Damage(power, atk, def, v, e, s);

        [Test]
        public void R007_PowerZeroDealsNoDamageAndNoMinimum()
        {
            Assert.AreEqual(0, HitRules.Damage(0, 50, 0, 110, 150, 125));
        }

        [TestCase(90, 6, 4, ExpectedResult = 96)]
        [TestCase(90, 0, 40, ExpectedResult = 20)]
        [TestCase(90, 30, 0, ExpectedResult = 100)]
        [TestCase(75, 3, 4, ExpectedResult = 72)]
        public int R006_HitChanceClamps(int acc, int a, int d) => HitRules.HitChance(acc, a, d);

        [Test]
        public void R006_ConstantsMatchBalanceData()
        {
            BalanceDef b = BattleFixtures.Db.Balance;
            Assert.AreEqual(b.Get("hitMin"), HitRules.HitMin);
            Assert.AreEqual(b.Get("hitMax"), HitRules.HitMax);
            Assert.AreEqual(b.Get("hitAgiFactor"), HitRules.AgiFactor);
        }

        [Test]
        public void R007_StabIs125ForTheOwnElement150WithTheResonanceKnotAnd100Otherwise()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec knotted = b.Put("foxfire", 1, Side.Ally, 2, 1).Knot("resonance_knot");
            GameSession s = b.Build();
            World w = s.World;
            ContentDb db = w.Content;
            Assert.AreEqual(125, HitRules.Stab(w, w.Get(hero.Id), db.Move("spark_flick")));
            Assert.AreEqual(100, HitRules.Stab(w, w.Get(hero.Id), db.Move("splash_shot")));
            Assert.AreEqual(100, HitRules.Stab(w, w.Get(hero.Id), db.Move("bump")), "plain is always 100");
            Assert.AreEqual(150, HitRules.Stab(w, w.Get(knotted.Id), db.Move("spark_flick")));
        }

        [Test]
        public void R006_AlwaysHitForNoAccuracySleepingAsleepAndDazedTargets()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec awake = b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting);
            PutSpec sleeping = b.Put("clodpup", 1, Side.Wild, 3, 1).Ai(WildAiState.Sleeping);
            PutSpec asleep = b.Put("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Hunting).Status("asleep", 2);
            PutSpec dazed = b.Put("clodpup", 1, Side.Wild, 5, 1).Ai(WildAiState.Hunting).Status("dazed", 2);
            GameSession s = b.Build();
            World w = s.World;
            MoveDef bump = w.Content.Move("bump");
            Assert.IsFalse(HitRules.IsAlwaysHit(w, bump, w.Get(awake.Id)));
            Assert.IsTrue(HitRules.IsAlwaysHit(w, bump, w.Get(sleeping.Id)));
            Assert.IsTrue(HitRules.IsAlwaysHit(w, bump, w.Get(asleep.Id)));
            Assert.IsTrue(HitRules.IsAlwaysHit(w, bump, w.Get(dazed.Id)));
            Assert.IsTrue(HitRules.IsAlwaysHit(w, w.Content.Move("hearth_glow"), w.Get(awake.Id)), "accuracy —");
        }
    }
}
