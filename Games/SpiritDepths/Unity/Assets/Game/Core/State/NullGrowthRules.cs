using System;

namespace SpiritDepths.Core.State
{
    /// <summary>Bare default for <see cref="RuleSet.Growth"/> (AD-31): GiveExp throws
    /// InvalidOperationException("growth not installed"), ProcessLearnQueue does nothing.</summary>
    internal sealed class NullGrowthRules : IGrowthRules
    {
        public void GiveExp(World w, Creature member, int amount)
        {
            throw new InvalidOperationException("growth not installed");
        }

        public void ProcessLearnQueue(World w)
        {
        }
    }
}
