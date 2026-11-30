using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Book;
using Origami.Core.Catalog;
using Origami.Core.Run;
using Origami.Core.Story;

namespace Origami.Runtime.Book
{
    /// <summary>What a book button does (<see cref="BookPanel.Press"/>).</summary>
    internal enum BookButtonKind
    {
        Contents = 0,    // → BookPanel.ClickContents(ModelId)
        Buy = 1,         // → BookPanel.ClickBuy()
        TurnBack = 2,    // → BookPanel.ClickTurn(−2)
        TurnForward = 3, // → BookPanel.ClickTurn(+2)
        Spine = 4,       // → BookPanel.ClickSpine(BookId)
    }

    /// <summary>One button of the book (label + what it does). Immutable.</summary>
    internal sealed class BookButton
    {
        public BookButton(BookButtonKind kind, string label, string modelId, string bookId = null, bool enabled = true)
        {
            Kind = kind;
            Label = label;
            ModelId = modelId;
            BookId = bookId;
            Enabled = enabled;
        }

        public BookButtonKind Kind { get; }
        public string Label { get; }

        /// <summary>Contents buttons: the model whose cover page they turn to.</summary>
        public string ModelId { get; }

        /// <summary>Buy and spine buttons: the book.</summary>
        public string BookId { get; }

        /// <summary>False = drawn dimmed (a locked book's "사기" while money &lt; price, C-392); pressing it still asks Core.</summary>
        public bool Enabled { get; }
    }

    /// <summary>
    /// Pre-built drawing model of one page (made in <see cref="BookPanel.Prepare"/>, drawn by <see cref="BookPanel.Draw"/>):
    /// title, text lines, buttons, the page-0 entry silhouettes, the B3 margin note and whether a picture
    /// (<see cref="BookPanel.DiagramTexture"/>) belongs to the page. Strings are built outside OnGUI (CODING_CONVENTION UI); tests
    /// read this model instead of screen pixels.
    /// </summary>
    internal sealed class BookPageView
    {
        private static readonly IReadOnlyList<ContentsEntry> NoEntries = new ReadOnlyCollection<ContentsEntry>(new ContentsEntry[0]);

        private BookPageView(BookPage page, string title, List<string> lines, List<BookButton> buttons, bool hasPicture,
            IReadOnlyList<ContentsEntry> silhouettes, string marginText)
        {
            Page = page;
            Title = title ?? "";
            Lines = lines.AsReadOnly();
            Buttons = buttons.AsReadOnly();
            HasPicture = hasPicture;
            Silhouettes = silhouettes ?? NoEntries;
            MarginText = marginText ?? "";
        }

        public BookPage Page { get; }
        public string Title { get; }
        public IReadOnlyList<string> Lines { get; }
        public IReadOnlyList<BookButton> Buttons { get; }
        public bool HasPicture { get; }

        /// <summary>
        /// Page 0 of a locked book: the models whose grey silhouettes are drawn (book order, <see cref="BookPanel.EntryTexture"/>);
        /// empty on every other page (a readable book's contents are buttons).
        /// </summary>
        public IReadOnlyList<ContentsEntry> Silhouettes { get; }

        /// <summary>B3 page 0: the S4 pencil note of the master (drawn with the paper-crane mark); otherwise "".</summary>
        public string MarginText { get; }

        /// <summary>A margin note is drawn (with the crane mark).</summary>
        public bool HasMargin => MarginText.Length > 0;

