using System;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Rules.Recruit;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Inventory
{
    /// <summary>
    /// Item effect "bond_ribbon" (R-015, R-022 table): the target is a wild adjacent to the hero (the R-015 reject codes
    /// NoTarget / NotRecruitable / PartyFull); <see cref="InventoryRules.Use"/> has already consumed the ribbon (success or
    /// failure) and spends the 1.0 afterwards; <see cref="Apply"/> is the recruit attempt. Stateless.
    /// </summary>
    internal sealed class RibbonEffect : IItemEffect
    {
        internal const string ItemId = "bond_ribbon";

        public RejectReason ValidateTarget(World w, ItemDef item, TargetRef target) => RecruitRules.Validate(w, target);

        public void Apply(World w, ItemDef item, TargetRef target) => RecruitRules.Attempt(w, RecruitRules.Resolve(w, target));

        /// <summary>The ribbon never creates a pending choice.</summary>
        public void ApplyChoice(World w, ItemDef item, ChoiceRef choice) =>
            throw new InvalidOperationException("the ribbon has no target choice");
    }
}
