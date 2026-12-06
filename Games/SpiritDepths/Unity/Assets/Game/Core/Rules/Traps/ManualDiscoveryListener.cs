using System;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Traps
{
    /// <summary>
    /// Manual discovery (R-025; MovementListener Order <see cref="RuleOrder.ManualDiscovery"/>, after the trap and the
    /// shrine). When the hero (only the hero) has entered a cell, every hidden trap and secret door at distance ≤ 1 from
    /// <c>c.Pos</c> rolls one Progress d100 in (y, x) order; d100 ≤ balance.manualDiscoverPct → revealed
    /// (<see cref="RevealReason.Manual"/>). After a warp this runs only at the arrival cell (AD-26). An ended run → return
    /// at once. Stateless.
    /// </summary>
    internal sealed class ManualDiscoveryListener : IMovementListener
    {
        public int Order => RuleOrder.ManualDiscovery;

        public void OnEntered(World w, Creature c, Pos from, Pos to, MoveKind how)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (w.Run.Ended || w.Floor == null || c.Side != Side.Hero) return;
            int pct = w.Content.Balance.Get("manualDiscoverPct");
            Pos at = c.Pos;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var p = new Pos(at.X + dx, at.Y + dy);
                    if (!w.Floor.Grid.InBounds(p) || !TrapRules.HasHidden(w, p)) continue;
                    if (w.Progress.Chance(pct)) TrapRules.Reveal(w, p, RevealReason.Manual);
                }
            }
        }
    }
}
