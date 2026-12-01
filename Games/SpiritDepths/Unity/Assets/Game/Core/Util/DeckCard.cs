using System;

namespace SpiritDepths.Core.Util
{
    /// <summary>One card kind of a <see cref="Deck"/>. Weight = number of copies (≥ 1).</summary>
    public sealed class DeckCard
    {
        public DeckCard(string id, int weight)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            if (weight < 1) throw new ArgumentOutOfRangeException(nameof(weight), "deck card weight must be >= 1");
            Weight = weight;
            Remaining = weight;
        }

        public string Id { get; }
        public int Weight { get; }

        /// <summary>Copies of this card left in the current cycle.</summary>
        public int Remaining { get; internal set; }
    }
}
