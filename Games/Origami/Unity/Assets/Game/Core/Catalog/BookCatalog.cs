using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Catalog.Books;

namespace Origami.Core.Catalog
{
    /// <summary>
    /// v3 book catalogue (C-320 [T3], A3-1, D-310, D-311, D-314): the six shelf books and the BOSS pages, built once from the book
    /// files <c>Core/Catalog/Books/Book1..Book6.cs</c> and <c>BossBook.cs</c> (each later task edits only its own book file).
    /// Catalogue order = book Order, then book order (R-012 tie order); <see cref="ModelDefinition.Order"/> is that position + 1.
    /// Until T5 the v2 <see cref="ModelCatalog"/> keeps its own five instances; the models here are separate v3 instances.
    /// </summary>
    public static class BookCatalog
    {
        private static readonly BookDefinition[] BookArray = CreateBooks();

        private static readonly IReadOnlyList<BookDefinition> BookList = new ReadOnlyCollection<BookDefinition>(BookArray);

        private static readonly IReadOnlyList<BookDefinition> ShelfList = CreateShelf();

        // D-314 / R-015: popular book of nights 1..12 (13 = boss night, none).
        private static readonly IReadOnlyList<string> Popular = new ReadOnlyCollection<string>(new[]
        {
            BookIds.B1, BookIds.B2, BookIds.B1, BookIds.B3, BookIds.B2, BookIds.B4,
            BookIds.B3, BookIds.B5, BookIds.B4, BookIds.B6, BookIds.B5, BookIds.B6,
        });

        /// <summary>B1..B6, BOSS (Order).</summary>
        public static IReadOnlyList<BookDefinition> Books => BookList;

        /// <summary>B1..B6.</summary>
        public static IReadOnlyList<BookDefinition> ShelfBooks => ShelfList;

        /// <summary>The book (Ordinal), or null for null/unknown IDs.</summary>
        public static BookDefinition Find(string bookId)
        {
            if (bookId == null) return null;
            foreach (var b in BookArray)
                if (string.Equals(b.Id, bookId, StringComparison.Ordinal)) return b;
            return null;
        }

        /// <summary>ID of the book that holds the model; null for null/unknown IDs.</summary>
        public static string BookOf(string modelId)
        {
            if (modelId == null) return null;
            foreach (var b in BookArray)
                if (b.Contains(modelId)) return b.Id;
            return null;
        }

        /// <summary>
        /// Model IDs of the given books in catalogue order (book Order, then book order) — the recognition candidates (R-013, A3-11).
        /// null, unknown and duplicate entries are ignored (Ordinal).
        /// </summary>
        /// <exception cref="ArgumentNullException">bookIds is null.</exception>
        public static IReadOnlyList<string> ModelIdsOf(IEnumerable<string> bookIds)
        {
            if (bookIds == null) throw new ArgumentNullException(nameof(bookIds));
            var wanted = new bool[BookArray.Length];
            foreach (var id in bookIds)
            {
                if (id == null) continue;
                for (int i = 0; i < BookArray.Length; i++)
                    if (string.Equals(BookArray[i].Id, id, StringComparison.Ordinal)) wanted[i] = true;
            }
            var ids = new List<string>();
            for (int i = 0; i < BookArray.Length; i++)
                if (wanted[i])
                    foreach (var m in BookArray[i].Models) ids.Add(m.Id);
            return new ReadOnlyCollection<string>(ids);
        }

        /// <summary>12 entries, [0] = night 1 (R-015).</summary>
        public static IReadOnlyList<string> PopularBookByDay => Popular;

        /// <summary>Popular book of day 1..12; null on day 13 (boss night).</summary>
        /// <exception cref="ArgumentOutOfRangeException">day not in 1..13.</exception>
        public static string PopularBookId(int day)
        {
            if (day < 1 || day > Popular.Count + 1) throw new ArgumentOutOfRangeException(nameof(day));
            return day == Popular.Count + 1 ? null : Popular[day - 1];
        }

        private static BookDefinition[] CreateBooks()
        {
            // Book order = shelf order (B1 left), BOSS last (D-310).
            var drafts = new[] { Book1.Create(), Book2.Create(), Book3.Create(), Book4.Create(), Book5.Create(), Book6.Create(), BossBook.Create() };
            var books = new BookDefinition[drafts.Length];
            int order = 0;
            for (int b = 0; b < drafts.Length; b++)
            {
                var d = drafts[b];
                bool initiallyOwned = string.Equals(d.Id, BookIds.B1, StringComparison.Ordinal);
                bool sellable = !string.Equals(d.Id, BookIds.Boss, StringComparison.Ordinal);
                var models = new ModelDefinition[d.Models.Length];
                for (int i = 0; i < models.Length; i++)
                {
                    var m = d.Models[i];
                    order++;
                    // PagePrice / InitiallyOwned are v2 members (deleted in T5): on v3 instances they mirror the book.
                    models[i] = new ModelDefinition(order, m.Id, m.DisplayName, d.Id, m.BasePrice, d.Price, initiallyOwned, m.Difficulty,
                        m.Techniques, m.CoverRotationDeg, m.Steps, m.Texts);
                }
                books[b] = new BookDefinition(b + 1, d.Id, d.DisplayName, d.Price, initiallyOwned, sellable, d.Teaches, d.MarginBeatId,
                    d.ColorHex, models);
            }
            return books;
        }

        private static IReadOnlyList<BookDefinition> CreateShelf()
        {
            var shelf = new List<BookDefinition>();
            foreach (var b in BookArray)
                if (BookIds.IsShelfBook(b.Id)) shelf.Add(b);
            return new ReadOnlyCollection<BookDefinition>(shelf);
        }
    }
}
