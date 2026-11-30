using System;
using System.Collections.Generic;
using System.Globalization;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Geometry;

namespace Origami.Core.Book
{
    /// <summary>
    /// Book page contents (C-321, R-010, F-007, F-008, CONTENT §3, D-313). Pure: the page content is not game state, it is
    /// recomputed from (book, page, owned books). Diagrams come from the reference sequences run through the Core engine (D-111).
    /// </summary>
    public static class BookPages
    {
        /// <summary>
        /// [T3] Content of page 0..PageCount − 1 of a v3 book (C-321 table). readable = BOSS ∨ the book is in
        /// <paramref name="ownedBookIds"/> (Ordinal; null/unknown/duplicate entries are ignored). A book that is not readable
        /// shows only page 0 (its cover: name, line, price, grey silhouettes, "사기"); every other page is sealed with no
        /// drawing data (model ID, kind and step numbers stay).
        /// </summary>
        /// <exception cref="ArgumentException">bookId is null or unknown.</exception>
        /// <exception cref="ArgumentOutOfRangeException">page not in 0..PageCount − 1 of that book.</exception>
        /// <exception cref="ArgumentNullException">ownedBookIds is null.</exception>
        public static BookPage Get(string bookId, int page, IEnumerable<string> ownedBookIds)
        {
            var book = BookCatalog.Find(bookId);
            if (book == null) throw new ArgumentException("unknown book ID " + (bookId ?? "null"), nameof(bookId));
            if (page < 0 || page >= book.PageCount) throw new ArgumentOutOfRangeException(nameof(page));
            if (ownedBookIds == null) throw new ArgumentNullException(nameof(ownedBookIds));
            bool readable = !book.Sellable || Owns(ownedBookIds, book.Id);

            var kind = book.KindOf(page);
            switch (kind)
            {
                case BookPageKind.Contents:
                case BookPageKind.Note:
                    var contents = BookContentsOf(book, readable);
                    var entries = new ContentsEntry[contents.Entries.Count];
                    for (int i = 0; i < entries.Length; i++) entries[i] = contents.Entries[i];
                    return new BookPage(book.Id, page, kind, null, false, 0, 0, null, null, null, entries, contents,
                        kind == BookPageKind.Note ? book.MarginBeatId : null);
                case BookPageKind.Symbols:
                    return new BookPage(book.Id, page, kind, null, !readable, 0, 0, null, null, null, null, null, null);
            }

            string id = book.ModelAt(page);
            ModelDefinition model = null;
            foreach (var m in book.Models)
                if (string.Equals(m.Id, id, StringComparison.Ordinal)) model = m;
            switch (kind)
            {
                case BookPageKind.Cover:
                    // v2 members PagePrice/Owned/Buyable (shim T5→T11): book price / true / false — a cover is only shown readable.
                    var cover = readable
                        ? new CoverInfo(model.Id, model.DisplayName, model.ReferenceState, model.CoverRotationDeg, model.Difficulty,
                            model.ActionCount, model.Techniques, model.BasePrice, book.Price, true)
                        : null;
                    return new BookPage(book.Id, page, kind, id, !readable, 0, 0, null, cover, null, null, null, null);
                case BookPageKind.Step:
                    int step = book.StepAt(page);
                    return new BookPage(book.Id, page, kind, id, !readable, step, model.ActionCount,
                        readable ? Diagram(model, step, model.StateBeforeStep) : null, null, null, null, null, null);
                default:
                    return new BookPage(book.Id, page, kind, id, !readable, 0, 0, null, null, readable ? model.ReferenceState : null,
                        null, null, null);
            }
        }

        /// <summary>
        /// [shim T5→T11] v2 one-book view for the Runtime = <c>Get(B1, page, books of the owned models)</c> (ARCHITECTURE §15.6).
        /// B1 is always among those books (every v3 run owns B1, R-002), so the view never seals a B1 page — v2 callers that pass an
        /// empty list for "just the picture" (World/BoardView) still get the cover data instead of a null cover.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">page not in 0..B1 PageCount − 1.</exception>
        /// <exception cref="ArgumentNullException">ownedModelIds is null.</exception>
        [Obsolete("v3 shim — T11에서 삭제: Get(bookId, page, ownedBookIds)")]
        public static BookPage Get(int page, IEnumerable<string> ownedModelIds)
        {
            if (ownedModelIds == null) throw new ArgumentNullException(nameof(ownedModelIds));
            var books = new List<string> { BookIds.B1 };
            foreach (var id in ownedModelIds)
            {
                string b = BookCatalog.BookOf(id);
                if (b != null) books.Add(b);
            }
            return Get(BookIds.B1, page, books);
        }

        internal static string Label(int step, int total) =>
            step.ToString(CultureInfo.InvariantCulture) + " / " + total.ToString(CultureInfo.InvariantCulture);

        private static bool Owns(IEnumerable<string> bookIds, string bookId)
        {
            foreach (var id in bookIds)
                if (string.Equals(id, bookId, StringComparison.Ordinal)) return true;
            return false;
        }

        private static BookContents BookContentsOf(BookDefinition book, bool readable)
        {
            var entries = new ContentsEntry[book.Models.Count];
            for (int i = 0; i < entries.Length; i++)
            {
                var m = book.Models[i];
                // v2 members Owned/PagePrice (shim T5→T11) = the book is owned / the book price.
                entries[i] = new ContentsEntry(m.Id, m.DisplayName, readable, book.Price, book.CoverPage(m.Id), m.ReferenceState,
                    m.CoverRotationDeg);
            }
            return new BookContents(book.Id, book.DisplayName, book.Teaches, book.Price, readable, book.Sellable && !readable,
                book.MarginBeatId, book.ColorHex, entries);
        }

        /// <param name="stateBefore">1-based state before step n (the catalogue's cached states — diagrams share them).</param>
        private static StepDiagram Diagram(ModelDefinition model, int stepNumber, Func<int, PaperState> stateBefore)
        {
            var step = model.Steps[stepNumber - 1];
            var before = stateBefore(stepNumber);
            var after = stateBefore(stepNumber + 1);
            int folds = 0, creases = 0;
            for (int i = 0; i < stepNumber - 1; i++)
            {
                if (model.Steps[i].Kind == FoldStepKind.Fold) folds++;
                else if (model.Steps[i].Kind == FoldStepKind.Crease) creases++;
            }
            // Reference steps always cross the paper (catalogue tests, D-111); a missing line would be a catalogue bug.
            if (!LineOnPaper.TryGet(before, step.Grab, step.Drop, out var a, out var b))
                throw new InvalidOperationException("reference step without a fold line: " + model.Id + " " + stepNumber);
            var snap = DropSnap.Snap(before, step.Grab, step.Drop);
            Vec2[] anchors;
            switch (snap.Kind)
            {
                case SnapKind.Point: anchors = new[] { snap.AnchorA }; break;
                case SnapKind.Line: anchors = new[] { snap.AnchorA, snap.AnchorB }; break;
                default: anchors = new Vec2[0]; break;
            }
            return new StepDiagram(step, before, after, folds, creases, a, b, snap.Kind, anchors, model.StepTexts[stepNumber - 1]);
        }
    }
}
