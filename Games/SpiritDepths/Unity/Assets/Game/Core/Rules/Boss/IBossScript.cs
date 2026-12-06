using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Boss
{
    /// <summary>
    /// One boss's scripted behaviour (IC-10h, R-026), registered in <see cref="BossRules"/> under its script id
    /// (species.json <c>boss.script</c> — equal to the species id in the content). Stateless: everything lives in the World.
    /// </summary>
    public interface IBossScript
    {
        /// <summary>The boss species (= the script id it is registered under).</summary>
        string SpeciesId { get; }

        /// <summary>
        /// Called by <see cref="BossPhaseListener"/> right after the common phase-2 change (BossPhase = 2, element and moves of
        /// species phase 2, BossPhaseChanged emitted): the boss-specific part (statuses, forced move, cooldowns).
        /// </summary>
        void OnPhase2(World w, Creature boss);

        /// <summary>The boss's turn before R-018 (forced / priority moves). true = it acted (time spent).</summary>
        bool TryAction(World w, Creature boss);

        /// <summary>After the boss fainted and was removed (its Pos is the defeat cell): rewards, stairs, experience, victory.
        /// Only called while the run has not ended.</summary>
        void OnDefeated(World w, Creature boss);
    }
}
