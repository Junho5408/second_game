using System;
using SpiritDepths.Core.Events;

namespace SpiritDepths.Core.State
{
    /// <summary>Bare default for <see cref="RuleSet.Combat"/> (IC-08): Bump throws, ApplyDamage only lowers HP (floor 0, no faint
    /// handling, no events), Heal raises HP up to the maximum, ResolvePendingFaints does nothing.</summary>
    internal sealed class NullCombatRules : ICombatRules
    {
        public void Bump(World w, Creature attacker, Creature target)
        {
            throw new InvalidOperationException("combat not installed");
        }

        public void ApplyDamage(World w, Creature target, int amount, HpCause cause, Creature source, string detailId, bool deferFaint)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (amount <= 0) return;
            target.Hp = Math.Max(0, target.Hp - amount);
        }

        public void Heal(World w, Creature target, int amount, HpCause cause)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (amount <= 0) return;
            target.Hp = Math.Min(target.MaxHp, target.Hp + amount);
        }

        public void ResolvePendingFaints(World w)
        {
        }
    }
}
