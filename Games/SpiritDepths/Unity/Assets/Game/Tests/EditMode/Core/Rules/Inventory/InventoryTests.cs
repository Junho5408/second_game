using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Inventory;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Rules.Growth;

namespace SpiritDepths.Tests.Rules.Inventory
{
    /// <summary>
    /// F-013 bag commands owned by P08 (AC-01, 02, 11, 21, 22, 25), the UseItem dispatch and the pending item choice (R-022)
    /// with stand-in item effects (the real dew/charm effects are P09's), identification (R-023) and the whole of F-006
    /// AC-03. Base of F-013: Room(9,9), hero sparknut Lv 1 at (1,1).
    /// </summary>
    public class InventoryTests
    {
        private static readonly Pos HeroCell = new Pos(1, 1);

        private static ScenarioBuilder Base(out PutSpec hero, System.Action<RuleSet> extra = null)
        {
            ScenarioBuilder b = GrowthFixtures.Builder(extra: extra);
            b.Room(9, 9);
            hero = b.Hero("sparknut", 1, 1, 1);
            return b;
        }

        // ---- stand-in item effects (P09 owns the real ones) ----

        /// <summary>Like the haste dew: the drinker becomes hasted (cost 50 %).</summary>
        private sealed class HasteLikeEffect : IItemEffect
        {
            public RejectReason ValidateTarget(World w, ItemDef item, TargetRef target) =>
                target.Kind == TargetKind.None ? RejectReason.None : RejectReason.InvalidItemTarget;

            public void Apply(World w, ItemDef item, TargetRef target) => w.Rules.Status.Apply(w, w.Hero, "hasted", 10, null);

            public void ApplyChoice(World w, ItemDef item, ChoiceRef choice) => throw new System.InvalidOperationException();
        }

        /// <summary>Like the tempering charm: candidates hero + every ally → a pending choice; records the answer.</summary>
        private sealed class ChoiceLikeEffect : IItemEffect
        {
            internal readonly List<ChoiceRef> Answers = new List<ChoiceRef>();

            public RejectReason ValidateTarget(World w, ItemDef item, TargetRef target) =>
                target.Kind == TargetKind.None ? RejectReason.None : RejectReason.InvalidItemTarget;

            public void Apply(World w, ItemDef item, TargetRef target)
            {
                var candidates = new List<ChoiceRef>();
                foreach (Creature c in w.PartyOrder) candidates.Add(ChoiceRef.Creature(c.Id));
                w.Pending.Item = new ItemChoice(item.Id, candidates, w.Now);
                w.Emit(new ItemChoiceRequiredEvent(w.Now, item.Id, candidates));
            }

            public void ApplyChoice(World w, ItemDef item, ChoiceRef choice) => Answers.Add(choice);
        }

        // ---- F-013 ----

        [Test]
        public void F013_AC01_PickUpAddsToTheBagAndRespectsFullSlots()
        {
            ScenarioBuilder b = Base(out PutSpec hero);
            b.Item(1, 1, "dew_heal");
            GameSession s = b.Build();
            StepResult r = s.Submit(Command.PickUp());
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(1, s.World.Bag.Count("dew_heal"));
            Assert.IsNull(s.World.Floor.PileAt(HeroCell));
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Get(hero.Id).NextTime, "time +1");

            // 16 slots full + a new kind → BagFull
            b = Base(out _);
            b.FillBag().Item(1, 1, "glow_fruit");
            s = b.Build();
            GrowthFixtures.AssertRejected(s, Command.PickUp(), RejectReason.BagFull);

            // a kind already in the bag with fewer than 20 can still be picked up
            b = Base(out _);
            b.Bag("bond_ribbon", 5).FillBag().Item(1, 1, "bond_ribbon");
            s = b.Build();
            Assert.IsTrue(s.Submit(Command.PickUp()).Accepted);
            Assert.AreEqual(6, s.World.Bag.Count("bond_ribbon"));

            // a kind at 20 needs a new slot
            b = Base(out _);
            b.Bag("bond_ribbon", 20).FillBag().Item(1, 1, "bond_ribbon");
            s = b.Build();
            GrowthFixtures.AssertRejected(s, Command.PickUp(), RejectReason.BagFull);
        }

        [Test]
        public void F013_AC02_PickUpOnAnEmptyCellIsNothingHere()
        {
            GameSession s = Base(out _).Build();
            GrowthFixtures.AssertRejected(s, Command.PickUp(), RejectReason.NothingHere);
        }

