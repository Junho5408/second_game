using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Ai
{
    /// <summary>R-017 edges added by review 008 round 1 (B-1, T-1, T-3, T-5, T-8).</summary>
    public sealed class WildBrainEdgeTests
    {
        // ---- B-1: icebound is not "후보 없음" (AD-08) ----

        [Test]
        public void AD08_IceboundInvestigatorWaitsWithoutCountingUntilItCanMove()
        {
            var b = AiFixtures.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec inv = b.Put("clodpup", 1, Side.Wild, 19, 1).Investigating(14, 1).Status("icebound", 3);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, inv);

            AiFixtures.Waits(s, 3); // t0..t2: frozen → waits, neither arrived nor "no candidate"
            Assert.AreEqual(new Pos(19, 1), c.Pos);
            Assert.AreEqual(0, c.InvestigateWaits);
            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            Assert.AreEqual(new Pos(14, 1), c.AiGoal);
            Assert.AreEqual(AiFixtures.T(3), c.NextTime, "one wait per turn");

            s.Submit(Command.Wait()); // t3: icebound ended at the t3 events → one step
            Assert.AreEqual(new Pos(18, 1), c.Pos);
        }

        [Test]
        public void AD08_IceboundWandererKeepsItsGoalAndDrawsNothing()
        {
            var b = AiFixtures.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wan = b.Put("clodpup", 1, Side.Wild, 19, 1).Wandering(15, 1).Status("icebound", 4);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, wan);
            ulong state = s.World.Progress.Core.State;

            AiFixtures.Waits(s, 3);

            Assert.AreEqual(new Pos(19, 1), c.Pos);
            Assert.AreEqual(new Pos(15, 1), c.AiGoal, "goal kept");
            Assert.AreEqual(state, s.World.Progress.Core.State, "no wander-goal draw while frozen");
            Assert.AreEqual(AiFixtures.T(3), c.NextTime, "one wait per turn");
        }

        [Test]
        public void R017_IceboundFleeingWildCannotStepAway_AttacksTheAdjacentPartyMember()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 1);
            PutSpec hero = b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 2, 1).Ai(WildAiState.Fleeing).Status("scared", 5).Status("icebound", 3).Moves();
            b.Roll(1, 100);
            GameSession s = b.Build();

            StepResult r = s.Submit(Command.Wait());

            Assert.AreEqual(new Pos(2, 1), AiFixtures.C(s, pup).Pos);
            List<AttackResolvedEvent> attacks = AiFixtures.Events<AttackResolvedEvent>(r.Events);
            Assert.AreEqual(1, attacks.Count);
            Assert.AreEqual(hero.Id, attacks[0].TargetId);
        }

        // ---- T-1: 마지막 본 칸 is where it last saw its target ----

        [Test]
        public void F010_AC04_HunterLosesTheHeroItSaw_InvestigatesWhereItLastSawItThenWandersAfterThreeWaits()
        {
            var b = AiFixtures.Builder();
            b.Room(30, 1);
            b.Hero("sparknut", 1, 12, 1);
            // The builder's last seen (30,1) is never the answer; icebound 2 keeps it in place for its t0 and t1 turns.
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 20, 1).Hunting(30, 1).Moves().Status("icebound", 2);
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, pup);

            s.Submit(Command.Wait()); // t0: d² 64 → sees the hero at (12,1)
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(new Pos(12, 1), c.LastSeen);

            s.Submit(Command.Move(Dir.W)); // hero (11,1): d² 81 → lost at its t1 turn
            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            Assert.AreEqual(new Pos(12, 1), c.AiGoal, "goal = the cell where it last saw the hero");
            Assert.AreEqual(0, c.InvestigateWaits);

            s.Testing.Repeat(Command.Move(Dir.W), 8); // hero walks to (3,1); 9+ away at every wild turn start
            Assert.AreEqual(new Pos(3, 1), s.World.Hero.Pos);
            Assert.AreEqual(new Pos(12, 1), c.Pos, "one step per turn toward the goal (t2..t9)");
            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            Assert.AreEqual(0, c.InvestigateWaits);

            AiFixtures.Waits(s, 3); // t10..t12: arrived → three waits
            Assert.AreEqual(3, c.InvestigateWaits);
            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            s.Submit(Command.Wait()); // t13: 돌아다님
            Assert.AreEqual(WildAiState.Wandering, c.Ai);
        }

        [Test]
        public void R017_LastSeenFollowsTheTargetEveryHuntingTurn()
        {
            var b = AiFixtures.Builder();
            b.Room(15, 3);
            b.Hero("sparknut", 1, 1, 2);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 9, 2).Hunting(15, 3).Moves();
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, pup);

            s.Submit(Command.Wait()); // its t0 turn sees (1,2)
            Assert.AreEqual(new Pos(1, 2), c.LastSeen);
            s.Submit(Command.Move(Dir.S)); // hero (1,3); its t1 turn sees it there
            Assert.AreEqual(new Pos(1, 3), c.LastSeen);
            s.Submit(Command.Move(Dir.N)); // (1,2)
            Assert.AreEqual(new Pos(1, 2), c.LastSeen);
        }

        // ---- T-3: the wander goal draw ----

        [Test]
        public void R017_WanderGoalIsAUniformDrawOverTheReachableFloorCellsInYXOrder()
        {
            var b = AiFixtures.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wan = b.Put("clodpup", 1, Side.Wild, 15, 1).Ai(WildAiState.Wandering); // no goal, sees nobody (d² 196)
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, wan);
            Pcg32 copy = s.World.Progress.Core.Clone();
            // Floor cells (1,1)..(20,1) without its own (15,1): 19 cells in (y, x) order (the hero's cell counts — walking distance).
            int k = copy.NextBelow(19);
            var cells = new List<Pos>();
            for (int x = 1; x <= 20; x++)
            {
                if (x != 15) cells.Add(new Pos(x, 1));
            }

            s.Submit(Command.Wait());

            Assert.AreEqual(cells[k], c.AiGoal);
            Assert.AreEqual(copy.State, s.World.Progress.Core.State, "exactly one Below(19)");
        }

        // ---- T-5: 도망 tie-break d² before direction order ----

        [Test]
        public void R017_FleeingPrefersTheLargerSquaredDistanceAmongEqualDistances()
        {
            var b = AiFixtures.Builder();
            b.Room(9, 9);
            b.Hero("sparknut", 1, 4, 6);
            // Wild at (5,5), NE of the hero (distance 1). Distance-2 cells: N (5,4) d² 5, NE (6,4) d² 8, E (6,5) d² 5, SE (6,6) d² 4.
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 5, 5).Ai(WildAiState.Fleeing).Status("scared", 5).Moves();
            GameSession s = b.Build();

            s.Submit(Command.Wait());

            Assert.AreEqual(new Pos(6, 4), AiFixtures.C(s, pup).Pos);
        }

        // ---- T-8 ----

        [Test]
        public void R017_SeeingAPartyMemberRestartsTheInvestigateCount()
        {
            var b = AiFixtures.Builder();
            b.Room(20, 1);
            b.Hero("sparknut", 1, 3, 1); // d² 81 from (12,1): not seen
            b.Put("clodpup", 1, Side.Wild, 11, 1).Ai(WildAiState.Sleeping).Next(100); // blocks the 1-cell corridor
            PutSpec inv = b.Put("clodpup", 1, Side.Wild, 12, 1).Investigating(4, 1).Moves();
            GameSession s = b.Build();
            Creature c = AiFixtures.C(s, inv);

            AiFixtures.Waits(s, 2); // t0, t1: no candidate → counted (AD-08)
            Assert.AreEqual(2, c.InvestigateWaits);

            s.Submit(Command.Move(Dir.E)); // hero (4,1): d² 64 → seen at its t2 turn → 쫓음, count restarts
            Assert.AreEqual(WildAiState.Hunting, c.Ai);
            Assert.AreEqual(new Pos(4, 1), c.LastSeen);
            Assert.AreEqual(0, c.InvestigateWaits);

            s.Submit(Command.Move(Dir.W)); // lost again: 살핌 with the same goal (4,1) → counts from 0
            Assert.AreEqual(WildAiState.Investigating, c.Ai);
            Assert.AreEqual(new Pos(4, 1), c.AiGoal);
            Assert.AreEqual(1, c.InvestigateWaits);
            AiFixtures.Waits(s, 2);
            Assert.AreEqual(WildAiState.Investigating, c.Ai, "three fresh waits are needed");
            Assert.AreEqual(3, c.InvestigateWaits);
        }

        // ---- review 033 W-2: the wander-goal fallback for a wild on an impassable cell (PickWanderGoalByScan) ----

        /// <summary>
        /// A wandering wild without a goal standing on a wall or a hidden secret door (only a broken save could do that; the
        /// terrain is set after Build): the walking-component snapshot has no answer for an impassable cell, so the goal comes
        /// from the plain BFS + (y, x) scan — the k-th floor-like cell (not its own) with a finite walking distance from its cell,
        /// k = one Progress <c>Below(count)</c>. Expected values are computed here independently (own BFS, cloned Pcg32).
        /// Room(15,5) split by a full wall column x = 7; hero (1,1) on the far side (unseen); wild clodpup (11,3).
        /// </summary>
        [TestCase(Tile.Wall)]
        [TestCase(Tile.SecretDoor)]
        public void W2_AWildOnAnImpassableCellPicksItsWanderGoalByTheScan(Tile under)
        {
            var b = AiFixtures.Builder();
            b.Room(15, 5).Wall((7, 1), (7, 2), (7, 3), (7, 4), (7, 5));
            b.Hero("sparknut", 1, 1, 1);
            PutSpec wan = b.Put("clodpup", 1, Side.Wild, 11, 3).Ai(WildAiState.Wandering);
            GameSession s = b.Build();
            World w = s.World;
            Creature c = AiFixtures.C(s, wan);
            var start = new Pos(11, 3);
            w.Floor.Grid.SetTile(start, under);
            Assert.IsNull(c.AiGoal, "precondition: no goal yet");

            List<Pos> candidates = WanderCandidates(w.Floor.Grid, start);
            Assert.AreEqual(8 * 5 - 1, candidates.Count, "x = 8..15, y = 1..5 without its own cell");
            Pcg32 rng = w.Progress.Core.Clone();
            Pos expected = candidates[rng.NextBelow(candidates.Count)];

            s.Submit(Command.Wait()); // the wild's time-0 turn: pick a goal, step toward it

            Assert.AreEqual(expected, c.AiGoal);
            Assert.AreEqual(rng.State, w.Progress.Core.State, "exactly one Below(count) draw");
            Assert.AreNotEqual(start, c.Pos, "it stepped off toward the goal");
        }

        /// <summary>R-017 돌아다님 candidates computed by the test: 8-direction walk from <paramref name="from"/> (the start may be
        /// impassable), impassable cells block; floor-like cells other than the start, (y, x) order.</summary>
        private static List<Pos> WanderCandidates(SpiritDepths.Core.Map.TileGrid g, Pos from)
        {
            var seen = new bool[g.Width, g.Height];
            var queue = new Queue<Pos>();
            seen[from.X, from.Y] = true;
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                Pos p = queue.Dequeue();
                foreach (Dir d in Dirs.All)
                {
                    Pos n = p.Step(d);
                    if (!g.InBounds(n) || seen[n.X, n.Y] || !Tiles.Passable(g[n])) continue;
                    seen[n.X, n.Y] = true;
                    queue.Enqueue(n);
                }
            }
            var list = new List<Pos>();
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (p != from && seen[x, y] && Tiles.IsFloorLike(g[p])) list.Add(p);
                }
            }
            return list;
        }
    }
}
