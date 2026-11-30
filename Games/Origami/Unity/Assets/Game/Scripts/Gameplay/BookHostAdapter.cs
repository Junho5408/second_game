using System;
using System.Collections.Generic;
using Origami.Core.Run;
using Origami.Core.Screens;
using Origami.Runtime.Book;

namespace Origami.Runtime.Gameplay
{
    /// <summary>
    /// <see cref="IBookHost"/> v3 over the game's <see cref="ScreenFlow"/> (C-392). A rejected purchase (e.g. not enough money)
    /// becomes the flow's Reject message, which the GUI shows as a toast over the book (review ORIGAMI-013 W-3).
    /// </summary>
    /// <remarks>
    /// <see cref="BossPageAvailable"/> = <c>Snapshot.BossPageAvailable</c> (T12, ORIGAMI-054): boss phase 2 while the night is on, so
    /// the spine row shows BOSS (F-016 AC-11); otherwise Core refuses <c>OpenBook(BOSS)</c> anyway (NotAvailable).
    /// </remarks>
    internal sealed class BookHostAdapter : IBookHost
    {
        private readonly ScreenFlow _flow;

        public BookHostAdapter(ScreenFlow flow)
        {
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
        }

        public string CurrentBookId => _flow.Snapshot.CurrentBookId;
        public int CurrentPage => _flow.Snapshot.BookPage;
        public IReadOnlyList<string> OwnedBookIds => _flow.Snapshot.OwnedBookIds;
        public bool BossPageAvailable => _flow.Snapshot.BossPageAvailable;
        public int Money => _flow.Snapshot.Money;
        public QuotaInfo NextQuota => _flow.Snapshot.NextQuota;
        public void OpenBook(string bookId) => _flow.OpenBook(bookId);
        public void TurnPage(int page) => _flow.TurnPage(page);
        public void BuyBook(string bookId) => _flow.BuyBook(bookId);
    }
}
