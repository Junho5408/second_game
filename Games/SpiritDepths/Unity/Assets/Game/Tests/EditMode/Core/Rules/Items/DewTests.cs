using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Rules.Items
{
    /// <summary>Drinking dews (CONTENT §5.2, R-022 target rule) through UseItem.</summary>
    public class DewTests
    {
        /// <summary>F-013 AC-04: puddlit Stats(40,6,5,5) HP 10 with burn → healing dew → HP 34 (+24), burn removed.</summary>
        [Test]
        public void F013_AC04_HealingDewHealsSixtyPercentAndRemovesBurn()
        {
            var b = Builder().Room(9, 9).Bag("dew_heal", 1);
            b.Hero("puddlit", 1, 1, 1).Stats(40, 6, 5, 5).Hp(10).Status("burn", 5);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(34, s.World.Hero.Hp);
            Assert.IsFalse(s.World.Hero.HasStatus("burn"));
            HpChangedEvent heal = Of<HpChangedEvent>(r.Events)[0];
            Assert.AreEqual(24, heal.Delta);
            Assert.AreEqual(HpCause.Dew, heal.Cause);
            Assert.AreEqual(RemoveReason.Item, Of<StatusRemovedEvent>(r.Events).Single().Reason);
            Assert.IsTrue(s.World.Identify.IsIdentified("dew_heal"));
        }

        /// <summary>F-013 AC-05: max HP 40, HP 30 → sturdy dew → max 46, HP 36; the +6 survives a level-up (and evolution).</summary>
        [Test]
        public void F013_AC05_SturdyDewAddsSixMaxHpForGood()
        {
            var b = Builder().Room(9, 9).Bag("dew_sturdy", 1);
            // AC-05 needs max HP 40: sparknut Lv5 (24 + 4.0 × 4) since the SPIRITDEPTHS-043 base HP 24 (Lv6 is now 44).
            PutSpec hero = b.Hero("sparknut", 5, 1, 1).Hp(30);
            GameSession s = b.Build();
            Assert.AreEqual(40, s.World.Hero.MaxHp);

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.AreEqual(46, s.World.Hero.MaxHp);
            Assert.AreEqual(36, s.World.Hero.Hp);
            HpChangedEvent e = Of<HpChangedEvent>(r.Events).Single();
            Assert.AreEqual(6, e.Delta);
            Assert.AreEqual(46, e.MaxHp);
            Assert.AreEqual(HpCause.Dew, e.Cause);

            s.Testing.GiveExp(hero.Id, 65); // Lv 5 → 7 (F-007 AC-07) → evolves (F-007 AC-06: max HP 51 without the dew)
            Assert.AreEqual(7, s.World.Hero.Level);
            Assert.AreEqual(57, s.World.Hero.MaxHp, "51 + 6");
        }

        /// <summary>F-013 AC-06: a healing dew for the adjacent ally heals it; an ally at distance 2 → InvalidItemTarget; a glow
        /// fruit for an ally → InvalidItemTarget.</summary>
        [Test]
        public void F013_AC06_DewsForAdjacentAlliesOnly()
        {
            var b = Builder().Room(9, 9).Bag("dew_heal", 2).Bag("glow_fruit", 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec near = b.Put("puddlit", 1, Side.Ally, 2, 2).Hp(5).Next(100);
            PutSpec far = b.Put("frostbun", 1, Side.Ally, 3, 1).Hp(5).Next(100);
            GameSession s = b.Build();

            AssertRejected(s, Command.UseItem(0, TargetRef.Creature(far.Id)), RejectReason.InvalidItemTarget);
            AssertRejected(s, Command.UseItem(1, TargetRef.Creature(near.Id)), RejectReason.InvalidItemTarget);

            StepResult r = s.Submit(Command.UseItem(0, TargetRef.Creature(near.Id)));
            Assert.IsTrue(r.Accepted);
            Creature a = s.World.Get(near.Id);
            Assert.AreEqual(5 + 13, a.Hp, "floor(23 × 60 / 100) = 13");
            Assert.AreEqual(near.Id, Of<ItemUsedEvent>(r.Events).Single().TargetId);
        }

        [Test]
        public void DewTargetByCellAndOtherInvalidTargets()
        {
            var b = Builder().Room(9, 9).Bag("dew_haste", 2);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 2, 1).Next(100);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 1, 2).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();

            AssertRejected(s, Command.UseItem(0, TargetRef.Creature(wild.Id)), RejectReason.InvalidItemTarget);
            AssertRejected(s, Command.UseItem(0, TargetRef.At(new Pos(5, 5))), RejectReason.InvalidItemTarget);
            StepResult r = s.Submit(Command.UseItem(0, TargetRef.At(new Pos(2, 1))));
            Assert.IsTrue(r.Accepted);
            StatusAppliedEvent e = Of<StatusAppliedEvent>(r.Events).Single();
            Assert.AreEqual(ally.Id, e.Id);
            Assert.AreEqual("hasted", e.StatusId);
            Assert.AreEqual(10, e.Amount);
        }

        [Test]
        public void CleanseDewRemovesEveryBadStatus()
        {
            var b = Builder().Room(9, 9).Bag("dew_cleanse", 1);
            b.Hero("puddlit", 1, 1, 1).Status("burn", 5).Status("slowed", 4).Status("hasted", 5);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0));

            Creature h = s.World.Hero;
            Assert.IsFalse(h.HasStatus("burn"));
            Assert.IsFalse(h.HasStatus("slowed"));
            Assert.IsTrue(h.HasStatus("hasted"), "good statuses stay");
            Assert.IsTrue(Of<StatusRemovedEvent>(r.Events).All(e => e.Reason == RemoveReason.Item));
        }

        /// <summary>F-006 AC-13: the cleansing dew given to a dazed ally at time 3 removes the daze and starts the daze immunity
        /// [3, 8): an application at 7.5 is ignored ("면역"), one at 8.0 takes.</summary>
        [Test]
        public void F006_AC13_CleanseOnADazedAllyStartsTheDazeImmunity()
        {
            var b = Builder().Room(5, 5).Bag("dew_cleanse", 1);
            b.Hero("sparknut", 1, 1, 1).Next(3);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 2, 1).Next(4).Status("dazed", 1);
            b.ApplyAt(7.5, ally, "dazed", 1);
            b.ApplyAt(8.0, ally, "dazed", 1);
            GameSession s = b.Build();
            Assert.AreEqual(GameTime.FromTurns(3), s.World.Now);

            StepResult used = s.Submit(Command.UseItem(0, TargetRef.Creature(ally.Id)));
            Creature a = s.World.Get(ally.Id);
            Assert.IsTrue(Of<StatusRemovedEvent>(used.Events).Any(e => e.Id == ally.Id && e.StatusId == "dazed"));
            Assert.AreEqual(GameTime.FromTurns(3), a.DazeImmuneFrom);

            var events = new List<GameEvent>(used.Events);
            events.AddRange(s.Testing.WaitUntil(8.5).Events);
            StatusResistedEvent resisted = Of<StatusResistedEvent>(events).Single(e => e.Id == ally.Id);
            Assert.AreEqual(ResistReason.DazeImmune, resisted.Reason);
            Assert.AreEqual(GameTime.FromDouble(7.5), resisted.Time);
            Assert.IsTrue(CountLines(events, "면역") >= 1);
            StatusAppliedEvent applied = Of<StatusAppliedEvent>(events).Single(e => e.Id == ally.Id && e.StatusId == "dazed");
            Assert.AreEqual(GameTime.FromTurns(8), applied.Time);
        }

        [Test]
        public void CinderAndSlumberDewsHurtTheDrinker()
        {
            var b = Builder().Room(9, 9).Bag("dew_cinder", 1).Bag("dew_slumber", 1);
            b.Hero("puddlit", 1, 1, 1);
            GameSession s = b.Build();

            StepResult cinder = s.Submit(Command.UseItem(0));
            StatusAppliedEvent burn = Of<StatusAppliedEvent>(cinder.Events).Single();
            Assert.AreEqual("burn", burn.StatusId);
            Assert.AreEqual(5, burn.Amount);

            StepResult slumber = s.Submit(Command.UseItem(1));
            StatusAppliedEvent sleep = Of<StatusAppliedEvent>(slumber.Events).First(e => e.StatusId == "asleep");
            Assert.AreEqual(6, sleep.Amount);
            Assert.AreEqual(0, Of<ItemShatteredEvent>(slumber.Events).Count, "drinking does not shatter");
        }

        /// <summary>F-013 AC-12: Lv 3 with 5 experience → insight dew → Lv 4 with 0.</summary>
        [Test]
        public void F013_AC12_InsightDewGivesExactlyOneLevel()
        {
            var b = Builder().Room(9, 9).Bag("dew_insight", 1);
            b.Hero("sparknut", 3, 1, 1).Exp(5);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.AreEqual(4, s.World.Hero.Level);
            Assert.AreEqual(0, s.World.Hero.Exp);
            Assert.AreEqual(15, Of<ExpGainedEvent>(r.Events).Single().Amount, "need(3) = 20 − 5");
        }

        /// <summary>F-013 AC-20: an insight dew fed to an ally of Lv 3 while the hero is Lv 3 → no effect (ally cap), the dew is
        /// used up and identified. With the hero at Lv 4 the ally reaches Lv 4.</summary>
        [TestCase(3, 3)]
        [TestCase(4, 4)]
        public void F013_AC20_InsightDewOnAnAllyIsCappedByTheHeroLevel(int heroLevel, int allyLevelAfter)
        {
            var b = Builder().Room(9, 9).Bag("dew_insight", 1);
            b.Hero("sparknut", heroLevel, 1, 1);
            PutSpec ally = b.Put("puddlit", 3, Side.Ally, 2, 1).Next(100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0, TargetRef.Creature(ally.Id)));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(allyLevelAfter, s.World.Get(ally.Id).Level);
            Assert.AreEqual(0, s.World.Bag.Count("dew_insight"));
            Assert.IsTrue(s.World.Identify.IsIdentified("dew_insight"));
            if (heroLevel == 3) Assert.AreEqual(0, Of<ExpGainedEvent>(r.Events).Count);
        }

        [Test]
        public void InsightDewAtTheMaxLevelDoesNothing()
        {
            var b = Builder().Room(9, 9).Bag("dew_insight", 1);
            b.Hero("sparknut", 20, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.AreEqual(20, s.World.Hero.Level);
            Assert.AreEqual(0, Of<ExpGainedEvent>(r.Events).Count);
        }
    }
}
