using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Run;

namespace Origami.Core.Game
{
    /// <summary>
    /// Immutable view of the whole game state (C-351, D-320). A new object is made for every accepted command; a rejected command
    /// leaves the same instance in <see cref="OrigamiGame.Snapshot"/>. Lists are read-only copies.
    /// </summary>
    public sealed class GameSnapshot
    {
        private readonly int[] _pages;   // by BookCatalog.Books index

        internal GameSnapshot(RunData run, WorkshopMode mode, bool bookOpen, SheetSnapshot sheet, IList<DisplayedPiece> display,
            int retryCount, int retryChapter, RunEndReason endReason, string endingId, bool epilogue, BossState boss)
        {
            Day = run.Day;
            Money = run.Money;
            SheetsLeft = run.SheetsLeft;
            Mode = mode;
            BookOpen = bookOpen;
            CurrentBookId = run.CurrentBookId;
            _pages = (int[])run.Pages.Clone();
            BookPage = _pages[RunData.BookIndex(run.CurrentBookId)];
            var owned = new List<string>();
            var books = BookCatalog.Books;
            for (int i = 0; i < books.Count; i++)
                if (run.Owned[i]) owned.Add(books[i].Id);
            OwnedBookIds = new ReadOnlyCollection<string>(owned);
            OwnedModelIds = BookCatalog.ModelIdsOf(owned);
            FreeSheetAvailable = run.FreeSheetAvailable;
            TutorialFinished = run.TutorialFinished;
            HasSat = run.HasSat;
            Sheet = sheet;
            Display = new ReadOnlyCollection<DisplayedPiece>(new List<DisplayedPiece>(display));
            Completions = run.Completions;
            Sales = run.Sales;
            FailureCount = run.Failures;
            TotalSales = run.TotalSales;
            TotalPaperCost = run.TotalPaperCost;
            TotalBookCost = run.TotalBookCost;
            TotalOilCost = run.TotalOilCost;
            QuotasPaidCount = run.QuotasPaidCount;
            QuotasPaidTotal = run.QuotasPaidTotal;
            RetryCount = retryCount;
            StoryLog = new ReadOnlyCollection<string>(new List<string>(run.StoryLog));
            LampOil = run.LampOil;
            Boss = boss;
            RetryChapter = retryChapter;
            EndReason = endReason;
            EndingId = endingId;
            Epilogue = epilogue;
        }

        /// <summary>1..12 work days, 13 = boss eve / boss night.</summary>
        public int Day { get; }

        /// <summary>≥ 0; = 20 + TotalSales − TotalPaperCost − TotalBookCost − TotalOilCost − QuotasPaidTotal (R-020).</summary>
        public int Money { get; }

        /// <summary>Sheets left today, 0..6 (day 13: 0).</summary>
        public int SheetsLeft { get; }

        public WorkshopMode Mode { get; }

        /// <summary>Seated / Boss "book open" flag (false in every other mode).</summary>
        public bool BookOpen { get; }

        /// <summary>Bookshelf, or (Seated ∨ Boss) with the book open.</summary>
        public bool BookVisible =>
            Mode == WorkshopMode.Bookshelf || ((Mode == WorkshopMode.Seated || Mode == WorkshopMode.Boss) && BookOpen);

        /// <summary>[T5] The book on the desk = the book last opened (B1 after NewRun).</summary>
        public string CurrentBookId { get; }

        /// <summary>Current (left, even) page of <see cref="CurrentBookId"/>; kept while the book is closed.</summary>
        public int BookPage { get; }

        /// <summary>[T5] Current (even) page of the book (0 after NewRun; a locked book stays on 0).</summary>
        /// <exception cref="ArgumentException">unknown or null book ID.</exception>
        public int PageOf(string bookId)
        {
            int i = RunData.BookIndex(bookId);
            if (i < 0) throw new ArgumentException("unknown book ID " + (bookId ?? "null"), nameof(bookId));
            return _pages[i];
        }

        /// <summary>[T5] Owned books in book Order (B1 always).</summary>
        public IReadOnlyList<string> OwnedBookIds { get; }

