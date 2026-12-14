using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.Rules.Combat;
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

        // ---- AD-63 KnownLine (SPIRITDEPTHS-047, IC-15 "KnownLine" tests ①-④) ----

        private static IReadOnlyList<Pos> Line(GameSession s, string moveId, int x, int y) =>
            Targeting.KnownLine(s.World, Db.Move(moveId), new Pos(x, y));

        private static Pos[] Cells(params int[] xy)
        {
            var cells = new Pos[xy.Length / 2];
            for (int i = 0; i < cells.Length; i++) cells[i] = new Pos(xy[2 * i], xy[2 * i + 1]);
            return cells;
        }

        private static bool Has(IReadOnlyList<Pos> line, Pos p)
        {
            for (int i = 0; i < line.Count; i++)
            {
                if (line[i] == p) return true;
            }
            return false;
        }

        /// <summary>Scenes whose every cell is remembered (RoomKnown), so the line to any target is known (IC-15 ①): an ally on
        /// the line, an unseen wild on the line, doors with and without a creature, a remembered (not visible) wall, the map edge.
        /// The hero carries a bolt (range 4), a beam (range 5) and a beam (range 6).</summary>
        private static GameSession KnownScene(int scene)
        {
            ScenarioBuilder b = B();
            switch (scene)
            {
                case 0: // an ally on the row, wilds in front of / behind it
                    b.RoomKnown(11, 7);
                    b.Hero("sparknut", 1, 2, 4).Moves("spark_flick", "bonfire_lance", "bolt_line");
                    b.Put("clodpup", 1, Side.Ally, 4, 4);
                    Wild(b, 6, 4);
                    Wild(b, 8, 4);
                    Wild(b, 4, 2);
                    Wild(b, 7, 6);
                    Wild(b, 3, 6);
                    Wild(b, 6, 2);
                    break;
                case 1: // a wild hidden behind tall grass on the row
                    b.RoomKnown(11, 5).Grass((4, 3));
                    b.Hero("sparknut", 1, 2, 3).Moves("spark_flick", "bonfire_lance", "bolt_line");
                    Wild(b, 5, 3);
                    Wild(b, 7, 3);
                    Wild(b, 5, 1);
                    Wild(b, 6, 5);
                    Wild(b, 8, 2);
                    break;
                case 2: // an empty door on the row, a door held by a wild above it
                    b.RoomKnown(11, 5).Door((5, 3), (4, 1));
                    b.Hero("sparknut", 1, 2, 3).Moves("spark_flick", "bonfire_lance", "bolt_line");
                    Wild(b, 4, 1);
                    Wild(b, 6, 1);
                    Wild(b, 7, 3);
                    Wild(b, 4, 4);
                    Wild(b, 6, 5);
                    break;
                case 3: // a remembered wall behind tall grass
                    b.RoomKnown(11, 5).Grass((4, 3)).Wall((6, 3));
                    b.Hero("sparknut", 1, 2, 3).Moves("spark_flick", "bonfire_lance", "bolt_line");
                    Wild(b, 8, 3);
                    Wild(b, 7, 2);
                    Wild(b, 5, 5);
                    Wild(b, 3, 1);
                    break;
                default: // the hero in a corner: beams run into the ring wall at the map edge
                    b.RoomKnown(6, 4);
                    b.Hero("sparknut", 1, 1, 1).Moves("spark_flick", "bonfire_lance", "bolt_line");
                    Wild(b, 4, 4);
                    Wild(b, 6, 1);
                    Wild(b, 6, 4);
                    Wild(b, 1, 4);
                    break;
            }
            return b.Build();
        }

        /// <summary>IC-15 ①: when the line to the target is known, ForMove (real terrain, KnownHit) picks exactly the visible wilds
        /// that are in range and lie on <c>KnownLine</c> (melee aside).</summary>
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void AD63_ForMoveEqualsKnownLineWhereTheLineIsKnown(int scene)
        {
            GameSession s = KnownScene(scene);
            World w = s.World;
            Creature hero = w.Hero;
            TileGrid g = w.Floor.Grid;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                    Assert.IsTrue(w.IsPartyVisible(new Pos(x, y)) || w.IsRemembered(new Pos(x, y)), "premise: every cell is known");
            }
            if (scene == 1) Assert.IsFalse(w.IsPartyVisible(new Pos(5, 3)), "premise: the wild behind the grass is unseen");
            if (scene == 3) Assert.IsFalse(w.IsPartyVisible(new Pos(6, 3)), "premise: the wall is only remembered");

            int candidates = 0;
            for (int slot = 1; slot <= hero.MoveSlots.Count; slot++)
            {
                MoveDef move = Db.Move(hero.MoveSlots[slot - 1]);
                var expected = new List<int>();
                for (int i = 0; i < w.Creatures.Count; i++)
                {
                    Creature c = w.Creatures[i];
                    if (c.Side != Side.Wild || c.Hp <= 0 || !w.IsPartyVisible(c.Pos)) continue;
                    if (MoveShapes.InRange(w, hero, move, c.Pos) && Has(Targeting.KnownLine(w, move, c.Pos), c.Pos)) expected.Add(c.Id);
                }
                int[] actual = Ids(Targeting.ForMove(w, slot));
                CollectionAssert.AreEquivalent(expected, actual, "scene " + scene + ", " + move.Id);
                candidates += actual.Length;
            }
            Assert.Greater(candidates, 0, "premise: the scene has candidates");
        }

        /// <summary>IC-15 ②: in a room the party knows completely (every cell known, every creature in sight) the line is the real
        /// move's presentation cells (<c>MoveShapes.Area</c>) for every cell in range.</summary>
        [Test]
        public void AD63_KnownLineEqualsMoveShapesAreaInAFullyKnownRoom()
        {
            ScenarioBuilder b = B().RoomKnown(9, 7).Wall((5, 3)).Door((7, 6));
            b.Hero("sparknut", 1, 3, 4).Moves("spark_flick", "bonfire_lance", "bolt_line");
            b.Put("clodpup", 1, Side.Ally, 4, 4);
            Wild(b, 6, 5);
            Wild(b, 2, 2);
            Wild(b, 6, 4);
            GameSession s = b.Build();
            World w = s.World;
            Creature hero = w.Hero;
            for (int i = 0; i < w.Creatures.Count; i++) Assert.IsTrue(w.IsPartyVisible(w.Creatures[i].Pos), "premise: every creature is seen");

            int compared = 0;
            for (int slot = 1; slot <= 3; slot++)
            {
                MoveDef move = Db.Move(hero.MoveSlots[slot - 1]);
                for (int y = 0; y < w.Floor.Grid.Height; y++)
                {
                    for (int x = 0; x < w.Floor.Grid.Width; x++)
                    {
                        var cell = new Pos(x, y);
                        if (!MoveShapes.InRange(w, hero, move, cell)) continue;
                        CollectionAssert.AreEqual(MoveShapes.Area(w, hero, move, cell), Targeting.KnownLine(w, move, cell), move.Id + " at " + cell);
                        compared++;
                    }
                }
            }
            Assert.Greater(compared, 50);
        }

        [Test]
        public void AD63_TheBoltPassesAnAllyAndStopsOnTheWild()
        {
            ScenarioBuilder b = B().Room(9, 3);
            b.Hero("sparknut", 1, 1, 2); // spark_flick: bolt, range 4
            b.Put("clodpup", 1, Side.Ally, 3, 2);
            Wild(b, 4, 2);
            GameSession s = b.Build();

            CollectionAssert.AreEqual(Cells(2, 2, 3, 2, 4, 2), Line(s, "spark_flick", 6, 2));
        }

        [Test]
        public void AD63_AnUnseenWildDoesNotShortenTheLine()
        {
            ScenarioBuilder b = B().Room(9, 3).Grass((3, 2));
            b.Hero("sparknut", 1, 1, 2);
            Wild(b, 4, 2);
            GameSession s = b.Build();
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(4, 2)), "premise: hidden behind the grass");

            CollectionAssert.AreEqual(Cells(2, 2, 3, 2, 4, 2, 5, 2), Line(s, "spark_flick", 5, 2));
        }

        [Test]
        public void AD63_TheBeamPassesCreaturesUpToItsRange()
        {
            ScenarioBuilder b = B().Room(9, 3);
            b.Hero("sparknut", 1, 1, 2).Moves("bonfire_lance"); // beam, range 5
            Wild(b, 2, 2);
            b.Put("clodpup", 1, Side.Ally, 3, 2);
            GameSession s = b.Build();

            CollectionAssert.AreEqual(Cells(2, 2, 3, 2, 4, 2, 5, 2, 6, 2), Line(s, "bonfire_lance", 2, 2));
        }

        [Test]
        public void AD63_AnEmptyDoorStopsTheLineAndADoorHeldBySeenCreatureDoesNot()
        {
            ScenarioBuilder b = B().Room(9, 3).Door((3, 2));
            b.Hero("sparknut", 1, 1, 2).Moves("bonfire_lance");
            GameSession s = b.Build();
            CollectionAssert.AreEqual(Cells(2, 2), Line(s, "bonfire_lance", 5, 2));

            ScenarioBuilder held = B().Room(9, 3).Door((3, 2));
            held.Hero("sparknut", 1, 1, 2).Moves("bonfire_lance");
            Wild(held, 3, 2);
            GameSession s2 = held.Build();
            Assert.IsTrue(s2.World.IsPartyVisible(new Pos(3, 2)), "premise: the door cell is seen");
            CollectionAssert.AreEqual(Cells(2, 2, 3, 2, 4, 2, 5, 2, 6, 2), Line(s2, "bonfire_lance", 5, 2));
        }

        [Test]
        public void AD63_ARememberedWallStopsTheLine()
        {
            ScenarioBuilder b = B().RoomKnown(9, 3).Grass((3, 2)).Wall((5, 2));
            b.Hero("sparknut", 1, 1, 2).Moves("bonfire_lance");
            GameSession s = b.Build();
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(5, 2)), "premise: behind the grass");
            Assert.IsTrue(s.World.IsRemembered(new Pos(5, 2)), "premise: remembered");

            CollectionAssert.AreEqual(Cells(2, 2, 3, 2, 4, 2), Line(s, "bonfire_lance", 8, 2));
        }

        /// <summary>AD-63 / review 046 R-1: a wall the party has never seen does not shorten the preview (no leak) — the same
        /// principle as <c>ThrowPath</c>; <c>ForMove</c> keeps the real terrain.</summary>
        [Test]
        public void AD63_AnUnseenWallDoesNotShortenTheLine()
        {
            ScenarioBuilder b = B().Room(9, 3).Grass((3, 2)).Wall((5, 2));
            b.Hero("sparknut", 1, 1, 2).Moves("bonfire_lance");
            GameSession s = b.Build();
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(5, 2)) || s.World.IsRemembered(new Pos(5, 2)), "premise: never seen");

            CollectionAssert.AreEqual(Cells(2, 2, 3, 2, 4, 2, 5, 2, 6, 2), Line(s, "bonfire_lance", 8, 2));
        }

        /// <summary>
        /// Review 047 R-2 (review 013 W-7): ForMove / KnownHit keep the <b>real</b> terrain on never-seen cells — only KnownLine
        /// treats them as open. A wild the party sees (through the ally) behind a wall nobody has seen is no ForMove candidate,
        /// although the preview line reaches it; without the wall the same wild is one (control).
        /// </summary>
        [Test]
        public void AD63_ForMoveKeepsTheRealTerrainBehindANeverSeenWall()
        {
            GameSession Scene(bool wall)
            {
                ScenarioBuilder b = B().Room(10, 3).Grass((3, 2), (6, 2));
                if (wall) b.Wall((5, 2));
                b.Hero("sparknut", 1, 1, 2).Moves("bolt_line");   // beam, range 6
                b.Put("clodpup", 1, Side.Ally, 9, 2);
                Wild(b, 7, 2);
                return b.Build();
            }

            GameSession s = Scene(true);
            World w = s.World;
            var wallCell = new Pos(5, 2);
            Assert.AreEqual(Tile.Wall, w.Floor.Grid[wallCell], "premise: a real wall");
            Assert.IsFalse(w.IsPartyVisible(wallCell) || w.IsRemembered(wallCell), "premise: never seen");
            Assert.IsTrue(w.IsPartyVisible(new Pos(7, 2)), "premise: the ally sees the wild");
            MoveDef beam = Db.Move("bolt_line");
            Assert.IsTrue(MoveShapes.InRange(w, w.Hero, beam, new Pos(7, 2)), "premise: in range");

            CollectionAssert.IsEmpty(Ids(Targeting.ForMove(w, 1)), "the real wall stops the beam: no candidate");
            IReadOnlyList<Pos> line = Targeting.KnownLine(w, beam, new Pos(7, 2));
            Assert.IsTrue(Has(line, wallCell), "the preview passes the never-seen wall");
            Assert.IsTrue(Has(line, new Pos(7, 2)), "and reaches the wild");

            GameSession open = Scene(false);
            Assert.AreEqual(1, Ids(Targeting.ForMove(open.World, 1)).Length, "control: without the wall the wild is a candidate");
        }

        /// <summary>Review 047 W-2: a never-seen ring wall is open for the preview, so the line runs onto it and stops before the
        /// first cell off the grid (shorter than the range).</summary>
        [Test]
        public void AD63_TheLineStopsBeforeTheGridEdge()
        {
            ScenarioBuilder b = B().Room(4, 3).Grass((3, 2));
            b.Hero("sparknut", 1, 1, 2).Moves("bonfire_lance");   // beam, range 5
            GameSession s = b.Build();
            World w = s.World;
            var edge = new Pos(5, 2);
            Assert.AreEqual(6, w.Floor.Grid.Width, "premise: x = 6 is off the grid");
            Assert.AreEqual(Tile.Wall, w.Floor.Grid[edge], "premise: the ring wall");
            Assert.IsFalse(w.IsPartyVisible(edge) || w.IsRemembered(edge), "premise: never seen");

            CollectionAssert.AreEqual(Cells(2, 2, 3, 2, 4, 2, 5, 2), Line(s, "bonfire_lance", 4, 2), "4 cells: the range (5) ends off the grid");
        }

        [Test]
        public void AD63_BoltLengthIsTheDistanceCappedAtTheRange()
        {
            ScenarioBuilder b = B().Room(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();

            CollectionAssert.AreEqual(Cells(2, 2), Line(s, "spark_flick", 2, 2), "an empty cell one away → exactly that cell");
            CollectionAssert.AreEqual(Cells(2, 2, 3, 2, 4, 2, 5, 2), Line(s, "spark_flick", 8, 2), "beyond the range → Range cells");
            CollectionAssert.IsEmpty(Line(s, "spark_flick", 1, 2), "the hero's cell");
        }

        [TestCase("cinder_nip")]
        [TestCase("ash_wave")]
        [TestCase("hearth_glow")]
        [TestCase("spring_mend")]
        [TestCase("burrow_call")]
        public void AD63_OtherShapesHaveNoLine(string moveId)
        {
            ScenarioBuilder b = B().Room(9, 3);
            b.Hero("sparknut", 1, 1, 2);
            Wild(b, 2, 2);
            GameSession s = b.Build();

            CollectionAssert.IsEmpty(Line(s, moveId, 2, 2));
            CollectionAssert.IsEmpty(Line(s, moveId, 4, 2));
        }

        [Test]
        public void AD63_KnownLineArguments()
        {
            ScenarioBuilder b = B().Room(5, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            MoveDef bolt = Db.Move("spark_flick");

            Assert.Throws<ArgumentNullException>(() => Targeting.KnownLine(null, bolt, new Pos(2, 2)));
            Assert.Throws<ArgumentNullException>(() => Targeting.KnownLine(s.World, null, new Pos(2, 2)));
            // AD-21: a world without hero or floor cannot be built with ScenarioBuilder — the internal blank world is used.
            World blank = World.CreateBlank(Db, RuleSetFactory.CreateDefault(), 1, "sparknut");
            Assert.Throws<InvalidOperationException>(() => Targeting.KnownLine(blank, bolt, new Pos(2, 2)));
        }

        [Test]
        public void AD63_KnownLineChangesNothing()
        {
            ScenarioBuilder b = B().Room(9, 3).Grass((3, 2));
            b.Hero("sparknut", 1, 1, 2).Moves("spark_flick", "bonfire_lance");
            Wild(b, 4, 2);
            Wild(b, 2, 1);
            GameSession s = b.Build();
            string before = s.Fingerprint();
            GameTime now = s.World.Now;

            for (int x = 0; x <= 10; x++)
            {
                Line(s, "spark_flick", x, 2);
                Line(s, "bonfire_lance", x, 1);
            }

            Assert.AreEqual(before, s.Fingerprint());
            Assert.AreEqual(now, s.World.Now);
        }

        // ---- IC-19g Wilds (059, F-028 attack target order) ----

        private static int[] Ids(IReadOnlyList<TargetCandidate> list)
        {
            var ids = new int[list.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = list[i].CreatureId;
            return ids;
        }

        /// <summary>R-3 (review 057): same distance, different hp% → the lower hp% first; same distance and hp% → creation
        /// order; nearer before farther. The last aimed wild is not moved to the front (that is the aim default, not this list).</summary>
        [Test]
        public void IC19g_WildsAreOrderedByDistanceThenHpPctThenId()
        {
            ScenarioBuilder b = B().Room(9, 9);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec far = Wild(b, 6, 6);           // distance 5
            PutSpec fullA = Wild(b, 3, 1);         // distance 2, hp% 100
            PutSpec half = Wild(b, 1, 3).Hp(8);    // distance 2, hp% 50
            PutSpec fullB = Wild(b, 3, 3);         // distance 2, hp% 100, created after fullA
            PutSpec near = Wild(b, 2, 2);          // distance 1
            GameSession s = b.Build();
            s.World.LastHeroTargetId = far.Id;     // internal setter (AD-21)
            string before = s.Fingerprint();

            IReadOnlyList<TargetCandidate> list = Targeting.Wilds(s.World);

            CollectionAssert.AreEqual(new[] { near.Id, half.Id, fullA.Id, fullB.Id, far.Id }, Ids(list));
            Assert.AreEqual(1, list[0].Distance);
            Assert.AreEqual(50, list[1].HpPct);
            Assert.AreEqual(new Pos(1, 3), list[1].Cell);
            Assert.AreEqual(before, s.Fingerprint(), "read-only");
        }

        [Test]
        public void IC19g_WildsHoldOnlyLivingWildsInPartyVision()
        {
            ScenarioBuilder b = B().Room(30, 1);
            b.Hero("sparknut", 1, 1, 1);
            b.Put("puddlit", 1, Side.Ally, 2, 1);
            PutSpec seen = Wild(b, 4, 1);
            PutSpec unseen = Wild(b, 30, 1);
            GameSession s = b.Build();
            Assert.IsFalse(s.World.IsPartyVisible(new Pos(30, 1)), "precondition: out of sight");

            CollectionAssert.AreEqual(new[] { seen.Id }, Ids(Targeting.Wilds(s.World)));
            Assert.IsFalse(Array.Exists(Ids(Targeting.Wilds(s.World)), id => id == unseen.Id));
        }

        [Test]
        public void IC19g_WildsWithoutHeroOrWildsIsEmpty()
        {
            ScenarioBuilder b = B().Room(5, 5);
            b.Hero("sparknut", 1, 1, 1);
            GameSession s = b.Build();
            Assert.AreEqual(0, Targeting.Wilds(s.World).Count, "no wild");

            World blank = World.CreateBlank(Db, RuleSetFactory.CreateDefault(), 1, "sparknut");
            Assert.AreEqual(0, Targeting.Wilds(blank).Count, "no hero or floor");
            Assert.Throws<ArgumentNullException>(() => Targeting.Wilds(null));
        }
    }
}
