using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Query
{
    /// <summary>F-022 / IC-15 Targeting: default target, candidates, Tab order, ally moves, bursts, fallbacks, throw/ribbon
    /// cursors and the throw preview (same flight as the Throw rule).</summary>
    public class TargetingTests
    {
        private static ContentDb Db => TestContent.Db;

        private static ScenarioBuilder B() => new ScenarioBuilder(Db);

        private static PutSpec Wild(ScenarioBuilder b, int x, int y) => b.Put("clodpup", 1, Side.Wild, x, y).Ai(WildAiState.Sleeping);

        private static int[] Ids(TargetList t)
        {
            var ids = new int[t.Ordered.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = t.Ordered[i].CreatureId;
            return ids;
        }

        // ---- AC-01..04 ----

        [Test]
        public void F022_AC01_NearestThenLowerHpPct()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 1, 1, 1); // spark_flick: bolt, range 4
            PutSpec full = Wild(b, 3, 1);           // distance 2, hp% 100
            PutSpec half = Wild(b, 1, 3).Hp(8);     // distance 2, hp% 50 (max 16)
            PutSpec far = Wild(b, 4, 4);            // distance 3
            GameSession s = b.Build();

            TargetList t = Targeting.ForMove(s.World, 1);

            CollectionAssert.AreEqual(new[] { half.Id, full.Id, far.Id }, Ids(t));
            Assert.AreEqual(2, t.Ordered[0].Distance);
            Assert.AreEqual(50, t.Ordered[0].HpPct);
            Assert.AreEqual(new Pos(1, 3), t.Ordered[0].Cell);
            Assert.IsNull(t.Fallback);
            Assert.IsFalse(t.AreaOnly);
        }

        [Test]
        public void F022_AC02_TheLastTargetComesFirstWhileItIsACandidate()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec far = Wild(b, 5, 1);  // distance 4, the line (2,1)..(4,1) is clear
            PutSpec near = Wild(b, 2, 2); // distance 1
            GameSession s = b.Build();
            s.World.LastHeroTargetId = far.Id; // internal setter (AD-21): how AD-27 records it is P05's test (LastTargetTests)

            CollectionAssert.AreEqual(new[] { far.Id, near.Id }, Ids(Targeting.ForMove(s.World, 1)));

            s.World.LastHeroTargetId = 999; // internal setter (AD-21): a target that is gone (dead / left)
            CollectionAssert.AreEqual(new[] { near.Id, far.Id }, Ids(Targeting.ForMove(s.World, 1)));
        }

        [Test]
        public void F022_AC02_TheLastTargetIsUsedOnlyWhenItIsACandidate()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec outOfRange = Wild(b, 7, 1); // distance 6 > range 4
            PutSpec near = Wild(b, 2, 2);
            GameSession s = b.Build();
            s.World.LastHeroTargetId = outOfRange.Id; // internal setter (AD-21)

            CollectionAssert.AreEqual(new[] { near.Id }, Ids(Targeting.ForMove(s.World, 1)));
        }

        [Test]
        public void F022_AC03_AWildBehindAnotherOnTheBoltLineIsNoCandidate()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec front = Wild(b, 2, 1);
            Wild(b, 4, 1); // behind the first on the line (1,1)→(4,1)
            GameSession s = b.Build();

            CollectionAssert.AreEqual(new[] { front.Id }, Ids(Targeting.ForMove(s.World, 1)));
        }

        [Test]
        public void F022_AC04_TabOrderIsDefaultThenDistanceThenHpThenCreation()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 1, 5, 5);
            PutSpec a = Wild(b, 6, 5);         // distance 1, hp% 100
            PutSpec bb = Wild(b, 4, 5);        // distance 1, hp% 100, created after a
            PutSpec c = Wild(b, 5, 3).Hp(8);   // distance 2, hp% 50
            PutSpec d = Wild(b, 5, 8);         // distance 3
            PutSpec e = Wild(b, 7, 7).Hp(4);   // distance 2, hp% 25
            GameSession s = b.Build();

            CollectionAssert.AreEqual(new[] { a.Id, bb.Id, e.Id, c.Id, d.Id }, Ids(Targeting.ForMove(s.World, 1)));

            s.World.LastHeroTargetId = d.Id; // internal setter (AD-21)
            CollectionAssert.AreEqual(new[] { d.Id, a.Id, bb.Id, e.Id, c.Id }, Ids(Targeting.ForMove(s.World, 1)));
        }

        [Test]
        public void F022_AC05_SpringMendTargetsTheLowestHpMemberInRange()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("puddlit", 5, 1, 1).Moves("splash_shot", "drench", "spring_mend").Stats(100, null, null, null).Hp(60);
            PutSpec allyA = b.Put("clodpup", 3, Side.Ally, 3, 1).Stats(100, null, null, null).Hp(30); // distance 2
            PutSpec allyB = b.Put("clodpup", 3, Side.Ally, 5, 1).Stats(100, null, null, null).Hp(20); // distance 4 > range 3
            GameSession s = b.Build();
            Assert.AreEqual(3, Db.Move("spring_mend").Range, "premise");

            TargetList t = Targeting.ForMove(s.World, 3);

            Assert.AreEqual(allyA.Id, t.Ordered[0].CreatureId);
            CollectionAssert.DoesNotContain(Ids(t), allyB.Id);
            CollectionAssert.AreEqual(new[] { allyA.Id, s.World.Hero.Id }, Ids(t), "hp% 30 then the hero (60)");
        }

        [Test]
        public void F022_AllyTiesKeepThePartyOrder()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("puddlit", 5, 1, 1).Moves("spring_mend").Stats(100, null, null, null).Hp(50);
            PutSpec ally = b.Put("clodpup", 3, Side.Ally, 2, 1).Stats(100, null, null, null).Hp(50);
            GameSession s = b.Build();

            CollectionAssert.AreEqual(new[] { s.World.Hero.Id, ally.Id }, Ids(Targeting.ForMove(s.World, 1)));
        }

        // ---- other shapes / fallbacks ----

        [Test]
        public void F022_BurstIsAreaOnly()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 9, 1, 1).Moves("ash_wave");
            Wild(b, 2, 1);
            GameSession s = b.Build();

            TargetList t = Targeting.ForMove(s.World, 1);

            Assert.IsTrue(t.AreaOnly);
            CollectionAssert.IsEmpty(t.Ordered);
            Assert.AreEqual(new Pos(1, 1), t.Fallback);
        }

        [Test]
        public void F022_SelfMoveAndEmptySlotHaveNoCandidates()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 5, 1, 1).Moves("hearth_glow");
            Wild(b, 2, 1);
            GameSession s = b.Build();

            TargetList self = Targeting.ForMove(s.World, 1);
            Assert.IsFalse(self.AreaOnly);
            CollectionAssert.IsEmpty(self.Ordered);
            Assert.AreEqual(new Pos(1, 1), self.Fallback);

            TargetList empty = Targeting.ForMove(s.World, 2);
            CollectionAssert.IsEmpty(empty.Ordered);
            Assert.AreEqual(new Pos(1, 1), empty.Fallback);
        }

        [Test]
        public void F022_NoCandidate_FallbackIsTheNearestVisibleWildElseTheHero()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec w1 = Wild(b, 7, 1); // distance 6: visible, out of range
            Wild(b, 8, 8);
            GameSession s = b.Build();

            TargetList t = Targeting.ForMove(s.World, 1);
            CollectionAssert.IsEmpty(t.Ordered);
            Assert.AreEqual(new Pos(7, 1), t.Fallback);
            Assert.AreNotEqual(0, w1.Id);

            ScenarioBuilder b2 = B().Room(9, 9);
            b2.Hero("sparknut", 1, 1, 1);
            GameSession s2 = b2.Build();
            TargetList none = Targeting.ForMove(s2.World, 1);
            CollectionAssert.IsEmpty(none.Ordered);
            Assert.AreEqual(new Pos(1, 1), none.Fallback);
        }

        [Test]
        public void F022_UnseenWildsAreNeverCandidatesNorFallback()
        {
            ScenarioBuilder b = B().Room(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            Wild(b, 15, 2); // distance 14: out of sight
            GameSession s = b.Build();

            TargetList t = Targeting.ForMove(s.World, 1);

            CollectionAssert.IsEmpty(t.Ordered);
            Assert.AreEqual(new Pos(1, 2), t.Fallback);
        }

        [Test]
        public void IC15_SlotOutsideTheHeroSlotsThrows()
        {
            ScenarioBuilder b = B().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            Assert.Throws<ArgumentOutOfRangeException>(() => Targeting.ForMove(s.World, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Targeting.ForMove(s.World, 4));
            Assert.Throws<ArgumentNullException>(() => Targeting.ForMove(null, 1));
        }

        [Test]
        public void F022_TargetingChangesNothing()
        {
            ScenarioBuilder b = B().Room(9, 9).Item(4, 4, "glow_fruit");
            b.Hero("sparknut", 1, 1, 1).Moves("spark_flick", "cinder_nip");
            Wild(b, 3, 1);
            Wild(b, 1, 2);
            GameSession s = b.Build();
            string before = s.Fingerprint();

            Targeting.ForMove(s.World, 1);
            Targeting.ForMove(s.World, 2);
            Targeting.ForThrow(s.World);
            Targeting.ForRibbon(s.World);
            Targeting.ThrowPath(s.World, new Pos(5, 5), out _);

            Assert.AreEqual(before, s.Fingerprint());
        }

        // ---- throw / ribbon cursors ----

        [Test]
        public void F022_ForThrowListsVisibleWildsWithinThrowRange()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec near = Wild(b, 2, 2);
            PutSpec five = Wild(b, 6, 6);
            Wild(b, 7, 7); // distance 6 > throwRange 5
            GameSession s = b.Build();
            Assert.AreEqual(5, Db.Balance.Get("throwRange"), "premise");

            TargetList t = Targeting.ForThrow(s.World);

            CollectionAssert.AreEqual(new[] { near.Id, five.Id }, Ids(t));
            Assert.IsNull(t.Fallback);
        }

        [Test]
        public void F022_ForThrowWithoutWildsFallsBackToTheHero()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();

            TargetList t = Targeting.ForThrow(s.World);

            CollectionAssert.IsEmpty(t.Ordered);
            Assert.AreEqual(new Pos(1, 1), t.Fallback);
        }

        [Test]
        public void F022_ForRibbonListsAdjacentRecruitableWildsOnly()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 1, 2, 2);
            Wild(b, 3, 2).Summon();               // adjacent summon: not recruitable
            PutSpec weak = Wild(b, 1, 1).Hp(4);   // adjacent, hp% 25
            PutSpec full = Wild(b, 3, 3);         // adjacent, hp% 100
            Wild(b, 4, 2);                        // distance 2
            GameSession s = b.Build();

            TargetList t = Targeting.ForRibbon(s.World);

            CollectionAssert.AreEqual(new[] { weak.Id, full.Id }, Ids(t));
        }

        [Test]
        public void F022_ForRibbonWithoutCandidatesFallsBackToTheHero()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 1, 2, 2);
            Wild(b, 5, 5);
            GameSession s = b.Build();

            TargetList t = Targeting.ForRibbon(s.World);

            CollectionAssert.IsEmpty(t.Ordered);
            Assert.AreEqual(new Pos(2, 2), t.Fallback);
        }

        // ---- throw preview ----

        [TestCase(6, 2, false, false)] // open line
        [TestCase(4, 2, true, false)]  // aimed at a wall at (4,2): stops before it
        [TestCase(0, 2, false, false)] // aimed at the ring wall next to the hero: nothing flown over
        [TestCase(6, 0, false, false)] // the line ends in the top wall
        [TestCase(6, 2, false, true)]  // a wild at (3,2)
        [TestCase(5, 1, false, false)] // diagonal-ish line
        public void F022_ThrowPathMatchesTheThrowRule(int tx, int ty, bool wall, bool wild)
        {
            ScenarioBuilder b = B().Room(9, 3).Bag("glow_fruit", 1);
            if (wall) b.Wall((4, 2));
            b.Hero("sparknut", 1, 1, 2);
            if (wild) Wild(b, 3, 2);
            GameSession s = b.Build();
            var target = new Pos(tx, ty);

            IReadOnlyList<Pos> preview = Targeting.ThrowPath(s.World, target, out Pos landing);
            StepResult r = s.Submit(Command.Throw(0, target));

            Assert.IsTrue(r.Accepted, r.Reject.ToString());
            ItemThrownEvent thrown = null;
            for (int i = 0; i < r.Events.Count; i++)
            {
                if (r.Events[i] is ItemThrownEvent e) thrown = e;
            }
            Assert.IsNotNull(thrown);
            CollectionAssert.AreEqual(thrown.Path, preview);
            Assert.AreEqual(thrown.Landing, landing);
        }

        /// <summary>Review 013 R-1: a creature the party cannot see (behind tall grass) never shortens the preview (no leak);
        /// the same creature in sight does.</summary>
        [Test]
        public void F022_ThrowPathIgnoresUnseenCreatures()
        {
            ScenarioBuilder b = B().Room(9, 3).Grass((3, 2));
            b.Hero("sparknut", 1, 1, 2);
            Wild(b, 4, 2);
            GameSession s = b.Build();
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(4, 2)), "premise: hidden behind the grass");

            IReadOnlyList<Pos> path = Targeting.ThrowPath(s.World, new Pos(5, 2), out Pos landing);

            CollectionAssert.AreEqual(new[] { new Pos(2, 2), new Pos(3, 2), new Pos(4, 2), new Pos(5, 2) }, path);
            Assert.AreEqual(new Pos(5, 2), landing);
            Assert.AreEqual(CellVisibility.Unknown, InfoQuery.Inspect(s.World, new Pos(4, 2)).Visibility, "consistent with Inspect");

            ScenarioBuilder seen = B().Room(9, 3);
            seen.Hero("sparknut", 1, 1, 2);
            Wild(seen, 4, 2);
            GameSession s2 = seen.Build();
            Assert.IsTrue(s2.World.IsPartyVisible(new Pos(4, 2)), "premise: in sight");
            CollectionAssert.AreEqual(new[] { new Pos(2, 2), new Pos(3, 2), new Pos(4, 2) }, Targeting.ThrowPath(s2.World, new Pos(5, 2), out Pos l2));
            Assert.AreEqual(new Pos(4, 2), l2);
        }

        /// <summary>A closed door is a blocker unless a creature the party can see holds it open.</summary>
        [Test]
        public void F022_ThrowPathStopsBeforeAClosedDoorAndCrossesAHeldOpenOne()
        {
            ScenarioBuilder b = B().Room(9, 3).Door((3, 2));
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            CollectionAssert.AreEqual(new[] { new Pos(2, 2) }, Targeting.ThrowPath(s.World, new Pos(5, 2), out Pos landing));
            Assert.AreEqual(new Pos(2, 2), landing);

            ScenarioBuilder held = B().Room(9, 3).Door((3, 2));
            held.Hero("sparknut", 1, 1, 2);
            Wild(held, 3, 2);
            GameSession s2 = held.Build();
            Assert.IsTrue(s2.World.IsPartyVisible(new Pos(3, 2)), "premise: the door cell is seen");
            CollectionAssert.AreEqual(new[] { new Pos(2, 2), new Pos(3, 2) }, Targeting.ThrowPath(s2.World, new Pos(5, 2), out Pos l2),
                "flies into the door cell and stops on the creature");
            Assert.AreEqual(new Pos(3, 2), l2);
        }

        [Test]
        public void F022_ThrowPathAtTheHeroCellIsEmpty()
        {
            ScenarioBuilder b = B().Room(5, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            IReadOnlyList<Pos> path = Targeting.ThrowPath(s.World, new Pos(1, 2), out Pos landing);

            CollectionAssert.IsEmpty(path);
            Assert.AreEqual(new Pos(1, 2), landing);
        }
    }
}
