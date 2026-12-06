using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Combat
{
    /// <summary>
    /// R-008 shapes (IC-10a, AD-29 — Moves references Combat, so shape geometry lives here). Distances are Chebyshev,
    /// lines are 공통 약속 "직선" (<see cref="StraightLine"/>). A line stops in front of a wall, a hidden secret door or a
    /// closed door (a door nobody stands on); grass does not stop it. Party (hero, allies) and wilds are hostile to each other.
    /// </summary>
    public static class MoveShapes
    {
        /// <summary>
        /// Presentation cells (MoveUsedEvent.Area): melee → [target]; bolt → the line up to the first hostile (included) or
        /// the cell before a blocker, at most up to the target cell; beam → the line up to the range, before a blocker;
        /// burst → every visible cell within the radius except the user's, (y, x) order; self → [user]; ally → [target or user];
        /// summon → []. A melee/bolt/beam without a target → [].
        /// </summary>
        public static IReadOnlyList<Pos> Area(World w, Creature user, MoveDef move, Pos? target)
        {
            Check(w, user, move);
            var cells = new List<Pos>();
            switch (move.Shape)
            {
                case MoveShape.Melee:
                    if (target.HasValue) cells.Add(target.Value);
                    break;
                case MoveShape.Bolt:
                    if (target.HasValue) LineCells(w, user, target.Value, Pos.Chebyshev(user.Pos, target.Value), true, cells, null);
                    break;
                case MoveShape.Beam:
                    if (target.HasValue) LineCells(w, user, target.Value, move.Range, false, cells, null);
                    break;
                case MoveShape.Burst:
                    BurstCells(w, user, move.Range, cells);
                    break;
                case MoveShape.Self:
                    cells.Add(user.Pos);
                    break;
                case MoveShape.Ally:
                    cells.Add(target ?? user.Pos);
                    break;
            }
            return cells.AsReadOnly();
        }

        /// <summary>Range only (no target check): melee distance 1, bolt/beam 1..R, ally ≤ R, burst ≤ radius,
        /// self → the user's cell, summon → true.</summary>
        public static bool InRange(World w, Creature user, MoveDef move, Pos target)
        {
            Check(w, user, move);
            int d = Pos.Chebyshev(user.Pos, target);
            switch (move.Shape)
            {
                case MoveShape.Melee: return d == 1;
                case MoveShape.Bolt:
                case MoveShape.Beam: return d >= 1 && d <= move.Range;
                case MoveShape.Ally:
                case MoveShape.Burst: return d <= move.Range;
                case MoveShape.Self: return d == 0;
                default: return true;
            }
        }

        // =====================================================================================
        // internal (MoveUse)
        // =====================================================================================

        /// <summary>Hero and allies are the party; party and wilds are hostile to each other (R-008).</summary>
        internal static bool IsParty(Creature c) => c.Side == Side.Hero || c.Side == Side.Ally;

        internal static bool Hostile(Creature a, Creature b) => IsParty(a) != IsParty(b);

        /// <summary>Unsorted target creatures of the shape (see <see cref="MoveUse.Targets"/>).</summary>
        internal static List<Creature> RawTargets(World w, Creature user, MoveDef move, Pos? target)
        {
            var list = new List<Creature>();
            switch (move.Shape)
            {
                case MoveShape.Melee:
                {
                    if (!target.HasValue || Pos.Chebyshev(user.Pos, target.Value) != 1) break;
                    Creature c = w.CreatureAt(target.Value);
                    if (c != null && Hostile(user, c)) list.Add(c);
                    break;
                }
                case MoveShape.Bolt:
                    if (!target.HasValue) break;
                    if (!InRange(w, user, move, target.Value)) break;
                    LineCells(w, user, target.Value, Pos.Chebyshev(user.Pos, target.Value), true, null, list);
                    break;
                case MoveShape.Beam:
                    if (!target.HasValue) break;
                    if (!InRange(w, user, move, target.Value)) break;
                    LineCells(w, user, target.Value, move.Range, false, null, list);
                    break;
                case MoveShape.Burst:
                {
                    var cells = new List<Pos>();
                    BurstCells(w, user, move.Range, cells);
                    for (int i = 0; i < cells.Count; i++)
                    {
                        Creature c = w.CreatureAt(cells[i]);
                        if (c != null && Hostile(user, c)) list.Add(c);
                    }
                    break;
                }
                case MoveShape.Self:
                    list.Add(user);
                    break;
                case MoveShape.Ally:
                {
                    Creature member = AllyTarget(w, user, move, target);
                    if (member != null) list.Add(member);
                    break;
                }
            }
            return list;
        }

        /// <summary>R-008 ally(R): a wild user → itself; a party user → the party member on <paramref name="target"/>
        /// (no target → itself) within distance R and in the user's sight. Not valid → null.</summary>
        internal static Creature AllyTarget(World w, Creature user, MoveDef move, Pos? target)
        {
            if (!IsParty(user) || !target.HasValue || target.Value == user.Pos) return user;
            Creature c = w.CreatureAt(target.Value);
            if (c == null || !IsParty(c)) return null;
            if (Pos.Chebyshev(user.Pos, c.Pos) > move.Range) return null;
            return w.SeesFromMember(user, c.Pos) ? c : null;
        }

        // =====================================================================================
        // private
        // =====================================================================================

        private static void Check(World w, Creature user, MoveDef move)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (move == null) throw new ArgumentNullException(nameof(move));
        }

        /// <summary>
        /// Walks the line k = 1..length: stops before a cell outside the grid, a wall, a hidden secret door or a closed door.
        /// Collects cells into <paramref name="cells"/> and hostile creatures into <paramref name="hostiles"/>; with
        /// <paramref name="firstHostileOnly"/> (bolt) it stops at the first hostile.
        /// </summary>
        private static void LineCells(World w, Creature user, Pos target, int length, bool firstHostileOnly, List<Pos> cells, List<Creature> hostiles)
        {
            if (w.Floor == null) return;
            TileGrid g = w.Floor.Grid;
            IReadOnlyList<Pos> line = StraightLine.Cells(user.Pos, target, length);
            for (int k = 0; k < line.Count; k++)
            {
                Pos p = line[k];
                if (!g.InBounds(p) || BlocksLine(w, g, p)) return;
                cells?.Add(p);
                Creature c = w.CreatureAt(p);
                if (c != null && Hostile(user, c))
                {
                    hostiles?.Add(c);
                    if (firstHostileOnly) return;
                }
            }
        }

        /// <summary>Wall, hidden secret door, or a door nobody stands on (R-008).</summary>
        private static bool BlocksLine(World w, TileGrid g, Pos p)
        {
            Tile t = g[p];
            if (t == Tile.Door) return w.CreatureAt(p) == null;
            return Tiles.BlocksLineBase(t);
        }

        /// <summary>Cells within Chebyshev <paramref name="radius"/> (user's cell excluded) in the user's sight, (y, x) order.</summary>
        private static void BurstCells(World w, Creature user, int radius, List<Pos> cells)
        {
            if (w.Floor == null) return;
            TileGrid g = w.Floor.Grid;
            Pos o = user.Pos;
            for (int y = o.Y - radius; y <= o.Y + radius; y++)
            {
                for (int x = o.X - radius; x <= o.X + radius; x++)
                {
                    var p = new Pos(x, y);
                    if (p == o || !g.InBounds(p)) continue;
                    if (w.SeesFromMember(user, p)) cells.Add(p);
                }
            }
        }
    }
}