        [Test]
        public void F013_AC11_DropPutsTheWholeSlotOnTopOfTheHeroCell()
        {
            ScenarioBuilder b = Base(out PutSpec hero);
            b.Item(1, 1, "bond_ribbon").Bag("dew_heal", 3);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Drop(0));

            Assert.IsTrue(r.Accepted);
            Assert.IsNull(s.World.Bag[0], "the bag slot is empty");
            ItemPile pile = s.World.Floor.PileAt(HeroCell);
            Assert.AreEqual("dew_heal", pile.Top.ItemId, "on top");
            Assert.AreEqual(3, pile.Top.Count);
            Assert.AreEqual(2, pile.Stacks.Count);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Get(hero.Id).NextTime);
            var placed = GrowthFixtures.Events<ItemPlacedEvent>(r.Events);
            Assert.AreEqual(PlaceReason.Drop, placed[0].Reason);
            Assert.AreEqual(3, placed[0].Count);
            Assert.AreEqual("dew_heal", s.World.Floor.RememberedTopItem[s.World.Floor.Grid.Index(HeroCell)], "memory sees the new top");
        }

        [Test]
        public void R029_DropOfAnEmptyOrOutOfRangeSlotIsRejected()
        {
            GameSession s = Base(out _).Build();
            GrowthFixtures.AssertRejected(s, Command.Drop(0), RejectReason.InvalidItemTarget);
            GrowthFixtures.AssertRejected(s, Command.Drop(16), RejectReason.InvalidItemTarget);
            GrowthFixtures.AssertRejected(s, Command.Drop(-1), RejectReason.InvalidItemTarget);
        }

        [Test]
        public void F013_AC21_PartialPickUpLeavesTheRestOnTheFloor()
        {
            ScenarioBuilder b = Base(out PutSpec hero);
            b.Bag("bond_ribbon", 18).FillBag().Item(1, 1, "bond_ribbon", 5);
            GameSession s = b.Build();
            Assert.AreEqual(0, s.World.Bag.FreeSlots);

            StepResult r = s.Submit(Command.PickUp());

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(20, s.World.Bag.Count("bond_ribbon"));
            ItemPile pile = s.World.Floor.PileAt(HeroCell);
            Assert.AreEqual("bond_ribbon", pile.Top.ItemId);
            Assert.AreEqual(3, pile.Top.Count);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Get(hero.Id).NextTime);
            var picked = GrowthFixtures.Events<ItemPickedUpEvent>(r.Events);
            Assert.AreEqual(2, picked[0].Count);
            Assert.AreEqual(3, picked[0].LeftOnFloor);
        }

        [Test]
        public void F013_AC22_ThePileIsLastInFirstOut()
        {
            ScenarioBuilder b = Base(out _);
            b.Bag("dew_heal", 1).Bag("bond_ribbon", 1);
            GameSession s = b.Build();

            Assert.IsTrue(s.Submit(Command.Drop(0)).Accepted);
            Assert.IsTrue(s.Submit(Command.Drop(1)).Accepted);
            StepResult first = s.Submit(Command.PickUp());
            StepResult second = s.Submit(Command.PickUp());

            Assert.AreEqual("bond_ribbon", GrowthFixtures.Events<ItemPickedUpEvent>(first.Events)[0].ItemId);
            Assert.AreEqual("dew_heal", GrowthFixtures.Events<ItemPickedUpEvent>(second.Events)[0].ItemId);
            Assert.IsNull(s.World.Floor.PileAt(HeroCell));
        }

        [Test]
        public void F013_AC25_ChooseItemTargetWithoutAChoiceIsNoChoicePending()
        {
            GameSession s = Base(out PutSpec hero).Build();
            GrowthFixtures.AssertRejected(s, Command.ChooseItemTarget(ChoiceRef.Creature(hero.Id)), RejectReason.NoChoicePending);
        }

        // ---- UseItem dispatch (R-022) ----

        [Test]
        public void R022_UseItemRejectsEmptySlotsKnotsTheLampAndUnregisteredEffects()
        {
            ScenarioBuilder b = Base(out _);
            b.Bag("sturdy_knot", 1).Bag("revival_lamp", 1).Bag("glow_fruit", 1);
            GameSession s = b.Build();
            GrowthFixtures.AssertRejected(s, Command.UseItem(0), RejectReason.InvalidItemTarget);
            GrowthFixtures.AssertRejected(s, Command.UseItem(1), RejectReason.InvalidItemTarget);
            GrowthFixtures.AssertRejected(s, Command.UseItem(2), RejectReason.NotSupported); // the fruit effect is P09's
            GrowthFixtures.AssertRejected(s, Command.UseItem(3), RejectReason.InvalidItemTarget);
            GrowthFixtures.AssertRejected(s, Command.UseItem(16), RejectReason.InvalidItemTarget);
        }

        /// <summary>R-002 "배율을 정하는 때" (design pass 029): the item's effect is applied before the cost is paid, so a
        /// haste-like drink already costs 0.5. Also R-023: drinking identifies the dew kind.</summary>
        [Test]
        public void R002_TheUseItemCostIsPaidAfterTheEffect()
        {
            ScenarioBuilder b = Base(out PutSpec hero, r => r.ItemEffects["dew_haste"] = new HasteLikeEffect());
            b.Bag("dew_haste", 2);
            GameSession s = b.Build();
            Assert.IsFalse(s.World.Identify.IsIdentified("dew_haste"));

            StepResult r = s.Submit(Command.UseItem(0));

            Assert.IsTrue(r.Accepted);
            Assert.AreEqual(GameTime.FromDouble(0.5), s.World.Get(hero.Id).NextTime, "1.0 × hasted 50 %");
            Assert.AreEqual(1, s.World.Bag.Count("dew_haste"), "one consumed");
            Assert.IsTrue(s.World.Identify.IsIdentified("dew_haste"));
            CollectionAssert.AreEqual(new[] { EventKind.ItemUsed, EventKind.ItemIdentified, EventKind.StatusApplied },
                GrowthFixtures.RuleKinds(r.Events));
        }

        /// <summary>R-022 pending item choice with a stand-in tempering-like effect (F-013 AC-18 itself is P09's).</summary>
        [Test]
        public void R022_APendingItemChoiceOnlyAcceptsACandidate()
        {
            var effect = new ChoiceLikeEffect();
            ScenarioBuilder b = Base(out PutSpec hero, r => r.ItemEffects["charm_temper"] = effect);
            b.Bag("charm_temper", 1);
            PutSpec ally = b.Put("clodpup", 1, Side.Ally, 2, 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 5, 5);
            GameSession s = b.Build();

            StepResult used = s.Submit(Command.UseItem(0));

            Assert.AreEqual(SessionState.AwaitingItemChoice, used.State);
            Assert.AreEqual(GameTime.Zero, s.World.Now, "time does not flow while waiting");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Get(hero.Id).NextTime, "read time + 1.0");
            Assert.AreEqual(0, s.World.Bag.Count("charm_temper"));
            Assert.IsTrue(s.World.Identify.IsIdentified("charm_temper"));
            GrowthFixtures.AssertRejected(s, Command.Move(Dir.S), RejectReason.ItemChoicePending);
            GrowthFixtures.AssertRejected(s, Command.LearnChoice(hero.Id, 1), RejectReason.ItemChoicePending);
            GrowthFixtures.AssertRejected(s, Command.ChooseItemTarget(ChoiceRef.Creature(wild.Id)), RejectReason.InvalidItemTarget);

            StepResult chosen = s.Submit(Command.ChooseItemTarget(ChoiceRef.Creature(ally.Id)));

            Assert.IsTrue(chosen.Accepted);
            CollectionAssert.AreEqual(new[] { ChoiceRef.Creature(ally.Id) }, effect.Answers);
            Assert.IsNull(s.World.Pending.Item);
            Assert.AreEqual(SessionState.AwaitingCommand, chosen.State);
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Get(hero.Id).NextTime, "choosing costs nothing more");
            GrowthFixtures.AssertRejected(s, Command.ChooseItemTarget(ChoiceRef.Creature(ally.Id)), RejectReason.NoChoicePending);
        }

        // ---- F-006 AC-03 (in full — P05 had only the UseMove part, review 007 contract-03) ----

        [Test]
        public void F006_AC03_IceboundBlocksMoveButNotUseMoveOrUseItem()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1).Status("icebound", 3);
            b.Bag("bond_ribbon", 1);
            PutSpec wild = b.Put("clodpup", 1, Side.Wild, 2, 1).Stats(60, null, null, null);
            GameSession s = b.Build();

            s.Submit(Command.Wait());
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);
            GrowthFixtures.AssertRejected(s, Command.Move(Dir.S), RejectReason.Icebound);

            s.Testing.Roll(100); // the recruit d100 fails (chance 20) — the command itself must be accepted
            StepResult item = s.Submit(Command.UseItem(0, TargetRef.Creature(wild.Id)));
            Assert.IsTrue(item.Accepted, "UseItem while icebound");
            Assert.AreEqual(1, GrowthFixtures.Events<ItemUsedEvent>(item.Events).Count);
            Assert.AreEqual(0, s.World.Bag.Count("bond_ribbon"));
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
            GrowthFixtures.AssertRejected(s, Command.Move(Dir.S), RejectReason.Icebound);

            s.Testing.Roll(1, 100);
            StepResult move = s.Submit(Command.UseMove(1, new Pos(2, 1)));
            Assert.IsTrue(move.Accepted, "UseMove while icebound");
            Assert.Less(s.World.Get(wild.Id).Hp, 60);
            Assert.AreEqual(GameTime.FromTurns(3), s.World.Now);

            Assert.IsTrue(s.World.Get(hero.Id).HasStatus("icebound") == false, "icebound ended at 3");
            Assert.IsTrue(s.Submit(Command.Move(Dir.S)).Accepted, "time 3: Move succeeds");
        }

        [Test]
        public void F006_AC03_AnIceHeroIsImmuneToIcebound()
        {
            ScenarioBuilder b = GrowthFixtures.Builder();
            b.Room(5, 5);
            PutSpec hero = b.Hero("frostbun", 1, 1, 1);
            b.ApplyAt(1, hero, "icebound", 3);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.IsFalse(s.World.Get(hero.Id).HasStatus("icebound"));
            var resisted = GrowthFixtures.Events<StatusResistedEvent>(r.Events);
            Assert.AreEqual(1, resisted.Count);
            Assert.AreEqual(ResistReason.Immune, resisted[0].Reason);
            Assert.Greater(GrowthFixtures.CountLines(r, "면역"), 0, "log \"면역\"");
        }

        // ---- identification (R-023, IC-10f) ----

        [Test]
        public void R023_DisplayNameShowsTheAssignedColourUntilIdentified()
        {
            GameSession s = Base(out _).Build();
            World w = s.World;
            w.Identify.Assign("dew_heal", "red"); // internal API (AD-21): the session-only rules have no run setup
            w.Identify.Assign("charm_temper", "star");

            Assert.AreEqual("붉은 이슬", Identification.DisplayName(w, "dew_heal"));
            Assert.AreEqual("별 부적", Identification.DisplayName(w, "charm_temper"));
            Assert.AreEqual("인연 리본", Identification.DisplayName(w, "bond_ribbon"));
            Assert.AreEqual(Texts.ItemName(w, "dew_heal"), Identification.DisplayName(w, "dew_heal"), "same as the log name");

            Identification.Identify(w, "dew_heal");

            Assert.AreEqual("회복 이슬", Identification.DisplayName(w, "dew_heal"));
            Assert.AreEqual("별 부적", Identification.DisplayName(w, "charm_temper"));
        }

        [Test]
        public void R023_TheLastUnidentifiedKindOfACategoryIsIdentifiedByElimination()
        {
            GameSession s = Base(out _).Build();
            World w = s.World;
            string[] dews = { "dew_heal", "dew_sturdy", "dew_cleanse", "dew_haste", "dew_insight", "dew_cinder" };
            foreach (string d in dews) Identification.Identify(w, d);
            List<GameEvent> events = w.TakeEvents();

            Assert.IsTrue(w.Identify.IsIdentified("dew_slumber"), "the 7th dew");
            Assert.IsFalse(w.Identify.IsIdentified("charm_temper"), "other categories untouched");
            var identified = GrowthFixtures.Events<ItemIdentifiedEvent>(events);
            Assert.AreEqual(7, identified.Count);
            Assert.AreEqual("dew_slumber", identified[6].ItemId);
            Assert.IsTrue(identified[6].ByElimination);
            Assert.IsFalse(identified[5].ByElimination);

            Identification.Identify(w, "dew_heal"); // already identified → nothing
            Identification.Identify(w, "bond_ribbon"); // not an unidentified kind → nothing
            Assert.AreEqual(0, w.TakeEvents().Count);
        }
    }
}
