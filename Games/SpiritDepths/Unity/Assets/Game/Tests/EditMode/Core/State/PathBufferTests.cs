using System;
using NUnit.Framework;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.State
{
    /// <summary>
    /// SPIRITDEPTHS-024 / ARCHITECTURE §11: World owns one reusable BFS buffer (<c>World.PathBuffer</c>) that
    /// MovementRules.Approach and PlaceArrivals use instead of allocating a DistanceField per call. Behaviour must not change
    /// and the buffer is never part of the saved state / fingerprint.
    /// </summary>
    public class PathBufferTests
    {
        [Test]
        public void PathBuffer_NoFloor_Throws()
        {
            World w = StateFixtures.Blank();
            Assert.Throws<InvalidOperationException>(() => { DistanceField _ = w.PathBuffer; });
        }

        [Test]
        public void PathBuffer_MatchesGridSize_AndIsReusedOnSameSizeFloors()
        {
            World w = StateFixtures.WithRoom(5, 5);
            DistanceField first = w.PathBuffer;
            Assert.AreEqual(7, first.Width);
            Assert.AreEqual(7, first.Height);
            Assert.AreSame(first, w.PathBuffer, "second access, same floor");

            w.SetFloor(StateFixtures.Room(5, 5));
            Assert.AreSame(first, w.PathBuffer, "a new floor of the same size keeps the buffer");
        }

        [Test]
        public void PathBuffer_ReallocatedWhenGridSizeChanges()
        {
            World w = StateFixtures.WithRoom(5, 5);
            DistanceField small = w.PathBuffer;

            w.SetFloor(StateFixtures.Room(8, 4));
            DistanceField wide = w.PathBuffer;
            Assert.AreNotSame(small, wide);
            Assert.AreEqual(10, wide.Width);
            Assert.AreEqual(6, wide.Height);
            Assert.AreSame(wide, w.PathBuffer);

            w.SetFloor(StateFixtures.Room(8, 5)); // same width, different height
            Assert.AreNotSame(wide, w.PathBuffer);
            Assert.AreEqual(10, w.PathBuffer.Width);
            Assert.AreEqual(7, w.PathBuffer.Height);
        }

        [Test]
        public void Approach_UsesTheWorldBuffer_SameInstanceAcrossCalls()
        {
            World w = StateFixtures.WithRoom(6, 6);
            Creature hero = StateFixtures.Put(w, "sparknut", 1, Side.Hero, 1, 1);
            DistanceField buffer = w.PathBuffer;
            Assert.AreEqual(DistanceField.Unreachable, buffer[new Pos(5, 5)], "fresh buffer");

            StepDecision d1 = MovementRules.Approach(w, hero, new Pos(5, 5), MovePolicy.ForWild(w, hero));
            Assert.AreEqual(StepKind.Step, d1.Kind);
            Assert.AreSame(buffer, w.PathBuffer);
            Assert.AreEqual(0, buffer[new Pos(5, 5)], "Approach computed into the world buffer (goal = 0)");
            Assert.AreEqual(4, buffer[hero.Pos]);

            StepDecision d2 = MovementRules.Approach(w, hero, new Pos(6, 1), MovePolicy.ForWild(w, hero));
            Assert.AreEqual(StepKind.Step, d2.Kind);
            Assert.AreSame(buffer, w.PathBuffer);
            Assert.AreEqual(0, buffer[new Pos(6, 1)], "second call overwrote the same buffer");
        }

        [Test]
        public void PlaceArrivals_UsesTheWorldBuffer()
        {
            World w = StateFixtures.WithRoom(5, 5);
            StateFixtures.Put(w, "sparknut", 1, Side.Hero, 5, 5);
            Creature ally = StateFixtures.Put(w, "clodpup", 1, Side.Ally, 4, 5);
            w.Floor.Arrival = new Pos(1, 1);
            DistanceField buffer = w.PathBuffer;

            MovementRules.PlaceArrivals(w);

            Assert.AreSame(buffer, w.PathBuffer);
            Assert.AreEqual(0, buffer[new Pos(1, 1)], "walking distances from the entrance were computed into the world buffer");
            Assert.AreEqual(4, buffer[new Pos(5, 5)]);
            Assert.AreEqual(new Pos(1, 1), w.Hero.Pos);
            Assert.AreEqual(1, Pos.DistSq(ally.Pos, new Pos(1, 1)), "ally next to the entrance (walk 1, d² 1)");
        }

        [Test]
        public void Approach_ResultsIdenticalToAFreshDistanceField_AcrossSizeChanges()
        {
            World w = StateFixtures.Blank();
            int compared = 0;
            foreach (FloorState floor in new[] { Maze(7, 6), Maze(7, 6), Maze(9, 5), Maze(7, 6) })
            {
                w.SetFloor(floor);
                compared += CompareAllPairs(w);
            }
            Assert.Greater(compared, 1000, "enough mover/goal pairs were compared");
        }

        [Test]
        public void Fingerprint_UnaffectedByBufferUse()
        {
            World used = ArrivalWorld();
            World unused = ArrivalWorld();
            string before = WorldJson.Encode(used);

            DistanceField _ = used.PathBuffer;
            Creature hero = used.Hero;
            for (int i = 0; i < 5; i++) MovementRules.Approach(used, hero, new Pos(5, 5 - i), MovePolicy.ForWild(used, hero));
            Assert.AreEqual(before, WorldJson.Encode(used), "computing into the buffer changes no saved state");
            Assert.AreEqual(WorldJson.Encode(unused), WorldJson.Encode(used));

            MovementRules.PlaceArrivals(used);
            MovementRules.PlaceArrivals(unused);
            string fp = WorldJson.Encode(used);
            Assert.AreEqual(WorldJson.Encode(unused), fp, "a pre-warmed buffer does not change placement results");
            StringAssert.DoesNotContain("pathBuffer", fp);
            StringAssert.DoesNotContain("PathBuffer", fp);
        }

        // ---- helpers ----

        private static World ArrivalWorld()
        {
            World w = StateFixtures.WithRoom(5, 5);
            StateFixtures.Put(w, "sparknut", 1, Side.Hero, 3, 3);
            StateFixtures.Put(w, "clodpup", 1, Side.Ally, 4, 4);
            StateFixtures.Put(w, "frostcap", 1, Side.Ally, 4, 5);
            w.Floor.Arrival = new Pos(1, 1);
            return w;
        }

        /// <summary>Room with a few interior walls and a hidden secret door so that paths bend.</summary>
        private static FloorState Maze(int w, int h)
        {
            FloorState f = StateFixtures.Room(w, h);
            TileGrid g = f.Grid;
            for (int y = 1; y < h; y++) g.SetTile(new Pos(3, y), Tile.Wall);
            g.SetTile(new Pos(3, 2), Tile.SecretDoor);
            for (int x = 4; x < w; x++) g.SetTile(new Pos(x, 3), Tile.Wall);
            return f;
        }

        /// <summary>Every mover cell × every goal cell (blockers placed): Approach == StepPlanner with a fresh field.</summary>
        private static int CompareAllPairs(World w)
        {
            TileGrid g = w.Floor.Grid;
            // Remove the creatures of the previous floor and place a mover plus two wild blockers.
            while (w.Creatures.Count > 0) w.RemoveCreature(w.Creatures[0], RemovalReason.Released);
            Creature mover = StateFixtures.Put(w, "sparknut", 1, Side.Wild, 1, 1);
            StateFixtures.Put(w, "clodpup", 1, Side.Wild, 2, 2);
            StateFixtures.Put(w, "frostcap", 1, Side.Wild, g.Width - 2, g.Height - 2);
            Func<Pos, bool> policy = MovePolicy.ForWild(w, mover);
            int n = 0;
            for (int my = 0; my < g.Height; my++)
            {
                for (int mx = 0; mx < g.Width; mx++)
                {
                    var from = new Pos(mx, my);
                    if (!Tiles.Passable(g[from])) continue;
                    Creature there = w.CreatureAt(from);
                    if (there != null && there != mover) continue;
                    mover.Pos = from;
                    for (int gy = -1; gy <= g.Height; gy++)
                    {
                        for (int gx = -1; gx <= g.Width; gx++)
                        {
                            var goal = new Pos(gx, gy);
                            Creature onGoal = g.InBounds(goal) ? w.CreatureAt(goal) : null;
                            bool goalBlocked = onGoal != null && onGoal != mover && policy(goal);
                            StepDecision expected = StepPlanner.Next(g, from, goal, policy, goalBlocked, new DistanceField(g.Width, g.Height));
                            StepDecision actual = MovementRules.Approach(w, mover, goal, policy);
                            Assert.AreEqual(expected.Kind, actual.Kind, "kind " + from + "->" + goal);
                            Assert.AreEqual(expected.Dir, actual.Dir, "dir " + from + "->" + goal);
                            Assert.AreEqual(expected.To, actual.To, "to " + from + "->" + goal);
                            n++;
                        }
                    }
                }
            }
            return n;
        }
    }
}
