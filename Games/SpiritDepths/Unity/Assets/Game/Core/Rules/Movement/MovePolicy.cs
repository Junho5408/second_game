using System;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Movement
{
    /// <summary>
    /// "한 칸 다가가기" step-1 blocked cells per mover (C-05 / AD-09). Each function returns true for a blocked cell.
    /// Cells outside the grid, walls and hidden secret doors are always blocked.
    /// </summary>
    public static class MovePolicy
    {
        /// <summary>Wild: walls, hidden secret doors and every other creature (AD-09 — wilds count all creatures).</summary>
        public static Func<Pos, bool> ForWild(World w, Creature mover)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (mover == null) throw new ArgumentNullException(nameof(mover));
            // Hot path (every BFS cell of a wild's "한 칸 다가가기" — SPIRITDEPTHS-027): one terrain lookup, one O(1) index read.
            return p =>
            {
                FloorState f = w.Floor;
                if (f == null) return true;
                TileGrid g = f.Grid;
                if (!g.InBounds(p) || !Tiles.Passable(g[p])) return true;
                Creature c = w.CreatureAt(p);
                return c != null && c != mover;
            };
        }

        /// <summary>Party member: walls, hidden secret doors, other creatures visible to the party, revealed traps.</summary>
        public static Func<Pos, bool> ForPartyMember(World w, Creature mover)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (mover == null) throw new ArgumentNullException(nameof(mover));
            return p => TerrainBlocked(w, p)
                        || (OtherCreatureAt(w, p, mover) != null && w.IsPartyVisible(p))
                        || RevealedTrap(w, p);
        }

        /// <summary>Hero Travel toward <paramref name="destination"/> (R-019): walls, hidden secret doors, visible wilds, revealed
        /// traps, cells that are neither remembered nor visible, and every unused spring (<see cref="Tile.Spring"/>) except the
        /// destination itself (R-019 "샘터 피해 가기", SPIRITDEPTHS-035 — Travel uses a spring only when it is the destination;
        /// a dried spring is ordinary floor). Allies are passable (the hero swaps with them).</summary>
        public static Func<Pos, bool> ForTravel(World w, Pos destination)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            return p => TerrainBlocked(w, p)
                        || (!w.IsRemembered(p) && !w.IsPartyVisible(p))
                        || RevealedTrap(w, p)
                        || (p != destination && w.Floor.Grid[p] == Tile.Spring)
                        || VisibleWild(w, p);
        }

        private static bool TerrainBlocked(World w, Pos p)
        {
            if (w.Floor == null || !w.Floor.Grid.InBounds(p)) return true;
            return !Tiles.Passable(w.Floor.Grid[p]);
        }

        private static Creature OtherCreatureAt(World w, Pos p, Creature mover)
        {
            Creature c = w.CreatureAt(p);
            return c == mover ? null : c;
        }

        private static bool RevealedTrap(World w, Pos p)
        {
            TrapState t = w.Floor.TrapAt(p);
            return t != null && !t.Hidden;
        }

        private static bool VisibleWild(World w, Pos p)
        {
            Creature c = w.CreatureAt(p);
            return c != null && c.Side == Side.Wild && w.IsPartyVisible(p);
        }
    }
}
