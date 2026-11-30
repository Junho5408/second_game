using Origami.Core.Recognition;

namespace Origami.Core.Run
{
    /// <summary>A displayed piece with its R-015 price (C-331): copy index k, popular-book flag and price. Immutable.</summary>
    public sealed class PricedSale
    {
        internal PricedSale(SaleItem item, int copyIndex, bool popular, int price)
        {
            ModelId = item.ModelId;
            BookId = item.BookId;
            Grade = item.Grade;
            CopyIndex = copyIndex;
            Popular = popular;
            Price = price;
        }

        public string ModelId { get; }
        public string BookId { get; }
        public Grade Grade { get; }

        /// <summary>k = number of pieces with the same model ID in display slots 1..i (grade ignored), 1-based.</summary>
        public int CopyIndex { get; }

        /// <summary>The piece's book is tonight's popular book.</summary>
        public bool Popular { get; }

        public int Price { get; }
    }
}
