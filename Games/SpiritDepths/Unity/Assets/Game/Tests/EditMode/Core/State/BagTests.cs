using System;
using NUnit.Framework;
using SpiritDepths.Core.State;

namespace SpiritDepths.Tests.State
{
    public class BagTests
    {
        private const int StackMax = 20; // items.json stackMax (R-022: 20)

        [Test]
        public void R022_SameKindStacksTo20ThenUsesANewSlot()
        {
            var bag = new Bag();
            Assert.AreEqual(25, bag.Add("dew_heal", 25, StackMax));
            Assert.AreEqual(20, bag[0].Count);
            Assert.AreEqual(5, bag[1].Count);
            Assert.AreEqual("dew_heal", bag[1].ItemId);
            Assert.AreEqual(25, bag.Count("dew_heal"));
            Assert.AreEqual(14, bag.FreeSlots);
        }

        [Test]
        public void R022_ExistingSameKindSlotsFillFirstInSlotOrder()
        {
            var bag = new Bag();
            bag.SetSlot(0, "dew_heal", 18);
            bag.SetSlot(1, "glow_fruit", 3);
            bag.SetSlot(2, "dew_heal", 15);
            Assert.AreEqual(10, bag.CanAccept("dew_heal", 10, StackMax));
            Assert.AreEqual(10, bag.Add("dew_heal", 10, StackMax));
            Assert.AreEqual(20, bag[0].Count, "+2");
            Assert.AreEqual(3, bag[1].Count, "other kind untouched");
            Assert.AreEqual(20, bag[2].Count, "+5");
            Assert.AreEqual(3, bag[3].Count, "rest into the first empty slot");
        }

        [Test]
        public void R022_SixteenSlotsPartialAdd()
        {
            // 15 slots of other items + one dew slot at 18: only 2 more dews fit.
            var bag = new Bag();
            for (int i = 0; i < Bag.Slots - 1; i++) bag.SetSlot(i, "glow_fruit", 20);
            bag.SetSlot(Bag.Slots - 1, "dew_heal", 18);
            Assert.AreEqual(0, bag.FreeSlots);
            Assert.AreEqual(2, bag.CanAccept("dew_heal", 5, StackMax));
            Assert.AreEqual(2, bag.Add("dew_heal", 5, StackMax), "only what fits is put in");
            Assert.AreEqual(20, bag[Bag.Slots - 1].Count);
            Assert.AreEqual(0, bag.CanAccept("dew_heal", 1, StackMax));
            Assert.AreEqual(0, bag.CanAccept("small_glow_fruit", 1, StackMax), "full bag, new kind");
            Assert.AreEqual(0, bag.Add("small_glow_fruit", 1, StackMax));
        }

        [Test]
        public void R022_KnotsAndLampsStackToo()
        {
            var bag = new Bag();
            bag.Add("sturdy_knot", 1, StackMax);
            bag.Add("sturdy_knot", 1, StackMax);
            bag.Add("revival_lamp", 2, StackMax);
            Assert.AreEqual(2, bag[0].Count);
            Assert.AreEqual(2, bag[1].Count);
            Assert.AreEqual(Bag.Slots - 2, bag.FreeSlots);
        }

        [Test]
        public void IC07_RemoveAtEmptiesSlotAtZero()
        {
            var bag = new Bag();
            bag.Add("dew_heal", 3, StackMax);
            bag.RemoveAt(0, 2);
            Assert.AreEqual(1, bag[0].Count);
            bag.RemoveAt(0, 1);
            Assert.IsNull(bag[0]);
            Assert.Throws<InvalidOperationException>(() => bag.RemoveAt(0, 1));
            bag.Add("dew_heal", 1, StackMax);
            Assert.Throws<ArgumentOutOfRangeException>(() => bag.RemoveAt(0, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => { ItemStack unused = bag[Bag.Slots]; });
        }

        [Test]
        public void IC07_BagSlotsMatchesBalance()
        {
            Assert.AreEqual(StateFixtures.Db.Balance.Get("bagSlots"), Bag.Slots);
        }
    }
}
