using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Growth
{
    /// <summary>
    /// The growth slot (<see cref="RuleSet.Growth"/>, AD-31, IC-10d): the turn engine's learn-queue processing and the test hook
    /// Exp(파티원, n) reach R-012/R-013 through here. Delegates only; stateless. Installed by GrowthInstall.
    /// </summary>
    public sealed class GrowthSlot : IGrowthRules
    {
        public void GiveExp(World w, Creature member, int amount) => GrowthRules.GiveExp(w, member, amount);

        public void ProcessLearnQueue(World w) => GrowthRules.ProcessLearnQueue(w);
    }
}
