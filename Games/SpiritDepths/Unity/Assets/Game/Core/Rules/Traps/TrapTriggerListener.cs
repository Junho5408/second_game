using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Traps
{
    /// <summary>
    /// Trap trigger (R-025; MovementListener Order <see cref="RuleOrder.Trap"/>). When a party member (hero or ally — wilds
    /// never trigger, R-017) enters a cell holding a trap, hidden or revealed: the trap is removed (single use), a hidden one
    /// is announced with TrapRevealed(Trigger), then TrapTriggered(cell, trapId, creature), then the trap's behaviour from the
    /// <see cref="TrapEffectCatalog"/>. A warp teleports inside this call; the outer listener loop then stops because the
    /// creature is no longer on the cell (AD-26). The cell is always <c>c.Pos</c> (IC-09b). An ended run → return at once.
    /// Stateless (the catalog is fixed).
    /// </summary>
    internal sealed class TrapTriggerListener : IMovementListener
    {
        private readonly TrapEffectCatalog _effects;

        internal TrapTriggerListener(TrapEffectCatalog effects)
        {
            _effects = effects ?? throw new ArgumentNullException(nameof(effects));
        }

        public int Order => RuleOrder.Trap;

        public void OnEntered(World w, Creature c, Pos from, Pos to, MoveKind how)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (w.Run.Ended || w.Floor == null) return;
            if (c.Side != Side.Hero && c.Side != Side.Ally) return;
            Pos cell = c.Pos;
            TrapState trap = w.Floor.TrapAt(cell);
            if (trap == null) return;
            string trapId = trap.TrapId;
            bool hidden = trap.Hidden;
            w.Floor.RemoveTrap(cell);
            if (hidden) w.Emit(new TrapRevealedEvent(w.Now, cell, trapId, RevealReason.Trigger));
            w.Emit(new TrapTriggeredEvent(w.Now, cell, trapId, c.Id));
            ITrapEffect effect = _effects.Find(trapId);
            if (effect == null || !w.Content.TryGetTrap(trapId, out TrapDef def)) return;
            effect.Apply(w, c, cell, def);
        }
    }
}
