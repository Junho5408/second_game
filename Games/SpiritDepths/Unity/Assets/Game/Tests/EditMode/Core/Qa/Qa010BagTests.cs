using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 010 — R-022 bag commands: stacking order and limits (16 slots, 20 per stack), partial pick-ups, LIFO floor piles
    /// with same-kind merging, Drop/PickUp round trips with item conservation, the empty/out-of-range slot ruling
    /// (DECISIONS 2026-12-06: InvalidItemTarget) and party memory of the cell.
    /// </summary>
    public class Qa010BagTests
    {
        private static readonly Pos Here = new Pos(1, 1);

        private static ScenarioBuilder Base()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            return b;
        }

        private static string BagText(World w)
        {
            var parts = new List<string>();
            for (int i = 0; i < Bag.Slots; i++) parts.Add(w.Bag[i] == null ? "-" : w.Bag[i].ItemId + ":" + w.Bag[i].Count);
            while (parts.Count > 0 && parts[parts.Count - 1] == "-") parts.RemoveAt(parts.Count - 1);
            return string.Join(" ", parts);
        }

        private static string PileText(World w, Pos p)
        {
            ItemPile pile = w.Floor.PileAt(p);
            if (pile == null) return "";
            var parts = new List<string>();
            foreach (ItemStack st in pile.Stacks) parts.Add(st.ItemId + ":" + st.Count);
            return string.Join(" ", parts); // bottom → top
        }

        [Test]
        public void R022_PickUp45IntoAnEmptyBag_TwentyTwentyFive()
        {
            ScenarioBuilder b = Base();
            b.Item(1, 1, "bond_ribbon", 45);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.PickUp());

            Assert.AreEqual("bond_ribbon:20 bond_ribbon:20 bond_ribbon:5", BagText(s.World));
            Assert.IsNull(s.World.Floor.PileAt(Here));
            ItemPickedUpEvent e = Qa010.Of<ItemPickedUpEvent>(r.Events)[0];
            Assert.AreEqual(45, e.Count);
            Assert.AreEqual(0, e.LeftOnFloor);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Hero.NextTime);
        }

        /// <summary>Same-kind slots first in slot order (15 → 20, 18 → 20), then the first empty slot (3).</summary>
        [Test]
        public void R022_PickUpFillsSameKindSlotsInOrderThenTheFirstEmptySlot()
        {
            ScenarioBuilder b = Base();
            b.Bag("bond_ribbon", 15).Bag("dew_heal", 3);
            b.Item(1, 1, "bond_ribbon", 10);
            GameSession s = b.Build();
            s.World.Bag.SetSlot(3, "bond_ribbon", 18); // internal: a second ribbon slot after an empty slot 2
            Assert.AreEqual("bond_ribbon:15 dew_heal:3 - bond_ribbon:18", BagText(s.World));

            s.Submit(Command.PickUp());

            Assert.AreEqual("bond_ribbon:20 dew_heal:3 bond_ribbon:3 bond_ribbon:20", BagText(s.World));
        }

        /// <summary>Full bag (16 slots) with two partial ribbon stacks (19, 18): 5 on the floor → 3 picked, 2 stay.</summary>
        [Test]
        public void R022_FullBag_PartialPickUpAcrossTwoPartialStacks()
        {
            ScenarioBuilder b = Base();
            b.Bag("bond_ribbon", 19).Bag("glow_fruit", 1).FillBag();
            b.Item(1, 1, "bond_ribbon", 5);
            GameSession s = b.Build();
            s.World.Bag.SetSlot(15, "bond_ribbon", 18);

            StepResult r = s.Submit(Command.PickUp());

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(20, s.World.Bag[0].Count);
            Assert.AreEqual(20, s.World.Bag[15].Count);
            Assert.AreEqual("bond_ribbon:2", PileText(s.World, Here));
            ItemPickedUpEvent e = Qa010.Of<ItemPickedUpEvent>(r.Events)[0];
            Assert.AreEqual(3, e.Count);
            Assert.AreEqual(2, e.LeftOnFloor);
            Qa010.Rejected(s, Command.PickUp(), RejectReason.BagFull);
        }

        /// <summary>R-022 "맨 위 더미 하나": a full bag rejects when the TOP stack cannot fit, even if the stack under it could.</summary>
        [Test]
        public void R022_OnlyTheTopStackCounts_ForBagFull()
        {
            ScenarioBuilder b = Base();
            b.Bag("bond_ribbon", 10).FillBag();
            b.Item(1, 1, "bond_ribbon", 2).Item(1, 1, "glow_fruit", 1);
            GameSession s = b.Build();
            Assert.AreEqual("bond_ribbon:2 glow_fruit:1", PileText(s.World, Here), "premise: fruit on top");

            Qa010.Rejected(s, Command.PickUp(), RejectReason.BagFull);
        }

        /// <summary>Drop onto a same-kind top merges into one stack (the floor has no 20 limit); picking the 35 back fills
        /// the freed slot and one more. Other kinds stack LIFO.</summary>
        [Test]
        public void R022_DropMergesWithASameKindTop_AndPilesAreLifo()
        {
            ScenarioBuilder b = Base();
            b.Bag("bond_ribbon", 20).Bag("dew_heal", 3).Bag("glow_fruit", 2);
            b.Item(1, 1, "bond_ribbon", 15);
            GameSession s = b.Build();

            StepResult d = s.Submit(Command.Drop(0));
            Assert.AreEqual("bond_ribbon:35", PileText(s.World, Here), "merged with the same-kind top");
            Assert.AreEqual(20, Qa010.Of<ItemPlacedEvent>(d.Events)[0].Count);
            s.Submit(Command.Drop(1));
            s.Submit(Command.Drop(2));
            Assert.AreEqual("bond_ribbon:35 dew_heal:3 glow_fruit:2", PileText(s.World, Here));
            Assert.AreEqual("", BagText(s.World));

            s.Submit(Command.PickUp());
            Assert.AreEqual("glow_fruit:2", BagText(s.World));
            s.Submit(Command.PickUp());
            s.Submit(Command.PickUp());
            Assert.AreEqual("glow_fruit:2 dew_heal:3 bond_ribbon:20 bond_ribbon:15", BagText(s.World));
            Assert.IsNull(s.World.Floor.PileAt(Here));
            Assert.AreEqual(GameTime.FromTurns(6), s.World.Hero.NextTime, "six item actions × 1.0");
            Assert.IsNull(s.World.Floor.RememberedTopItem[s.World.Floor.Grid.Index(Here)], "memory: nothing left on the cell");
        }

        /// <summary>R-009 꽁꽁 "아이템 가능" (review W-7 area: F-006 AC-03 tests only UseItem): PickUp and Drop are accepted while
        /// icebound (1.0 each), Move is not.</summary>
        [Test]
        public void R009_IceboundHeroCanPickUpAndDrop()
        {
            ScenarioBuilder b = Qa010.NoAi();
            b.Room(5, 5).Bag("dew_heal", 2).Item(1, 1, "bond_ribbon", 3);
            b.Hero("sparknut", 1, 1, 1).Status("icebound", 5);
            GameSession s = b.Build();

            Qa010.Rejected(s, Command.Move(Dir.E), RejectReason.Icebound);
            Assert.IsTrue(s.Submit(Command.PickUp()).Accepted);
            Assert.IsTrue(s.Submit(Command.Drop(0)).Accepted);
            Assert.IsTrue(s.World.Hero.HasStatus("icebound"), "still icebound at t2");
            Assert.AreEqual("- bond_ribbon:3", BagText(s.World), "ribbons took slot 1; the dews left slot 0");
            Assert.AreEqual("dew_heal:2", PileText(s.World, Here));
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Hero.NextTime);
        }

        /// <summary>DECISIONS 2026-12-06: empty or out-of-range bag slots → InvalidItemTarget for Drop and UseItem.</summary>
        [Test]
        public void R029_EmptyOrOutOfRangeSlots_InvalidItemTarget()
        {
            ScenarioBuilder b = Base();
            b.Bag("bond_ribbon", 1);
            GameSession s = b.Build();
            foreach (int slot in new[] { -1, 1, 15, 16, 1000, int.MinValue })
            {
                Qa010.Rejected(s, Command.Drop(slot), RejectReason.InvalidItemTarget);
                Qa010.Rejected(s, Command.UseItem(slot), RejectReason.InvalidItemTarget);
            }
        }

        /// <summary>
        /// Round trip property: 40 random bag/floor layouts, 60 random Drop / PickUp / Move steps each. Per kind, bag + every
        /// floor pile is conserved; slots ≤ 16; every stack 1..20 in the bag; accepted Drop/PickUp/Move cost exactly 1.0;
        /// a rejection changes nothing.
        /// </summary>
        [Test]
        public void R022_RandomDropPickUpWalk_ConservesItemsAndLimits()
        {
            string[] kinds = { "bond_ribbon", "dew_heal", "glow_fruit", "sturdy_knot", "charm_map" };
            Pcg32 rng = Pcg32.Seed(2022, 10);
            int accepted = 0, rejected = 0;
            for (int round = 0; round < 40; round++)
            {
                ScenarioBuilder b = Base();
                int bagKinds = rng.NextBelow(6);
                for (int i = 0; i < bagKinds; i++) b.Bag(kinds[rng.NextBelow(kinds.Length)], 1 + rng.NextBelow(30));
                if (rng.NextBelow(3) == 0) b.FillBag("small_glow_fruit");
                for (int i = 0; i < 6; i++) b.Item(1 + rng.NextBelow(3), 1 + rng.NextBelow(3), kinds[rng.NextBelow(kinds.Length)], 1 + rng.NextBelow(45));
                GameSession s = b.Build();
                Dictionary<string, int> total = Totals(s.World);
                for (int step = 0; step < 60; step++)
                {
                    int k = rng.NextBelow(10);
                    Command c = k < 4 ? Command.PickUp() : k < 7 ? Command.Drop(rng.NextBelow(18) - 1) : Command.Move((Dir)rng.NextBelow(8));
                    string fp = s.Fingerprint();
                    GameTime before = s.World.Hero.NextTime;
                    StepResult r = s.Submit(c);
                    string at = "round " + round + " step " + step + " " + c;
                    if (r.Accepted)
                    {
                        accepted++;
                        Assert.AreEqual(before + GameTime.FromTurns(1), s.World.Hero.NextTime, at + ": 1.0");
                    }
                    else
                    {
                        rejected++;
                        Assert.AreEqual(fp, s.Fingerprint(), at + ": rejected " + r.Reject + " changed the state");
                    }
                    CollectionAssert.AreEquivalent(total, Totals(s.World), at + ": items conserved");
                    for (int i = 0; i < Bag.Slots; i++)
                    {
                        ItemStack st = s.World.Bag[i];
                        if (st == null) continue;
                        Assert.That(st.Count, Is.InRange(1, 20), at + " slot " + i);
                    }
                }
            }
            Assert.Greater(accepted, 500);
            Assert.Greater(rejected, 50);
        }

        private static Dictionary<string, int> Totals(World w)
        {
            var d = new Dictionary<string, int>();
            for (int i = 0; i < Bag.Slots; i++)
            {
                if (w.Bag[i] == null) continue;
                d.TryGetValue(w.Bag[i].ItemId, out int n);
                d[w.Bag[i].ItemId] = n + w.Bag[i].Count;
            }
            foreach (ItemPile p in w.Floor.Piles)
            {
                foreach (ItemStack st in p.Stacks)
                {
                    d.TryGetValue(st.ItemId, out int n);
                    d[st.ItemId] = n + st.Count;
                }
            }
            return d;
        }
    }
}