        /// <summary>
        /// Builds the view of a page. <paramref name="money"/> dims "사기" when it is below the price; <paramref name="nextQuota"/> is
        /// printed on a locked cover (null → no line).
        /// </summary>
        public static BookPageView Build(BookPage page, int money, QuotaInfo nextQuota)
        {
            var lines = new List<string>();
            var buttons = new List<BookButton>();
            IReadOnlyList<ContentsEntry> silhouettes = null;
            string margin = null;
            string title = "";
            bool picture = false;
            string name = page.ModelId != null ? NameOf(page.ModelId) : "";

            switch (page.Kind)
            {
                case BookPageKind.Contents:
                case BookPageKind.Note:
                {
                    var book = page.Book;
                    if (page.Kind == BookPageKind.Note)
                    {
                        title = StoryCatalog.LastPageTitle;
                        var note = StoryCatalog.Find(page.NoteBeatId ?? StoryBeatIds.S10);
                        if (note != null && note.Text.Length > 0) lines.Add(note.Text);
                    }
                    else if (book != null)
                    {
                        title = BookTexts.BookTitle(book.Name);
                        string teaches = BookTexts.Teaches(book.Teaches);
                        if (teaches.Length > 0) lines.Add(teaches);
                    }
                    if (book == null) break;
                    if (book.Owned)
                    {
                        foreach (var e in book.Entries)
                            buttons.Add(new BookButton(BookButtonKind.Contents, BookTexts.ContentsLabel(e), e.ModelId, book.BookId));
                    }
                    else
                    {
                        // Locked book (C-392): name, line, grey silhouettes, price, money, next quota and "사기".
                        silhouettes = book.Entries;
                        lines.Add(BookTexts.BookPrice(book.Price));
                        lines.Add(BookTexts.Money(money));
                        string quota = BookTexts.NextQuota(nextQuota);
                        if (quota.Length > 0) lines.Add(quota);
                        if (book.Buyable)
                            buttons.Add(new BookButton(BookButtonKind.Buy, BookTexts.Buy, null, book.BookId, money >= book.Price));
                    }
                    if (page.Kind == BookPageKind.Contents && book.MarginBeatId != null)
                    {
                        var beat = StoryCatalog.Find(book.MarginBeatId);
                        if (beat != null) margin = beat.Text;
                    }
                    break;
                }
                case BookPageKind.Symbols:
                    if (page.Sealed)
                    {
                        lines.Add(BookTexts.Sealed);
                        break;
                    }
                    title = BookTexts.SymbolsTitle;
                    lines.AddRange(BookTexts.SymbolLabels);
                    picture = true;
                    break;
                case BookPageKind.Cover:
                    var c = page.Cover;
                    if (page.Sealed || c == null)
                    {
                        lines.Add(BookTexts.Sealed);
                        break;
                    }
                    title = c.Name;
                    picture = true;
                    lines.Add(BookTexts.Difficulty(c.Difficulty));
                    lines.Add(BookTexts.ActionCount(c.ActionCount));
                    lines.Add(BookTexts.Techniques(c.Techniques));
                    if (page.BookId != BookIds.Boss) lines.Add(BookTexts.BasePrice(c.BasePrice));
                    break;
                case BookPageKind.Step:
                    if (page.Sealed)
                    {
                        lines.Add(BookTexts.Sealed);
                        break;
                    }
                    title = name + "  " + page.StepLabel;
                    picture = page.Diagram != null;
                    if (page.Diagram != null)
                    {
                        lines.Add(BookTexts.ActionLine(page.Diagram.Step));
                        lines.Add(page.Diagram.Text ?? "");
                    }
                    break;
                default: // Complete
                    if (page.Sealed)
                    {
                        lines.Add(BookTexts.Sealed);
                        break;
                    }
                    title = BookTexts.CompleteTitle(name);
                    picture = page.CompleteShape != null;
                    var model = ModelCatalog.Find(page.ModelId);
                    if (page.BookId == BookIds.Boss) lines.Add(BookTexts.MasterDragon);
                    else if (model != null) lines.Add(BookTexts.CompletePrice(model.BasePrice));
                    break;
            }
            return new BookPageView(page, title, lines, buttons, picture, silhouettes, margin);
        }

        private static string NameOf(string id)
        {
            var m = ModelCatalog.Find(id);
            return m != null ? m.DisplayName : "";
        }
    }
}
