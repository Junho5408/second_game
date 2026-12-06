using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Survival
{
    /// <summary>
    /// R-002 ① (b) natural regeneration (Order <see cref="RuleOrder.Regen"/>, R-010). At whole times that are a multiple of
    /// balance.regenInterval, every living party member below its max HP heals max(1, floor(max × balance.regenPct / 100))
    /// (HpCause.NaturalRegen) in party order; the hero is skipped while the light is out (R-011 "꺼져감"). Wilds never
    /// regenerate. Fractional times, other whole times and an ended run → return at once without allocating (AD-42).
    /// Stateless.
    /// </summary>
    internal sealed class RegenPhase : ITimePhase
    {
        public int Order => RuleOrder.Regen;

        /// <summary>Whole turns only, which the turn engine visits anyway → always null.</summary>
        public GameTime? NextTime(World w, GameTime after) => null;

        public void Run(World w, GameTime t)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (w.Run.Ended || !t.IsWhole) return;
            int interval = w.Content.Balance.Get("regenInterval");
            if (interval <= 0 || t.FloorTurns % interval != 0) return;
            int pct = w.Content.Balance.Get("regenPct");
            IReadOnlyList<Creature> party = w.PartyOrder;
            for (int i = 0; i < party.Count; i++)
            {
                Creature c = party[i];
                if (c.Hp <= 0) continue;
                if (c.Side == Side.Hero && w.Light <= 0) continue;
                int max = c.MaxHp;
                if (c.Hp >= max) continue;
                w.Rules.Combat.Heal(w, c, Math.Max(1, IntMath.Pct(max, pct)), HpCause.NaturalRegen);
            }
        }
    }
}
