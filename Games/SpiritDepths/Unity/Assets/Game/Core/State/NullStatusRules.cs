using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// Bare default for <see cref="RuleSet.Status"/> (IC-08): no immunity, no forced waits, cost 100. Apply only adds the
    /// instance at <see cref="World.Now"/> (amount = turns for Turns statuses, actions for Actions statuses); an existing
    /// instance of the same status is replaced (Restarted). No events.
    /// </summary>
    internal sealed class NullStatusRules : IStatusRules
    {
        private const int NoChangePercent = 100;

        public StatusApplyResult Apply(World w, Creature target, string statusId, int amount, Creature source)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (target == null) throw new ArgumentNullException(nameof(target));
            StatusDef def = w.Content.Status(statusId);
            bool existed = target.RemoveStatus(statusId);
            bool actions = def.Timing == StatusTiming.Actions;
            target.AddStatus(new StatusInstance(statusId, w.Now, actions ? 0 : amount, actions ? amount : 0));
            return existed ? StatusApplyResult.Restarted : StatusApplyResult.Applied;
        }

        public void Remove(World w, Creature target, string statusId, RemoveReason reason)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            target.RemoveStatus(statusId);
        }

        public void RemoveAllBad(World w, Creature target, RemoveReason reason)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (target == null) throw new ArgumentNullException(nameof(target));
            for (int i = target.Statuses.Count - 1; i >= 0; i--)
            {
                if (i >= target.Statuses.Count) continue;
                string id = target.Statuses[i].StatusId;
                if (w.Content.TryGetStatus(id, out StatusDef def) && def.IsBad) target.RemoveStatus(id);
            }
        }

        public void RemoveAll(World w, Creature target, RemoveReason reason)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            target.ClearStatuses();
        }

        public bool ConsumeForcedWait(World w, Creature c) => false;

        public int CostPercent(World w, Creature c, ActionKind kind) => NoChangePercent;

        public bool IsImmune(World w, Creature c, string statusId) => false;
    }
}
