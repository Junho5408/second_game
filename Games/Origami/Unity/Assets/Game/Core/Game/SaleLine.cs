using Origami.Core.Recognition;

namespace Origami.Core.Game
{
    /// <summary>One sold piece of the night settlement (C-351, D-322). Immutable.</summary>
    public sealed class SaleLine
    {
        internal SaleLine(string modelId, string bookId, Grade grade, bool popular, int copyIndex, int price)
        {
            ModelId = modelId;
            BookId = bookId;
            Grade = grade;
            Popular = popular;
            CopyIndex = copyIndex;
            Price = price;
        }

        public string ModelId { get; }

        /// <summary>[T5] The book that holds the model.</summary>
        public string BookId { get; }

        public Grade Grade { get; }

        /// <summary>The model's book was the popular book of the sale night.</summary>
        public bool Popular { get; }

        /// <summary>[T5] k: copies of the same model in display slots 1..i (R-015 saturation).</summary>
        public int CopyIndex { get; }

        /// <summary>R-015 price (= the piece's price tag, A3-7).</summary>
        public int Price { get; }
    }
}
