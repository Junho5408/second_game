using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Rules.Combat
{
    /// <summary>
    /// F-004 battle judgement (M1: AC-01·02·03·06·07·08·12, M2: AC-04·05·11) and F-002 AC-02.
    /// F-004 setup: Room(5,5), hero 불씨톨 Lv1 (1,1), target adjacent at (2,1). The basic attack is Move(E).
    /// </summary>
    public class BattleJudgementTests
    {
        private static ScenarioBuilder Setup(out PutSpec hero, out PutSpec target, string targetSpecies = "clodpup")
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            hero = b.Hero("sparknut", 1, 1, 1);
            target = b.Put(targetSpecies, 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting);
            return b;
        }

        private static AttackResolvedEvent OnlyAttack(StepResult r)
        {
            List<AttackResolvedEvent> list = BattleFixtures.Events<AttackResolvedEvent>(r.Events);
            Assert.AreEqual(1, list.Count, "one attack resolution");
            return list[0];
        }

        [Test]
        public void F004_AC01_BumpHitsClodpupForSix()
        {
            ScenarioBuilder b = Setup(out PutSpec hero, out PutSpec target);
            b.Roll(96, 100); // hit chance 90 + 3×(6−4) = 96
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Move(Dir.E));
            AttackResolvedEvent a = OnlyAttack(r);
            Assert.IsTrue(a.Hit);
            Assert.AreEqual(6, a.Damage);
            Assert.AreEqual("bump", a.MoveId);
            Assert.AreEqual(10, s.World.Get(target.Id).Hp);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void F004_AC02_Roll97MissesAndTheTurnIsSpent()
        {
            ScenarioBuilder b = Setup(out PutSpec hero, out PutSpec target);
            b.Roll(97);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Move(Dir.E));
            Assert.IsFalse(OnlyAttack(r).Hit);
            Assert.AreEqual(16, s.World.Get(target.Id).Hp);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Get(hero.Id).NextTime);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.AreEqual(new Pos(1, 1), s.World.Get(hero.Id).Pos, "a bump does not move");
        }

        [TestCase(110, ExpectedResult = 7)]
        [TestCase(90, ExpectedResult = 6)]
        public int F004_AC03_VarianceBounds(int v)
        {
            ScenarioBuilder b = Setup(out _, out PutSpec target);
            b.Roll(1, v);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(16 - OnlyAttack(r).Damage, s.World.Get(target.Id).Hp);
            return OnlyAttack(r).Damage;
        }

        [Test]
        public void F004_AC04_SparkFlickOnFrostcapIsStrongForSixteenAndFaints()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec frostcap = b.Put("frostcap", 1, Side.Wild, 4, 1).Ai(WildAiState.Hunting); // distance 3
            b.Roll(99, 100); // 90 + 3×(6−3) = 99
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(4, 1)));
            AttackResolvedEvent a = OnlyAttack(r);
            Assert.IsTrue(a.Hit);
            Assert.AreEqual(16, a.Damage);
            Assert.AreEqual(150, a.Effectiveness);
            Assert.IsNull(s.World.Get(frostcap.Id), "서리갓 (HP 13) fainted");
            Assert.AreEqual(1, BattleFixtures.Events<CreatureFaintedEvent>(r.Events).Count);
            Assert.IsTrue(BattleFixtures.AnyLineContains(r, "상성 유리!"));
        }

        [Test]
        public void F004_AC05_SparkFlickOnDiverbugIsWeakForSix()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec bug = b.Put("diverbug", 1, Side.Wild, 3, 1).Ai(WildAiState.Hunting);
            b.Roll(90, 100); // 90 + 3×(6−6) = 90
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(3, 1)));
            AttackResolvedEvent a = OnlyAttack(r);
            Assert.AreEqual(6, a.Damage);
            Assert.AreEqual(67, a.Effectiveness);
            Assert.AreEqual(5, s.World.Get(bug.Id).Hp);
            Assert.IsTrue(BattleFixtures.AnyLineContains(r, "상성 불리…"));
        }

        [Test]
        public void F004_AC06_MinimumDamageIsOne()
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Stats(20, 1, 4, 6);
            PutSpec target = b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting).Stats(50, 1, 40, 6);
            b.Roll(1, 90);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Move(Dir.E));
            Assert.AreEqual(1, OnlyAttack(r).Damage);
            Assert.AreEqual(49, s.World.Get(target.Id).Hp);
        }

        [TestCase(0, 40, 20, true)]
        [TestCase(0, 40, 21, false)]
        [TestCase(30, 0, 100, true)]
        public void F004_AC07_HitChanceIsClampedTo20And100(int heroAgi, int targetAgi, int roll, bool hit)
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Stats(null, null, null, heroAgi);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting).Stats(50, null, null, targetAgi);
            b.Roll(roll, 100);
            GameSession s = b.Build();
            AttackResolvedEvent a = OnlyAttack(s.Submit(Command.Move(Dir.E)));
            Assert.AreEqual(hit, a.Hit);
            Assert.IsFalse(a.AlwaysHit, "a rolled hit");
        }

        [TestCase("sleeping")]
        [TestCase("asleep")]
        [TestCase("dazed")]
        public void F004_AC08_SleepingAsleepOrDazedTargetsAreHitWithoutARoll(string how)
        {
            ScenarioBuilder b = BattleFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec target = b.Put("clodpup", 1, Side.Wild, 2, 1);
            if (how == "sleeping") target.Ai(WildAiState.Sleeping);
            else target.Ai(WildAiState.Hunting).Status(how, 2);
            b.Roll(100); // used as V (as a hit roll 100 > 96 would miss)
            GameSession s = b.Build();
            AttackResolvedEvent a = OnlyAttack(s.Submit(Command.Move(Dir.E)));
            Assert.IsTrue(a.Hit);
            Assert.IsTrue(a.AlwaysHit);
            Assert.AreEqual(6, a.Damage, "P4 ATK7 DEF6 V100");
            Assert.AreEqual(10, s.World.Get(target.Id).Hp);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void F004_AC11_GuardedTargetAndEmpoweredAttacker()
        {
            ScenarioBuilder b = Setup(out _, out PutSpec target);
            target.Status("guarded", 5); // DEF 6 → 9
            b.Roll(1, 100);
            GameSession s = b.Build();
            Assert.AreEqual(9, StatCalculator.Get(s.World, s.World.Get(target.Id), StatKind.Def));
            Assert.AreEqual(5, OnlyAttack(s.Submit(Command.Move(Dir.E))).Damage);

            ScenarioBuilder b2 = Setup(out PutSpec hero2, out _);
            hero2.Status("empowered", 5); // ATK 7 → 9
            b2.Roll(1, 100);
            GameSession s2 = b2.Build();
            Assert.AreEqual(9, StatCalculator.Get(s2.World, s2.World.Hero, StatKind.Atk));
            Assert.AreEqual(8, OnlyAttack(s2.Submit(Command.Move(Dir.E))).Damage);
        }

        [TestCase("clodpup")]
        [TestCase("frostcap")]
        [TestCase("diverbug")]
        [TestCase("foxfire")]
        [TestCase("staticfluff")]
        public void F004_AC12_PlainBasicAttackHasNoEffectivenessPhrase(string species)
        {
            ScenarioBuilder b = Setup(out _, out _, species);
            b.Roll(1, 100);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Move(Dir.E));
            AttackResolvedEvent a = OnlyAttack(r);
            Assert.IsTrue(a.Hit);
            Assert.AreEqual(100, a.Effectiveness);
            Assert.IsFalse(BattleFixtures.AnyLineContains(r, "상성"), string.Join(" / ", BattleFixtures.Lines(r)));
        }

        [Test]
        public void F002_AC02_AWildFelledAtTheSameTimeNeverActs()
        {
            var brain = new CountingBrain();
            ScenarioBuilder b = BattleFixtures.Builder(r => r.Brains["wild"] = brain);
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting).Hp(1);
            PutSpec other = b.Put("clodpup", 1, Side.Wild, 5, 5).Ai(WildAiState.Hunting); // control: acts at 0
            b.Roll(1, 100);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.Move(Dir.E));
            Assert.IsNull(s.World.Get(wild.Id));
            CollectionAssert.DoesNotContain(brain.Turns, wild.Id, "the felled wild never acted");
            CollectionAssert.Contains(brain.Turns, other.Id, "a wild at time 0 acts after the hero");
            foreach (MoveUsedEvent m in BattleFixtures.Events<MoveUsedEvent>(r.Events)) Assert.AreNotEqual(wild.Id, m.UserId);
        }
    }
}
