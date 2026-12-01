namespace SpiritDepths.Core.State
{
    /// <summary>Bare default for <see cref="RuleSet.Reviver"/>: never revives.</summary>
    internal sealed class NullReviver : IReviver
    {
        public bool TryRevive(World w, Creature hero) => false;
    }
}
