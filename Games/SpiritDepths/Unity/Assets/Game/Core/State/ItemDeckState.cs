using System.Collections.Generic;
using System.Collections.ObjectModel;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>Category deck + kind decks per category (R-024, DS-20 ITEMDECKS; kinds serialized in categoryDeck order).
    /// Empty state: Category null, no kinds.</summary>
    public sealed class ItemDeckState
    {
        private readonly Dictionary<ItemCategory, Deck> _kinds = new Dictionary<ItemCategory, Deck>();

        internal ItemDeckState()
        {
            Kinds = new ReadOnlyDictionary<ItemCategory, Deck>(_kinds);
        }

        /// <summary>null = not set up yet.</summary>
        public Deck Category { get; internal set; }

        public IReadOnlyDictionary<ItemCategory, Deck> Kinds { get; }

        /// <summary>Deep copy (decks cloned).</summary>
        public ItemDeckState Clone()
        {
            var c = new ItemDeckState { Category = Category?.Clone() };
            foreach (KeyValuePair<ItemCategory, Deck> kv in _kinds) c._kinds[kv.Key] = kv.Value.Clone();
            return c;
        }

        /// <summary>null removes the kind deck.</summary>
        internal void SetKind(ItemCategory category, Deck deck)
        {
            if (deck == null) _kinds.Remove(category);
            else _kinds[category] = deck;
        }
    }
}
