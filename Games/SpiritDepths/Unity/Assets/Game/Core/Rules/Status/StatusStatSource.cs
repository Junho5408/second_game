using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Status
{
    /// <summary>
    /// R-005 stage 6 (StatusAdd, Order 600: sum of <see cref="IStatusBehaviour.AddModifier"/>) or stage 7 (StatusMul,
    /// Order 700: <see cref="IStatusBehaviour.PercentModifier"/>) of the creature's statuses. Two percent statuses on the same
    /// stat would be combined here with one floor per factor — the content has none (empowered: ATK, guarded: DEF).
    /// </summary>
    internal sealed class StatusStatSource : IStatModifierSource
    {
        private const int PercentBase = 100;
        private readonly StatusRules _rules;

        internal StatusStatSource(StatusRules rules, StatStage stage)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            if (stage != StatStage.StatusAdd && stage != StatStage.StatusMul) throw new ArgumentOutOfRangeException(nameof(stage));
            Stage = stage;
        }

        public int Order => Stage == StatStage.StatusAdd ? RuleOrder.StatusAdd : RuleOrder.StatusMul;

        public StatStage Stage { get; }

        public int AddFor(World w, Creature c, StatKind stat)
        {
            if (Stage != StatStage.StatusAdd) return 0;
            int sum = 0;
            for (int i = 0; i < c.Statuses.Count; i++)
            {
                IStatusBehaviour b = _rules.Behaviour(c.Statuses[i].StatusId);
                if (b != null) sum += b.AddModifier(w, c, stat);
            }
            return sum;
        }

        public int PercentFor(World w, Creature c, StatKind stat)
        {
            if (Stage != StatStage.StatusMul) return PercentBase;
            long pct = PercentBase;
            for (int i = 0; i < c.Statuses.Count; i++)
            {
                IStatusBehaviour b = _rules.Behaviour(c.Statuses[i].StatusId);
                if (b == null) continue;
                int p = b.PercentModifier(w, c, stat);
                if (p != PercentBase) pct = checked(pct * p / PercentBase);
            }
            return checked((int)pct);
        }
    }
}
