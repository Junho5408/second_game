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
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Rules.Items
{
    /// <summary>R-022 knots: Equip / Unequip (IC-10g) and the knot stat source (R-005 stage 4, Order 400).</summary>
    public class KnotTests
    {
        private static int Stat(GameSession s, Creature c, StatKind k) => StatCalculator.Get(s.World, c, k);

        /// <summary>F-013 AC-10: sturdy knot → DEF 4 → 7; nimble knot → sturdy back to the bag, AGI 6 → 9, DEF 4; a full bag →
        /// Unequip rejected (BagFull).</summary>
        [Test]
        public void F013_AC10_EquipSwapAndUnequipWithAFullBag()
        {
            var b = Builder().Room(9, 9).Bag("sturdy_knot", 1).Bag("nimble_knot", 1);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            Creature h = s.World.Hero;
            Assert.AreEqual(4, Stat(s, h, StatKind.Def));

            StepResult r = s.Submit(Command.Equip(0, hero.Id));
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual("sturdy_knot", h.KnotId);
            Assert.AreEqual(7, Stat(s, h, StatKind.Def));
            Assert.AreEqual(0, s.World.Bag.Count("sturdy_knot"));
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now, "Equip costs 1.0");
            KnotChangedEvent e = Of<KnotChangedEvent>(r.Events)[0];
            Assert.AreEqual(hero.Id, e.MemberId);
            Assert.AreEqual("sturdy_knot", e.NewKnotId);
            Assert.IsNull(e.OldKnotId);

            r = s.Submit(Command.Equip(1, hero.Id));
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual("nimble_knot", h.KnotId);
            Assert.AreEqual(1, s.World.Bag.Count("sturdy_knot"), "the old knot is back in the bag");
            Assert.AreEqual(9, Stat(s, h, StatKind.Agi));
            Assert.AreEqual(4, Stat(s, h, StatKind.Def));
            Assert.AreEqual("sturdy_knot", Of<KnotChangedEvent>(r.Events)[0].OldKnotId);

            var full = Builder().Room(9, 9).FillBag();
            PutSpec hero2 = full.Hero("sparknut", 1, 1, 1).Knot("sturdy_knot");
            GameSession f = full.Build();
            AssertRejected(f, Command.Unequip(hero2.Id), RejectReason.BagFull);
        }

        [Test]
        public void UnequipPutsTheKnotBackAndCostsOneTurn()
        {
            var b = Builder().Room(9, 9);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Knot("nimble_knot");
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Unequip(hero.Id));

            Assert.IsTrue(r.Accepted);
            Assert.IsNull(s.World.Hero.KnotId);
            Assert.AreEqual(1, s.World.Bag.Count("nimble_knot"));
            Assert.AreEqual(6, Stat(s, s.World.Hero, StatKind.Agi));
            KnotChangedEvent e = Of<KnotChangedEvent>(r.Events)[0];
            Assert.IsNull(e.NewKnotId);
            Assert.AreEqual("nimble_knot", e.OldKnotId);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
        }

        [Test]
        public void EquipOnAnAllyWorksAtAnyDistance()
        {
            var b = Builder().Room(15, 5).Bag("sturdy_knot", 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 14, 5).Next(1000);
            GameSession s = b.Build();
            Creature a = s.World.Get(ally.Id);
            int def = Stat(s, a, StatKind.Def);

            Assert.IsTrue(s.Submit(Command.Equip(0, ally.Id)).Accepted);

            Assert.AreEqual("sturdy_knot", a.KnotId);
            Assert.AreEqual(def + 3, Stat(s, a, StatKind.Def));
        }

        [Test]
        public void EquipRejectsWhenTheOldKnotCannotGoBackToAFullBag()
        {
            var b = Builder().Room(9, 9).Bag("sturdy_knot", 2).FillBag();
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Knot("nimble_knot");
            GameSession s = b.Build();

            AssertRejected(s, Command.Equip(0, hero.Id), RejectReason.BagFull);
        }

        [Test]
        public void EquipWithTheLastKnotOfASlotFitsEvenInAFullBag()
        {
            var b = Builder().Room(9, 9).Bag("sturdy_knot", 1).FillBag();
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Knot("nimble_knot");
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Equip(0, hero.Id));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual("sturdy_knot", s.World.Hero.KnotId);
            Assert.AreEqual(1, s.World.Bag.Count("nimble_knot"));
        }

        [Test]
        public void InvalidKnotCommandsAreRejected()
        {
            var b = Builder().Room(9, 9).Bag("dew_heal", 1).Bag("sturdy_knot", 1);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 8, 8).Ai(WildAiState.Sleeping).Next(1000);
            GameSession s = b.Build();

            AssertRejected(s, Command.Equip(0, hero.Id), RejectReason.InvalidItemTarget);   // not a knot
            AssertRejected(s, Command.Equip(1, wild.Id), RejectReason.InvalidItemTarget);   // not a party member
            AssertRejected(s, Command.Equip(1, 999), RejectReason.InvalidItemTarget);       // nobody
            AssertRejected(s, Command.Equip(5, hero.Id), RejectReason.InvalidItemTarget);   // empty slot
            AssertRejected(s, Command.Equip(16, hero.Id), RejectReason.InvalidItemTarget);  // outside the bag
            AssertRejected(s, Command.Unequip(hero.Id), RejectReason.InvalidItemTarget);    // no knot
            AssertRejected(s, Command.UseItem(1), RejectReason.InvalidItemTarget);          // F-013 AC-19: knots are not used
        }

        /// <summary>F-004 AC-10: the hero wearing the resonance knot repeats F-004 AC-04 (spark_flick on frostcap at distance 3,
        /// Roll(99, 100)) → 19 damage (S 150 instead of 125).</summary>
        [Test]
        public void F004_AC10_ResonanceKnotRaisesTheSameElementBonus()
        {
            var b = Builder().Room(5, 5).Roll(99, 100);
            b.Hero("sparknut", 1, 1, 1).Knot("resonance_knot");
            b.Put("frostcap", 1, Side.Wild, 4, 1).Ai(WildAiState.Hunting);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.UseMove(1, new Pos(4, 1)));

            AttackResolvedEvent a = Of<AttackResolvedEvent>(r.Events)[0];
            Assert.IsTrue(a.Hit);
            Assert.AreEqual(19, a.Damage);
        }

        [Test]
        public void KnotSourceAddsOnlyTheMatchingParam()
        {
            var b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Knot("resonance_knot");
            GameSession s = b.Build();
            Creature h = s.World.Hero;
            var src = new SpiritDepths.Core.Rules.Items.KnotStatSource();

            foreach (StatKind k in new[] { StatKind.Hp, StatKind.Atk, StatKind.Def, StatKind.Agi })
            {
                Assert.AreEqual(0, src.AddFor(s.World, h, k), "resonance has only 'stab'");
                Assert.AreEqual(100, src.PercentFor(s.World, h, k));
            }
            h.KnotId = "sturdy_knot";
            Assert.AreEqual(3, src.AddFor(s.World, h, StatKind.Def));
            Assert.AreEqual(0, src.AddFor(s.World, h, StatKind.Agi));
        }
    }
}
