using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>F-010 (wild AI, R-017/R-018) and the M1 ACs that need a wild acting on its own turn.</summary>
    public sealed class WildBrainTests
    {
        // ---- M1 ----

        /// <summary>_Part: the defeat, its cause and RunEnded afterwards. "중단 저장 없음, 기록의 총 런 +1·승리 불변" is P10's
        /// (save/records).</summary>
        [Test]
        public void F001_AC05_HuntingClodpupBumpEndsTheRunInDefeat_Part()
        {
            var b = AiFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Hp(1);
            b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting).Moves();
            b.Roll(1, 100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(SessionState.RunEnded, r.State);
            Assert.AreEqual(0, s.World.Hero.Hp);
            Assert.AreEqual(RunResult.Defeat, s.World.Run.Result);
            Assert.AreEqual("흙강아지 · 기본 공격", s.World.Run.DeathCause);
            AiFixtures.AssertRejected(s, Command.Move(Dir.E), RejectReason.RunEnded);
        }

        [Test]
        public void F002_AC01_FastHuntingStaticfluffStepsTwiceInOneTurn()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec fluff = b.Put("staticfluff", 1, Side.Wild, 9, 1).Ai(WildAiState.Hunting).Moves();
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
            Assert.AreEqual(AiFixtures.T(1.0), s.World.Now, "next command requested at 1.0");
            Assert.AreEqual(new Pos(7, 1), AiFixtures.C(s, fluff).Pos);
            CollectionAssert.AreEqual(new[] { new Pos(8, 1), new Pos(7, 1) }, AiFixtures.StepsOf(r, fluff.Id), "0.5 per step");
        }

        // F-004 AC-09: damage 5, hero HP 24 → 19 (sparknut Lv1 HP 24 / DEF 5 since SPIRITDEPTHS-043); a miss leaves 24.
        [TestCase(84, 19)]
        [TestCase(85, 24)]
        public void F004_AC09_WildBasicAttackHitChance84(int hitRoll, int heroHpAfter)
        {
            var b = AiFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Hunting).Moves();
            b.Roll(hitRoll, 100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            List<AttackResolvedEvent> attacks = AiFixtures.Events<AttackResolvedEvent>(r.Events);
            Assert.AreEqual(1, attacks.Count);
            Assert.AreEqual(pup.Id, attacks[0].UserId);
            Assert.AreEqual("bump", attacks[0].MoveId);
            Assert.AreEqual(heroHpAfter, s.World.Hero.Hp);
        }

        // ---- F-010 ----

        // F-010 AC-01: wakePct 10 (SPIRITDEPTHS-043) → Roll(10) hunts, Roll(11) sleeps on.
        [TestCase(10, WildAiState.Hunting)]
        [TestCase(11, WildAiState.Sleeping)]
        public void F010_AC01_SleepingWildThatSeesThePartyWakesOnD100AtMost10(int roll, WildAiState expected)
        {
            var b = AiFixtures.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 6, 1).Ai(WildAiState.Sleeping);
            b.Roll(roll);
            GameSession s = b.Build();

            s.Submit(Command.Wait());

            Creature c = AiFixtures.C(s, pup);
            Assert.AreEqual(expected, c.Ai);
            Assert.AreEqual(new Pos(6, 1), c.Pos);
            Assert.AreEqual(AiFixtures.T(1.0), c.NextTime);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining, "one wake roll");
        }

        [Test]
        public void F010_AC02_DamageWakesASleepingWildAtOnce_NextTurnHuntsWithoutAWakeRoll()
        {
            var b = AiFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Sleeping).Moves().Next(1);
            b.Roll(100); // asleep (AI) target: always hit, so this is V
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Move(Dir.E));

            Creature c = AiFixtures.C(s, pup);
            Assert.AreEqual(WildAiState.Hunting, c.Ai, "at once");
            Assert.AreEqual(AiFixtures.T(1.0), c.NextTime, "next action time unchanged");
            Assert.AreEqual(1, AiFixtures.Events<AiStateChangedEvent>(r.Events).Count);
            Assert.AreEqual(new Pos(1, 1), c.LastSeen, "R-017 ①: the visible hero's cell");

            // Its turn at 1.0: no wake roll — the forced 1 is the hit d100 (a wake roll would take it and the hit would use 90 > 84).
            s.Testing.Roll(1, 90);
            int hpBefore = s.World.Hero.Hp;
            StepResult r2 = s.Submit(Command.Wait());
            List<AttackResolvedEvent> attacks = AiFixtures.Events<AttackResolvedEvent>(r2.Events);
            Assert.AreEqual(1, attacks.Count);
            Assert.AreEqual(pup.Id, attacks[0].UserId);
            Assert.IsTrue(attacks[0].Hit);
            Assert.Less(s.World.Hero.Hp, hpBefore);
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
        }

        [Test]
        public void F010_AC03_WanderingWildThatSeesThePartyHuntsAndStepsInTheSameTurn()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 6, 1).Ai(WildAiState.Wandering);
            GameSession s = b.Build();

            s.Submit(Command.Wait());

            Creature c = AiFixtures.C(s, pup);
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(new Pos(5, 1), c.Pos);
            Assert.AreEqual(AiFixtures.T(1.0), c.NextTime);
        }

        [Test]
        public void F010_AC04_HuntingWildThatLosesThePartyInvestigatesThenWandersAfterThreeWaits()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 1);
            b.Grass((4, 1)); // the hero at (1,1) and the wild east of the grass do not see each other
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 7, 1).Hunting(5, 1);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, pup);

            s.Submit(Command.Wait()); // t0: 쫓음, nobody visible → 살핌 (goal = last seen (5,1)) and one step
            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            Assert.AreEqual(new Pos(5, 1), c.AiGoal);
            Assert.AreEqual(new Pos(6, 1), c.Pos);

            s.Submit(Command.Wait()); // t1: arrives at (5,1)
            Assert.AreEqual(new Pos(5, 1), c.Pos);
            Assert.AreEqual(0, c.InvestigateWaits);

            AiFixtures.Waits(s, 3); // t2, t3, t4: three waits at the goal
            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            Assert.AreEqual(3, c.InvestigateWaits);
            Assert.AreEqual(new Pos(5, 1), c.Pos);

            s.Submit(Command.Wait()); // t5: turn start → 돌아다님
            Assert.AreEqual(WildAiState.Wandering, c.Ai);
        }

        [Test]
        public void F010_AC05_HeroAndAllyAtTheSameDistance_TargetIsTheHero()
        {
            var b = AiFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 3, 3).Next(100);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 2).Ai(WildAiState.Hunting).Moves();
            b.Roll(1, 100);
            GameSession s = b.Build();

            Assert.AreSame(s.World.Hero, Perception.ChaseTarget(s.World, AiFixtures.C(s, wild)));
            StepResult r = s.Submit(Command.Wait());

            List<AttackResolvedEvent> attacks = AiFixtures.Events<AttackResolvedEvent>(r.Events);
            Assert.AreEqual(1, attacks.Count);
            Assert.AreEqual(hero.Id, attacks[0].TargetId);
            Assert.AreNotEqual(ally.Id, attacks[0].TargetId);
            Assert.AreEqual(new Pos(1, 1), AiFixtures.C(s, wild).LastSeen);
        }

        [Test]
        public void F010_AC06_FoxfireFleesForEightTurnsAtItsThresholdOnce()
        {
            var b = AiFixtures.Builder();
            b.Room(8, 5); // small: the cornered fox stays in sight (dx ≤ 7)
            b.Hero("sparknut", 1, 1, 3).Stats(20, 1, 4, 6); // ATK 1: the basic attack deals the minimum 1
            PutSpec fox = b.Put("foxfire", 8, Side.Wild, 2, 3).Ai(WildAiState.Hunting).Stats(null, null, 40, null).Hp(8);
            b.Roll(1, 90);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, fox);
            Assert.AreEqual(28, c.MaxHp);

            s.Submit(Command.Move(Dir.E)); // basic attack: 8 → 7 = 25% of 28
            Assert.AreEqual(7, c.Hp);
            Assert.AreEqual(WildAiState.Fleeing, c.Ai);
            Assert.AreEqual(AiFixtures.T(8), c.FleeUntil);
            Assert.IsTrue(c.TraitFleeUsed);

            s.Testing.WaitUntil(8); // its turns up to 7.5 are still 도망 (it moves away)
            Assert.AreEqual(WildAiState.Fleeing, c.Ai);
            Assert.Greater(Pos.Chebyshev(c.Pos, s.World.Hero.Pos), 1);

            StepResult r = s.Submit(Command.Wait()); // its turn at 8.0: 쫓음
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.IsNull(c.FleeUntil);
            List<AiStateChangedEvent> changes = AiFixtures.Events<AiStateChangedEvent>(r.Events);
            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(WildAiState.Fleeing, changes[0].From);
            Assert.AreEqual(WildAiState.Hunting, changes[0].To);

            // HP falls further: no second flee.
            s.World.Rules.Combat.ApplyDamage(s.World, c, 1, HpCause.Attack, s.World.Hero, "bump", false);
            Assert.AreEqual(6, c.Hp);
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.IsNull(c.FleeUntil);
        }

        [Test]
        public void F010_AC08_FleeingWildWithNoWayToGetFurtherAttacksTheAdjacentPartyMember()
        {
            var b = AiFixtures.Builder();
            b.Room(2, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Fleeing).Status("scared", 8).Moves();
            b.Roll(1, 100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            List<AttackResolvedEvent> attacks = AiFixtures.Events<AttackResolvedEvent>(r.Events);
            Assert.AreEqual(1, attacks.Count);
            Assert.AreEqual(pup.Id, attacks[0].UserId);
            Assert.AreEqual(s.World.Hero.Id, attacks[0].TargetId);
            Assert.AreEqual(WildAiState.Fleeing, AiFixtures.C(s, pup).Ai);
        }

        [Test]
        public void F010_AC12_ClodpupLv4UsesClayShellFirstWithTheHeroAtDistance3()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 4, Side.Wild, 4, 1).Ai(WildAiState.Hunting);
            GameSession s = b.Build();
            CollectionAssert.AreEqual(new[] { "mud_toss", "clay_shell", null }, AiFixtures.C(s, pup).MoveSlots);

            StepResult r = s.Submit(Command.Wait());

            List<MoveUsedEvent> used = AiFixtures.MovesBy(r, pup.Id);
            Assert.AreEqual(1, used.Count);
            Assert.AreEqual("clay_shell", used[0].MoveId);
            Assert.IsTrue(AiFixtures.C(s, pup).HasStatus("guarded"));
        }

        [Test]
        public void F010_AC13_SleepingWildThatSeesNobodyDoesNotRoll()
        {
            var b = AiFixtures.Builder();
            b.Room(15, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 15, 1).Ai(WildAiState.Sleeping); // d² 196 > 72
            b.Roll(1);
            GameSession s = b.Build();

            s.Submit(Command.Wait());

            Creature c = AiFixtures.C(s, pup);
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "no roll consumed");
            Assert.AreEqual(WildAiState.Sleeping, c.Ai);
            Assert.AreEqual(AiFixtures.T(1.0), c.NextTime, "waited 1.0");
            Assert.AreEqual(new Pos(15, 1), c.Pos);
        }

        [Test]
        public void F010_AC15_FrostcapDoesNotLullAnAsleepHero_UsesTheBasicAttack()
        {
            var b = AiFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Status("asleep", 3);
            PutSpec cap = b.Put("frostcap", 2, Side.Wild, 2, 1).Ai(WildAiState.Hunting).Cooldown("frost_flick", 10);
            b.Roll(100); // asleep hero: always hit → V
            GameSession s = b.BuildWithoutStart();
            CollectionAssert.AreEqual(new[] { "frost_flick", "snow_lull", null }, AiFixtures.C(s, cap).MoveSlots);

            StepResult r = s.Start(); // the asleep hero's turn is a forced wait; the frostcap acts at 0

            List<MoveUsedEvent> used = AiFixtures.MovesBy(r, cap.Id);
            Assert.AreEqual(1, used.Count);
            Assert.AreEqual("bump", used[0].MoveId);
        }

        [Test]
        public void F010_AC16_UnseenBurnTickMakesItHuntItsOwnCell_WaitsThreeTimesThenWanders()
        {
            var b = AiFixtures.Builder();
            b.Room(15, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 15, 1).Ai(WildAiState.Sleeping).Status("burn", 3);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, pup);

            StepResult r = s.Submit(Command.Wait()); // t0: asleep, sees nobody → wait; t1 events: burn tick → 쫓음 at once
            Assert.AreEqual(15, c.Hp);
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(new Pos(15, 1), c.LastSeen, "R-017 ③: own cell");

            s.Submit(Command.Wait()); // its t1 turn: 살핌 (goal (15,1)), arrived → wait
            Assert.AreEqual(new Pos(15, 1), c.Pos);
            Assert.AreEqual(new Pos(15, 1), c.AiGoal);
            Assert.AreEqual(1, c.InvestigateWaits);

            AiFixtures.Waits(s, 2); // t2, t3: waits (the burn ticks at t2/t3 make it 쫓음 again, same goal — still counting)
            Assert.AreEqual(new Pos(15, 1), c.Pos);
            Assert.AreEqual(3, c.InvestigateWaits);

            s.Submit(Command.Wait()); // t4: 돌아다님
            Assert.AreEqual(WildAiState.Wandering, c.Ai);
        }

        [Test]
        public void F010_AC17_UnseenAttackerHitsASleepingWild_ItInvestigatesTheAttackersCell()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 1);
            b.Grass((3, 1));
            b.Hero("stormjelly", 9, 1, 1).Moves("bolt_line");
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 5, 1).Ai(WildAiState.Sleeping).Stats(50, 4, 6, 4);
            b.Roll(100); // asleep AI target: always hit → V
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, pup);
            Assert.IsFalse(s.World.Sees(c, s.World.Hero), "the grass hides them from each other");

            s.Submit(Command.UseMove(1, new Pos(2, 1)));

            Assert.AreEqual(34, c.Hp, "damage 16");
            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            Assert.AreEqual(new Pos(1, 1), c.AiGoal, "R-017 ②: the attacker's cell");
            Assert.AreEqual(new Pos(4, 1), c.Pos);
        }

        [Test]
        public void F010_AC18_TwoInvestigatorsConvergeOnOneGoal_BothArriveAndWanderAtTime4()
        {
            var b = AiFixtures.Builder();
            b.Room(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 13, 2).Investigating(12, 2);
            PutSpec bb = b.Put("clodpup", 1, Side.Wild, 14, 2).Investigating(12, 2);
            GameSession s = b.Build();
            Creature ca = AiFixtures.C(s, a);
            Creature cb = AiFixtures.C(s, bb);

            s.Submit(Command.Wait()); // t0
            Assert.AreEqual(new Pos(12, 2), ca.Pos);
            Assert.AreEqual(new Pos(13, 2), cb.Pos, "candidates (13,1)/(13,2)/(13,3) → smallest d²");

            AiFixtures.Waits(s, 3); // t1..t3: both arrived → wait
            Assert.AreEqual(new Pos(12, 2), ca.Pos);
            Assert.AreEqual(new Pos(13, 2), cb.Pos);
            Assert.AreEqual(WildAiState.Investigating, ca.Ai);
            Assert.AreEqual(WildAiState.Investigating, cb.Ai);

            s.Submit(Command.Wait()); // t4
            Assert.AreEqual(WildAiState.Wandering, ca.Ai);
            Assert.AreEqual(WildAiState.Wandering, cb.Ai);
        }

        // ---- C-04 / AD-08 decision tests ----

        [Test]
        public void AD08_InvestigatorBlockedInAOneCellCorridorByAWild_WandersAfterThreeWaits()
        {
            var b = AiFixtures.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 15, 1).Ai(WildAiState.Sleeping); // the blocker (sees nobody, sleeps)
            PutSpec inv = b.Put("clodpup", 1, Side.Wild, 16, 1).Investigating(12, 1);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, inv);

            AiFixtures.Waits(s, 3); // t0..t2: no candidate → wait, counted (AD-08)
            Assert.AreEqual(new Pos(16, 1), c.Pos);
            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            Assert.AreEqual(3, c.InvestigateWaits);
            Assert.AreEqual(AiFixtures.T(3), c.NextTime);

            s.Submit(Command.Wait()); // t3: 돌아다님
            Assert.AreEqual(WildAiState.Wandering, c.Ai);
        }

        [Test]
        public void AD08_WandererWithAnUnreachableGoal_WaitsDropsTheGoalAndPicksANewOneNextTurn()
        {
            var b = AiFixtures.Builder();
            b.Room(5, 1);
            b.Wall((3, 1)); // two pockets: (1,1)-(2,1) and (4,1)-(5,1)
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wan = b.Put("clodpup", 1, Side.Wild, 4, 1).Wandering(2, 1); // goal in the other pocket
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, wan);

            s.Submit(Command.Wait()); // t0: no candidate → wait, goal dropped
            Assert.AreEqual(new Pos(4, 1), c.Pos);
            Assert.IsNull(c.AiGoal);
            Assert.AreEqual(AiFixtures.T(1), c.NextTime);
            Assert.AreEqual(WildAiState.Wandering, c.Ai);

            s.Submit(Command.Wait()); // t1: the only reachable floor cell other than its own is (5,1)
            Assert.AreEqual(new Pos(5, 1), c.AiGoal);
            Assert.AreEqual(new Pos(5, 1), c.Pos);

            s.Submit(Command.Wait()); // t2: arrived → new goal (4,1), one step
            Assert.AreEqual(new Pos(4, 1), c.AiGoal);
            Assert.AreEqual(new Pos(4, 1), c.Pos);
        }

        // ---- other R-017 edges ----

        [Test]
        public void R017_WildsNeverAttackOtherWildsAndWildMoversTreatEveryCreatureAsBlocked()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec front = b.Put("clodpup", 1, Side.Wild, 3, 1).Ai(WildAiState.Sleeping).Next(100);
            PutSpec back = b.Put("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Hunting).Moves();
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(new Pos(4, 1), AiFixtures.C(s, back).Pos, "blocked by the other wild: no candidate → wait");
            Assert.AreEqual(0, AiFixtures.Events<AttackResolvedEvent>(r.Events).Count);
            Assert.AreEqual(AiFixtures.T(1), AiFixtures.C(s, back).NextTime);
            Assert.AreEqual(AiFixtures.C(s, front).MaxHp, AiFixtures.C(s, front).Hp);
        }

        [Test]
        public void R017_ScaredWildStepsAwayFromTheNearestPartyMember_ThenHuntsWhenScaredEnds()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 3, 2).Ai(WildAiState.Hunting).Moves();
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, pup);

            AlarmRules.Scare(s.World, c, 2);
            Assert.AreEqual(WildAiState.Fleeing, c.Ai, "at once");
            Assert.AreEqual(AiFixtures.T(0), c.NextTime, "next action time kept");

            s.Submit(Command.Wait()); // t0: distance 2 → 3: (4,1)/(4,2)/(4,3) → largest d² to the hero (1,2) → (4,1) (N-side first)
            Assert.AreEqual(new Pos(4, 1), c.Pos);

            s.Submit(Command.Wait()); // t1: still scared (ends at 2) → (5,x)
            Assert.AreEqual(5, c.Pos.X);
            s.Submit(Command.Wait()); // t2: scared expired at the t2 events → 쫓음, approaches
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(4, c.Pos.X);
        }
    }
}
