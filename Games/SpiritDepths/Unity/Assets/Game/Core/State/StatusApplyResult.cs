namespace SpiritDepths.Core.State
{
    /// <summary>Outcome of <see cref="IStatusRules.Apply"/> (R-009).</summary>
    public enum StatusApplyResult
    {
        Applied,
        Restarted,
        IgnoredWeaker,
        Immune,
        DazeImmune,
    }
}
