using SpiritDepths.Core.Commands;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Growth
{
    /// <summary>LearnChoice(member, slot or skip) — R-013. Time 0 (RuleCosts.Free): the session then continues the learn queue.</summary>
    internal sealed class LearnChoiceHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => GrowthRules.ValidateLearnChoice(w, c.CreatureId, c.Slot);

        public void Execute(World w, Command c) => GrowthRules.ResolveLearnChoice(w, c.CreatureId, c.Slot);
    }
}
