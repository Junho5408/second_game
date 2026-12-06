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

        // ---------------------------------------------------------------- F-013 AC-26 / AC-30 (R-022 "비행 판정", design 034·035)

        /// <summary>F-013 AC-26 base: Room(9,9), hero puddlit Lv1 (1,1), ally frostbun Lv1 (4,3) (it keeps (5,1) in party vision
        /// behind the blocker), bag ribbon 5 (slot 0) and cinder dew 1 (slot 1). The ally and wilds never act (Next 100).</summary>
        private static ScenarioBuilder Ac26Base(out PutSpec ally)
        {
            var b = Builder().Room(9, 9).Bag("bond_ribbon", 5).Bag("dew_cinder", 1);
            b.Hero("puddlit", 1, 1, 1);
            ally = b.Put("frostbun", 1, Side.Ally, 4, 3).Next(100);
            return b;
        }

        /// <summary>F-013 AC-26 (a)–(d): Throw(ribbon, (5,1)) with (3,1) = wall / closed door / hidden secret door → the ribbon
        /// lies on (2,1) (the cell before the blocker), bag ribbon 4, time +1; (d) a door with a sleeping wild on it does not
        /// block (a creature's door is open) → the ribbon stops on that creature's cell (3,1).</summary>
        [TestCase("wall", 2)]
        [TestCase("door", 2)]
        [TestCase("secretDoor", 2)]
        [TestCase("doorWithWild", 3)]
        public void F013_AC26_ad_TheFlightStopsBeforeAWallDoorOrSecretDoor(string blocker, int landingX)
        {
            ScenarioBuilder b = Ac26Base(out _);
            switch (blocker)
            {
                case "wall": b.Wall((3, 1)); break;
                case "door": b.Door((3, 1)); break;
                case "secretDoor": b.SecretDoor((3, 1)); break;
                case "doorWithWild":
                    b.Door((3, 1));
                    b.Put("clodpup", 1, Side.Wild, 3, 1).Ai(WildAiState.Sleeping).Next(100);
                    break;
            }
            GameSession s = b.Build();
            World w = s.World;
            Assert.IsTrue(w.IsPartyVisible(new Pos(5, 1)), "precondition: (5,1) is in party vision");

            StepResult r = s.Submit(Command.Throw(0, new Pos(5, 1)));

            Assert.IsTrue(r.Accepted);
            var landing = new Pos(landingX, 1);
            Assert.AreEqual(landing, Of<ItemThrownEvent>(r.Events).Single().Landing);
            Assert.AreEqual("bond_ribbon", w.Floor.PileAt(landing).Top.ItemId);
            Assert.IsNull(w.Floor.PileAt(new Pos(5, 1)));
            Assert.AreEqual(4, w.Bag.Count("bond_ribbon"));
            Assert.AreEqual(GameTime.FromTurns(1), w.Now);
        }

        /// <summary>F-013 AC-26 (e): <c>Wall((2,1))</c> — the first cell blocks → not rejected, the ribbon lies on top of the hero's
        /// cell (1,1), bag ribbon 4, time +1.</summary>
        [Test]
        public void F013_AC26_e_TheFirstCellBlocks_TheItemLandsOnTheHerosCell()
        {
            ScenarioBuilder b = Ac26Base(out _).Wall((2, 1));
            GameSession s = b.Build();
            World w = s.World;
            Assert.IsTrue(w.IsPartyVisible(new Pos(5, 1)), "precondition: (5,1) is in party vision");

            StepResult r = s.Submit(Command.Throw(0, new Pos(5, 1)));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(new Pos(1, 1), Of<ItemThrownEvent>(r.Events).Single().Landing);
            Assert.AreEqual("bond_ribbon", w.Floor.PileAt(new Pos(1, 1)).Top.ItemId);
            Assert.AreEqual(4, w.Bag.Count("bond_ribbon"));
            Assert.AreEqual(GameTime.FromTurns(1), w.Now);
        }

        /// <summary>F-013 AC-26 (f): (e) + wild clodpup Lv1 (1,2) asleep, Throw(cinder, (5,1)) → the dew shatters on the hero's
        /// cell: burn 4 on the hero then the clodpup at time 0 ((y, x) order), the ally (4,3) is outside the 3×3, the cinder kind
        /// is identified, bag cinder 0, the hero's next action at 1.0.</summary>
        [Test]
        public void F013_AC26_f_ACinderDewBlockedAtTheFirstCellBurnsTheHeroAndItsNeighbours()
        {
            ScenarioBuilder b = Ac26Base(out PutSpec ally).Wall((2, 1));
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 1, 2).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            World w = s.World;

            StepResult r = s.Submit(Command.Throw(1, new Pos(5, 1)));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(new Pos(1, 1), Of<ItemShatteredEvent>(r.Events).Single().Center);
            List<StatusAppliedEvent> burns = Of<StatusAppliedEvent>(r.Events);
            CollectionAssert.AreEqual(new[] { w.Hero.Id, wild.Id }, burns.Select(e => e.Id).ToArray(), "(y, x): hero (1,1) → clodpup (1,2)");
            Assert.IsTrue(burns.All(e => e.StatusId == "burn" && e.Amount == 4 && e.Time == GameTime.Zero));
            Assert.IsFalse(w.Get(ally.Id).HasStatus("burn"));
            Assert.IsTrue(w.Identify.IsIdentified("dew_cinder"));
            Assert.AreEqual(0, w.Bag.Count("dew_cinder"));
            Assert.AreEqual(GameTime.FromTurns(1), w.Hero.NextTime);
        }

        /// <summary>F-013 AC-30 (a)(b) (R-022 — the aimed cell's terrain is not checked): hero puddlit (1,1), <c>Wall((2,1), (5,3))</c>,
        /// bag ribbon 5. (a) Throw(ribbon, (2,1)) — an adjacent visible wall → accepted, the ribbon lies on (1,1), ribbon 4, time
        /// +1. (b) Throw(ribbon, (5,3)) — a visible wall at distance 4: the line (2,2) → (3,2) → (4,3) → (5,3) stops at (5,3) → the
        /// ribbon lies on (4,3), time +1.</summary>
        [Test]
        public void F013_AC30_ab_ThrowingAtAVisibleWallIsValid()
        {
            var b = Builder().Room(9, 9).Wall((2, 1), (5, 3)).Bag("bond_ribbon", 5).Bag("dew_cinder", 1);
            b.Hero("puddlit", 1, 1, 1);
            GameSession s = b.Build();
            World w = s.World;

            StepResult r = s.Submit(Command.Throw(0, new Pos(2, 1)));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(new Pos(1, 1), Of<ItemThrownEvent>(r.Events).Single().Landing);
            Assert.AreEqual("bond_ribbon", w.Floor.PileAt(new Pos(1, 1)).Top.ItemId);
            Assert.AreEqual(4, w.Bag.Count("bond_ribbon"));
            Assert.AreEqual(GameTime.FromTurns(1), w.Now);

            r = s.Submit(Command.Throw(0, new Pos(5, 3)));

            Assert.IsTrue(r.Accepted);
            ItemThrownEvent t = Of<ItemThrownEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(4, 3), t.Landing);
            Assert.AreEqual("bond_ribbon", w.Floor.PileAt(new Pos(4, 3)).Top.ItemId);
            Assert.AreEqual(3, w.Bag.Count("bond_ribbon"));
            Assert.AreEqual(GameTime.FromTurns(2), w.Now);
        }

        /// <summary>F-013 AC-30 (c): a fresh scenario, Throw(cinder, (2,1)) at the adjacent wall → the dew shatters on (1,1): the
        /// hero burns 4, the cinder kind is identified, the next command at 1.0.</summary>
        [Test]
        public void F013_AC30_c_ACinderDewAimedAtAnAdjacentWallShattersOnTheThrower()
        {
            var b = Builder().Room(9, 9).Wall((2, 1), (5, 3)).Bag("bond_ribbon", 5).Bag("dew_cinder", 1);
            b.Hero("puddlit", 1, 1, 1);
            GameSession s = b.Build();
            World w = s.World;

            StepResult r = s.Submit(Command.Throw(1, new Pos(2, 1)));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(new Pos(1, 1), Of<ItemShatteredEvent>(r.Events).Single().Center);
            StatusAppliedEvent burn = Of<StatusAppliedEvent>(r.Events).Single();
            Assert.AreEqual(w.Hero.Id, burn.Id);
            Assert.AreEqual("burn", burn.StatusId);
            Assert.AreEqual(4, burn.Amount);
            Assert.IsTrue(w.Identify.IsIdentified("dew_cinder"));
            Assert.AreEqual(GameTime.FromTurns(1), w.Now);
        }
    }
}