        /// <summary>= <see cref="BookCatalog.ModelIdsOf"/>(OwnedBookIds): the recognition candidates, catalogue order.</summary>
        public IReadOnlyList<string> OwnedModelIds { get; }

        /// <summary>The run's first sheet (free tutorial sheet) has not been taken yet.</summary>
        public bool FreeSheetAvailable { get; }

        /// <summary>The tutorial sheet was finished or discarded.</summary>
        public bool TutorialFinished { get; }

        /// <summary>Interact(table) was accepted at least once in this run (F-013 walk hint).</summary>
        public bool HasSat { get; }

        /// <summary>Sheet on the table, or null.</summary>
        public SheetSnapshot Sheet { get; }

        /// <summary>Today's display in completion order (= counter slot order).</summary>
        public IReadOnlyList<DisplayedPiece> Display { get; }

        public CompletionCounts Completions { get; }

        /// <summary>[T5] Pieces sold per model (R-020).</summary>
        public SalesCounts Sales { get; }

        /// <summary>Crumpled + discarded sheets of days 1..12.</summary>
        public int FailureCount { get; }

        public int TotalSales { get; }
        public int TotalPaperCost { get; }
        public int TotalBookCost { get; }

        /// <summary>[T5] Lamp oil bought (R-026, 100 per purchase).</summary>
        public int TotalOilCost { get; }

        /// <summary>[T5] Quotas paid, 0..4.</summary>
        public int QuotasPaidCount { get; }

        /// <summary>[T5] Sum of the paid quotas, 0..1000.</summary>
        public int QuotasPaidTotal { get; }

        /// <summary>[T5] RestoreChapter count of this run (not restored by RestoreChapter; NewRun → 0).</summary>
        public int RetryCount { get; }

        /// <summary>[T5] <see cref="RunCalendar.ChapterOf"/>(Day): 1..4, 5 = the last night.</summary>
        public int Chapter => RunCalendar.ChapterOf(Day);

        /// <summary>[T5] Today's popular book; null on day 13.</summary>
        public string PopularBookId => BookCatalog.PopularBookId(Day);

        /// <summary>[T5] <see cref="RunCalendar.NextQuota"/>(Day); null on day 13.</summary>
        public QuotaInfo NextQuota => RunCalendar.NextQuota(Day);

        /// <summary>[T5] Story beats fired in this time line, in firing order (R-024).</summary>
        public IReadOnlyList<string> StoryLog { get; }

        /// <summary>[T5] Lamp oil owned (R-026): bought at the day-13 counter, +2 boss sheets.</summary>
        public bool LampOil { get; }

        /// <summary>
        /// [T6] Boss night state (C-355); null before <c>StartBoss</c> (and after NewRun / RestoreChapter), the last value after the end.
        /// </summary>
        public BossState Boss { get; }

        /// <summary>[T6] Boss phase 2 while the boss night is on: the BOSS pages can be read (spine row shows BOSS).</summary>
        public bool BossPageAvailable => Boss != null && Boss.Phase == BossPhase.Dragon && !Boss.IsOver;

        /// <summary>[T5] Chapter of the last snapshot: 1..4, 5 = the last night (R-023).</summary>
        public int RetryChapter { get; }

        /// <summary>[T5] IsEnded ∧ EndReason ≠ BossWon (RestoreChapter would be accepted).</summary>
        public bool CanRestore => IsEnded && EndReason != RunEndReason.BossWon;

        /// <summary>None while the run is in progress.</summary>
        public RunEndReason EndReason { get; }

        /// <summary><c>Endings.EndingIds</c> value once ended, else null.</summary>
        public string EndingId { get; }

        /// <summary>[T5] The epilogue line is added (GOOD/TRUE with money ≥ 300, R-018).</summary>
        public bool Epilogue { get; }

        public bool IsEnded => EndReason != RunEndReason.None;

        /// <summary>[shim T5→T11] v2 popular model; always null in v3.</summary>
        [Obsolete("v3 shim — T11에서 삭제: PopularBookId")]
        public string PopularModelId => null;
    }
}
