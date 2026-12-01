using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>item_decks.json (DS-11). One configuration for both the generation and the drop decks (R-024).</summary>
    public sealed class ItemDecksDef
    {
        public ItemDecksDef(IReadOnlyList<WeightedId> categoryDeck, IReadOnlyList<KindDeckDef> kindDecks, IReadOnlyList<GuaranteeBundleDef> bundles, string floorFruitItemId, string lampItemId, IReadOnlyList<int> lampFloors, IReadOnlyList<ItemCount> startBag, int dropChancePct)
        {
            CategoryDeck = ContentLists.Of(categoryDeck);
            KindDecks = ContentLists.Of(kindDecks);
            Bundles = ContentLists.Of(bundles);
            FloorFruitItemId = floorFruitItemId;
            LampItemId = lampItemId;
            LampFloors = ContentLists.Of(lampFloors);
            StartBag = ContentLists.Of(startBag);
            DropChancePct = dropChancePct;
        }

        /// <summary>Id = "dew" | "charm" | "fruit" | "ribbon" | "knot".</summary>
        public IReadOnlyList<WeightedId> CategoryDeck { get; }

        public IReadOnlyList<KindDeckDef> KindDecks { get; }

        public IReadOnlyList<GuaranteeBundleDef> Bundles { get; }

        public string FloorFruitItemId { get; }

        public string LampItemId { get; }

        public IReadOnlyList<int> LampFloors { get; }

        public IReadOnlyList<ItemCount> StartBag { get; }

        public int DropChancePct { get; }
    }
}
