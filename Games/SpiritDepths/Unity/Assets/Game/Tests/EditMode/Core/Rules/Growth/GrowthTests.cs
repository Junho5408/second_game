using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Growth;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Rules.Growth
{
    /// <summary>
    /// F-007 (R-012 experience and level-ups, R-013 learning, R-014 evolution) with the real growth slot (AD-31: Exp(파티원, n)
    /// = <c>s.Testing.GiveExp</c>). Kills are basic attacks of the hero on an HP 1 wild with Roll(1, 100). AC-08 (tempering
    /// charm) is P09's.
    /// </summary>
    public class GrowthTests
    {
        private static int Stat(GameSession s, int id, StatKind k) => StatCalculator.Get(s.World, s.World.Get(id), k);

        [Test]
        public void F007_AC01_SparknutLv1Plus10ReachesLv2WithItsStatsAndHp()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            Assert.AreEqual(24, s.World.Get(hero.Id).Hp);

            StepResult r = s.Testing.GiveExp(hero.Id, 10);

            Creature h = s.World.Get(hero.Id);
            Assert.AreEqual(2, h.Level);
            Assert.AreEqual(0, h.Exp);
            Assert.AreEqual(28, h.MaxHp);
            Assert.AreEqual(8, Stat(s, hero.Id, StatKind.Atk));
            Assert.AreEqual(5, Stat(s, hero.Id, StatKind.Def));
            Assert.AreEqual(6, Stat(s, hero.Id, StatKind.Agi));
            Assert.AreEqual(28, h.Hp, "current HP 24 → 28");
            var up = GrowthFixtures.Events<LeveledUpEvent>(r.Events);
            Assert.AreEqual(1, up.Count);
            Assert.AreEqual(2, up[0].Level);
            Assert.AreEqual(4, up[0].MaxHpDelta);
            Assert.AreEqual(SessionState.AwaitingCommand, r.State);
        }

        [Test]
        public void F007_AC02_KillingALv2WildGivesHeroAndAllyFourEach()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 1, 2);
            b.Put("clodpup", 2, Side.Wild, 2, 1).Hp(1);
            GameSession s = b.Build();

            StepResult r = GrowthFixtures.KillWith(s, Dir.E);

            var gained = GrowthFixtures.Events<ExpGainedEvent>(r.Events);
            Assert.AreEqual(2, gained.Count);
            Assert.AreEqual(hero.Id, gained[0].Id, "party order: the hero first");
            Assert.AreEqual(4, gained[0].Amount);
            Assert.AreEqual(ally.Id, gained[1].Id);
            Assert.AreEqual(4, gained[1].Amount);
            Assert.AreEqual(4, s.World.Get(hero.Id).Exp);
            Assert.AreEqual(4, s.World.Get(ally.Id).Exp);
        }

        [TestCase(6, 2)]
        [TestCase(7, 0)]
        [TestCase(4, 4)]
        public void F007_AC03_LevelDecayOfKillExperience(int heroLevel, int expected)
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", heroLevel, 1, 1);
            b.Put("clodpup", 2, Side.Wild, 2, 1).Hp(1);
            GameSession s = b.Build();

            GrowthFixtures.KillWith(s, Dir.E);

            Assert.AreEqual(heroLevel, s.World.Get(hero.Id).Level);
            Assert.AreEqual(expected, s.World.Get(hero.Id).Exp);
            Assert.AreEqual(expected, GrowthRules.KillExp(heroLevel, 2, GrowthFixtures.Db.Progression));
        }

        [Test]
        public void F007_AC04_SparknutLv1Plus25LearnsCinderNipIntoTheEmptySlot()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Testing.GiveExp(hero.Id, 25);

            Creature h = s.World.Get(hero.Id);
            Assert.AreEqual(3, h.Level);
            Assert.AreEqual(0, h.Exp);
            CollectionAssert.AreEqual(new[] { "spark_flick", "cinder_nip", null }, GrowthFixtures.Moves(h));
            Assert.AreEqual(SessionState.AwaitingCommand, r.State, "no learn choice");
            var learned = GrowthFixtures.Events<MoveLearnedEvent>(r.Events);
            Assert.AreEqual(1, learned.Count);
            Assert.AreEqual(2, learned[0].Slot);
            Assert.IsNull(learned[0].ReplacedMoveId);
        }

        /// <summary>AD-16: level-ups (and their HP) are finished first, the learned move comes after them.</summary>
        [Test]
        public void AD16_LevelUpsComeBeforeTheQueuedLearnEvents()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Testing.GiveExp(hero.Id, 25);

            CollectionAssert.AreEqual(new[]
            {
                EventKind.ExpGained,
                EventKind.LeveledUp, EventKind.HpChanged,
                EventKind.LeveledUp, EventKind.HpChanged,
                EventKind.MoveLearned,
            }, GrowthFixtures.RuleKinds(r.Events));
        }

        [TestCase(1, new[] { "ash_wave", "cinder_nip", "hearth_glow" })]
        [TestCase(Command.LearnSkip, new[] { "spark_flick", "cinder_nip", "hearth_glow" })]
        public void F007_AC05_FullSlotsWaitForALearnChoice(int slot, string[] expected)
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("hearthtail", 8, 1, 1);
            GameSession s = b.Build();
            CollectionAssert.AreEqual(new[] { "spark_flick", "cinder_nip", "hearth_glow" }, GrowthFixtures.Moves(s.World.Get(hero.Id)));

            StepResult r = s.Testing.GiveExp(hero.Id, 45);

            Assert.AreEqual(9, s.World.Get(hero.Id).Level);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, r.State);
            var required = GrowthFixtures.Events<LearnChoiceRequiredEvent>(r.Events);
            Assert.AreEqual(1, required.Count);
            Assert.AreEqual("ash_wave", required[0].MoveId);
            GrowthFixtures.AssertRejected(s, Command.Move(Dir.E), RejectReason.LearnPending);

            GameTime before = s.World.Now;
            StepResult chosen = s.Submit(Command.LearnChoice(hero.Id, slot));

            Assert.IsTrue(chosen.Accepted);
            Assert.AreEqual(SessionState.AwaitingCommand, chosen.State);
            Assert.AreEqual(before, s.World.Now, "LearnChoice takes no time");
            Creature h = s.World.Get(hero.Id);
            CollectionAssert.AreEqual(expected, GrowthFixtures.Moves(h));
            if (slot == Command.LearnSkip) return;
            Assert.IsTrue(h.CooldownReadyAt("ash_wave") <= s.World.Now, "no cooldown on the new move");
            StepResult used = s.Submit(Command.UseMove(1));
            Assert.IsTrue(used.Accepted, "ash_wave can be used at once");
            Assert.AreEqual(1, GrowthFixtures.Events<MoveUsedEvent>(used.Events).Count);
        }

        [Test]
        public void F007_AC06_SparknutLv6EvolvesAtLv7()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 6, 1, 1).Hp(30);
            GameSession s = b.Build();
            Assert.AreEqual(44, s.World.Get(hero.Id).MaxHp);
            string[] movesBefore = GrowthFixtures.Moves(s.World.Get(hero.Id));

            StepResult r = s.Testing.GiveExp(hero.Id, 35);

            Creature h = s.World.Get(hero.Id);
            Assert.AreEqual(7, h.Level);
            Assert.AreEqual("hearthtail", h.SpeciesId);
            Assert.AreEqual(51, h.MaxHp);
            Assert.AreEqual(37, h.Hp, "Lv 7 HP 34/48, evolution +3 → 37/51");
            Assert.AreEqual(18, Stat(s, hero.Id, StatKind.Atk));
            Assert.AreEqual(11, Stat(s, hero.Id, StatKind.Def));
            Assert.AreEqual(11, Stat(s, hero.Id, StatKind.Agi));
            CollectionAssert.AreEqual(movesBefore, GrowthFixtures.Moves(h));
            var evolved = GrowthFixtures.Events<EvolvedEvent>(r.Events);
            Assert.AreEqual(1, evolved.Count);
            Assert.AreEqual("sparknut", evolved[0].FromSpeciesId);
            Assert.AreEqual("hearthtail", evolved[0].ToSpeciesId);
        }

        [Test]
        public void F007_AC07_SeveralLevelsOverTheEvolveLevelEvolveOnce()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 5, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Testing.GiveExp(hero.Id, 65);

            Creature h = s.World.Get(hero.Id);
            Assert.AreEqual(7, h.Level);
            Assert.AreEqual(0, h.Exp);
            Assert.AreEqual("hearthtail", h.SpeciesId);
            Assert.AreEqual(1, GrowthFixtures.Events<EvolvedEvent>(r.Events).Count);
            Assert.AreEqual(1, GrowthFixtures.CountLines(r, "진화했다"), "log \"진화\" once");
        }

        [Test]
        public void F007_AC09_ExpToTheAllyOnlyStopsAtTheHeroLevel()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 3, 1, 1);
            PutSpec ally = b.Put("clodpup", 3, Side.Ally, 1, 2);
            GameSession s = b.Build();

            s.Testing.GiveExp(ally.Id, 30);

            Assert.AreEqual(3, s.World.Get(ally.Id).Level);
            Assert.AreEqual(19, s.World.Get(ally.Id).Exp);
            Assert.AreEqual(3, s.World.Get(hero.Id).Level, "the hero is unchanged");
            Assert.AreEqual(0, s.World.Get(hero.Id).Exp);
        }

        [Test]
        public void F007_AC10_Lv20StaysAtZeroExperience()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("hearthtail", 20, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Testing.GiveExp(hero.Id, 100);

            Assert.AreEqual(20, s.World.Get(hero.Id).Level);
            Assert.AreEqual(0, s.World.Get(hero.Id).Exp);
            Assert.AreEqual(0, GrowthFixtures.Events<LeveledUpEvent>(r.Events).Count);
        }

        /// <summary>C-07 configuration: hero and ally hearthtail Lv 8, experience 40, a Lv 8 wild is killed (+10 each → Lv 9,
        /// ash_wave with three full slots for both).</summary>
        private static GameSession BothWaiting(out PutSpec hero, out PutSpec ally, out StepResult kill)
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            hero = b.Hero("hearthtail", 8, 1, 1).Exp(40);
            ally = b.Put("hearthtail", 8, Side.Ally, 1, 2).Exp(40);
            b.Put("cairnhound", 8, Side.Wild, 2, 1).Hp(1);
            GameSession s = b.Build();
            kill = GrowthFixtures.KillWith(s, Dir.E);
            return s;
        }

        [Test]
        public void F007_AC11_HeroChoiceFirstThenTheAllysChoice()
        {
            GameSession s = BothWaiting(out PutSpec hero, out PutSpec ally, out StepResult kill);

            Assert.AreEqual(9, s.World.Get(hero.Id).Level);
            Assert.AreEqual(9, s.World.Get(ally.Id).Level);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, kill.State);
            Assert.AreEqual(hero.Id, s.World.Pending.CurrentLearn.MemberId, "the hero's choice first");
            var required = GrowthFixtures.Events<LearnChoiceRequiredEvent>(kill.Events);
            Assert.AreEqual(1, required.Count, "the ally's choice is announced only when its turn comes");
            Assert.AreEqual(hero.Id, required[0].Id);

            StepResult first = s.Submit(Command.LearnChoice(hero.Id, 2));

            Assert.AreEqual(SessionState.AwaitingLearnChoice, first.State);
            Assert.AreEqual(ally.Id, s.World.Pending.CurrentLearn.MemberId);
            var next = GrowthFixtures.Events<LearnChoiceRequiredEvent>(first.Events);
            Assert.AreEqual(1, next.Count);
            Assert.AreEqual(ally.Id, next[0].Id);
            CollectionAssert.AreEqual(new[] { "spark_flick", "ash_wave", "hearth_glow" }, GrowthFixtures.Moves(s.World.Get(hero.Id)));

            StepResult second = s.Submit(Command.LearnChoice(ally.Id, 3));

            Assert.AreEqual(SessionState.AwaitingCommand, second.State);
            CollectionAssert.AreEqual(new[] { "spark_flick", "cinder_nip", "ash_wave" }, GrowthFixtures.Moves(s.World.Get(ally.Id)));
            Assert.IsNull(s.World.Pending.CurrentLearn);
            Assert.AreEqual(0, s.World.Pending.LearnQueue.Count);
        }

        [Test]
        public void F007_AC12_PartyOrderHeroLevelsFirstSoTheAllyMayFollow()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 3, 1, 1).Exp(15);
            PutSpec ally = b.Put("clodpup", 3, Side.Ally, 1, 2).Exp(15);
            b.Put("clodpup", 5, Side.Wild, 2, 1).Hp(1);
            GameSession s = b.Build();

            GrowthFixtures.KillWith(s, Dir.E);

            Assert.AreEqual(4, s.World.Get(hero.Id).Level);
            Assert.AreEqual(2, s.World.Get(hero.Id).Exp);
            Assert.AreEqual(4, s.World.Get(ally.Id).Level, "cap = the hero's new Lv 4");
            Assert.AreEqual(2, s.World.Get(ally.Id).Exp);
        }

        [Test]
        public void F007_AC13_TheAllyCapKeepsNeedMinusOne()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 3, 1, 1);
            PutSpec ally = b.Put("clodpup", 3, Side.Ally, 1, 2).Exp(15);
            b.Put("clodpup", 5, Side.Wild, 2, 1).Hp(1);
            GameSession s = b.Build();

            GrowthFixtures.KillWith(s, Dir.E);

            Assert.AreEqual(3, s.World.Get(hero.Id).Level);
            Assert.AreEqual(7, s.World.Get(hero.Id).Exp);
            Assert.AreEqual(3, s.World.Get(ally.Id).Level);
            Assert.AreEqual(19, s.World.Get(ally.Id).Exp);
        }

        [Test]
        public void F007_AC14_WrongLearnChoicesAreRejected()
        {
            // (1) no pending choice → NoChoicePending
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("hearthtail", 8, 1, 1);
            GameSession s = b.Build();
            GrowthFixtures.AssertRejected(s, Command.LearnChoice(hero.Id, 1), RejectReason.NoChoicePending);

            // (2) AC-05's choice: slot 4 → InvalidChoice, the choice stays
            s.Testing.GiveExp(hero.Id, 45);
            GrowthFixtures.AssertRejected(s, Command.LearnChoice(hero.Id, 4), RejectReason.InvalidChoice);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, s.State);
            Assert.AreEqual("ash_wave", s.World.Pending.CurrentLearn.MoveId);

            // (3) C-07: both waiting, the hero's turn — LearnChoice(ally, 1) → InvalidChoice, the choice stays
            GameSession both = BothWaiting(out PutSpec h2, out PutSpec ally, out _);
            GrowthFixtures.AssertRejected(both, Command.LearnChoice(ally.Id, 1), RejectReason.InvalidChoice);
            Assert.AreEqual(h2.Id, both.World.Pending.CurrentLearn.MemberId);
            Assert.AreEqual(SessionState.AwaitingLearnChoice, both.State);
        }

        [Test]
        public void R012_WildsDoNotGainExperience()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 3, 3);
            GameSession s = b.Build();
            Assert.Throws<ArgumentException>(() => GrowthRules.GiveExp(s.World, s.World.Get(wild.Id), 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => GrowthRules.GiveExp(s.World, s.World.Hero, -1));
        }

        /// <summary>R-012: a summon gives no experience (combat skips kill rewards for summons).</summary>
        [Test]
        public void R012_KillingASummonGivesNoExperience()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 2, Side.Wild, 2, 1).Hp(1).Summon();
            GameSession s = b.Build();

            StepResult r = GrowthFixtures.KillWith(s, Dir.E);

            Assert.AreEqual(0, s.World.Get(hero.Id).Exp);
            Assert.AreEqual(0, GrowthFixtures.Events<ExpGainedEvent>(r.Events).Count);
        }

        /// <summary>R-013: a queued member that left before its turn (released / fainted) is dropped without a choice.</summary>
        [Test]
        public void R013_AQueuedMemberThatIsGoneIsSkipped()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            s.World.Pending.EnqueueLearn(new LearnRequest(99, "ash_wave")); // internal API (AD-21): no public way to queue
            s.World.Pending.EnqueueLearn(new LearnRequest(hero.Id, "cinder_nip"));

            GrowthRules.ProcessLearnQueue(s.World);

            Assert.AreEqual(0, s.World.Pending.LearnQueue.Count);
            Assert.IsFalse(s.World.Pending.LearnWaiting);
            CollectionAssert.AreEqual(new[] { "spark_flick", "cinder_nip", null }, GrowthFixtures.Moves(s.World.Get(hero.Id)));
        }

        [Test]
        public void IC10d_SetLevelKeepsTheHpRatioOrTheHpGrowth()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("clodpup", 3, 1, 1).Hp(16); // max 31, 51 %
            GameSession s = b.Build();
            Creature h = s.World.Get(hero.Id);

            GrowthRules.SetLevel(s.World, h, 1, true);
            Assert.AreEqual(1, h.Level);
            Assert.AreEqual(11, h.Hp, "floor(22 × 51 / 100)");

            GrowthRules.SetLevel(s.World, h, 3, false);
            Assert.AreEqual(20, h.Hp, "11 + (31 − 22)");
            Assert.Throws<ArgumentOutOfRangeException>(() => GrowthRules.SetLevel(s.World, h, 21, false));
        }

        [Test]
        public void R001_TheSameKillAndChoicesGiveTheSameState()
        {
            string Play()
            {
                GameSession s = BothWaiting(out PutSpec hero, out PutSpec ally, out _);
                s.Submit(Command.LearnChoice(hero.Id, 1));
                s.Submit(Command.LearnChoice(ally.Id, Command.LearnSkip));
                return s.Fingerprint();
            }

            Assert.AreEqual(Play(), Play());
        }
    }
}
