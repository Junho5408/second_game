using SpiritDepths.Core.Events;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// Status slot (IC-10b; implemented by P05 StatusRules). Null default: no forced waits, cost 100, Apply only adds (or
    /// replaces) the instance, Remove* remove instances, no immunity.
    /// </summary>
    public interface IStatusRules
    {
        /// <summary>Immunity, boss halving, daze immunity, re-application (R-009). <paramref name="source"/> may be null.</summary>
        StatusApplyResult Apply(World w, Creature target, string statusId, int amount, Creature source);

        void Remove(World w, Creature target, string statusId, RemoveReason reason);

        void RemoveAllBad(World w, Creature target, RemoveReason reason);

        void RemoveAll(World w, Creature target, RemoveReason reason);

        /// <summary>Turn start: dazed/asleep → decrement, pay the wait, true.</summary>
        bool ConsumeForcedWait(World w, Creature c);

        /// <summary>Hasted 50 × slowed 200 / 100.</summary>
        int CostPercent(World w, Creature c, ActionKind kind);

        bool IsImmune(World w, Creature c, string statusId);
    }
}
