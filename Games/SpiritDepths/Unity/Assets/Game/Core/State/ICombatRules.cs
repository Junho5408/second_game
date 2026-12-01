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

        /// <param name="source">May be null.</param>
        void ApplyDamage(World w, Creature target, int amount, HpCause cause, Creature source, bool deferFaint);

        /// <summary>Stops at max HP.</summary>
        void Heal(World w, Creature target, int amount, HpCause cause);

        /// <summary>End of an action (target order) — ARCHITECTURE §4.3.</summary>
        void ResolvePendingFaints(World w);
    }
}
