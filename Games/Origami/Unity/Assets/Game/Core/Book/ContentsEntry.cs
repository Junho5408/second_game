using Origami.Core.Folding;

namespace Origami.Core.Book
{
    /// <summary>
    /// One line of the contents page (C-160, C-321, CONTENT §3: name, small silhouette, cover page). Immutable.
    /// v2 meaning of <see cref="Owned"/> / <see cref="PagePrice"/>: per model page; on v3 pages: the book is owned / the book price.
    /// </summary>
    public sealed class ContentsEntry
    {
        internal ContentsEntry(string modelId, string name, bool owned, int pagePrice, int coverPage, PaperState silhouette,
            double rotationDeg)
        {
            ModelId = modelId;
            Name = name;
            Owned = owned;
            PagePrice = pagePrice;
            CoverPage = coverPage;
            Silhouette = silhouette;
            RotationDeg = rotationDeg;
        }

        public string ModelId { get; }
        public string Name { get; }
        public bool Owned { get; }
        public int PagePrice { get; }

        /// <summary>Page of the model's cover inside its book (a contents click turns to it, R-010).</summary>
        public int CoverPage { get; }

        /// <summary>[T3] Reference state of the model (drawn grey on a locked book's cover).</summary>
        public PaperState Silhouette { get; }

        /// <summary>[T3] Picture rotation (= the cover rotation).</summary>
        public double RotationDeg { get; }
    }
}
