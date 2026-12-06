using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Growth
{
    /// <summary>KillRewards, Order <see cref="RuleOrder.Exp"/> (R-012): party experience for a fainted wild (combat does not call
    /// kill rewards for bosses or summons). Stateless.</summary>
    internal sealed class ExpReward : IKillReward
    {
        public int Order => RuleOrder.Exp;

        public void OnWildFainted(World w, Creature wild, Creature killer) => GrowthRules.AwardKill(w, wild);
    }
}
