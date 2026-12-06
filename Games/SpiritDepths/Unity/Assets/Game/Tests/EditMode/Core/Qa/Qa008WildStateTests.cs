using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 008: R-017 wild state transitions with the real default rule set — the out-of-turn stimulus matrix (damage with and
    /// without a source the wild cannot see, alarm, scare) for every state, turn-start transitions, the statuses that touch the
    /// AI (icebound, dazed, asleep) and the two icebound gaps handed over by review 008 (W-6, W-7).
    /// </summary>
    public sealed class Qa008WildStateTests
    {
        public enum Stimulus
        {
            DamageFromUnseenHero,
            DamageWithoutSource,
            Alarm,
            Scare,
        }

        // =====================================================================================
        // out-of-turn stimulus matrix (R-017 "차례 밖 전환": at once, next action time kept)
        // =====================================================================================

        [TestCase(WildAiState.Sleeping, Stimulus.DamageFromUnseenHero, WildAiState.Hunting)]
        [TestCase(WildAiState.Wandering, Stimulus.DamageFromUnseenHero, WildAiState.Hunting)]
        [TestCase(WildAiState.Investigating, Stimulus.DamageFromUnseenHero, WildAiState.Hunting)]
        [TestCase(WildAiState.Hunting, Stimulus.DamageFromUnseenHero, WildAiState.Hunting)]
        [TestCase(WildAiState.Fleeing, Stimulus.DamageFromUnseenHero, WildAiState.Fleeing)]
        [TestCase(WildAiState.Sleeping, Stimulus.DamageWithoutSource, WildAiState.Hunting)]
        [TestCase(WildAiState.Wandering, Stimulus.DamageWithoutSource, WildAiState.Hunting)]
        [TestCase(WildAiState.Investigating, Stimulus.DamageWithoutSource, WildAiState.Hunting)]
        [TestCase(WildAiState.Hunting, Stimulus.DamageWithoutSource, WildAiState.Hunting)]
        [TestCase(WildAiState.Fleeing, Stimulus.DamageWithoutSource, WildAiState.Fleeing)]
        [TestCase(WildAiState.Sleeping, Stimulus.Alarm, WildAiState.Investigating)]
        [TestCase(WildAiState.Wandering, Stimulus.Alarm, WildAiState.Investigating)]
        [TestCase(WildAiState.Investigating, Stimulus.Alarm, WildAiState.Investigating)]
        [TestCase(WildAiState.Hunting, Stimulus.Alarm, WildAiState.Hunting)]
        [TestCase(WildAiState.Fleeing, Stimulus.Alarm, WildAiState.Fleeing)]
        [TestCase(WildAiState.Sleeping, Stimulus.Scare, WildAiState.Fleeing)]
        [TestCase(WildAiState.Wandering, Stimulus.Scare, WildAiState.Fleeing)]
        [TestCase(WildAiState.Investigating, Stimulus.Scare, WildAiState.Fleeing)]
        [TestCase(WildAiState.Hunting, Stimulus.Scare, WildAiState.Fleeing)]
        [TestCase(WildAiState.Fleeing, Stimulus.Scare, WildAiState.Fleeing)]
        public void R017_OutOfTurnStimulusMatrix(WildAiState start, Stimulus stimulus, WildAiState expected)
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            // (16,1): d² 225 from the hero — it sees nobody. Goal / last seen (18,1) so every field is distinguishable.
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 16, 1).Moves().Next(3);
            switch (start)
            {
                case WildAiState.Hunting: spec.Hunting(18, 1); break;
                case WildAiState.Investigating: spec.Investigating(18, 1); break;
                case WildAiState.Wandering: spec.Wandering(18, 1); break;
                default: spec.Ai(start); break;
            }
            GameSession s = b.Build();
            World w = s.World;
            Creature c = Qa008.C(s, spec);
            Pos? lastSeenBefore = c.LastSeen;
            Pos? goalBefore = c.AiGoal;
            Assert.IsFalse(w.Sees(c, w.Hero), "premise: unseen");

            switch (stimulus)
            {
                case Stimulus.DamageFromUnseenHero:
                    w.Rules.Combat.ApplyDamage(w, c, 1, HpCause.Attack, w.Hero, "bump", false);
                    break;
                case Stimulus.DamageWithoutSource:
                    w.Rules.Combat.ApplyDamage(w, c, 1, HpCause.Burn, null, null, false);
                    break;
                case Stimulus.Alarm:
                    AlarmRules.Raise(w, new Pos(10, 1), new Pos(10, 1));
                    break;
                default:
                    AlarmRules.Scare(w, c, 8);
                    break;
            }
            List<GameEvent> events = Qa008.Drain(s);

            Assert.AreEqual(expected, c.Ai);
            Assert.AreEqual(Qa008.T(3), c.NextTime, "R-017: an out-of-turn transition keeps the next action time");
            List<AiStateChangedEvent> changed = Qa008.Of<AiStateChangedEvent>(events);
            Assert.AreEqual(start == expected ? 0 : 1, changed.Count, "AiStateChanged only on a change");
            if (changed.Count == 1)
            {
                Assert.AreEqual(start, changed[0].From);
                Assert.AreEqual(expected, changed[0].To);
            }

            bool becameHunting = start != WildAiState.Hunting && expected == WildAiState.Hunting;
            if (becameHunting)
            {
                // R-017 마지막 본 칸: ① nobody visible → ② the source's cell → ③ its own cell.
                Pos want = stimulus == Stimulus.DamageFromUnseenHero ? new Pos(1, 1) : new Pos(16, 1);
                Assert.AreEqual(want, c.LastSeen);
            }
            else if (start == WildAiState.Hunting && expected == WildAiState.Hunting)
            {
                Assert.AreEqual(lastSeenBefore, c.LastSeen, "a hunting wild keeps its last seen cell when hit");
            }
            if (stimulus == Stimulus.Alarm)
            {
                List<AlarmRaisedEvent> alarms = Qa008.Of<AlarmRaisedEvent>(events);
                Assert.AreEqual(1, alarms.Count, "Raise emits AlarmRaised itself, exactly once");
                bool affected = expected == WildAiState.Investigating;
                CollectionAssert.AreEqual(affected ? new[] { c.Id } : new int[0], alarms[0].AffectedIds);
                if (affected)
                {
                    Assert.AreEqual(new Pos(10, 1), c.AiGoal);
                    Assert.AreEqual(0, c.InvestigateWaits);
                }
                else Assert.AreEqual(goalBefore, c.AiGoal);
            }
            if (expected == WildAiState.Fleeing && start != WildAiState.Fleeing) Assert.IsNull(c.AiGoal, "도망 drops the goal");
        }

        [TestCase(WildAiState.Sleeping, Stimulus.DamageFromUnseenHero, WildAiState.Hunting)]
        [TestCase(WildAiState.Sleeping, Stimulus.DamageWithoutSource, WildAiState.Hunting)]
        [TestCase(WildAiState.Sleeping, Stimulus.Alarm, WildAiState.Sleeping)]
        [TestCase(WildAiState.Sleeping, Stimulus.Scare, WildAiState.Sleeping)]
        [TestCase(WildAiState.Hunting, Stimulus.DamageFromUnseenHero, WildAiState.Hunting)]
        [TestCase(WildAiState.Hunting, Stimulus.Alarm, WildAiState.Hunting)]
        [TestCase(WildAiState.Hunting, Stimulus.Scare, WildAiState.Hunting)]
        public void R017_BossOutOfTurnStimulusMatrix(WildAiState start, Stimulus stimulus, WildAiState expected)
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("moundmother", 1, Side.Wild, 16, 1).Next(3);
            if (start == WildAiState.Hunting) spec.Hunting(18, 1);
            else spec.Ai(start);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = Qa008.C(s, spec);

            switch (stimulus)
            {
                case Stimulus.DamageFromUnseenHero:
                    w.Rules.Combat.ApplyDamage(w, c, 1, HpCause.Attack, w.Hero, "bump", false);
                    break;
                case Stimulus.DamageWithoutSource:
                    w.Rules.Combat.ApplyDamage(w, c, 1, HpCause.Burn, null, null, false);
                    break;
                case Stimulus.Alarm:
                    AlarmRules.Raise(w, new Pos(10, 1), new Pos(10, 1));
                    break;
                default:
                    AlarmRules.Scare(w, c, 8);
                    break;
            }
            List<GameEvent> events = Qa008.Drain(s);

            Assert.AreEqual(expected, c.Ai);
            Assert.AreEqual(Qa008.T(3), c.NextTime);
            Assert.IsFalse(c.HasStatus("scared"), "bosses are immune to scared (R-009)");
            if (stimulus == Stimulus.Scare) Assert.AreEqual(1, Qa008.Of<StatusResistedEvent>(events).Count, "로그 \"면역\"");
            if (stimulus == Stimulus.Alarm) CollectionAssert.IsEmpty(Qa008.Of<AlarmRaisedEvent>(events)[0].AffectedIds);
            if (start == WildAiState.Sleeping && expected == WildAiState.Hunting)
                Assert.AreEqual(stimulus == Stimulus.DamageFromUnseenHero ? new Pos(1, 1) : new Pos(16, 1), c.LastSeen);
            if (start == WildAiState.Hunting) Assert.AreEqual(new Pos(18, 1), c.LastSeen, "a hunting boss keeps its last seen cell");
        }

        // =====================================================================================
        // its own turn after an unseen hit
        // =====================================================================================

        [Test]
        public void R017_UnseenHitWhileWandering_NextTurnInvestigatesTheAttackersCellAndSteps()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 16, 1).Moves().Wandering(20, 1).Next(1);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = Qa008.C(s, spec);
            w.Rules.Combat.ApplyDamage(w, c, 1, HpCause.Attack, w.Hero, "bump", false);
            s.Submit(Command.Wait()); // hero t0 → hero's t1 turn comes first (ties: hero first)
            Assert.AreEqual(WildAiState.Hunting, c.Ai);

            StepResult r = s.Submit(Command.Wait()); // its t1 turn: 쫓음, nobody visible → 살핌 (goal (1,1)) and one step

            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            Assert.AreEqual(new Pos(1, 1), c.AiGoal, "goal = 마지막 본 칸 = the unseen attacker's cell");
            Assert.AreEqual(0, c.InvestigateWaits);
            CollectionAssert.AreEqual(new[] { new Pos(15, 1) }, Qa008.StepsOf(r, c.Id));
            Assert.AreEqual(Qa008.T(2), c.NextTime);
        }

        [Test]
        public void R017_UnseenSourcelessHitWhileInvestigatingAtTheGoal_TheCountSurvives_WandersAfterTheThirdWait()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 16, 1).Moves().Investigating(16, 1);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = Qa008.C(s, spec);

            Qa008.Waits(s, 2); // t0, t1: arrived → 2 waits
            Assert.AreEqual(2, c.InvestigateWaits);

            w.Rules.Combat.ApplyDamage(w, c, 1, HpCause.Burn, null, null, false); // ③ last seen = own cell = the same goal
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(2, c.InvestigateWaits, "an unseen hit does not reset the count (F-010 AC-16)");

            s.Submit(Command.Wait()); // t2: 쫓음 → 살핌 (same goal) → arrived wait → 3
            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            Assert.AreEqual(3, c.InvestigateWaits);
            Assert.AreEqual(new Pos(16, 1), c.Pos);
            s.Submit(Command.Wait()); // t3: 돌아다님
            Assert.AreEqual(WildAiState.Wandering, c.Ai);
        }

        [Test]
        public void R017_UnseenHitFromElsewhereWhileInvestigating_NewGoalRestartsTheCount()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 16, 1).Moves().Investigating(16, 1);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = Qa008.C(s, spec);
            Qa008.Waits(s, 2);
            Assert.AreEqual(2, c.InvestigateWaits);

            w.Rules.Combat.ApplyDamage(w, c, 1, HpCause.Attack, w.Hero, "bump", false); // ② (1,1)
            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            Assert.AreEqual(new Pos(1, 1), c.AiGoal);
            Assert.AreEqual(0, c.InvestigateWaits, "a different goal starts the count over");
            CollectionAssert.AreEqual(new[] { new Pos(15, 1) }, Qa008.StepsOf(r, c.Id));
        }

        [Test]
        public void R017_AlarmOnAnInvestigatorWithWaitsCounted_GoalAndCountReset()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 16, 1).Moves().Investigating(16, 1);
            GameSession s = b.Build();
            Creature c = Qa008.C(s, spec);
            Qa008.Waits(s, 2);
            Assert.AreEqual(2, c.InvestigateWaits);

            AlarmRules.Raise(s.World, new Pos(19, 1), new Pos(19, 1));
            Assert.AreEqual(0, c.InvestigateWaits);
            Assert.AreEqual(new Pos(19, 1), c.AiGoal);
            StepResult r = s.Submit(Command.Wait());
            CollectionAssert.AreEqual(new[] { new Pos(17, 1) }, Qa008.StepsOf(r, c.Id), "walks to the alarm cell");
        }

        // =====================================================================================
        // turn-start transitions not pinned elsewhere
        // =====================================================================================

        [Test]
        public void R017_InvestigatorThatSeesAnAdjacentHero_HuntsAndAttacksInTheSameTurn()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 2, 1).Moves().Investigating(9, 1);
            b.Roll(1, 100);
            GameSession s = b.Build();
            Creature c = Qa008.C(s, spec);

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(new Pos(1, 1), c.LastSeen);
            List<AttackResolvedEvent> attacks = Qa008.Of<AttackResolvedEvent>(r.Events);
            Assert.AreEqual(1, attacks.Count);
            Assert.AreEqual(c.Id, attacks[0].UserId);
            Assert.AreEqual(hero.Id, attacks[0].TargetId);
            Assert.AreEqual(Qa008.T(1), c.NextTime);
        }

        [Test]
        public void R017_WandererStandingOnItsGoal_DrawsANewGoalAndStepsInTheSameTurn()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 15, 1).Moves().Wandering(15, 1); // arrived
            GameSession s = b.Build();
            Creature c = Qa008.C(s, spec);
            Pcg32 copy = s.World.Progress.Core.Clone();
            int k = copy.NextBelow(19); // (1,1)..(20,1) without (15,1)
            Pos want = new Pos(k + 1 < 15 ? k + 1 : k + 2, 1);

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(want, c.AiGoal);
            Assert.AreEqual(copy.State, s.World.Progress.Core.State, "one draw");
            Pos expectedStep = new Pos(want.X < 15 ? 14 : 16, 1);
            CollectionAssert.AreEqual(new[] { expectedStep }, Qa008.StepsOf(r, c.Id), "new goal and one step in the same turn");
        }

        [Test]
        public void R017_TraitFleeOutlastsAShorterScare_StaysFleeingUntilTheTraitTimeThenHunts()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            // foxfire Lv8 max HP 28 (F-010 AC-06), threshold 25%: HP 8 → 7 is the first time HP×100 ≤ 28×25.
            PutSpec spec = b.Put("foxfire", 8, Side.Wild, 17, 1).Moves().Hp(8).Hunting(1, 1).Next(1);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = Qa008.C(s, spec);
            Assert.AreEqual(28, c.MaxHp);

            w.Rules.Combat.ApplyDamage(w, c, 1, HpCause.Burn, null, null, false); // t0: trait flee until t8
            Assert.AreEqual(WildAiState.Fleeing, c.Ai);
            Assert.AreEqual(Qa008.T(8), c.FleeUntil);
            AlarmRules.Scare(w, c, 2); // scared [0, 2)
            Assert.IsTrue(c.HasStatus("scared"));

            Qa008.Waits(s, 3); // t1, t2, t3
            Assert.IsFalse(c.HasStatus("scared"), "scared over at t2");
            Assert.AreEqual(WildAiState.Fleeing, c.Ai, "the trait flee time (8) is not reached");
            Qa008.Waits(s, 5); // its turns ..t7
            Assert.AreEqual(WildAiState.Fleeing, c.Ai, "t7 < 8");
            StepResult r = s.Submit(Command.Wait()); // its t8 turn: 도망 over → 쫓음; nobody visible → 살핌 in the same turn
            List<AiStateChangedEvent> ch = Qa008.Of<AiStateChangedEvent>(r.Events);
            Assert.AreEqual(2, ch.Count);
            Assert.AreEqual(WildAiState.Fleeing, ch[0].From);
            Assert.AreEqual(WildAiState.Hunting, ch[0].To, "trait flee over at its t8 turn");
            Assert.AreEqual(WildAiState.Investigating, ch[1].To);
            Assert.AreEqual(c.Pos, c.AiGoal, "③ own cell (it saw nobody)");
            Assert.IsNull(c.FleeUntil);
            Assert.IsTrue(c.TraitFleeUsed);

            w.Rules.Combat.ApplyDamage(w, c, 1, HpCause.Burn, null, null, false);
            Assert.AreEqual(WildAiState.Hunting, c.Ai, "trait flee happens once (the hit makes the 살핌 wild hunt)");
        }

        [Test]
        public void R017_FleeingWildInADeadEndThatIsNotAdjacent_Waits()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 6, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 9, 1).Ai(WildAiState.Fleeing).Status("scared", 5).Moves("mud_toss");
            GameSession s = b.Build();
            Creature c = Qa008.C(s, spec);

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(new Pos(9, 1), c.Pos);
            Assert.AreEqual(0, Qa008.Of<MoveUsedEvent>(r.Events).Count, "no attack from distance 3 (R-017 도망: 인접 파티원 공격만)");
            Assert.AreEqual(0, Qa008.Of<AttackResolvedEvent>(r.Events).Count);
            Assert.AreEqual(Qa008.T(1), c.NextTime);
        }

        [Test]
        public void R017_FleeingWildAdjacentToTheHeroThatCanStepAway_StepsInsteadOfAttacking()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 3, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Fleeing).Status("scared", 5).Moves();
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(new Pos(5, 1), Qa008.C(s, spec).Pos);
            Assert.AreEqual(0, Qa008.Of<AttackResolvedEvent>(r.Events).Count);
        }

        // =====================================================================================
        // statuses
        // =====================================================================================

        [Test]
        public void R009_DazedHuntingWildNextToTheHero_TheTurnIsAWait_NoRollUsed_ThenAttacks()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 2, 1).Moves().Hunting(1, 1).Status("dazed", 1);
            b.Roll(1, 100);
            GameSession s = b.Build();
            Creature c = Qa008.C(s, spec);

            StepResult r = s.Submit(Command.Wait());
            Assert.AreEqual(0, Qa008.Of<AttackResolvedEvent>(r.Events).Count);
            Assert.AreEqual(2, s.World.Progress.ForcedRemaining, "a forced wait rolls nothing");
            Assert.AreEqual(Qa008.T(1), c.NextTime);
            Assert.IsFalse(c.HasStatus("dazed"));

            r = s.Submit(Command.Wait());
            Assert.AreEqual(1, Qa008.Of<AttackResolvedEvent>(r.Events).Count);
        }

        [Test]
        public void R009_AsleepStatusOnASleepingWildThatSeesTheHero_NoWakeRollWhileAsleep()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 5, 1).Moves().Ai(WildAiState.Sleeping).Status("asleep", 2);
            b.Roll(1);
            GameSession s = b.Build();
            Creature c = Qa008.C(s, spec);

            Qa008.Waits(s, 2); // t0, t1: forced waits
            Assert.AreEqual(1, s.World.Progress.ForcedRemaining, "no wake roll during the asleep waits");
            Assert.AreEqual(WildAiState.Sleeping, c.Ai);
            Assert.AreEqual(Qa008.T(2), c.NextTime);

            s.Submit(Command.Wait()); // t2: its own turn → wake roll 1 ≤ 30
            Assert.AreEqual(0, s.World.Progress.ForcedRemaining);
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
        }

        [Test]
        public void R009_HitOnAnAsleepStatusSleepingWild_RemovesAsleepAndHuntsAtOnce()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 16, 1).Moves().Ai(WildAiState.Sleeping).Status("asleep", 3).Next(2);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = Qa008.C(s, spec);

            w.Rules.Combat.ApplyDamage(w, c, 1, HpCause.Attack, w.Hero, "bump", false);

            Assert.IsFalse(c.HasStatus("asleep"));
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(new Pos(1, 1), c.LastSeen);
            Assert.AreEqual(Qa008.T(2), c.NextTime);
        }

        [Test]
        public void R009_IceboundHunterNextToTheHero_AttacksWithoutMoving()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 2, 1).Moves().Hunting(1, 1).Status("icebound", 3);
            b.Roll(1, 100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            List<AttackResolvedEvent> a = Qa008.Of<AttackResolvedEvent>(r.Events);
            Assert.AreEqual(1, a.Count, "R-009 꽁꽁: 야생은 이동 없이 행동");
            Assert.AreEqual(hero.Id, a[0].TargetId);
            Assert.AreEqual(new Pos(2, 1), Qa008.C(s, spec).Pos);
        }

        [Test]
        public void R009_IceboundHunterOutOfReach_WaitsInPlace_UsesABoltWhenInRange()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 3);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec melee = b.Put("clodpup", 1, Side.Wild, 4, 1).Moves().Hunting(1, 1).Status("icebound", 3);
            // (5,2) → (1,1): line (4,2), (3,1), (2,1), (1,1) — clear of the other wild; distance 4 = mud_toss range.
            PutSpec bolt = b.Put("clodpup", 1, Side.Wild, 5, 2).Moves("mud_toss").Hunting(1, 1).Status("icebound", 3);
            b.Roll(1, 100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(new Pos(4, 1), Qa008.C(s, melee).Pos);
            Assert.AreEqual(0, Qa008.StepsOf(r, melee.Id).Count);
            Assert.AreEqual(Qa008.T(1), Qa008.C(s, melee).NextTime, "a wait");
            List<MoveUsedEvent> used = Qa008.Of<MoveUsedEvent>(r.Events);
            Assert.AreEqual(1, used.Count);
            Assert.AreEqual(bolt.Id, used[0].UserId);
            Assert.AreEqual("mud_toss", used[0].MoveId, "icebound does not stop a move (R-009)");
            Assert.AreEqual(new Pos(5, 2), Qa008.C(s, bolt).Pos);
        }

        [Test]
        public void R009_IceboundWandererThatSeesTheHero_HuntsAndStaysPut()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 6, 1).Moves().Wandering(9, 1).Status("icebound", 3);
            GameSession s = b.Build();
            Creature c = Qa008.C(s, spec);

            s.Submit(Command.Wait());

            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(new Pos(6, 1), c.Pos);
            Assert.AreEqual(Qa008.T(1), c.NextTime);
        }

        // =====================================================================================
        // review 008 W-6 / W-7 (handed to QA)
        // =====================================================================================

        /// <summary>W-6: a goal-less icebound wanderer draws a goal on its first frozen turn and then keeps it — no further
        /// progress draws (kills the "AiGoal = null unconditionally" mutation at WildBrain.cs new-goal branch).</summary>
        [Test]
        public void AD08_IceboundWandererWithoutAGoalDrawsOnceAndKeepsIt()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 19, 1).Moves().Ai(WildAiState.Wandering).Status("icebound", 4);
            GameSession s = b.Build();
            Creature c = Qa008.C(s, spec);
            Assert.IsNull(c.AiGoal, "premise: no goal");
            ulong before = s.World.Progress.Core.State;

            s.Submit(Command.Wait()); // t0: draw a goal, frozen → wait, goal kept
            Assert.AreNotEqual(before, s.World.Progress.Core.State, "the first turn draws");
            Assert.IsTrue(c.AiGoal.HasValue, "the new goal is kept while frozen");
            ulong state = s.World.Progress.Core.State;
            Pos goal = c.AiGoal.Value;

            Qa008.Waits(s, 2); // t1, t2: still icebound
            Assert.AreEqual(state, s.World.Progress.Core.State, "no further draw while frozen");
            Assert.AreEqual(goal, c.AiGoal);
            Assert.AreEqual(new Pos(19, 1), c.Pos);
            Assert.AreEqual(WildAiState.Wandering, c.Ai);
            Assert.AreEqual(Qa008.T(3), c.NextTime, "one wait per turn");
        }

        /// <summary>W-7: an icebound investigator that is already "arrived" counts its waits like any other (R-017), on the goal
        /// itself and next to a goal held by another creature (공통 약속 "도착").</summary>
        [TestCase(true, 19, false)]
        [TestCase(false, 19, false)]
        [TestCase(true, 18, true)]
        [TestCase(false, 18, true)]
        public void AD08_IceboundInvestigatorAlreadyArrived_CountsThreeWaitsThenWanders(bool icebound, int x, bool goalOccupied)
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            if (goalOccupied) b.Put("clodpup", 1, Side.Wild, 19, 1).Ai(WildAiState.Sleeping).Next(100);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, x, 1).Moves().Investigating(19, 1);
            if (icebound) spec.Status("icebound", 5);
            GameSession s = b.Build();
            Creature c = Qa008.C(s, spec);

            for (int i = 1; i <= 3; i++)
            {
                s.Submit(Command.Wait());
                Assert.AreEqual(i, c.InvestigateWaits, "arrived wait #" + i);
                Assert.AreEqual(WildAiState.Investigating, c.Ai);
                Assert.AreEqual(new Pos(x, 1), c.Pos);
            }
            s.Submit(Command.Wait());
            Assert.AreEqual(WildAiState.Wandering, c.Ai);
        }

        [Test]
        public void AD08_IceboundInvestigatorTwoCellsFromAnOccupiedGoal_IsNotArrived_DoesNotCount()
        {
            ScenarioBuilder b = Qa008.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 19, 1).Ai(WildAiState.Sleeping).Next(100);
            PutSpec spec = b.Put("clodpup", 1, Side.Wild, 17, 1).Moves().Investigating(19, 1).Status("icebound", 3);
            GameSession s = b.Build();
            Creature c = Qa008.C(s, spec);

            Qa008.Waits(s, 3);

            Assert.AreEqual(0, c.InvestigateWaits);
            Assert.AreEqual(new Pos(17, 1), c.Pos);
            s.Submit(Command.Wait()); // t3: free → one step to (18,1)
            Assert.AreEqual(new Pos(18, 1), c.Pos);
        }
    }
}
