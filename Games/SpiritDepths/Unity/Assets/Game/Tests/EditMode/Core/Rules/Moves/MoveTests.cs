using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Rules.Combat;

namespace SpiritDepths.Tests.Rules.Moves
{
    /// <summary>F-005 AC-01~14·16·17 and AC-15(b) (R-008 shapes, cooldowns, effects and the roll-consumption rule).
    /// AC-15(a) (the drop roll) is P09's. Setup Room(9,9) unless an AC says otherwise.</summary>
    public class MoveTests
    {
        private static ScenarioBuilder Room9() => BattleFixtures.Builder().Room(9, 9);

        private static List<int> AttackedIds(StepResult r)
        {
            var ids = new List<int>();
            foreach (AttackResolvedEvent a in BattleFixtures.Events<AttackResolvedEvent>(r.Events)) ids.Add(a.TargetId);
            return ids;
        }

        [Test]
        public void F005_AC01_SparkFlickCoolsDownForTwoTurns()
        {
            ScenarioBuilder b = Room9();
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 4, 1).Stats(60, null, null, null);
            b.Roll(1, 100);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.UseMove(1, new Pos(4, 1))).Accepted);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            BattleFixtures.AssertRejected(s, Command.UseMove(1, new Pos(4, 1)), RejectReason.OnCooldown);
            s.Submit(Command.Wait());
            s.Testing.Roll(1, 100);
            Assert.IsTrue(s.Submit(Command.UseMove(1, new Pos(4, 1))).Accepted, "time 2");
        }

        [Test]
        public void F005_AC02_AMissStillStartsTheCooldown()
        {
            ScenarioBuilder b = Room9();
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 4, 1);
            b.Roll(100); // 96 < 100
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(4, 1)));
            Assert.IsFalse(BattleFixtures.Events<AttackResolvedEvent>(r.Events)[0].Hit);
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Get(hero.Id).CooldownReadyAt("spark_flick"));
            BattleFixtures.AssertRejected(s, Command.UseMove(1, new Pos(4, 1)), RejectReason.OnCooldown);
        }

        [Test]
        public void F005_AC03_ABoltHitsOnlyTheFirstHostileOnItsLine()
        {
            ScenarioBuilder b = Room9();
            b.Hero("sparknut", 1, 1, 1);
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 3, 1);
            PutSpec c = b.Put("clodpup", 1, Side.Wild, 4, 1);
            b.Roll(1, 100);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(4, 1)));
            CollectionAssert.AreEqual(new[] { a.Id }, AttackedIds(r));
            Assert.Less(s.World.Get(a.Id).Hp, 16);
            Assert.AreEqual(16, s.World.Get(c.Id).Hp);
        }

        [Test]
        public void F005_AC04_ABoltPassesThroughAnAlly()
        {
            ScenarioBuilder b = Room9();
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 1).Next(50);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 3, 1);
            b.Roll(1, 100);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(3, 1)));
            CollectionAssert.AreEqual(new[] { wild.Id }, AttackedIds(r));
            Assert.Less(s.World.Get(wild.Id).Hp, 16);
            Assert.AreEqual(22, s.World.Get(ally.Id).Hp);
        }

        [Test]
        public void F005_AC05_AWallOrATargetOutOfRangeIsNoTarget()
        {
            ScenarioBuilder b = Room9();
            b.Wall((2, 1));
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 3, 1);
            b.Put("clodpup", 1, Side.Wild, 6, 5);
            GameSession s = b.Build();
            BattleFixtures.AssertRejected(s, Command.UseMove(1, new Pos(3, 1)), RejectReason.NoTarget);
            BattleFixtures.AssertRejected(s, Command.UseMove(1, new Pos(6, 5)), RejectReason.NoTarget); // distance 5 > 4, clear line
            BattleFixtures.AssertRejected(s, Command.UseMove(1), RejectReason.NoTarget);
        }

        [Test]
        public void F005_AC06_ABeamExtendsToItsRange()
        {
            ScenarioBuilder b = Room9();
            b.Hero("stormjelly", 9, 1, 5).Moves("bolt_line");
            PutSpec w1 = b.Put("clodpup", 1, Side.Wild, 3, 5).Stats(60, null, null, null);
            PutSpec w2 = b.Put("clodpup", 1, Side.Wild, 5, 5).Stats(60, null, null, null);
            PutSpec w3 = b.Put("clodpup", 1, Side.Wild, 7, 5).Stats(60, null, null, null);
            PutSpec w4 = b.Put("clodpup", 1, Side.Wild, 8, 5).Stats(60, null, null, null);
            b.Roll(1, 100, 1, 100, 1, 100);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(3, 5)));
            CollectionAssert.AreEqual(new[] { w1.Id, w2.Id, w3.Id }, AttackedIds(r), "three roll sets, distance order");
            Assert.AreEqual(60, s.World.Get(w4.Id).Hp, "distance 7: untouched");
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void F005_AC07_ABurstHitsOnlyAdjacentHostiles()
        {
            ScenarioBuilder b = Room9();
            b.Hero("hearthtail", 9, 5, 5).Moves("ash_wave");
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 4, 4).Stats(60, null, null, null);
            PutSpec c = b.Put("clodpup", 1, Side.Wild, 5, 4).Stats(60, null, null, null);
            PutSpec d = b.Put("clodpup", 1, Side.Wild, 6, 6).Stats(60, null, null, null);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 4, 5).Next(50);
            PutSpec far = b.Put("clodpup", 1, Side.Wild, 7, 5).Stats(60, null, null, null);
            b.Roll(1, 100, 100, 1, 100, 100, 1, 100, 100); // per target: hit, V, burn 20% (fails)
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1));
            CollectionAssert.AreEqual(new[] { a.Id, c.Id, d.Id }, AttackedIds(r));
            Assert.AreEqual(22, s.World.Get(ally.Id).Hp);
            Assert.AreEqual(60, s.World.Get(far.Id).Hp);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void F005_AC08_ABurstWithNobodyAroundIsStillUsed()
        {
            ScenarioBuilder b = Room9();
            PutSpec hero = b.Hero("hearthtail", 9, 5, 5).Moves("ash_wave");
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1));
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(1, BattleFixtures.Events<MoveUsedEvent>(r.Events).Count);
            Assert.AreEqual(0, BattleFixtures.Events<AttackResolvedEvent>(r.Events).Count);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            Assert.AreEqual(GameTime.FromTurns(6), s.World.Get(hero.Id).CooldownReadyAt("ash_wave"));
        }

        [Test]
        public void F005_AC09_HearthGlowEmpowersForFiveTurns()
        {
            ScenarioBuilder b = Room9();
            PutSpec hero = b.Hero("sparknut", 5, 1, 1); // R-021: [spark_flick, cinder_nip, hearth_glow]
            GameSession s = b.Build();
            World w = s.World;
            Creature h = w.Get(hero.Id);
            Assert.AreEqual(13, StatCalculator.Get(w, h, StatKind.Atk));
            Assert.IsTrue(s.Submit(Command.UseMove(3)).Accepted);
            StatusInstance st = h.FindStatus("empowered");
            Assert.IsNotNull(st);
            Assert.AreEqual(5, st.Duration);
            Assert.AreEqual(GameTime.Zero, st.AppliedAt);
            Assert.AreEqual(16, StatCalculator.Get(w, h, StatKind.Atk));
        }

        [Test]
        public void F005_AC10_SpringMendHealsAnAllyInRangeOnly()
        {
            ScenarioBuilder b = Room9();
            b.Hero("puddlit", 5, 1, 1); // [splash_shot, drench, spring_mend]
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 4, 1).Next(50).Stats(30, null, null, null).Hp(10);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(3, new Pos(4, 1)));
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(19, s.World.Get(ally.Id).Hp);
            Assert.AreEqual(0, BattleFixtures.Events<AttackResolvedEvent>(r.Events).Count, "not an attack");

            ScenarioBuilder b2 = Room9();
            b2.Hero("puddlit", 5, 1, 1);
            b2.Put("clodpup", 1, Side.Ally, 5, 1).Next(50).Stats(30, null, null, null).Hp(10);
            GameSession s2 = b2.Build();
            BattleFixtures.AssertRejected(s2, Command.UseMove(3, new Pos(5, 1)), RejectReason.NoTarget);
        }

        [TestCase(0, 16, 18)]
        [TestCase(5, 5, 12)]
        public void F005_AC11_WarmthStealHealsHalfTheHpActuallyLost(int targetHp, int lost, int heroHpAfter)
        {
            ScenarioBuilder b = Room9();
            PutSpec hero = b.Hero("frostbun", 1, 1, 1).Hp(10).Moves("warmth_steal");
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 2, 1);
            if (targetHp > 0) pup.Hp(targetHp);
            b.Roll(1, 100);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(2, 1)));
            AttackResolvedEvent a = BattleFixtures.Events<AttackResolvedEvent>(r.Events)[0];
            Assert.AreEqual(16, a.Damage, "ice → earth 150, resonance 125");
            Assert.IsNull(s.World.Get(pup.Id), "fainted");
            Assert.AreEqual(heroHpAfter, s.World.Get(hero.Id).Hp, "healed floor(" + lost + " × 50 / 100)");
        }

        [TestCase(30, true)]
        [TestCase(31, false)]
        public void F005_AC12_CinderNipBurnsOnItsEffectRoll(int effectRoll, bool burned)
        {
            ScenarioBuilder b = Room9();
            b.Hero("sparknut", 3, 1, 1).Moves("cinder_nip");
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 2, 1);
            b.Roll(1, 100, effectRoll);
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1, new Pos(2, 1)));
            AttackResolvedEvent a = BattleFixtures.Events<AttackResolvedEvent>(r.Events)[0];
            Assert.AreEqual(14, a.Damage);
            Assert.AreEqual(2, a.HpAfter);
            Creature c = s.World.Get(pup.Id);
            Assert.AreEqual(burned, c.HasStatus("burn"));
            List<StatusAppliedEvent> applied = BattleFixtures.Events<StatusAppliedEvent>(r.Events);
            Assert.AreEqual(burned ? 1 : 0, applied.Count);
            if (burned)
            {
                Assert.AreEqual(3, applied[0].Amount, "그을음 3턴");
                Assert.AreEqual(GameTime.Zero, c.FindStatus("burn").AppliedAt);
                Assert.AreEqual(1, c.Hp, "and its first tick at 1 (14 damage left 2)");
            }
            else
            {
                Assert.AreEqual(2, c.Hp);
            }
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void F005_AC13_AnEmptySlotIsNoMove()
        {
            ScenarioBuilder b = Room9();
            b.Hero("sparknut", 1, 1, 1); // [spark_flick, —, —]
            GameSession s = b.Build();
            BattleFixtures.AssertRejected(s, Command.UseMove(3), RejectReason.NoMove);
            BattleFixtures.AssertRejected(s, Command.UseMove(4), RejectReason.NoMove);
        }

        [Test]
        public void F005_AC14_CooldownsCarryOverToTheNextFloor()
        {
            ScenarioBuilder b = Room9();
            b.Time(10);
            b.Stairs(2, 1);
            b.Hero("frostbun", 1, 1, 1).Moves("hail_burst"); // cooldown 8
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.UseMove(1)).Accepted);
            s.Submit(Command.Move(Dir.E));
            Assert.IsTrue(s.Submit(Command.Descend()).Accepted);
            Assert.AreEqual(2, s.World.Floor.Number);
            s.Testing.WaitUntil(17);
            Assert.AreEqual(GameTime.FromTurns(17), s.World.Now);
            BattleFixtures.AssertRejected(s, Command.UseMove(1), RejectReason.OnCooldown);
            s.Submit(Command.Wait());
            Assert.IsTrue(s.Submit(Command.UseMove(1)).Accepted, "time 18");
        }

        [TestCase("sparknut", 5, "hearth_glow")]
        [TestCase("frostbun", 1, "snow_quilt")]
        [TestCase("puddlit", 5, "spring_mend")]
        public void F005_AC15b_SelfAndAllyMovesConsumeNoRoll(string species, int level, string move)
        {
            ScenarioBuilder b = Room9();
            b.Hero(species, level, 1, 1).Moves(move);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 2, 1).Stats(60, null, null, 40); // bump hit chance 20
            b.Roll(5, 100);
            GameSession s = b.Build();
            Assert.IsTrue(s.Submit(Command.UseMove(1)).Accepted);
            Assert.AreEqual(2, s.World.Progress.ForcedRemaining, move + " rolled nothing");
            StepResult r = s.Submit(Command.Move(Dir.E));
            AttackResolvedEvent a = BattleFixtures.Events<AttackResolvedEvent>(r.Events)[0];
            Assert.IsTrue(a.Hit, "the next basic attack's hit roll is 5 (100 would miss)");
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
            Assert.Less(s.World.Get(pup.Id).Hp, 60);
        }

        [Test]
        public void F005_AC16_SnowLullRollsHitAndEffectButNoVariance()
        {
            ScenarioBuilder b = Room9();
            b.Hero("frostcap", 2, 1, 1).Moves("snow_lull");
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 2, 1);
            b.Roll(72, 100); // hit chance 75 + 3×(3−4) = 72; then the effect roll (no V)
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.UseMove(1));
            AttackResolvedEvent a = BattleFixtures.Events<AttackResolvedEvent>(r.Events)[0];
            Assert.IsTrue(a.Hit);
            Assert.AreEqual(0, a.Damage);
            Creature c = s.World.Get(pup.Id);
            Assert.AreEqual(16, c.Hp);
            StatusAppliedEvent applied = BattleFixtures.Events<StatusAppliedEvent>(r.Events)[0];
            Assert.AreEqual("asleep", applied.StatusId);
            Assert.AreEqual(4, applied.Amount, "꾸벅잠 4");
            Assert.AreEqual(3, c.FindStatus("asleep").ActionsLeft, "its own turn at 0 was the first forced wait");
            Assert.AreEqual(0, BattleFixtures.Events<HpChangedEvent>(r.Events).Count);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void F005_AC16_NoVarianceIsRolledAndSeventyThreeMisses()
        {
            ScenarioBuilder b = Room9();
            b.Hero("frostcap", 2, 1, 1).Moves("snow_lull");
            b.Put("clodpup", 1, Side.Wild, 2, 1);
            b.Roll(72, 100, 7);
            GameSession s = b.Build();
            s.Submit(Command.UseMove(1));
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "two rolls: hit and effect");

            ScenarioBuilder b2 = Room9();
            b2.Hero("frostcap", 2, 1, 1).Moves("snow_lull");
            PutSpec pup2 = b2.Put("clodpup", 1, Side.Wild, 2, 1);
            b2.Roll(73, 1);
            GameSession s2 = b2.Build();
            StepResult r2 = s2.Submit(Command.UseMove(1));
            Assert.IsFalse(BattleFixtures.Events<AttackResolvedEvent>(r2.Events)[0].Hit);
            Assert.IsFalse(s2.World.Get(pup2.Id).HasStatus("asleep"));
            Assert.AreEqual(1, s2.World.Progress.ForcedRemaining, "a miss rolls no effect");
        }

        [Test]
        public void F005_AC17_AnOffAxisBeamFollowsTheStraightLine()
        {
            ScenarioBuilder b = Room9();
            PutSpec hero = b.Hero("stormjelly", 9, 1, 1).Moves("bolt_line");
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 3, 2).Stats(60, null, null, null);
            PutSpec c = b.Put("clodpup", 1, Side.Wild, 6, 3).Stats(60, null, null, null);
            PutSpec off = b.Put("clodpup", 1, Side.Wild, 6, 2).Stats(60, null, null, null);
            b.Roll(1, 100, 1, 100);
            GameSession s = b.Build();
            World w = s.World;
            var expected = new[] { new Pos(2, 1), new Pos(3, 2), new Pos(4, 2), new Pos(5, 2), new Pos(6, 3), new Pos(7, 3) };
            CollectionAssert.AreEqual(expected, MoveShapes.Area(w, w.Get(hero.Id), w.Content.Move("bolt_line"), new Pos(4, 2)));
            BattleFixtures.AssertRejected(s, Command.UseMove(1, new Pos(8, 1)), RejectReason.NoTarget); // distance 7
            StepResult r = s.Submit(Command.UseMove(1, new Pos(4, 2)));
            CollectionAssert.AreEqual(new[] { a.Id, c.Id }, AttackedIds(r));
            CollectionAssert.AreEqual(expected, BattleFixtures.Events<MoveUsedEvent>(r.Events)[0].Area);
            Assert.AreEqual(60, w.Get(off.Id).Hp);
        }
    }
}
