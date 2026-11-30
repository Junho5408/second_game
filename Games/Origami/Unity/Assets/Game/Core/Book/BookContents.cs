using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Origami.Core.Book
{
    /// <summary>
    /// [T3] Page-0 data of a book (C-321, D-313): the contents page, the cover of a locked book (grey silhouettes, price, "사기")
    /// and the BOSS note page share it. The next quota on a locked cover is drawn by Runtime from the game snapshot (C-392).
    /// Immutable.
    /// </summary>
    public sealed class BookContents
    {
        internal BookContents(string bookId, string name, string teaches, int price, bool owned, bool buyable, string marginBeatId,
            string colorHex, ContentsEntry[] entries)
        {
            BookId = bookId;
            Name = name;
            Teaches = teaches;
            Price = price;
            Owned = owned;
            Buyable = buyable;
            MarginBeatId = marginBeatId;
            ColorHex = colorHex;
            Entries = new ReadOnlyCollection<ContentsEntry>((ContentsEntry[])entries.Clone());
        }

        public string BookId { get; }

        /// <summary>Book name without 「」.</summary>
        public string Name { get; }

        /// <summary>"가르치는 것" line (BOSS "").</summary>
        public string Teaches { get; }

        public int Price { get; }

        /// <summary>= readable (owned, or BOSS).</summary>
        public bool Owned { get; }

        /// <summary>Sellable ∧ !Owned (the money check is Runtime's: the button is dimmed).</summary>
        public bool Buyable { get; }

        /// <summary>B3 "S4", BOSS "S10", otherwise null.</summary>
        public string MarginBeatId { get; }

        /// <summary>"#RRGGBB".</summary>
        public string ColorHex { get; }

        /// <summary>Models in book order.</summary>
        public IReadOnlyList<ContentsEntry> Entries { get; }
    }
}
