using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.State
{
    /// <summary>
    /// SPIRITDEPTHS-027: <see cref="World.CreatureAt"/> answers from a per-cell index. It must always equal the linear
    /// definition "lowest-Id creature of <see cref="World.Creatures"/> whose Pos is p" — through add, remove, every Pos write
    /// (step, swap, teleport, placement, ScenarioBuilder/test hooks), SetSide, RestoreParty and SetFloor (including creatures
    /// still holding the previous floor's coordinates) — and it is not part of the saved state / fingerprint.
    /// </summary>
    public class CreatureIndexTests
    {
        private static readonly string[] Species = { "sparknut", "clodpup" };

        /// <summary>The definition the index must reproduce.</summary>
        private static Creature Linear(World w, Pos p)
        {
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Pos == p) return all[i];
            }
            return null;
        }

        /// <summary>Every cell of the current grid plus a ring of outside positions; returns the first mismatch or null.</summary>
        private static string Mismatch(World w)
        {
            int width = w.Floor != null ? w.Floor.Grid.Width : 12;
            int height = w.Floor != null ? w.Floor.Grid.Height : 12;
            for (int y = -2; y < height + 2; y++)
            {
                for (int x = -2; x < width + 2; x++)
                {
                    var p = new Pos(x, y);
                    Creature want = Linear(w, p);
                    Creature got = w.CreatureAt(p);
                    if (want != got) return "at " + p + ": index #" + (got?.Id ?? 0) + ", linear #" + (want?.Id ?? 0);
                }
            }
            // Creatures standing far outside the grid (previous floor's coordinates) must be found as well.
            foreach (Creature c in w.Creatures)
            {
                if (w.CreatureAt(c.Pos) != Linear(w, c.Pos)) return "creature #" + c.Id + " at " + c.Pos;
            }
            return null;
        }

        private static void AssertConsistent(World w, string tag)
        {
            string m = Mismatch(w);
            Assert.IsNull(m, tag + ": " + m);
        }

        /// <summary>The O(1) path is really taken (review 027 W-01): the index is built for the current floor and every
        /// query of a cell of the current grid is answered from it (the consistency checks alone cannot tell, because the
        /// fallback is the very linear scan they compare against).</summary>
        private static void AssertIndexUsed(World w, string tag)
        {
            Assert.IsTrue(w.CreatureIndexActiveForTests, tag + ": index built for the current floor");
            TileGrid g = w.Floor.Grid;
            int before = w.CreatureIndexHitsForTests;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++) w.CreatureAt(new Pos(x, y));
            }
            Assert.AreEqual(g.Width * g.Height, unchecked(w.CreatureIndexHitsForTests - before), tag + ": in-grid queries answered by the index");
            int outside = w.CreatureIndexHitsForTests;
            w.CreatureAt(new Pos(-1, 0));
            w.CreatureAt(new Pos(g.Width, g.Height));
            Assert.AreEqual(outside, w.CreatureIndexHitsForTests, tag + ": positions outside the grid use the list scan");
        }

        [Test]
        public void Index_IsUsed_AfterEveryWayAFloorIsSet()
        {
            World room = StateFixtures.WithRoom(10, 8);
            StateFixtures.Put(room, "sparknut", 5, Side.Hero, 2, 2);
            AssertIndexUsed(room, "StateFixtures.WithRoom");
            room.SetFloor(StateFixtures.Room(5, 4));
            AssertIndexUsed(room, "SetFloor, smaller grid");
            room.SetFloor(StateFixtures.Room(14, 11));
            AssertIndexUsed(room, "SetFloor, larger grid");

            World noFloor = StateFixtures.Blank();
            Assert.IsFalse(noFloor.CreatureIndexActiveForTests, "no floor, no index");

            var b = new ScenarioBuilder(TestContent.Db);
            b.Room(12, 8);
            b.Hero("sparknut", 5, 2, 2);
            b.Put("clodpup", 3, Side.Wild, 9, 6);
            AssertIndexUsed(b.Build().World, "ScenarioBuilder.Build");

            GameSession s = ScenarioBuilder.FromNewRun(TestContent.Db, 11, "sparknut", 1).Build();
            AssertIndexUsed(s.World, "new run (generated floor 1)");
            FloorTransition.Descend(s.World);
            s.World.TakeEvents();
            Assert.AreEqual(2, s.World.Floor.Number);
            AssertIndexUsed(s.World, "FloorTransition.Descend");
            AssertIndexUsed(ScenarioBuilder.FromNewRun(TestContent.Db, 5, "sparknut", 3).BuildWithoutStart().World, "new run at floor 3");
        }

        [Test]
        public void RandomOperations_10000_IndexEqualsLinearScan()
        {
            World w = StateFixtures.WithRoom(10, 8); // 12×10 grid
            var rng = Pcg32.Seed(27, 0x1D);
            int hero = 0;
            int multi = 0;
            int outside = 0;
            for (int op = 0; op < 10000; op++)
            {
                IReadOnlyList<Creature> all = w.Creatures;
                int kind = rng.NextBelow(all.Count == 0 ? 1 : 10);
                Pos anywhere = RandomPos(w, rng);
                switch (kind)
                {
                    case 0: // add (cells may already be occupied: the World API does not forbid it)
                    case 1:
                        if (all.Count < 40)
                        {
                            Side side = rng.NextBelow(3) == 0 ? Side.Ally : Side.Wild;
                            if (w.Hero == null && rng.NextBelow(4) == 0) side = Side.Hero;
                            Creature c = w.AddCreature(new CreatureInit(Species[rng.NextBelow(2)], 3, side, anywhere, GameTime.Zero));
                            if (c.Side == Side.Hero) hero++;
                        }
                        break;
                    case 2: // remove
                        w.RemoveCreature(all[rng.NextBelow(all.Count)], RemovalReason.Released);
                        break;
                    case 3: // plain Pos write (step / teleport / placement / ScenarioBuilder.MoveCreature)
                    case 4:
                        all[rng.NextBelow(all.Count)].Pos = anywhere;
                        break;
                    case 5: // swap: both briefly share a cell (lowest Id must win), then the second one moves
                    {
                        Creature a = all[rng.NextBelow(all.Count)];
                        Creature b = all[rng.NextBelow(all.Count)];
                        Pos pa = a.Pos;
                        Pos pb = b.Pos;
                        a.Pos = pb;
                        if (rng.NextBelow(2) == 0) AssertConsistent(w, "mid-swap op " + op);
                        b.Pos = pa;
                        break;
                    }
                    case 6: // side change (recruit / release / a new hero)
                    {
                        Creature c = all[rng.NextBelow(all.Count)];
                        Side side = (Side)rng.NextBelow(3);
                        if (side == Side.Hero && w.Hero != null && w.Hero != c) side = Side.Ally;
                        w.SetSide(c, side);
                        break;
                    }
                    case 7: // save decoder party restore (recruit order reversed)
                    {
                        var allies = new List<int>();
                        foreach (Creature c in all) if (c.Side == Side.Ally) allies.Insert(0, c.Id);
                        w.RestoreParty(w.Hero?.Id ?? 0, allies);
                        break;
                    }
                    case 8: // floor change: same size, smaller or larger grid (creatures keep their coordinates)
                        if (rng.NextBelow(8) == 0)
                        {
                            int size = rng.NextBelow(3);
                            w.SetFloor(size == 0 ? StateFixtures.Room(10, 8) : size == 1 ? StateFixtures.Room(5, 4) : StateFixtures.Room(14, 11));
                        }
                        break;
                    default: // a "real" step: a neighbouring cell
                    {
                        Creature c = all[rng.NextBelow(all.Count)];
                        c.Pos = c.Pos.Step(Dirs.All[rng.NextBelow(8)]);
                        break;
                    }
                }
                foreach (Creature c in w.Creatures)
                {
                    if (w.Floor == null || !w.Floor.Grid.InBounds(c.Pos)) outside++;
                    else if (Linear(w, c.Pos) != c) multi++;
                }
                AssertConsistent(w, "op " + op + " kind " + kind);
            }
            // The run must really have exercised the special cases.
            AssertIndexUsed(w, "after the random operations");
            Assert.Greater(hero, 0, "a hero was added");
            Assert.Greater(multi, 0, "cells shared by two creatures");
            Assert.Greater(outside, 0, "creatures outside the grid");
        }

        private static Pos RandomPos(World w, Pcg32 rng)
        {
            TileGrid g = w.Floor.Grid;
            // Mostly inside, sometimes on the border or just outside the current grid.
            return new Pos(rng.NextBelow(g.Width + 4) - 2, rng.NextBelow(g.Height + 4) - 2);
        }

        [Test]
        public void NoFloor_UsesTheCreatureList()
        {
            World w = StateFixtures.Blank();
            Creature a = StateFixtures.Put(w, "clodpup", 2, Side.Wild, 3, 3);
            Assert.AreSame(a, w.CreatureAt(new Pos(3, 3)));
            a.Pos = new Pos(4, 4);
            Assert.IsNull(w.CreatureAt(new Pos(3, 3)));
            Assert.AreSame(a, w.CreatureAt(new Pos(4, 4)));
            w.SetFloor(StateFixtures.Room(5, 5));
            Assert.AreSame(a, w.CreatureAt(new Pos(4, 4)), "SetFloor indexes the creatures already there");
        }

        [Test]
        public void SharedCell_LowestIdWins_ThenTheOtherOneAfterItLeaves()
        {
            World w = StateFixtures.WithRoom(6, 6);
            Creature a = StateFixtures.Put(w, "clodpup", 2, Side.Wild, 2, 2);
            Creature b = StateFixtures.Put(w, "clodpup", 2, Side.Wild, 3, 2);
            b.Pos = new Pos(2, 2); // b (higher Id) joins a
            Assert.AreSame(a, w.CreatureAt(new Pos(2, 2)));
            a.Pos = new Pos(3, 2); // a leaves: b is the one left
            Assert.AreSame(b, w.CreatureAt(new Pos(2, 2)));
            Assert.AreSame(a, w.CreatureAt(new Pos(3, 2)));
            a.Pos = new Pos(2, 2); // a joins b: a has the lower Id
            Assert.AreSame(a, w.CreatureAt(new Pos(2, 2)));
            w.RemoveCreature(a, RemovalReason.Fainted);
            Assert.AreSame(b, w.CreatureAt(new Pos(2, 2)));
            Assert.IsNull(w.CreatureAt(new Pos(3, 2)));
        }

        [Test]
        public void SwapOfHeroAndAlly_KeepsTheIndex()
        {
            World w = StateFixtures.WithRoom(6, 6);
            Creature hero = StateFixtures.Put(w, "sparknut", 5, Side.Hero, 2, 2);
            Creature ally = StateFixtures.Put(w, "clodpup", 5, Side.Ally, 3, 2);
            MovementRules.Swap(w, hero, ally);
            Assert.AreSame(hero, w.CreatureAt(new Pos(3, 2)));
            Assert.AreSame(ally, w.CreatureAt(new Pos(2, 2)));
            AssertConsistent(w, "after swap");
        }

        [Test]
        public void RemovedCreature_PosWrite_DoesNotTouchTheIndex()
        {
            World w = StateFixtures.WithRoom(6, 6);
            Creature a = StateFixtures.Put(w, "clodpup", 2, Side.Wild, 2, 2);
            Creature b = StateFixtures.Put(w, "clodpup", 2, Side.Wild, 4, 4);
            w.RemoveCreature(a, RemovalReason.Fainted);
            a.Pos = new Pos(4, 4); // a stale reference is written after removal
            Assert.AreSame(b, w.CreatureAt(new Pos(4, 4)));
            Assert.IsNull(w.CreatureAt(new Pos(2, 2)));
            AssertConsistent(w, "stale write");
        }

        /// <summary>Review 027 W-04: a removed creature's Id is reused by a new creature; writing the old object's Pos must
        /// not touch the index (the hook checks the object, not only the Id).</summary>
        [Test]
        public void RemovedCreature_IdReused_StalePosWrite_DoesNotTouchTheIndex()
        {
            World w = StateFixtures.WithRoom(6, 6);
            Creature b = StateFixtures.Put(w, "clodpup", 2, Side.Wild, 4, 4);
            Creature a = StateFixtures.Put(w, "clodpup", 2, Side.Wild, 2, 2);
            int reused = a.Id;
            w.RemoveCreature(a, RemovalReason.Fainted);
            w.SetNextCreatureId(reused);
            Creature c = StateFixtures.Put(w, "sparknut", 2, Side.Wild, 1, 1);
            Assert.AreEqual(reused, c.Id, "the new creature reuses the removed one's Id");
            Assert.AreNotSame(a, c);

            a.Pos = new Pos(4, 4); // stale reference: from (2,2) to b's cell
            a.Pos = new Pos(1, 1); // onto the new creature's cell
            a.Pos = new Pos(5, 5); // and onto an empty cell
            Assert.AreSame(b, w.CreatureAt(new Pos(4, 4)));
            Assert.AreSame(c, w.CreatureAt(new Pos(1, 1)));
            Assert.IsNull(w.CreatureAt(new Pos(2, 2)));
            Assert.IsNull(w.CreatureAt(new Pos(5, 5)), "the removed creature is not found on its new cell");
            AssertConsistent(w, "stale write after Id reuse");

            c.Pos = new Pos(3, 3); // the listed creature still moves normally
            Assert.IsNull(w.CreatureAt(new Pos(1, 1)));
            Assert.AreSame(c, w.CreatureAt(new Pos(3, 3)));
            AssertConsistent(w, "listed creature moved");
            AssertIndexUsed(w, "after the stale writes");
        }

        [Test]
        public void FloorChange_AlliesKeepOldCoordinatesUntilPlaced()
        {
            World w = StateFixtures.WithRoom(20, 12);
            Creature hero = StateFixtures.Put(w, "sparknut", 5, Side.Hero, 18, 10);
            Creature ally = StateFixtures.Put(w, "clodpup", 5, Side.Ally, 19, 11);
            FloorState small = StateFixtures.Room(5, 5);
            small.Arrival = new Pos(2, 2);
            w.SetFloor(small);
            Assert.AreSame(ally, w.CreatureAt(new Pos(19, 11)), "outside the new grid: found by the list scan");
            AssertConsistent(w, "before placement");
            MovementRules.PlaceArrivals(w);
            Assert.AreSame(hero, w.CreatureAt(new Pos(2, 2)));
            Assert.AreSame(ally, w.CreatureAt(ally.Pos));
            Assert.IsNull(w.CreatureAt(new Pos(19, 11)));
            AssertConsistent(w, "after placement");
        }

        /// <summary>The index is derived data: WorldJson has no field for it, and two worlds reaching the same state by
        /// different move histories (one with a shared cell on the way) encode identically. (The index itself is a function
        /// of the current positions, so this does not prove more than "no index data in the save".)</summary>
        [Test]
        public void WorldJson_HasNoIndexData_SameStateByDifferentHistoriesEncodesEqually()
        {
            World direct = StateFixtures.WithRoom(8, 8);
            StateFixtures.Put(direct, "sparknut", 5, Side.Hero, 2, 2);
            StateFixtures.Put(direct, "clodpup", 3, Side.Wild, 5, 5);

            World moved = StateFixtures.WithRoom(8, 8);
            Creature h = StateFixtures.Put(moved, "sparknut", 5, Side.Hero, 7, 7);
            Creature c = StateFixtures.Put(moved, "clodpup", 3, Side.Wild, 1, 1);
            c.Pos = new Pos(7, 7); // shares the hero's cell for a moment
            h.Pos = new Pos(2, 2);
            c.Pos = new Pos(5, 5);

            string a = WorldJson.Encode(direct);
            string b = WorldJson.Encode(moved);
            Assert.AreEqual(a, b);
            StringAssert.DoesNotContain("index", a.ToLowerInvariant());
        }

        [Test]
        public void ScenarioBuilderAndTestHooks_KeepTheIndex()
        {
            var b = new ScenarioBuilder(TestContent.Db);
            b.Room(12, 8);
            b.Hero("sparknut", 5, 2, 2);
            b.Put("clodpup", 3, Side.Wild, 9, 6);
            GameSession s = b.Build();
            AssertConsistent(s.World, "built");
            s.Testing.Spawn("clodpup", 3, Side.Ally, 3, 2);
            AssertConsistent(s.World, "spawned");
            s.Testing.Remove(2);
            AssertConsistent(s.World, "removed");
            Assert.IsNull(s.World.CreatureAt(new Pos(9, 6)));

            // ScenarioBuilder.MoveHero writes Pos on an existing world (ApplyMoves) before Start.
            World probe = ScenarioBuilder.FromNewRun(TestContent.Db, 5, "sparknut", 2).BuildWithoutStart().World;
            Pos heroAt = probe.Hero.Pos;
            Pos target = FreeAround(probe, heroAt);
            Assert.AreNotEqual(heroAt, target, "the arrival cell has a free neighbour");
            ScenarioBuilder again = ScenarioBuilder.FromNewRun(TestContent.Db, 5, "sparknut", 2);
            again.MoveHero(target.X, target.Y);
            World moved = again.BuildWithoutStart().World;
            Assert.AreSame(moved.Hero, moved.CreatureAt(target));
            Assert.AreNotSame(moved.Hero, moved.CreatureAt(heroAt));
            AssertConsistent(moved, "MoveHero");
        }

        /// <summary>A real session: random hero commands with allies, then descents (wilds removed, new floor, R-019
        /// placement). The index equals the linear scan after every step.</summary>
        [Test]
        public void RealSession_RandomCommandsAndDescents_KeepTheIndex()
        {
            GameSession s = ScenarioBuilder.FromNewRun(TestContent.Db, 11, "sparknut", 1).Build();
            World w = s.World;
            for (int i = 0; i < 2; i++)
            {
                Pos n = FreeAround(w, w.Hero.Pos);
                if (n != w.Hero.Pos) s.Testing.Spawn("clodpup", 5, Side.Ally, n.X, n.Y);
            }
            var rng = Pcg32.Seed(99, 3);
            for (int step = 0; step < 400 && s.State == SessionState.AwaitingCommand; step++)
            {
                if (step % 100 == 99 && w.Floor.Number < 4)
                {
                    FloorTransition.Descend(w);
                    w.TakeEvents();
                }
                else
                {
                    s.Submit(rng.NextBelow(4) == 0 ? Command.Wait() : Command.Move(Dirs.All[rng.NextBelow(8)]));
                }
                AssertConsistent(w, "step " + step);
            }
            Assert.Greater(w.Floor.Number, 1, "at least one descent happened");
            AssertIndexUsed(w, "after the session");
        }

        private static Pos FreeAround(World w, Pos p)
        {
            for (int i = 0; i < 8; i++)
            {
                Pos n = p.Step(Dirs.All[i]);
                if (w.Floor.Grid.InBounds(n) && Tiles.IsFloorLike(w.Floor.Grid[n]) && Linear(w, n) == null && w.Floor.TrapAt(n) == null) return n;
            }
            return p;
        }
    }
}
