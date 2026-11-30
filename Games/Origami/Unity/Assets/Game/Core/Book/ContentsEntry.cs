using System;
using Origami.Core.Folding;

namespace Origami.Core.Book
{
    /// <summary>
    /// One line of the contents page (C-321, CONTENT §3: name, small silhouette, cover page). Immutable.
    /// </summary>
    public sealed class ContentsEntry
    {
        private readonly bool _owned;
        private readonly int _pagePrice;

        internal ContentsEntry(string modelId, string name, bool owned, int pagePrice, int coverPage, PaperState silhouette,
            double rotationDeg)
        {
            ModelId = modelId;
            Name = name;
            _owned = owned;
            _pagePrice = pagePrice;
            CoverPage = coverPage;
            Silhouette = silhouette;
            RotationDeg = rotationDeg;
        }

        public string ModelId { get; }
        public string Name { get; }

        /// <summary>[shim T5→T11] The book can be read (owned).</summary>
        [Obsolete("v3 shim — T11에서 삭제: BookContents.Owned")]
        public bool Owned => _owned;

        /// <summary>[shim T5→T11] The book price.</summary>
        [Obsolete("v3 shim — T11에서 삭제: BookContents.Price")]
        public int PagePrice => _pagePrice;

        /// <summary>Page of the model's cover inside its book (a contents click turns to it, R-010).</summary>
        public int CoverPage { get; }

        /// <summary>[T3] Reference state of the model (drawn grey on a locked book's cover).</summary>
        public PaperState Silhouette { get; }

        /// <summary>[T3] Picture rotation (= the cover rotation).</summary>
        public double RotationDeg { get; }
    }
}
