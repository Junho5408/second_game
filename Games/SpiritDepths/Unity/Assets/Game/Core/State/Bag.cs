using System;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// The party bag: 16 slots (R-022, DS-20 "bag"). Same-kind items stack up to the item's stackMax (20); a kind that
    /// exceeds it uses another slot. Read-only outside Core.
    /// </summary>
    public sealed class Bag
    {
        /// <summary>Must equal balance.json bagSlots (checked by the validator).</summary>
        public const int Slots = 16;

        private readonly ItemStack[] _slots = new ItemStack[Slots];

        internal Bag()
        {
        }

        /// <summary>Slot content; empty slot → null. Slot outside 0..15 → <see cref="ArgumentOutOfRangeException"/>.</summary>
        public ItemStack this[int slot]
        {
            get
            {
                CheckSlot(slot);
                return _slots[slot];
            }
        }

        /// <summary>Total count of <paramref name="itemId"/> over all slots.</summary>
        public int Count(string itemId)
        {
            int n = 0;
            for (int i = 0; i < Slots; i++)
            {
                if (_slots[i] != null && string.Equals(_slots[i].ItemId, itemId, StringComparison.Ordinal)) n += _slots[i].Count;
            }
            return n;
        }

        public int FreeSlots
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Slots; i++)
                {
                    if (_slots[i] == null) n++;
                }
                return n;
            }
        }

        /// <summary>
        /// How many of <paramref name="count"/> would fit (R-022): first the room left in existing slots of the same kind
        /// (up to <paramref name="stackMax"/>), then empty slots of <paramref name="stackMax"/> each.
        /// </summary>
        public int CanAccept(string itemId, int count, int stackMax)
        {
            Check(itemId, count, stackMax);
            long room = 0;
            for (int i = 0; i < Slots; i++)
            {
                ItemStack s = _slots[i];
                if (s == null) room += stackMax;
                else if (string.Equals(s.ItemId, itemId, StringComparison.Ordinal) && s.Count < stackMax) room += stackMax - s.Count;
            }
            return (int)Math.Min(room, count);
        }

        /// <summary>Puts up to <paramref name="count"/> in (same-kind slots in slot order, then empty slots in slot order);
        /// returns how many were actually put in.</summary>
        internal int Add(string itemId, int count, int stackMax)
        {
            Check(itemId, count, stackMax);
            int left = count;
            for (int i = 0; i < Slots && left > 0; i++)
            {
                ItemStack s = _slots[i];
                if (s == null || !string.Equals(s.ItemId, itemId, StringComparison.Ordinal) || s.Count >= stackMax) continue;
                int put = Math.Min(left, stackMax - s.Count);
                s.Count += put;
                left -= put;
            }
            for (int i = 0; i < Slots && left > 0; i++)
            {
                if (_slots[i] != null) continue;
                int put = Math.Min(left, stackMax);
                _slots[i] = new ItemStack(itemId, put);
                left -= put;
            }
            return count - left;
        }

        /// <summary>Removes <paramref name="count"/> from a slot; the slot empties at 0. More than the slot holds → exception.</summary>
        internal void RemoveAt(int slot, int count)
        {
            CheckSlot(slot);
            ItemStack s = _slots[slot];
            if (s == null) throw new InvalidOperationException("bag slot " + slot + " is empty");
            if (count < 1 || count > s.Count) throw new ArgumentOutOfRangeException(nameof(count), "slot " + slot + " holds " + s.Count);
            s.Count -= count;
            if (s.Count == 0) _slots[slot] = null;
        }

        /// <summary>Overwrites a slot (null itemId = empty). For decoding and swaps; no stacking rules applied.</summary>
        internal void SetSlot(int slot, string itemId, int count)
        {
            CheckSlot(slot);
            _slots[slot] = itemId == null ? null : new ItemStack(itemId, count);
        }

        private static void CheckSlot(int slot)
        {
            if (slot < 0 || slot >= Slots) throw new ArgumentOutOfRangeException(nameof(slot), "bag slot must be 0.." + (Slots - 1));
        }

        private static void Check(string itemId, int count, int stackMax)
        {
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (stackMax < 1) throw new ArgumentOutOfRangeException(nameof(stackMax));
        }
    }
}
