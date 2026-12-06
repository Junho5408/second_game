using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Items
{
    /// <summary>R-024 wild drop as a kill reward (Order <see cref="RuleOrder.Drop"/>, after experience 100) →
    /// <see cref="ItemRules.RollDrop"/>. Stateless.</summary>
    internal sealed class DropReward : IKillReward
    {
        public int Order => RuleOrder.Drop;

        public void OnWildFainted(World w, Creature wild, Creature killer) => ItemRules.RollDrop(w, wild);
    }
}
