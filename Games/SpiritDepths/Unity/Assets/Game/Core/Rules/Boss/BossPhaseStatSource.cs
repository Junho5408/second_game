using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Boss
{
    /// <summary>
    /// StatSource, Order <see cref="RuleOrder.BossPhaseMul"/> (710), stage <see cref="StatStage.StatusMul"/> (R-005 stage 7,
    /// R-026): a boss's ATK × species.json <c>boss.phases[BossPhase − 1].atkPct</c> / 100 (bellcrab phase 2: 120 → ATK 26).
    /// Every other stat, non-bosses and a phase outside the list → 100. Stateless.
    /// </summary>
    public sealed class BossPhaseStatSource : IStatModifierSource
    {
        public int Order => RuleOrder.BossPhaseMul;

        public StatStage Stage => StatStage.StatusMul;

        public int AddFor(World w, Creature c, StatKind stat) => 0;

        public int PercentFor(World w, Creature c, StatKind stat)
        {
            if (c == null || stat != StatKind.Atk || !c.IsBoss || c.BossPhase < 1) return RuleCosts.PercentBase;
            IReadOnlyList<BossPhaseDef> phases = c.Species.BossPhases;
            if (c.BossPhase > phases.Count) return RuleCosts.PercentBase;
            return phases[c.BossPhase - 1].AtkPct;
        }
    }
}
