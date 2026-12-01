namespace SpiritDepths.Core.Content
{
    /// <summary>Deck entry: id + weight (= card count).</summary>
    public sealed class WeightedId
    {
        public WeightedId(string id, int weight)
        {
            Id = id;
            Weight = weight;
        }

        /// <summary>Species/room/trap/item id, category name, or "@unchosen1"/"@unchosen2" in spawn decks.</summary>
        public string Id { get; }

        public int Weight { get; }
    }
}
