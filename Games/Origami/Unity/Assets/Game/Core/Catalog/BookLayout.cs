using System;

namespace Origami.Core.Catalog
{
    /// <summary>
    /// [shim T5→T11] The v2 static one-book layout, now a view of book B1 (ARCHITECTURE §15.6). Runtime only; Core code and Core tests
    /// use <see cref="BookCatalog.Find"/>(b) and the <see cref="BookDefinition"/> page layout instead.
    /// </summary>
    [Obsolete("v3 shim — T11에서 삭제: BookCatalog.Find(b) 쪽 배치")]
    public static class BookLayout
    {
        public const int ContentsPage = BookDefinition.ContentsPage, SymbolsPage = BookDefinition.SymbolsPage;

        private static BookDefinition B1 => BookCatalog.Find(BookIds.B1);

        /// <summary>B1 page count (27).</summary>
        public static int PageCount => B1.PageCount;

        /// <summary>Cover page of the model inside B1; 0 when the model is in another book.</summary>
        /// <exception cref="ArgumentException">unknown or null model ID.</exception>
        public static int CoverPage(string modelId)
        {
            if (ModelCatalog.IndexOf(modelId) < 0) throw new ArgumentException("unknown model ID " + (modelId ?? "null"), nameof(modelId));
            return B1.Contains(modelId) ? B1.CoverPage(modelId) : 0;
        }

        /// <summary>= B1.KindOf(page).</summary>
        /// <exception cref="ArgumentOutOfRangeException">page not in 0..PageCount − 1.</exception>
        public static BookPageKind KindOf(int page) => B1.KindOf(page);

        /// <summary>= B1.ModelAt(page).</summary>
        /// <exception cref="ArgumentOutOfRangeException">page not in 0..PageCount − 1.</exception>
        public static string ModelAt(int page) => B1.ModelAt(page);

        /// <summary>= B1.StepAt(page).</summary>
        /// <exception cref="ArgumentOutOfRangeException">page not in 0..PageCount − 1.</exception>
        public static int StepAt(int page) => B1.StepAt(page);

        /// <summary>= B1.ClampToSpread(page) (never throws).</summary>
        public static int ClampToSpread(int page) => B1.ClampToSpread(page);
    }
}
