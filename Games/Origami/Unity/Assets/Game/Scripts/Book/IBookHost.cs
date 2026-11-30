using System.Collections.Generic;
using Origami.Core.Run;

namespace Origami.Runtime.Book
{
    /// <summary>
    /// What the book view needs from the game (C-392, v3 — replaces the v2 C-192 page host). The game implementation
    /// (<c>Gameplay/BookHostAdapter</c>) forwards to <c>ScreenFlow</c>; tests use a fake. The panel never changes game state itself —
    /// it only calls <see cref="OpenBook"/>, <see cref="TurnPage"/> and <see cref="BuyBook"/>, and Core decides (R-010, R-014).
    /// </summary>
    public interface IBookHost
    {
        /// <summary>The book on screen (<c>GameSnapshot.CurrentBookId</c>). Null/unknown is shown as B1.</summary>
        string CurrentBookId { get; }

        /// <summary>Left (even) page of the open spread of <see cref="CurrentBookId"/> (<c>GameSnapshot.BookPage</c>).</summary>
        int CurrentPage { get; }

        /// <summary>Owned books (<c>GameSnapshot.OwnedBookIds</c>). Null is treated as "none owned".</summary>
        IReadOnlyList<string> OwnedBookIds { get; }

        /// <summary>The BOSS pages can be opened (boss phase 2, F-016 AC-05): the spine row then shows BOSS too.</summary>
        bool BossPageAvailable { get; }

        /// <summary>Current money (a locked cover dims "사기" when it is below the book price).</summary>
        int Money { get; }

        /// <summary>Next quota (<c>GameSnapshot.NextQuota</c>), printed on a locked book's cover; null on day 13.</summary>
        QuotaInfo NextQuota { get; }

        /// <summary><c>ScreenFlow.OpenBook(bookId)</c> (a spine click, F-007).</summary>
        void OpenBook(string bookId);

        /// <summary><c>ScreenFlow.TurnPage</c> (Core clamps to a spread of the current book, R-010).</summary>
        void TurnPage(int page);

        /// <summary><c>ScreenFlow.BuyBook</c> (Core decides acceptance, F-008).</summary>
        void BuyBook(string bookId);
    }
}
