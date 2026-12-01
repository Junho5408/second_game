using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Map
{
    public class StepPlannerTests
    {
        /// <summary>Wild policy stand-in (AD-09): walls (terrain) and every creature cell are blocked.</summary>
        private static Func<Pos, bool> Creatures(params Pos[] cells)
        {
            var set = new HashSet<Pos>(cells);
            return p => set.Contains(p);
        }

        private static StepDecision Next(TileGrid g, Pos mover, Pos goal, Func<Pos, bool> blocked, bool goalHasBlockingCreature) =>
            StepPlanner.Next(g, mover, goal, blocked, goalHasBlockingCreature, new DistanceField(g.Width, g.Height));

        [Test]
        public void CommonRule_Step3_SmallestDistSqAmongShortestPathCells()
        {
            TileGrid g = MapGrids.Room(9, 5);
            StepDecision d = Next(g, new Pos(2, 3), new Pos(5, 3), Creatures(), false);
            Assert.AreEqual(StepKind.Step, d.Kind);
            Assert.AreEqual(Dir.E, d.Dir);
            Assert.AreEqual(new Pos(3, 3), d.To);
        }

        [Test]
        public void CommonRule_Step3_TieGoesToFixedDirectionOrder()
        {
            // (3,3) blocked: candidates (3,2) NE and (3,4) SE both d² = 5 → NE comes first in N, NE, E, SE, … .
            TileGrid g = MapGrids.Room(9, 5);
            StepDecision d = Next(g, new Pos(2, 3), new Pos(5, 3), Creatures(new Pos(3, 3)), false);
            Assert.AreEqual(StepKind.Step, d.Kind);
            Assert.AreEqual(Dir.NE, d.Dir);
            Assert.AreEqual(new Pos(3, 2), d.To);
        }

        [Test]
        public void CommonRule_Step2_OnlyCellsOneStepCloserOnThePath()
        {
            // The goal is straight below behind a wall; the only shortest path goes west through the gap at (2,2).
            TileGrid g = MapGrids.Parse(
                "#######",
                "#.....#",
                "##.####",
                "#.....#",
                "#######");
            StepDecision d = Next(g, new Pos(5, 1), new Pos(5, 3), Creatures(), false);
            Assert.AreEqual(StepKind.Step, d.Kind);
            Assert.AreEqual(new Pos(4, 1), d.To);
        }

        [Test]
        public void CommonRule_Step1_GoalCellIsNotBlockedForThePath()
        {
            // blocked(goal) is true (e.g. a revealed trap there for a party member) but no creature stands on it:
            // the goal is still the destination and a candidate.
            TileGrid g = MapGrids.Room(9, 1);
            var goal = new Pos(5, 1);
            StepDecision far = Next(g, new Pos(3, 1), goal, Creatures(goal), false);
            Assert.AreEqual(new Pos(4, 1), far.To);
            StepDecision near = Next(g, new Pos(4, 1), goal, Creatures(goal), false);
            Assert.AreEqual(StepKind.Step, near.Kind);
            Assert.AreEqual(goal, near.To);
        }

        [Test]
        public void CommonRule_Step1_MoverOwnCellNeverBlocksItself()
        {
            // The wild policy counts every creature, including the mover itself.
            TileGrid g = MapGrids.Room(9, 1);
            StepDecision d = Next(g, new Pos(2, 1), new Pos(6, 1), Creatures(new Pos(2, 1)), false);
            Assert.AreEqual(StepKind.Step, d.Kind);
            Assert.AreEqual(new Pos(3, 1), d.To);
        }

        [Test]
        public void CommonRule_Step4_NoPathIsNoCandidate()
        {
            TileGrid g = MapGrids.Room(9, 1);
            StepDecision d = Next(g, new Pos(1, 1), new Pos(6, 1), Creatures(new Pos(3, 1)), false);
            Assert.AreEqual(StepKind.NoCandidate, d.Kind);
            Assert.AreEqual(new Pos(1, 1), d.To);
        }

        [Test]
        public void CommonRule_Arrival_MoverOnGoal()
        {
            TileGrid g = MapGrids.Room(5, 5);
            Assert.AreEqual(StepKind.Arrived, Next(g, new Pos(3, 3), new Pos(3, 3), Creatures(), false).Kind);
        }

        [Test]
        public void CommonRule_Arrival_BlockingCreatureOnGoalAtDistanceOne()
        {
            TileGrid g = MapGrids.Room(5, 5);
            var goal = new Pos(3, 3);
            Assert.AreEqual(StepKind.Arrived, Next(g, new Pos(4, 4), goal, Creatures(goal), true).Kind);
            // Without a blocking creature, distance 1 is not arrival: step onto the goal.
            StepDecision d = Next(g, new Pos(4, 4), goal, Creatures(), false);
            Assert.AreEqual(StepKind.Step, d.Kind);
            Assert.AreEqual(goal, d.To);
        }

        [Test]
        public void CommonRule_Step2_GoalWithBlockingCreatureIsNotACandidate()
        {
            // Corridor: mover two cells away from a goal held by a creature steps next to it, never onto it.
            TileGrid g = MapGrids.Room(9, 1);
            var goal = new Pos(5, 1);
            StepDecision d = Next(g, new Pos(3, 1), goal, Creatures(goal), true);
            Assert.AreEqual(new Pos(4, 1), d.To);
        }

        [Test]
        public void F010_AC18_SameGoalConvergence_Part()
        {
            // Room(15,3); wild A (13,2), B (14,2), both investigating goal (12,2). Wild policy: every creature blocks (AD-09).
            // _Part (C-01): only the pure step choices of F-010 AC-18 (A onto G, B to (13,2), both "arrived" at time 1).
            // Missing here and owned by P06 (Ai): the turn loop — waits at times 1·2·3, state stays 살핌, both switch to 돌아다님
            // on their time-4 turn.
            TileGrid g = MapGrids.Room(15, 3);
            var goal = new Pos(12, 2);
            var a = new Pos(13, 2);
            var b = new Pos(14, 2);

            // Time 0, A first: the goal is free → A steps onto it.
            StepDecision da = Next(g, a, goal, Creatures(a, b), false);
            Assert.AreEqual(StepKind.Step, da.Kind);
            Assert.AreEqual(goal, da.To);
            a = da.To;

            // Time 0, B: A holds the goal → candidates (13,1)·(13,2)·(13,3), d² 2·1·2 → (13,2).
            StepDecision db = Next(g, b, goal, Creatures(a, b), true);
            Assert.AreEqual(StepKind.Step, db.Kind);
            Assert.AreEqual(new Pos(13, 2), db.To);
            b = db.To;

            // Time 1: A is on the goal, B is at distance 1 from the goal's blocking creature → both arrived.
            Assert.AreEqual(StepKind.Arrived, Next(g, a, goal, Creatures(a, b), false).Kind);
            Assert.AreEqual(StepKind.Arrived, Next(g, b, goal, Creatures(a, b), true).Kind);
        }
    }
}
