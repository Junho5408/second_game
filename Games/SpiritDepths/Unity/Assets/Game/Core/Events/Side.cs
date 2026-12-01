namespace SpiritDepths.Core.Events
{
    /// <summary>Which side a creature is on. Lives in Events because State references Events (no cycle).</summary>
    public enum Side
    {
        Hero,
        Ally,
        Wild,
    }
}
