using Origami.Core.Folding;
using Origami.Core.Recognition;

namespace Origami.Core.Game
{
    /// <summary>
    /// A finished piece on today's display (C-351, D-321). Immutable. <see cref="CopyIndex"/>, <see cref="Popular"/> and
    /// <see cref="Price"/> are fixed when the piece is displayed (A3-7) and equal the price it sells for tonight (appending never
    /// changes earlier slots, R-015).
    /// </summary>
    public sealed class DisplayedPiece
    {
        internal DisplayedPiece(string modelId, string bookId, Grade grade, double score, int percent, PaperState shape, int copyIndex,
            bool popular, int price)
        {
            ModelId = modelId;
            BookId = bookId;
            Grade = grade;
            Score = score;
            Percent = percent;
            Shape = shape;
            CopyIndex = copyIndex;
            Popular = popular;
            Price = price;
        }

        public string ModelId { get; }

        /// <summary>[T5] The book that holds the model.</summary>
        public string BookId { get; }

        /// <summary>★1~★3.</summary>
        public Grade Grade { get; }

        /// <summary>Match score s (0..1).</summary>
        public double Score { get; }

        /// <summary>Grading.Percent(Score).</summary>
        public int Percent { get; }

        /// <summary>The player's paper state at the moment of Finish (drawn on the counter).</summary>
        public PaperState Shape { get; }

        /// <summary>[T5] k = copies of the same model in display slots 1..this one (R-015).</summary>
        public int CopyIndex { get; }

        /// <summary>[T5] The model's book is today's popular book.</summary>
        public bool Popular { get; }

        /// <summary>[T5] Tonight's sale price (price tag value, A3-7).</summary>
        public int Price { get; }
    }
}
