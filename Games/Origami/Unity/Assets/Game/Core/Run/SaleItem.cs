using System;
using Origami.Core.Recognition;

namespace Origami.Core.Run
{
    /// <summary>
    /// One displayed piece as input of <see cref="NightRules"/> (C-331). Model and book are plain IDs and the base price an integer,
    /// because Run does not reference Catalog (ARCHITECTURE §15.2). Immutable.
    /// </summary>
    public sealed class SaleItem
    {
        /// <exception cref="ArgumentException">modelId or bookId null or empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">basePrice &lt; 0, or grade not ★1..★3.</exception>
        public SaleItem(string modelId, string bookId, int basePrice, Grade grade)
        {
            if (string.IsNullOrEmpty(modelId)) throw new ArgumentException("model ID is null or empty", nameof(modelId));
            if (string.IsNullOrEmpty(bookId)) throw new ArgumentException("book ID is null or empty", nameof(bookId));
            if (basePrice < 0) throw new ArgumentOutOfRangeException(nameof(basePrice), basePrice, "base price < 0");
            if (grade != Grade.Star1 && grade != Grade.Star2 && grade != Grade.Star3)
                throw new ArgumentOutOfRangeException(nameof(grade), grade, "grade must be ★1..★3");
            ModelId = modelId;
            BookId = bookId;
            BasePrice = basePrice;
            Grade = grade;
        }

        public string ModelId { get; }
        public string BookId { get; }
        public int BasePrice { get; }
        public Grade Grade { get; }
    }
}
