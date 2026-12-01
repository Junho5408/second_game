using SpiritDepths.Core.Events;

namespace SpiritDepths.Core.State
{
    /// <summary>Called after a creature lost HP (amount ≥ 1), ordered by Order. Stateless.</summary>
    public interface IDamageListener
    {
        int Order { get; }

        /// <param name="source">Attacker; may be null.</param>
        void OnDamaged(World w, Creature target, int amount, Creature source, HpCause cause);
    }
}
