namespace SpiritDepths.Core.State
{
    /// <summary>Bare default for <see cref="RuleSet.Boss"/>: no scripted action, OnDefeated does nothing.</summary>
    internal sealed class NullBossRules : IBossRules
    {
        public bool TryScriptedAction(World w, Creature boss) => false;

        public void OnDefeated(World w, Creature boss, Creature killer)
        {
        }
    }
}
