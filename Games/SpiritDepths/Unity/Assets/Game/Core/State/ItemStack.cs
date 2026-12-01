using System;

namespace SpiritDepths.Core.State
{
    /// <summary>A stack of one item kind (bag slot or floor pile layer).</summary>
    public sealed class ItemStack
    {
        internal ItemStack(string itemId, int count)
        {
            ItemId = itemId ?? throw new ArgumentNullException(nameof(itemId));
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count), "stack count must be >= 1");
            Count = count;
        }

        public string ItemId { get; internal set; }

        public int Count { get; internal set; }
    }
}
