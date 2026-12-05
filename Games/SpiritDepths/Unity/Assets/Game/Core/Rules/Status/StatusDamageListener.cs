using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Status
{
    /// <summary>DamageListeners Order 100 (ARCHITECTURE §4.3): damage ≥ 1 removes the statuses that end on damage (asleep —
    /// R-009) with RemoveReason.Damage.</summary>
    internal sealed class StatusDamageListener : IDamageListener
    {
        private readonly StatusRules _rules;

        internal StatusDamageListener(StatusRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public int Order => RuleOrder.StatusOnDamage;

        public void OnDamaged(World w, Creature target, int amount, Creature source, HpCause cause)
        {
            if (amount < 1) return;
            List<string> ending = null;
            for (int i = 0; i < target.Statuses.Count; i++)
            {
                IStatusBehaviour b = _rules.Behaviour(target.Statuses[i].StatusId);
                if (b == null || !b.RemovedByDamage) continue;
                if (ending == null) ending = new List<string>();
                ending.Add(target.Statuses[i].StatusId);
            }
            if (ending == null) return;
            for (int i = 0; i < ending.Count; i++) w.Rules.Status.Remove(w, target, ending[i], RemoveReason.Damage);
        }
    }
}
