namespace SpiritDepths.Core.State
{
    /// <summary>
    /// Growth slot (AD-31). The turn engine and SessionTestHooks.GiveExp reach R-012/R-013 (P08) only through
    /// <see cref="RuleSet.Growth"/>. Null default: GiveExp throws InvalidOperationException("growth not installed"),
    /// ProcessLearnQueue does nothing.
    /// </summary>
    public interface IGrowthRules
    {
        /// <summary>R-012 for that one member: level-ups, ally cap, Lv20, evolution, learn queue.</summary>
        void GiveExp(World w, Creature member, int amount);

        /// <summary>R-013/AD-16: process the learn queue from the front; if a member's slots are full, create the pending choice and stop.</summary>
        void ProcessLearnQueue(World w);
    }
}
