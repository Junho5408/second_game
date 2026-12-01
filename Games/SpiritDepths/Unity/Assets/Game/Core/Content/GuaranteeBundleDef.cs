using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>item_decks.json guarantees entry. Item order = placement roll order.</summary>
    public sealed class GuaranteeBundleDef
    {
        public GuaranteeBundleDef(IReadOnlyList<int> floors, IReadOnlyList<ItemCount> items)
        {
            Floors = ContentLists.Of(floors);
            Items = ContentLists.Of(items);
        }

        public IReadOnlyList<int> Floors { get; }

        public IReadOnlyList<ItemCount> Items { get; }
    }
}
