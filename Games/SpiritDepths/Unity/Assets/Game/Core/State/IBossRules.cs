namespace SpiritDepths.Core.State
{
    /// <summary>Boss script slot (P10). Null default: no scripted action, OnDefeated does nothing.</summary>
    public interface IBossRules
    {
        /// <summary>Called by the boss brain before R-018. true = acted.</summary>
        bool TryScriptedAction(World w, Creature boss);

        /// <summary>Summon cleanup, rewards, stairs, experience, victory.</summary>
        void OnDefeated(World w, Creature boss, Creature killer);
    }
}
