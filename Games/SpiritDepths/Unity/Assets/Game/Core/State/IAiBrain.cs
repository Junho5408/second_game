namespace SpiritDepths.Core.State
{
    /// <summary>AI brain registered by ID in <see cref="RuleSet.Brains"/> ("ally", "wild", "boss"). Stateless.</summary>
    public interface IAiBrain
    {
        /// <summary>Must spend time (act or wait).</summary>
        void TakeTurn(World w, Creature self);
    }
}
