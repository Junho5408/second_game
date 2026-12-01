namespace SpiritDepths.Core.Content
{
    /// <summary>Item id + count (guarantees, start bag, boss reward).</summary>
    public sealed class ItemCount
    {
        public ItemCount(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }

        public string ItemId { get; }

        public int Count { get; }
    }
}
