using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Survival
{
    /// <summary>
    /// Shrine spring (CONTENT §8 room_shrine; MovementListener Order <see cref="RuleOrder.Shrine"/>). When the hero (only the
    /// hero) enters a <see cref="Tile.Spring"/> cell: the spring dries (<see cref="Tile.SpringDry"/>, TileChanged), then every
    /// party member — wherever it stands — in party order heals to its max HP (HpCause.Shrine) and loses every bad status
    /// (RemoveReason.Shrine; removing daze starts the daze immunity, R-009). No time is spent (only the move's cost). Uses
    /// <c>c.Pos</c> as the cell (IC-09b); an ended run → return at once. Stateless.
    /// </summary>
    internal sealed class ShrineListener : IMovementListener
    {
        public int Order => RuleOrder.Shrine;

        public void OnEntered(World w, Creature c, Pos from, Pos to, MoveKind how)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (w.Run.Ended || c.Side != Side.Hero || w.Floor == null) return;
            TileGrid g = w.Floor.Grid; // Survival → Map (ARCHITECTURE §2.1, AD-48): read the spring, SetTile it dry (Version++)
            Pos cell = c.Pos;
            if (!g.InBounds(cell) || g[cell] != Tile.Spring) return;
            g.SetTile(cell, Tile.SpringDry);
            w.Emit(new TileChangedEvent(w.Now, cell, Tile.SpringDry));
            IReadOnlyList<Creature> party = w.PartyOrder;
            for (int i = 0; i < party.Count; i++)
            {
                Creature m = party[i];
                if (m.Hp <= 0) continue;
                int missing = m.MaxHp - m.Hp;
                if (missing > 0) w.Rules.Combat.Heal(w, m, missing, HpCause.Shrine);
                w.Rules.Status.RemoveAllBad(w, m, RemoveReason.Shrine);
            }
        }
    }
}
