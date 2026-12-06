using SpiritDepths.Core.Commands;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Recruit
{
    /// <summary>Release(ally) — R-015. Time 0 (RuleCosts.Free). Not an ally on the floor → NoTarget.</summary>
    internal sealed class ReleaseHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => RecruitRules.ValidateRelease(w, c.CreatureId);

        public void Execute(World w, Command c) => RecruitRules.Release(w, w.Get(c.CreatureId));
    }
}
