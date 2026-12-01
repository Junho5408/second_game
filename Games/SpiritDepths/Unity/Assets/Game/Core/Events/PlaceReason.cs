namespace SpiritDepths.Core.Events
{
    /// <summary>Why items were placed on the floor.</summary>
    public enum PlaceReason
    {
        Drop,
        Loot,
        KnotFall,
        Reward,
        Thrown,
        BagOverflow,
    }
}
