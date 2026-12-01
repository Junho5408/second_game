using System;
using System.Collections.Generic;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>Items lying on one cell (R-022): stacks bottom → top, the last placed is on top (LIFO).</summary>
    public sealed class ItemPile
    {
        private readonly List<ItemStack> _stacks = new List<ItemStack>();

        internal ItemPile(Pos cell)
        {
            Cell = cell;
            Stacks = _stacks.AsReadOnly();
        }

        public Pos Cell { get; }

        /// <summary>[0] = bottom, last = top. Never empty while the pile is on the floor.</summary>
        public IReadOnlyList<ItemStack> Stacks { get; }

        /// <summary>Top stack; empty pile → null.</summary>
        public ItemStack Top => _stacks.Count == 0 ? null : _stacks[_stacks.Count - 1];

        /// <summary>Places on top; the same kind on top merges into that stack (R-022).</summary>
        internal void Push(string itemId, int count)
        {
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            ItemStack top = Top;
            if (top != null && string.Equals(top.ItemId, itemId, StringComparison.Ordinal)) top.Count += count;
            else _stacks.Add(new ItemStack(itemId, count));
        }

        /// <summary>Takes <paramref name="count"/> from the top stack (the stack disappears at 0).</summary>
        internal void TakeTop(int count)
        {
            ItemStack top = Top;
            if (top == null) throw new InvalidOperationException("pile at " + Cell + " is empty");
            if (count < 1 || count > top.Count) throw new ArgumentOutOfRangeException(nameof(count), "top stack holds " + top.Count);
            top.Count -= count;
            if (top.Count == 0) _stacks.RemoveAt(_stacks.Count - 1);
        }
    }
}
