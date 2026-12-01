using System;
using NUnit.Framework;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.State
{
    public class FloorStateTests
    {
        [Test]
        public void R022_FloorPileIsLifoAndMergesSameKindOnTop()
        {
            FloorState f = StateFixtures.Room(5, 5);
            var cell = new Pos(2, 2);
            f.PutItem(cell, "glow_fruit", 1);
            f.PutItem(cell, "dew_heal", 2);
            f.PutItem(cell, "dew_heal", 1); // same kind on top → merged
            ItemPile pile = f.PileAt(cell);
            Assert.AreEqual(2, pile.Stacks.Count);
            Assert.AreEqual("glow_fruit", pile.Stacks[0].ItemId, "bottom");
            Assert.AreEqual("dew_heal", pile.Top.ItemId, "last placed is on top");
            Assert.AreEqual(3, pile.Top.Count);

            f.PutItem(cell, "glow_fruit", 1); // same kind as the bottom but not the top → new layer
            Assert.AreEqual(3, pile.Stacks.Count);
            Assert.AreEqual(1, pile.Top.Count);

            f.TakeTopItem(cell, 1);
            Assert.AreEqual("dew_heal", pile.Top.ItemId, "LIFO");
            f.TakeTopItem(cell, 2); // partial pick-up leaves the rest on the floor
            Assert.AreEqual(1, pile.Top.Count);
            f.TakeTopItem(cell, 1);
            f.TakeTopItem(cell, 1);
            Assert.IsNull(f.PileAt(cell), "an empty pile disappears");
            Assert.AreEqual(0, f.Piles.Count);
            Assert.Throws<InvalidOperationException>(() => f.TakeTopItem(cell, 1));
        }

        [Test]
        public void DS20_PilesAndTrapsAreKeptInYXOrder()
        {
            FloorState f = StateFixtures.Room(5, 5);
            f.PutItem(new Pos(3, 2), "a_item", 1);
            f.PutItem(new Pos(1, 3), "b_item", 1);
            f.PutItem(new Pos(4, 1), "c_item", 1);
            f.PutItem(new Pos(1, 2), "d_item", 1);
            Assert.AreEqual(new Pos(4, 1), f.Piles[0].Cell);
            Assert.AreEqual(new Pos(1, 2), f.Piles[1].Cell);
            Assert.AreEqual(new Pos(3, 2), f.Piles[2].Cell);
            Assert.AreEqual(new Pos(1, 3), f.Piles[3].Cell);

            f.AddTrap(new Pos(2, 4), "trap_spike", true);
            f.AddTrap(new Pos(5, 1), "trap_bog", false);
            f.AddTrap(new Pos(1, 4), "trap_warp", true);
            Assert.AreEqual(new Pos(5, 1), f.Traps[0].Cell);
            Assert.AreEqual(new Pos(1, 4), f.Traps[1].Cell);
            Assert.AreEqual(new Pos(2, 4), f.Traps[2].Cell);
            Assert.AreEqual("trap_spike", f.TrapAt(new Pos(2, 4)).TrapId);
            Assert.IsNull(f.TrapAt(new Pos(3, 3)));
            Assert.Throws<InvalidOperationException>(() => f.AddTrap(new Pos(2, 4), "trap_bog", false));
            Assert.IsTrue(f.RemoveTrap(new Pos(1, 4)));
            Assert.AreEqual(2, f.Traps.Count);
        }

        [Test]
        public void IC07_PutItemValidatesBeforeCreatingAPile()
        {
            // Review W2: a rejected PutItem must not leave an empty pile behind (it would be encoded as "stacks":[]).
            FloorState f = StateFixtures.Room(5, 5);
            Assert.Throws<ArgumentOutOfRangeException>(() => f.PutItem(new Pos(2, 2), "dew_heal", 0));
            Assert.Throws<ArgumentNullException>(() => f.PutItem(new Pos(2, 2), null, 1));
            Assert.AreEqual(0, f.Piles.Count);
            Assert.IsNull(f.PileAt(new Pos(2, 2)));
        }

        [Test]
        public void IC07_ShrineUsedFollowsDriedSpring()
        {
            FloorState f = StateFixtures.Room(3, 3);
            f.Grid.SetTile(new Pos(2, 2), Tile.Spring);
            Assert.IsFalse(f.ShrineUsed);
            f.Grid.SetTile(new Pos(2, 2), Tile.SpringDry);
            Assert.IsTrue(f.ShrineUsed);
        }

        [Test]
        public void IC07_RememberedViewsAreReadOnlyAndIndexedByCell()
        {
            FloorState f = StateFixtures.Room(3, 3);
            var p = new Pos(2, 1);
            Assert.IsFalse(f.IsRemembered(p));
            f.SetRemembered(p, true);
            f.SetRememberedTopItem(p, "glow_fruit");
            Assert.IsTrue(f.Remembered[f.Grid.Index(p)]);
            Assert.AreEqual("glow_fruit", f.RememberedTopItem[f.Grid.Index(p)]);
            Assert.IsFalse(f.IsRemembered(new Pos(-1, 0)));
        }
    }
}
