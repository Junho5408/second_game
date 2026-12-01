namespace SpiritDepths.Core.Content
{
    /// <summary>Answers whether a behaviour class is registered for an ID (implemented by RuleSet, IC-08).</summary>
    public interface IBehaviourCatalog
    {
        bool Has(BehaviourKind kind, string id);
    }
}
