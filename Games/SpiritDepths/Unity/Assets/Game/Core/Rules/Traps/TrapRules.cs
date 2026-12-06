using System;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Traps
{
    /// <summary>
    /// R-025 discovery (IC-10g): <see cref="Search"/> and <see cref="Reveal"/>. A cell "holds something hidden" when it has a
    /// hidden trap or is a <see cref="Tile.SecretDoor"/>. Revealing a secret door turns it into a <see cref="Tile.Door"/>
    /// (TileChanged, then SecretDoorRevealed). Distances are Chebyshev (공통 약속 "거리"); scans go in (y, x) order. Stateless.
    /// </summary>
    public static class TrapRules
    {
        /// <summary>
        /// `Search` (R-025): every hidden trap and secret door at distance ≤ balance.searchRadius from the hero is revealed
        /// (<see cref="RevealReason.Search"/>, (y, x) order, no roll), then the hero spends 2.0 (<see cref="RuleCosts.Search"/>,
        /// ActionKind.Search). No hero or no floor → <see cref="InvalidOperationException"/>.
        /// </summary>
        public static void Search(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (ValidateSearch(w) != RejectReason.None) throw new InvalidOperationException("Search is not valid now");
            Creature hero = w.Hero;
            int radius = w.Content.Balance.Get("searchRadius");
            Pos c = hero.Pos;
            TileGrid g = w.Floor.Grid;
            for (int y = c.Y - radius; y <= c.Y + radius; y++)
            {
                for (int x = c.X - radius; x <= c.X + radius; x++)
                {
                    var p = new Pos(x, y);
                    if (g.InBounds(p) && HasHidden(w, p)) Reveal(w, p, RevealReason.Search);
                }
            }
            ActionClock.Spend(w, hero, RuleCosts.Search, ActionKind.Search);
        }

        /// <summary>
        /// Reveals what is hidden on <paramref name="cell"/>: a hidden trap → visible + TrapRevealed(reason); a secret door →
        /// Door + TileChanged + SecretDoorRevealed. Nothing hidden there (or outside the grid) → nothing.
        /// </summary>
        public static void Reveal(World w, Pos cell, RevealReason r)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (w.Floor == null || !w.Floor.Grid.InBounds(cell)) return;
            TrapState trap = w.Floor.TrapAt(cell);
            if (trap != null && trap.Hidden)
            {
                trap.Hidden = false;
                w.Emit(new TrapRevealedEvent(w.Now, cell, trap.TrapId, r));
            }
            TileGrid g = w.Floor.Grid;
            if (g[cell] == Tile.SecretDoor)
            {
                g.SetTile(cell, Tile.Door);
                w.Emit(new TileChangedEvent(w.Now, cell, Tile.Door));
                w.Emit(new SecretDoorRevealedEvent(w.Now, cell));
            }
        }

        // =====================================================================================
        // internal
        // =====================================================================================

        /// <summary>Search is always possible while there is a hero on a floor (time 2.0).</summary>
        internal static RejectReason ValidateSearch(World w) =>
            w.Hero == null || w.Floor == null ? RejectReason.NotSupported : RejectReason.None;

        /// <summary>A hidden trap or a secret door lies on <paramref name="p"/> (inside the grid).</summary>
        internal static bool HasHidden(World w, Pos p)
        {
            if (w.Floor.Grid[p] == Tile.SecretDoor) return true;
            TrapState t = w.Floor.TrapAt(p);
            return t != null && t.Hidden;
        }
    }
}
