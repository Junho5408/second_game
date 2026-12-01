using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>item_decks.json kindDecks entry.</summary>
    public sealed class KindDeckDef
    {
        public KindDeckDef(ItemCategory category, IReadOnlyList<WeightedId> kinds)
        {
            Category = category;
            Kinds = ContentLists.Of(kinds);
        }

        public ItemCategory Category { get; }

        public IReadOnlyList<WeightedId> Kinds { get; }
    }
}
