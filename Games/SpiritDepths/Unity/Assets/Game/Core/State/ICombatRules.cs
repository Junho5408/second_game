using SpiritDepths.Core.Events;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// Combat slot (IC-10a; implemented by P05 CombatRules). Null default: Bump throws InvalidOperationException
    /// ("combat not installed"), ApplyDamage only lowers HP (no faint handling), Heal raises HP up to the maximum,
    /// ResolvePendingFaints does nothing.
    /// </summary>
    public interface ICombatRules
    {
        /// <summary>Basic attack from a Move command. Time 1.0.</summary>
        void Bump(World w, Creature attacker, Creature target);

        /// <summary>The single damage entry (ARCHITECTURE §4.3). A hero brought to 0 HP whose revive fails ends the run with
        /// <c>w.EndInDefeat(cause, source?.SpeciesId, detailId)</c> (AD-35); deferred faints go to <c>w.AddPendingFaint</c>.</summary>
        /// <param name="source">May be null.</param>
        /// <param name="detailId">Move Id for Attack (basic attack "bump"), trap Id for Trap, otherwise null (AD-35).</param>
        void ApplyDamage(World w, Creature target, int amount, HpCause cause, Creature source, string detailId, bool deferFaint);

        /// <summary>Stops at max HP.</summary>
        void Heal(World w, Creature target, int amount, HpCause cause);

        /// <summary>End of an action (target order) — ARCHITECTURE §4.3: takes the list with <c>w.TakePendingFaints()</c>;
        /// once the run ended the remaining entries are dropped.</summary>
        void ResolvePendingFaints(World w);
    }
}
