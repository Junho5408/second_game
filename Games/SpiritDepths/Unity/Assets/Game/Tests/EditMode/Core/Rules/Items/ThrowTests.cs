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
    /// <summary>R-022 Throw (IC-10g ItemRules.ValidateThrow / Throw): range and vision, the flight, shattering dews and
    /// landing items.</summary>
    public class ThrowTests
    {
        /// <summary>F-013 AC-07: a cinder dew thrown at (4,1) burns both creatures in the 3×3 (wild (4,1), ally (4,2)) for 4 turns,
        /// the hero at (1,1) is outside; the cinder kind becomes identified.</summary>
        [Test]
        public void F013_AC07_ThrownCinderDewBurnsEveryCreatureInTheThreeByThree()
        {
            var b = Builder().Room(9, 9).Bag("dew_cinder", 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Sleeping).Next(100);
            PutSpec ally = b.Put("frostbun", 1, Side.Ally, 4, 2).Next(100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Throw(0, new Pos(4, 1)));

            World w = s.World;
            Assert.IsTrue(r.Accepted);
            Assert.IsTrue(w.Get(wild.Id).HasStatus("burn"));
            Assert.IsTrue(w.Get(ally.Id).HasStatus("burn"));
            Assert.IsFalse(w.Hero.HasStatus("burn"));
            List<StatusAppliedEvent> applied = Of<StatusAppliedEvent>(r.Events);
            Assert.AreEqual(2, applied.Count);
            Assert.IsTrue(applied.All(e => e.StatusId == "burn" && e.Amount == 4));
            Assert.IsTrue(w.Identify.IsIdentified("dew_cinder"));
            Assert.AreEqual(0, w.Bag.Count("dew_cinder"));
            Assert.AreEqual(GameTime.FromTurns(1), w.Now, "Throw costs 1.0");

            ItemThrownEvent thrown = Of<ItemThrownEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(1, 1), thrown.From);
            Assert.AreEqual(new Pos(4, 1), thrown.Landing);
            CollectionAssert.AreEqual(new[] { new Pos(2, 1), new Pos(3, 1), new Pos(4, 1) }, thrown.Path);
            ItemShatteredEvent shattered = Of<ItemShatteredEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(4, 1), shattered.Center);
            CollectionAssert.AreEqual(new[] { wild.Id, ally.Id }, shattered.AffectedIds, "(y, x) order");
            List<EventKind> kinds = RuleKinds(r.Events);
            Assert.Less(kinds.IndexOf(EventKind.ItemThrown), kinds.IndexOf(EventKind.ItemIdentified));
            Assert.Less(kinds.IndexOf(EventKind.ItemIdentified), kinds.IndexOf(EventKind.ItemShattered));
            Assert.Less(kinds.IndexOf(EventKind.ItemShattered), kinds.IndexOf(EventKind.StatusApplied));
            Assert.IsNull(w.Floor.PileAt(new Pos(4, 1)), "a dew leaves nothing on the floor");
        }

        [Test]
        public void ThrownSlumberDewPutsTheHeroToSleepWhenItLandsNextToIt()
        {
            var b = Builder().Room(9, 9).Bag("dew_slumber", 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 2).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Throw(0, new Pos(3, 3)));

            ItemThrownEvent thrown = Of<ItemThrownEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(2, 2), thrown.Landing, "stops on the first creature");
            CollectionAssert.AreEqual(new[] { s.World.Hero.Id, wild.Id }, Of<ItemShatteredEvent>(r.Events).Single().AffectedIds);
            List<StatusAppliedEvent> asleep = Of<StatusAppliedEvent>(r.Events).FindAll(e => e.StatusId == "asleep");
            CollectionAssert.AreEqual(new[] { s.World.Hero.Id, wild.Id }, asleep.Select(e => e.Id).ToArray());
            Assert.IsTrue(asleep.All(e => e.Amount == 4), "shatterTurns 4");
        }

        /// <summary>F-013 AC-08: a thrown healing dew has no effect, identifies its kind and leaves the bag.</summary>
        [Test]
        public void F013_AC08_ThrownHealingDewOnlyIdentifies()
        {
            var b = Builder().Room(9, 9).Bag("dew_heal", 2);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 4, 1).Hp(3).Next(100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Throw(0, new Pos(4, 1)));

            Assert.AreEqual(1, s.World.Bag.Count("dew_heal"));
            Assert.IsTrue(s.World.Identify.IsIdentified("dew_heal"));
            Assert.AreEqual(3, s.World.Get(ally.Id).Hp, "no effect");
            Assert.AreEqual(0, Of<HpChangedEvent>(r.Events).Count);
            CollectionAssert.IsEmpty(Of<ItemShatteredEvent>(r.Events).Single().AffectedIds);
        }

        /// <summary>F-013 AC-09: a ribbon thrown at the empty (4,1) lies there; with a wild on (3,1) it lands on (3,1).</summary>
        [Test]
        public void F013_AC09_ThrownRibbonLandsOnTheCellOrTheFirstCreature()
        {
            var b = Builder().Room(9, 9).Bag("bond_ribbon", 2);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Throw(0, new Pos(4, 1)));

            Assert.AreEqual(1, s.World.Bag.Count("bond_ribbon"));
            Assert.AreEqual("bond_ribbon", s.World.Floor.PileAt(new Pos(4, 1)).Top.ItemId);
            ItemPlacedEvent placed = Of<ItemPlacedEvent>(r.Events).Single();
            Assert.AreEqual(PlaceReason.Thrown, placed.Reason);
            Assert.AreEqual(new Pos(4, 1), placed.Cell);
            Assert.AreEqual(1, placed.Count);

            var c = Builder().Room(9, 9).Bag("bond_ribbon", 1);
            c.Hero("sparknut", 1, 1, 1);
            PutSpec wild = c.Put("clodpup", 1, Side.Wild, 3, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession t = c.Build();
            int hp = t.World.Get(wild.Id).Hp;

            t.Submit(Command.Throw(0, new Pos(4, 1)));

            Assert.AreEqual("bond_ribbon", t.World.Floor.PileAt(new Pos(3, 1)).Top.ItemId);
            Assert.IsNull(t.World.Floor.PileAt(new Pos(4, 1)));
            Assert.AreEqual(hp, t.World.Get(wild.Id).Hp, "no damage");
        }

        [Test]
        public void AnAllyOnTheLineCatchesTheThrow()
        {
            var b = Builder().Room(9, 9).Bag("glow_fruit", 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("puddlit", 1, Side.Ally, 2, 1).Next(100);
            GameSession s = b.Build();

            s.Submit(Command.Throw(0, new Pos(5, 1)));

            Assert.AreEqual("glow_fruit", s.World.Floor.PileAt(new Pos(2, 1)).Top.ItemId);
        }

        /// <summary>F-013 AC-23: distance 6, a cell outside party vision and the hero's own cell are rejected (InvalidItemTarget).</summary>
        [Test]
        public void F013_AC23_ThrowOutOfRangeOutOfSightOrOnTheHeroIsRejected()
        {
            var b = Builder().Room(9, 9).Bag("bond_ribbon", 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            AssertRejected(s, Command.Throw(0, new Pos(7, 1)), RejectReason.InvalidItemTarget);   // distance 6
            AssertRejected(s, Command.Throw(0, new Pos(1, 1)), RejectReason.InvalidItemTarget);   // the hero's cell
            AssertRejected(s, Command.Throw(3, new Pos(3, 1)), RejectReason.InvalidItemTarget);   // empty slot
            Assert.IsTrue(s.Submit(Command.Throw(0, new Pos(6, 1))).Accepted, "distance 5 is fine");

            var c = Builder().Room(9, 9).Bag("bond_ribbon", 1).Wall((2, 1), (2, 2), (1, 2));
            c.Hero("sparknut", 1, 1, 1);
            GameSession hidden = c.Build();
            Assert.IsFalse(hidden.World.IsPartyVisible(new Pos(3, 3)));
            AssertRejected(hidden, Command.Throw(0, new Pos(3, 3)), RejectReason.InvalidItemTarget); // outside party vision
        }

        [Test]
        public void ValidateThrowDoesNotChangeTheWorld()
        {
            var b = Builder().Room(9, 9).Bag("dew_cinder", 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            string before = s.Fingerprint();

            Assert.AreEqual(RejectReason.None, SpiritDepths.Core.Rules.Items.ItemRules.ValidateThrow(s.World, 0, new Pos(3, 3)));
            Assert.AreEqual(RejectReason.InvalidItemTarget, SpiritDepths.Core.Rules.Items.ItemRules.ValidateThrow(s.World, -1, new Pos(3, 3)));
            Assert.AreEqual(RejectReason.InvalidItemTarget, SpiritDepths.Core.Rules.Items.ItemRules.ValidateThrow(s.World, 0, new Pos(-5, 3)));

            Assert.AreEqual(before, s.Fingerprint());
        }
    }
}
