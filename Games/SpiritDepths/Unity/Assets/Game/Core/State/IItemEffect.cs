using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;

namespace SpiritDepths.Core.State
{
    /// <summary>Item effect registered by ItemId in <see cref="RuleSet.ItemEffects"/>. Stateless.</summary>
    public interface IItemEffect
    {
        /// <summary>R-022 target table.</summary>
        RejectReason ValidateTarget(World w, ItemDef item, TargetRef target);

        /// <summary>Called after consumption/identification. Creates <see cref="PendingState.Item"/> when a choice is needed.</summary>
        void Apply(World w, ItemDef item, TargetRef target);

        /// <summary>Answer to a pending item choice (tempering and appraisal charms only).</summary>
        void ApplyChoice(World w, ItemDef item, ChoiceRef choice);
    }
}
