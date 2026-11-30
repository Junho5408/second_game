using System;
using System.Collections.Generic;
using Origami.Core.Catalog;
using Origami.Core.Economy;

namespace Origami.Core.Game
{
    /// <summary>
    /// The part of the game state a chapter snapshot copies (D-320 "RunData", R-023, A3-4). Mutable, owned by one
    /// <see cref="OrigamiGame"/>; <see cref="Clone"/> makes the snapshot copy (arrays and lists deep, immutable values shared).
    /// Everything not here (mode, open book, the sheet, the display, the ending, the retry bookkeeping) is scene state.
    /// </summary>
    internal sealed class RunData
    {
        internal int Day;
        internal int Money;
        internal int SheetsLeft;

        /// <summary>Owned flags by <see cref="BookCatalog.Books"/> index (BOSS never owned).</summary>
        internal bool[] Owned;

        internal string CurrentBookId;

        /// <summary>Current (even) page by <see cref="BookCatalog.Books"/> index.</summary>
        internal int[] Pages;

        internal bool FreeSheetAvailable;
        internal bool TutorialFinished;
        internal bool HasSat;
        internal CompletionCounts Completions;
        internal SalesCounts Sales;
        internal int Failures;
        internal int TotalSales;
        internal int TotalPaperCost;
        internal int TotalBookCost;
        internal int TotalOilCost;
        internal int QuotasPaidCount;
        internal int QuotasPaidTotal;
        internal List<string> StoryLog;
        internal bool LampOil;

        /// <summary>R-002 start values (D-320 "NewRun 값"); the story log is empty (NewRun fires S1·S2 itself).</summary>
        internal static RunData Start()
        {
            var books = BookCatalog.Books;
            var data = new RunData
            {
                Day = 1,
                Money = RuleConstants.StartMoney,
                SheetsLeft = RuleConstants.DailySheets,
                Owned = new bool[books.Count],
                CurrentBookId = BookIds.B1,
                Pages = new int[books.Count],
                FreeSheetAvailable = true,
                Completions = CompletionCounts.Empty,
                Sales = SalesCounts.Empty,
                TotalOilCost = 0,
                StoryLog = new List<string>(),
                LampOil = false,
            };
            for (int i = 0; i < books.Count; i++) data.Owned[i] = books[i].InitiallyOwned;
            return data;
        }

        /// <summary>Copy for a chapter snapshot / RestoreChapter (no shared mutable parts).</summary>
        internal RunData Clone()
        {
            var copy = (RunData)MemberwiseClone();
            copy.Owned = (bool[])Owned.Clone();
            copy.Pages = (int[])Pages.Clone();
            copy.StoryLog = new List<string>(StoryLog);
            return copy;
        }

        internal int OwnedCount
        {
            get
            {
                int n = 0;
                foreach (var o in Owned) if (o) n++;
                return n;
            }
        }

        internal bool Owns(string bookId)
        {
            int i = BookIndex(bookId);
            return i >= 0 && Owned[i];
        }

        internal List<string> OwnedIds()
        {
            var ids = new List<string>();
            var books = BookCatalog.Books;
            for (int i = 0; i < books.Count; i++)
                if (Owned[i]) ids.Add(books[i].Id);
            return ids;
        }

        /// <summary>Index in <see cref="BookCatalog.Books"/> (Ordinal), −1 for null/unknown IDs.</summary>
        internal static int BookIndex(string bookId)
        {
            if (bookId == null) return -1;
            var books = BookCatalog.Books;
            for (int i = 0; i < books.Count; i++)
                if (string.Equals(books[i].Id, bookId, StringComparison.Ordinal)) return i;
            return -1;
        }
    }
}
