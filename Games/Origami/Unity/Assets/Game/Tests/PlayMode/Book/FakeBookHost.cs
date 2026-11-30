using System.Collections.Generic;
using Origami.Core.Catalog;
using Origami.Core.Run;
using Origami.Core.Screens;
using Origami.Runtime.Book;

namespace Origami.Tests.PlayMode.BookTests
{
    /// <summary>
    /// Test-only <see cref="IBookHost"/> v3 (C-392) that records calls. OpenBook switches the book (page 0 the first time, then the
    /// remembered page, like Core R-010); TurnPage clamps with the current book's <c>BookDefinition.ClampToSpread</c>; BuyBook only
    /// records (the panel never changes state itself).
    /// </summary>
    internal sealed class FakeBookHost : IBookHost
    {
        public string Book = BookIds.B1;
        public int Page;
        public readonly List<string> Owned = new List<string> { BookIds.B1 };
        public int Cash = 20;
        public bool Boss;
        public QuotaInfo Quota = RunCalendar.NextQuota(1);
        public readonly List<string> OpenCalls = new List<string>();
        public readonly List<int> TurnCalls = new List<int>();
        public readonly List<string> BuyCalls = new List<string>();
        private readonly Dictionary<string, int> _pages = new Dictionary<string, int>();

        public string CurrentBookId => Book;
        public int CurrentPage => Page;
        public IReadOnlyList<string> OwnedBookIds => Owned;
        public bool BossPageAvailable => Boss;
        public int Money => Cash;
        public QuotaInfo NextQuota => Quota;

        public void OpenBook(string bookId)
        {
            OpenCalls.Add(bookId);
            if (BookCatalog.Find(bookId) == null) return;
            _pages[Book] = Page;
            Book = bookId;
            Page = _pages.TryGetValue(bookId, out var p) ? p : 0;
        }

        public void TurnPage(int page)
        {
            TurnCalls.Add(page);
            Page = BookCatalog.Find(Book).ClampToSpread(page);
        }

        public void BuyBook(string bookId) => BuyCalls.Add(bookId);
    }

    /// <summary>
    /// Test-only <see cref="IBookHost"/> over a real <see cref="ScreenFlow"/> (what <c>BookHostAdapter</c> forwards to). The new
    /// run's S1 letter is closed at construction (ARCHITECTURE §15.9: test tools close the start story overlay).
    /// </summary>
    internal sealed class FlowBookHost : IBookHost
    {
        public readonly ScreenFlow Flow = new ScreenFlow();

        public FlowBookHost()
        {
            Flow.AcknowledgeStory();
        }

        public string CurrentBookId => Flow.Snapshot.CurrentBookId;
        public int CurrentPage => Flow.Snapshot.BookPage;
        public IReadOnlyList<string> OwnedBookIds => Flow.Snapshot.OwnedBookIds;
        public bool BossPageAvailable => false;
        public int Money => Flow.Snapshot.Money;
        public QuotaInfo NextQuota => Flow.Snapshot.NextQuota;
        public void OpenBook(string bookId) => Flow.OpenBook(bookId);
        public void TurnPage(int page) => Flow.TurnPage(page);
        public void BuyBook(string bookId) => Flow.BuyBook(bookId);
    }
}
