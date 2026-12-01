namespace SpiritDepths.Core.State
{
    /// <summary>Revival lamp slot (P09). Null default: false.</summary>
    public interface IReviver
    {
        /// <summary>true = the faint is cancelled (HP and statuses handled by the reviver).</summary>
        bool TryRevive(World w, Creature hero);
    }
}
