namespace SpiritDepths.Core.Events
{
    /// <summary>Wild/boss AI state (R-017). Lives in Events because State references Events.</summary>
    public enum WildAiState
    {
        Sleeping,
        Wandering,
        Hunting,
        Investigating,
        Fleeing,
    }
}
