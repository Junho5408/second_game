using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Query;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 013 — information leaks of F-022 targeting (R-004 "자동 조준 … 파티 시야/기억을 쓴다", R-023, DECISIONS 2026-12-06
    /// "던지기 미리보기는 파티가 보는 칸의 생물·문만 반영"). Each case is built twice — with and without a creature the party
    /// cannot see — and the party's view must be the same.
    /// <para>W-6 (review 013): the throw preview and a door held open by an unseen creature.</para>
    /// <para>BUG-SPIRITDEPTHS-013-1 (Reports/qa/SPIRITDEPTHS-013.md): <c>Targeting.ForMove</c> uses the true creature positions
    /// on a bolt/beam line, so an unseen wild on the line removes (bolt) or adds (beam through a door it holds open) a visible
    /// candidate. These tests fail until ForMove judges the line from what the party can see.</para>
    /// <para>BUG-SPIRITDEPTHS-013-2 (Low): <c>Targeting.ThrowPath</c> stops before walls/doors the party has never seen (a line
    /// through tall grass into unexplored cells), so the cursor preview maps unexplored terrain.</para>
    /// </summary>
    public sealed class Qa013TargetingLeakTests
    {
        private static ScenarioBuilder B() => new ScenarioBuilder(Qa013.Db);

        private static Pos P(int x, int y) => new Pos(x, y);

        private static string Path(IReadOnlyList<Pos> path, Pos landing)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < path.Count; i++) sb.Append(path[i]);
            return sb.Append(" → ").Append(landing).ToString();
        }

        // ---- W-6: throw preview and a door held open by an unseen creature ----

        /// <summary>Row y=1 of a known 7×3 room: hero (1,1), tall grass (2,1) (blocks sight, not flight), door (3,1); with
        /// <paramref name="onDoor"/> a sleeping wild stands on the door.</summary>
        private static GameSession DoorBehindGrass(bool onDoor)
        {
            ScenarioBuilder b = B().RoomKnown(7, 3).Grass((2, 1)).Door((3, 1));
            b.Hero("sparknut", 1, 1, 1);
            if (onDoor) b.Put("clodpup", 1, Side.Wild, 3, 1).Ai(WildAiState.Sleeping).Next(1000);
            return b.Build();
        }

        [Test]
        public void W6_ADoorHeldOpenByAnUnseenWild_ThePreviewStopsBeforeTheDoor()
        {
            GameSession s = DoorBehindGrass(true);
            World w = s.World;
            Assert.IsFalse(w.IsPartyVisible(P(3, 1)), "premise: the door cell is outside party vision (behind the tall grass)");
            Assert.IsTrue(w.IsRemembered(P(3, 1)), "premise: remembered");
            Assert.IsNotNull(w.CreatureAt(P(3, 1)), "premise: a wild holds the door open");
            Assert.IsNull(InfoQuery.Inspect(w, P(3, 1)).Creature, "premise: the party does not know it");

            IReadOnlyList<Pos> path = Targeting.ThrowPath(w, P(5, 1), out Pos landing);

            CollectionAssert.AreEqual(new[] { P(2, 1) }, path, "the door looks closed to the party: the flight stops before it");
            Assert.AreEqual(P(2, 1), landing);
        }

        [Test]
        public void W6_ThePreviewIsTheSameWithAndWithoutTheUnseenWildOnTheDoor()
        {
            GameSession with = DoorBehindGrass(true);
            GameSession without = DoorBehindGrass(false);

            for (int x = 2; x <= 7; x++)
            {
                IReadOnlyList<Pos> a = Targeting.ThrowPath(with.World, P(x, 1), out Pos la);
                IReadOnlyList<Pos> b = Targeting.ThrowPath(without.World, P(x, 1), out Pos lb);
                Assert.AreEqual(Path(b, lb), Path(a, la), "toward (" + x + ",1)");
            }
        }

        [Test]
        public void W6_ASeenWildOnTheDoor_ThePreviewEntersTheDoorAndStopsOnIt()
        {
            // Control: the same door without the grass — the party sees the wild, the door is open, the flight stops on it.
            ScenarioBuilder b = B().RoomKnown(7, 3).Door((3, 1));
            b.Hero("sparknut", 1, 1, 1);
            b.Put("clodpup", 1, Side.Wild, 3, 1).Ai(WildAiState.Sleeping).Next(1000);
            World w = b.Build().World;
            Assert.IsTrue(w.IsPartyVisible(P(3, 1)), "premise");

            IReadOnlyList<Pos> path = Targeting.ThrowPath(w, P(5, 1), out Pos landing);

            CollectionAssert.AreEqual(new[] { P(2, 1), P(3, 1) }, path);
            Assert.AreEqual(P(3, 1), landing);
        }

        // ---- BUG-SPIRITDEPTHS-013-1: ForMove candidates depend on unseen wilds ----

        /// <summary>
        /// Room 9×7. Hero sparknut (1,3), tall grass (2,3), wall (4,4); ally clodpup (5,5); visible target wild (5,3) — seen
        /// by the ally only. With <paramref name="hidden"/> a wild stands on (3,3): behind the grass for the hero, behind the
        /// wall for the ally, so the party cannot see it. With <paramref name="door"/> (3,3) is a door (closed unless the hidden
        /// wild stands on it). <paramref name="move"/> replaces the hero's moves.
        /// </summary>
        private static GameSession LineThroughAnUnseenCell(bool hidden, bool door, string move, out int targetId)
        {
            ScenarioBuilder b = B().Room(9, 7).Grass((2, 3)).Wall((4, 4));
            if (door) b.Door((3, 3));
            b.Hero("sparknut", 5, 1, 3).Moves(move);
            b.Put("clodpup", 3, Side.Ally, 5, 5);
            targetId = b.Put("clodpup", 1, Side.Wild, 5, 3).Ai(WildAiState.Sleeping).Next(1000).Id;
            if (hidden) b.Put("clodpup", 1, Side.Wild, 3, 3).Ai(WildAiState.Sleeping).Next(1000);
            GameSession s = b.Build();
            Assert.IsFalse(s.World.IsPartyVisible(P(3, 3)), "premise: (3,3) is outside party vision");
            Assert.IsTrue(s.World.IsPartyVisible(P(5, 3)), "premise: the target is in party vision (the ally sees it)");
            return s;
        }

        private static string Candidates(TargetList t)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < t.Ordered.Count; i++) sb.Append('#').Append(t.Ordered[i].CreatureId).Append(' ');
            return sb.Append("fallback ").Append(t.Fallback).ToString();
        }

        [Test]
        public void BUG1_Bolt_AnUnseenWildOnTheLineMustNotRemoveAVisibleCandidate()
        {
            GameSession clear = LineThroughAnUnseenCell(false, false, "spark_flick", out int target);
            GameSession hidden = LineThroughAnUnseenCell(true, false, "spark_flick", out _);
            Assert.AreEqual(target, Targeting.ForMove(clear.World, 1).Ordered[0].CreatureId, "premise: without it, the target is a candidate");

            Assert.AreEqual(Candidates(Targeting.ForMove(clear.World, 1)), Candidates(Targeting.ForMove(hidden.World, 1)),
                "the candidates (and the red fallback cursor) reveal a wild the party cannot see");
        }

        [Test]
        public void BUG1_Beam_AnUnseenWildHoldingADoorOpenMustNotAddAVisibleCandidate()
        {
            GameSession closed = LineThroughAnUnseenCell(false, true, "bonfire_lance", out _);
            GameSession heldOpen = LineThroughAnUnseenCell(true, true, "bonfire_lance", out _);
            Assert.AreEqual(0, Targeting.ForMove(closed.World, 1).Ordered.Count, "premise: the closed door stops the beam");

            Assert.AreEqual(Candidates(Targeting.ForMove(closed.World, 1)), Candidates(Targeting.ForMove(heldOpen.World, 1)),
                "a candidate behind a door that looks closed reveals the wild holding it open");
        }

        // ---- BUG-SPIRITDEPTHS-013-2 (Low): the throw preview walks unexplored terrain ----

        /// <summary>Room 9×3, nothing remembered. Hero (1,2), tall grass (2,2): (3,2).. are unexplored. With
        /// <paramref name="wall"/> (4,2) is a wall.</summary>
        private static GameSession BehindGrass(bool wall)
        {
            ScenarioBuilder b = B().Room(9, 3).Grass((2, 2));
            if (wall) b.Wall((4, 2));
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            Assert.AreEqual(CellVisibility.Unknown, InfoQuery.Inspect(s.World, P(3, 2)).Visibility, "premise: (3,2) unexplored");
            Assert.AreEqual(CellVisibility.Unknown, InfoQuery.Inspect(s.World, P(4, 2)).Visibility, "premise: (4,2) unexplored");
            return s;
        }

        [Test]
        public void BUG2_ThePreviewDoesNotRevealTheTerrainOfUnexploredCells()
        {
            IReadOnlyList<Pos> open = Targeting.ThrowPath(BehindGrass(false).World, P(6, 2), out Pos lo);
            IReadOnlyList<Pos> walled = Targeting.ThrowPath(BehindGrass(true).World, P(6, 2), out Pos lw);

            Assert.AreEqual(Path(open, lo), Path(walled, lw), "the preview shows where an unexplored wall is");
        }

        [Test]
        public void ThrowAndRibbonCursorsIgnoreTheUnseenWild()
        {
            // The same layouts for the other cursors (they list only visible wilds): no difference.
            GameSession clear = LineThroughAnUnseenCell(false, false, "spark_flick", out _);
            GameSession hidden = LineThroughAnUnseenCell(true, false, "spark_flick", out _);

            Assert.AreEqual(Candidates(Targeting.ForThrow(clear.World)), Candidates(Targeting.ForThrow(hidden.World)));
            Assert.AreEqual(Candidates(Targeting.ForRibbon(clear.World)), Candidates(Targeting.ForRibbon(hidden.World)));
            for (int x = 2; x <= 6; x++)
            {
                IReadOnlyList<Pos> a = Targeting.ThrowPath(clear.World, P(x, 3), out Pos la);
                IReadOnlyList<Pos> b = Targeting.ThrowPath(hidden.World, P(x, 3), out Pos lb);
                Assert.AreEqual(Path(a, la), Path(b, lb), "throw preview toward (" + x + ",3)");
            }
        }
    }
}
