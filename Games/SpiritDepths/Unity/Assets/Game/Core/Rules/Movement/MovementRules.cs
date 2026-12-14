using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Movement
{
    /// <summary>
    /// Grid movement (R-003), entering a cell (doors, grass, water, vision, movement listeners — IC-09b, AD-26) and arrival
    /// placement (R-019). Named MovementRules, not Movement: the namespace is Rules.Movement (AD-20).
    /// <para>Entering a cell (Step / Swap / Teleport): position change (CreatureMoved) → doors (the entered door opens,
    /// the left door closes when nobody stands on it) → tall grass becomes short grass → short grass (no effect) →
    /// shallow water removes burn → party vision/memory update (VisionChanged) → <see cref="RuleSet.MovementListeners"/>
    /// in Order. After every listener the loop stops unless the creature is still alive, still on <c>to</c> and the run
    /// has not ended (AD-26). A teleport inside a listener runs the whole entering sequence again at its arrival cell.</para>
    /// </summary>
    public static class MovementRules
    {
        /// <summary>Status that forbids Move (R-003/R-009 icebound).</summary>
        private const string IceboundId = "icebound";

        /// <summary>Status removed by shallow water (R-003).</summary>
        private const string BurnId = "burn";

        /// <summary>The creature is icebound (R-003/R-009 — it may not step, a basic attack is still allowed).</summary>
        public static bool IsIcebound(Creature c) => c != null && c.HasStatus(IceboundId);

        /// <summary>
        /// R-003 checks for the hero's Move(d): outside / wall / hidden secret door → Blocked; a wild there → None (basic
        /// attack is allowed even when icebound); hero icebound → Icebound (empty cell or ally); icebound ally → Blocked.
        /// </summary>
        public static RejectReason ValidateHeroMove(World w, Dir d)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Creature hero = w.Hero ?? throw new InvalidOperationException("the world has no hero");
            if (w.Floor == null) throw new InvalidOperationException("the world has no floor");
            Pos to = hero.Pos.Step(d);
            if (!w.Floor.Grid.InBounds(to) || !Tiles.Passable(w.Floor.Grid[to])) return RejectReason.Blocked;
            Creature other = w.CreatureAt(to);
            if (other != null && other.Side == Side.Wild) return RejectReason.None;
            if (hero.HasStatus(IceboundId)) return RejectReason.Icebound;
            if (other != null && other.HasStatus(IceboundId)) return RejectReason.Blocked;
            return RejectReason.None;
        }

        /// <summary>
        /// The hero's Move(d) after <see cref="ValidateHeroMove"/> returned None: empty cell → <see cref="Step"/> + Move cost,
        /// ally → swap + Move cost (the ally's next time is unchanged, R-003), wild → <see cref="ICombatRules.Bump"/>
        /// (the combat rules spend the attack time).
        /// </summary>
        public static void HeroMove(World w, Dir d)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Creature hero = w.Hero ?? throw new InvalidOperationException("the world has no hero");
            Pos to = hero.Pos.Step(d);
            Creature other = w.CreatureAt(to);
            if (other == null)
            {
                if (!Step(w, hero, d)) throw new InvalidOperationException("HeroMove(" + d + ") is blocked — call ValidateHeroMove first");
                ActionClock.Spend(w, hero, RuleCosts.Move, ActionKind.Move);
            }
            else if (other.Side == Side.Ally)
            {
                Swap(w, hero, other);
                ActionClock.Spend(w, hero, RuleCosts.Move, ActionKind.Move);
            }
            else
            {
                w.Rules.Combat.Bump(w, hero, other);
            }
        }

        /// <summary>
        /// One step for AI (checks included): false when the target cell is outside, impassable, occupied, or the creature is
        /// icebound. Runs the entering sequence. Time is the caller's (<see cref="ActionClock"/>).
        /// </summary>
        public static bool Step(World w, Creature c, Dir d)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (w.Floor == null) throw new InvalidOperationException("the world has no floor");
            Pos from = c.Pos;
            Pos to = from.Step(d);
            if (!CanEnter(w, to) || c.HasStatus(IceboundId)) return false;
            c.Pos = to;
            w.Emit(new CreatureMovedEvent(w.Now, c.Id, from, to, MoveKind.Step));
            Enter(w, c, from, to, MoveKind.Step);
            return true;
        }

        /// <summary>
        /// Teleport (trap, items): moves to <paramref name="to"/> and runs the whole entering sequence there (listeners included,
        /// <see cref="MoveKind.Teleport"/>). The cell must be inside, passable and free (otherwise <see cref="ArgumentException"/>).
        /// </summary>
        public static void Teleport(World w, Creature c, Pos to)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (w.Floor == null) throw new InvalidOperationException("the world has no floor");
            if (!CanEnter(w, to)) throw new ArgumentException("teleport target " + to + " is not a free passable cell", nameof(to));
            Pos from = c.Pos;
            c.Pos = to;
            w.Emit(new CreatureMovedEvent(w.Now, c.Id, from, to, MoveKind.Teleport));
            Enter(w, c, from, to, MoveKind.Teleport);
        }

        /// <summary>
        /// One "한 칸 다가가기" decision toward <paramref name="goal"/> (StepPlanner with the given policy).
        /// goalHasBlockingCreature = another creature stands on the goal and the policy blocks that cell.
        /// Computes into <c>World.PathBuffer</c> (no allocation); <paramref name="policy"/> must not call Approach itself.
        /// </summary>
        public static StepDecision Approach(World w, Creature c, Pos goal, Func<Pos, bool> policy)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (policy == null) throw new ArgumentNullException(nameof(policy));
            if (w.Floor == null) throw new InvalidOperationException("the world has no floor");
            TileGrid g = w.Floor.Grid;
            Creature onGoal = g.InBounds(goal) ? w.CreatureAt(goal) : null;
            bool goalBlocked = onGoal != null && onGoal != c && policy(goal);
            // The world's reusable BFS buffer (ARCHITECTURE §11, SPIRITDEPTHS-024): no per-call allocation.
            return StepPlanner.Next(g, c.Pos, goal, policy, goalBlocked, w.PathBuffer);
        }

        /// <summary>
        /// R-019 arrival placement on the current floor: the hero goes to <see cref="FloorState.Arrival"/>; then each ally in
        /// recruit order goes to the first candidate — a floor-like passable cell with no creature and no trap (hidden ones
        /// included) — by walking distance from the entrance, then d², then y, then x. Emits CreatureMoved(Place) for each
        /// placed member. No entering sequence (placement is not a step). No candidate → <see cref="InvalidOperationException"/>.
        /// Walking distances are computed into <c>World.PathBuffer</c>.
        /// </summary>
        public static void PlaceArrivals(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            FloorState f = w.Floor ?? throw new InvalidOperationException("the world has no floor");
            TileGrid g = f.Grid;
            Pos arrival = f.Arrival;
            IReadOnlyList<Creature> allyView = w.Allies;
            var unplaced = new List<Creature>(allyView.Count);
            for (int i = 0; i < allyView.Count; i++) unplaced.Add(allyView[i]);

            Creature hero = w.Hero;
            if (hero != null)
            {
                Creature blocker = OccupantIgnoring(w, arrival, unplaced, hero);
                if (blocker != null) throw new InvalidOperationException("the entrance " + arrival + " is occupied by #" + blocker.Id);
                Place(w, hero, arrival);
            }
            if (unplaced.Count == 0) return;

            // The world's reusable BFS buffer (ARCHITECTURE §11); nothing below uses it again before the scan ends.
            DistanceField walk = w.PathBuffer;
            walk.ComputeWalk(g, arrival, null); // 공통 약속 "걸음 거리": only walls and hidden secret doors block
            while (unplaced.Count > 0)
            {
                Creature ally = unplaced[0];
                unplaced.RemoveAt(0);
                bool found = false;
                Pos best = arrival;
                int bestWalk = int.MaxValue;
                int bestD2 = int.MaxValue;
                // (y, x) scan + strict "<" on (walk, d²) keeps the smallest y, then x, among ties (R-019 order).
                for (int y = 0; y < g.Height; y++)
                {
                    for (int x = 0; x < g.Width; x++)
                    {
                        var p = new Pos(x, y);
                        if (!Tiles.IsFloorLike(g[p])) continue;
                        if (f.TrapAt(p) != null) continue;
                        if (OccupantIgnoring(w, p, unplaced, ally) != null) continue;
                        int dist = walk[p];
                        if (dist == DistanceField.Unreachable) continue;
                        int d2 = Pos.DistSq(p, arrival);
                        if (dist < bestWalk || (dist == bestWalk && d2 < bestD2))
                        {
                            best = p;
                            bestWalk = dist;
                            bestD2 = d2;
                            found = true;
                        }
                    }
                }
                if (!found) throw new InvalidOperationException("no arrival cell for ally #" + ally.Id);
                Place(w, ally, best);
            }
        }

        // =====================================================================================
        // internal (Session uses these)
        // =====================================================================================

        /// <summary>Swaps two creatures (R-003) and runs the entering sequence for <paramref name="a"/>, then <paramref name="b"/>.
        /// No time is spent here.</summary>
        internal static void Swap(World w, Creature a, Creature b)
        {
            Pos pa = a.Pos;
            Pos pb = b.Pos;
            a.Pos = pb;
            b.Pos = pa;
            w.Emit(new CreatureMovedEvent(w.Now, a.Id, pa, pb, MoveKind.Swap));
            w.Emit(new CreatureMovedEvent(w.Now, b.Id, pb, pa, MoveKind.Swap));
            Enter(w, a, pa, pb, MoveKind.Swap);
            if (!w.Run.Ended && w.Get(b.Id) == b && b.Hp > 0 && b.Pos == pa) Enter(w, b, pb, pa, MoveKind.Swap);
        }

        /// <summary>Inside the grid, passable terrain and nobody there.</summary>
        internal static bool CanEnter(World w, Pos to) =>
            w.Floor.Grid.InBounds(to) && Tiles.Passable(w.Floor.Grid[to]) && w.CreatureAt(to) == null;

        /// <summary>The entering sequence (class summary). The creature already stands on <paramref name="to"/>.</summary>
        internal static void Enter(World w, Creature c, Pos from, Pos to, MoveKind how)
        {
            TileGrid g = w.Floor.Grid;
            bool visionDirty = c.Side == Side.Hero || c.Side == Side.Ally;
            if (how != MoveKind.Swap)
            {
                // R-003 doors: open while someone stands on them. A swap leaves both cells occupied (no change).
                if (g[to] == Tile.Door)
                {
                    w.Emit(new DoorChangedEvent(w.Now, to, true));
                    visionDirty = true;
                }
                if (g.InBounds(from) && g[from] == Tile.Door && w.CreatureAt(from) == null)
                {
                    w.Emit(new DoorChangedEvent(w.Now, from, false));
                    visionDirty = true;
                }
            }
            if (g[to] == Tile.TallGrass)
            {
                g.SetTile(to, Tile.ShortGrass);
                w.Emit(new TileChangedEvent(w.Now, to, Tile.ShortGrass));
                visionDirty = true;
            }
            // Short grass: entering it has no effect (it is listed in the IC-09b order only for completeness).
            if (g[to] == Tile.Water && c.HasStatus(BurnId)) w.Rules.Status.Remove(w, c, BurnId, RemoveReason.Water);
            if (visionDirty)
            {
                w.UpdateMemory();
                w.Emit(new VisionChangedEvent(w.Now));
            }
            IList<IMovementListener> listeners = w.Rules.MovementListeners;
            for (int i = 0; i < listeners.Count; i++)
            {
                if (!StillOn(w, c, to)) break; // AD-26: alive, still on `to`, run not ended
                listeners[i].OnEntered(w, c, from, to, how);
            }
        }

        private static bool StillOn(World w, Creature c, Pos to) =>
            !w.Run.Ended && w.Get(c.Id) == c && c.Hp > 0 && c.Pos == to;

        private static void Place(World w, Creature c, Pos to)
        {
            Pos from = c.Pos;
            c.Pos = to;
            w.Emit(new CreatureMovedEvent(w.Now, c.Id, from, to, MoveKind.Place));
        }

        /// <summary>The creature on <paramref name="p"/>, ignoring <paramref name="self"/> and members not placed yet (their
        /// coordinates still belong to the previous floor).</summary>
        private static Creature OccupantIgnoring(World w, Pos p, List<Creature> unplaced, Creature self)
        {
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                Creature o = all[i];
                if (o == self || o.Pos != p || unplaced.Contains(o)) continue;
                return o;
            }
            return null;
        }
    }
}
