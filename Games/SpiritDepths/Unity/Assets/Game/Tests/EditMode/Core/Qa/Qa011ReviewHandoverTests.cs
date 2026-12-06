using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Items;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using static SpiritDepths.Tests.Rules.Survival.P09Fixtures;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 011 — tests requested by review 011 (W-1 R-022 throw blocking, W-2 R-010 regen minimum 1, W-4 dread Id order,
    /// identify de-duplication, blink uniform draw over unreachable cells). Expected values are worked out by hand from
    /// GAME_RULES R-010 / R-022 / 공통 약속 "직선" and CONTENT §5.3, not read from the code. Each test was shown to fail under the
    /// corresponding code mutation (Reports/qa/SPIRITDEPTHS-011.md, "변이 확인").
    /// </summary>
    public sealed class Qa011ReviewHandoverTests
    {
        // ================================================================ W-1: R-022 throw blocking

        /// <summary>Room(9,9), hero (1,1), one blocker on (3,1), a ribbon thrown at (4,1) (seen by an ally on (4,3)).
        /// Line (2,1) (3,1) (4,1): a wall, a hidden secret door and a closed (empty) door each stop it on (2,1).</summary>
        [TestCase("wall")]
        [TestCase("secret")]
        [TestCase("door")]
        public void W1_ABlockerOnTheLineStopsTheItemOnTheCellBefore(string blocker)
        {
            var b = Builder().Room(9, 9).Bag("bond_ribbon", 2);
            if (blocker == "wall") b.Wall((3, 1));
            else if (blocker == "secret") b.SecretDoor((3, 1));
            else b.Door((3, 1));
            b.Hero("sparknut", 1, 1, 1);
            b.Put("puddlit", 1, Side.Ally, 4, 3).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            Assert.IsTrue(w.IsPartyVisible(new Pos(4, 1)), "the target is in party vision (ally)");

            StepResult r = s.Submit(Command.Throw(0, new Pos(4, 1)));

            Assert.IsTrue(r.Accepted);
            ItemThrownEvent thrown = Of<ItemThrownEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(1, 1), thrown.From);
            Assert.AreEqual(new Pos(2, 1), thrown.Landing, blocker + " blocks: the cell before");
            CollectionAssert.AreEqual(new[] { new Pos(2, 1) }, thrown.Path);
            ItemPlacedEvent placed = Of<ItemPlacedEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(2, 1), placed.Cell);
            Assert.AreEqual("bond_ribbon", placed.ItemId);
            Assert.AreEqual(1, placed.Count);
            Assert.AreEqual(PlaceReason.Thrown, placed.Reason);
            Assert.AreEqual("bond_ribbon", w.Floor.PileAt(new Pos(2, 1)).Top.ItemId);
            Assert.IsNull(w.Floor.PileAt(new Pos(3, 1)));
            Assert.IsNull(w.Floor.PileAt(new Pos(4, 1)));
            Assert.AreEqual(1, w.Bag.Count("bond_ribbon"));
            Assert.AreEqual(GameTime.FromTurns(1), w.Now, "Throw costs 1.0");
        }

        /// <summary>A diagonal line: hero (1,1) → (5,3). 공통 약속 "직선": k=1 (2, 1+round(0.5)=2), k=2 (3,2), k=3 (4, 1+round(1.5)=3),
        /// k=4 (5,3). A closed door on (3,2) stops the dew on (2,2), whose 3×3 holds the hero → the hero burns.</summary>
        [Test]
        public void W1_DiagonalLineStopsBeforeAClosedDoorAndTheDewShattersThere()
        {
            var b = Builder().Room(9, 9).Bag("dew_cinder", 1).Door((3, 2));
            b.Hero("puddlit", 1, 1, 1); // not fire: burn applies
            b.Put("frostbun", 1, Side.Ally, 6, 5).Next(100);
            GameSession s = b.Build();
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(5, 3)));

            StepResult r = s.Submit(Command.Throw(0, new Pos(5, 3)));

            ItemThrownEvent thrown = Of<ItemThrownEvent>(r.Events).Single();
            CollectionAssert.AreEqual(new[] { new Pos(2, 2) }, thrown.Path);
            Assert.AreEqual(new Pos(2, 2), thrown.Landing);
            ItemShatteredEvent sh = Of<ItemShatteredEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(2, 2), sh.Center);
            CollectionAssert.AreEqual(new[] { s.World.Hero.Id }, sh.AffectedIds);
            Assert.IsTrue(s.World.Hero.HasStatus("burn"));
        }

        /// <summary>A door with a creature on it is open: it does not block, the creature catches the item on the door cell.</summary>
        [TestCase(Side.Ally)]
        [TestCase(Side.Wild)]
        public void W1_ADoorWithACreatureOnItDoesNotBlock_TheCreatureCatchesTheItem(Side side)
        {
            var b = Builder().Room(9, 9).Bag("bond_ribbon", 1).Door((3, 1));
            b.Hero("sparknut", 1, 1, 1);
            PutSpec onDoor = b.Put("clodpup", 1, side, 3, 1).Next(100);
            if (side == Side.Wild) onDoor.Ai(WildAiState.Sleeping);
            GameSession s = b.Build();
            World w = s.World;
            int hp = w.Get(onDoor.Id).Hp;
            Assert.IsTrue(w.IsPartyVisible(new Pos(4, 1)), "the occupied door is open → (4,1) is seen");

            StepResult r = s.Submit(Command.Throw(0, new Pos(4, 1)));

            ItemThrownEvent thrown = Of<ItemThrownEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(3, 1), thrown.Landing);
            CollectionAssert.AreEqual(new[] { new Pos(2, 1), new Pos(3, 1) }, thrown.Path);
            ItemPlacedEvent placed = Of<ItemPlacedEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(3, 1), placed.Cell);
            Assert.AreEqual(PlaceReason.Thrown, placed.Reason);
            Assert.AreEqual("bond_ribbon", w.Floor.PileAt(new Pos(3, 1)).Top.ItemId);
            Assert.IsNull(w.Floor.PileAt(new Pos(4, 1)));
            Assert.AreEqual(hp, w.Get(onDoor.Id).Hp, "no damage");
        }

        /// <summary>The first cell of the line blocks (wall (2,1)) → the item lands on the hero's own cell: Path empty,
        /// Landing = (1,1), ItemPlaced(Thrown) on (1,1).</summary>
        [TestCase("wall")]
        [TestCase("secret")]
        [TestCase("door")]
        public void W1_FirstCellBlocks_ItemLandsOnTheHeroCell(string blocker)
        {
            var b = Builder().Room(9, 9).Bag("glow_fruit", 1);
            if (blocker == "wall") b.Wall((2, 1));
            else if (blocker == "secret") b.SecretDoor((2, 1));
            else b.Door((2, 1));
            b.Hero("sparknut", 1, 1, 1);
            b.Put("puddlit", 1, Side.Ally, 3, 3).Next(100);
            GameSession s = b.Build();
            World w = s.World;
            Assert.IsTrue(w.IsPartyVisible(new Pos(3, 1)));

            StepResult r = s.Submit(Command.Throw(0, new Pos(3, 1)));

            Assert.IsTrue(r.Accepted);
            ItemThrownEvent thrown = Of<ItemThrownEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(1, 1), thrown.Landing);
            CollectionAssert.IsEmpty(thrown.Path);
            ItemPlacedEvent placed = Of<ItemPlacedEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(1, 1), placed.Cell);
            Assert.AreEqual(PlaceReason.Thrown, placed.Reason);
            Assert.AreEqual("glow_fruit", w.Floor.PileAt(new Pos(1, 1)).Top.ItemId);
            Assert.AreEqual(0, w.Bag.Count("glow_fruit"));
        }

        /// <summary>First cell blocks and the item is a cinder dew: it shatters on the hero's cell, the hero (in the 3×3) burns
        /// for shatterTurns 4; the ally on (3,3) is outside the 3×3 of (1,1).</summary>
        [Test]
        public void W1_FirstCellBlocks_AThrownCinderDewBurnsTheHero()
        {
            var b = Builder().Room(9, 9).Bag("dew_cinder", 1).Wall((2, 1));
            b.Hero("puddlit", 1, 1, 1); // not fire: burn applies
            PutSpec ally = b.Put("frostbun", 1, Side.Ally, 3, 3).Next(100);
            GameSession s = b.Build();
            World w = s.World;

            StepResult r = s.Submit(Command.Throw(0, new Pos(3, 1)));

            ItemThrownEvent thrown = Of<ItemThrownEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(1, 1), thrown.Landing);
            CollectionAssert.IsEmpty(thrown.Path);
            ItemShatteredEvent sh = Of<ItemShatteredEvent>(r.Events).Single();
            Assert.AreEqual(new Pos(1, 1), sh.Center);
            CollectionAssert.AreEqual(new[] { w.Hero.Id }, sh.AffectedIds);
            StatusAppliedEvent burn = Of<StatusAppliedEvent>(r.Events).Single();
            Assert.AreEqual(w.Hero.Id, burn.Id);
            Assert.AreEqual("burn", burn.StatusId);
            Assert.AreEqual(4, burn.Amount);
            Assert.IsTrue(w.Hero.HasStatus("burn"));
            Assert.IsFalse(w.Get(ally.Id).HasStatus("burn"));
            Assert.AreEqual(0, Of<ItemPlacedEvent>(r.Events).Count, "a dew leaves nothing on the floor");
            Assert.IsNull(w.Floor.PileAt(new Pos(1, 1)));
        }

        // ================================================================ W-2: R-010 regen minimum 1

        /// <summary>R-010: max(1, floor(12 × 5 / 100) = 0) = 1. Hero max HP 12, HP 5, 10 waits → HP 6 at time 10,
        /// HpChanged(NaturalRegen) Delta 1.</summary>
        [Test]
        public void W2_RegenIsAtLeastOne_HeroMaxHp12()
        {
            var b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1).Stats(12, null, null, null).Hp(5);
            GameSession s = b.Build();
            Assert.AreEqual(12, s.World.Hero.MaxHp);

            StepResult r = s.Testing.Repeat(Command.Wait(), 10);

            Assert.AreEqual(GameTime.FromTurns(10), s.World.Now);
            Assert.AreEqual(6, s.World.Hero.Hp);
            HpChangedEvent regen = Of<HpChangedEvent>(r.Events).Single();
            Assert.AreEqual(HpCause.NaturalRegen, regen.Cause);
            Assert.AreEqual(1, regen.Delta);
            Assert.AreEqual(6, regen.HpAfter);
            Assert.AreEqual(12, regen.MaxHp);
        }

        /// <summary>The same minimum for an ally (max HP 7, HP 2): time 10 → 3, time 20 → 4.</summary>
        [Test]
        public void W2_RegenIsAtLeastOne_AllyMaxHp7()
        {
            var b = Builder().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec ally = b.Put("puddlit", 1, Side.Ally, 3, 3).Stats(7, null, null, null).Hp(2).Next(1000);
            GameSession s = b.Build();

            s.Testing.Repeat(Command.Wait(), 10);
            Assert.AreEqual(3, s.World.Get(ally.Id).Hp);
            s.Testing.Repeat(Command.Wait(), 10);
            Assert.AreEqual(4, s.World.Get(ally.Id).Hp);
        }

        // ================================================================ W-4

        /// <summary>Dread charm: the visible wilds are scared in Id order (R-002 creation order). Ids 2, 3, 4 stand at
        /// (6,4), (3,2), (5,1) — neither (y, x) nor distance order is Id order.</summary>
        [Test]
        public void W4_DreadScaresInIdOrder()
        {
            var b = Builder().Room(9, 5).Bag("charm_dread", 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec a = b.Put("clodpup", 1, Side.Wild, 6, 4).Ai(WildAiState.Sleeping).Next(100);
            PutSpec c = b.Put("clodpup", 1, Side.Wild, 3, 2).Ai(WildAiState.Sleeping).Next(100);
            PutSpec d = b.Put("frostcap", 1, Side.Wild, 5, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = b.Build();
            Assert.Less(a.Id, c.Id);
            Assert.Less(c.Id, d.Id);

            StepResult r = s.Submit(Command.UseItem(0));

            List<int> order = Of<StatusAppliedEvent>(r.Events).Where(e => e.StatusId == "scared").Select(e => e.Id).ToList();
            CollectionAssert.AreEqual(new[] { a.Id, c.Id, d.Id }, order);
            Assert.IsTrue(Of<StatusAppliedEvent>(r.Events).All(e => e.StatusId != "scared" || e.Amount == 8));
        }

        /// <summary>Identify charm candidates = bag unidentified kinds in bag-slot order, each kind once. Haste in slots 0 and 2
        /// (20 + 5), slumber in slot 1 → candidates exactly [haste, slumber].</summary>
        [Test]
        public void W4_IdentifyCandidatesListEachUnknownKindOnce()
        {
            var b = Builder().Room(9, 9).Bag("dew_haste", 20).Bag("dew_slumber", 1).Bag("dew_haste", 5).Bag("charm_identify", 1);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            World w = s.World;
            Assert.AreEqual("dew_haste", w.Bag[0].ItemId);
            Assert.AreEqual("dew_slumber", w.Bag[1].ItemId);
            Assert.AreEqual("dew_haste", w.Bag[2].ItemId);
            Assert.AreEqual(5, w.Bag[2].Count);
            Assert.AreEqual("charm_identify", w.Bag[3].ItemId);

            StepResult r = s.Submit(Command.UseItem(3));

            var expected = new[] { ChoiceRef.ItemKind("dew_haste"), ChoiceRef.ItemKind("dew_slumber") };
            CollectionAssert.AreEqual(expected, Of<ItemChoiceRequiredEvent>(r.Events).Single().Candidates);
            CollectionAssert.AreEqual(expected, w.Pending.Item.Candidates);
            Assert.AreEqual(SessionState.AwaitingItemChoice, s.State);
        }

        /// <summary>CONTENT §5.3 blink: a cell the hero cannot reach has walking distance ∞ (공통 약속) and is a candidate; the
        /// destination is a uniform Progress draw over the candidates in (y, x) order. Room(9,3) with the wall column x = 3:
        /// candidates = the 18 cells x 4..9, y 1..3. For each seed the destination = candidates[NextBelow(18)] of a clone of the
        /// Progress generator, the generator advances by exactly that one draw, and over 12 seeds ≥ 2 distinct destinations
        /// appear.</summary>
        [Test]
        public void W4_BlinkDrawsUniformlyAmongUnreachableCells()
        {
            var seen = new HashSet<Pos>();
            for (uint seed = 1; seed <= 12; seed++)
            {
                var b = Builder().Room(9, 3).Seed(seed).Wall((3, 1), (3, 2), (3, 3));
                b.Hero("sparknut", 1, 1, 1);
                GameSession s = b.Build();
                World w = s.World;
                var candidates = new List<Pos>();
                for (int y = 1; y <= 3; y++)
                {
                    for (int x = 4; x <= 9; x++) candidates.Add(new Pos(x, y));
                }
                Pcg32 clone = w.Progress.Core.Clone();
                Pos expected = candidates[clone.NextBelow(candidates.Count)];

                Pos p = ItemRules.BlinkDestination(w);

                Assert.AreEqual(expected, p, "seed " + seed);
                Assert.AreEqual(clone.State, w.Progress.Core.State, "exactly one Progress draw, seed " + seed);
                seen.Add(p);
            }
            Assert.IsTrue(seen.Count >= 2, "different seeds → different walled-off destinations: " + seen.Count);
        }

        /// <summary>The same through UseItem(charm_blink): the hero ends on the predicted walled-off cell.</summary>
        [Test]
        public void W4_BlinkCharmThroughUseItemLandsOnThePredictedUnreachableCell()
        {
            var b = Builder().Room(9, 3).Seed(5).Wall((3, 1), (3, 2), (3, 3)).Bag("charm_blink", 1).Identified("charm_blink");
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            World w = s.World;
            var candidates = new List<Pos>();
            for (int y = 1; y <= 3; y++)
            {
                for (int x = 4; x <= 9; x++) candidates.Add(new Pos(x, y));
            }
            Pos expected = candidates[w.Progress.Core.Clone().NextBelow(candidates.Count)];

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.AreEqual(expected, w.Hero.Pos);
            Assert.AreEqual(MoveKind.Teleport, Of<CreatureMovedEvent>(r.Events).Single(e => e.Id == w.Hero.Id).How);
        }
    }
}
