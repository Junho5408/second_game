namespace Origami.Core.Game
{
    /// <summary>Why a command was rejected (C-351, R-019). <see cref="None"/> for accepted commands.</summary>
    public enum RejectReason
    {
        None = 0,
        RunEnded = 1,
        WrongMode = 2,
        UnknownTarget = 3,
        SheetOnTable = 4,
        NoSheetsLeft = 5,
        NotEnoughMoney = 6,
        NoSheet = 7,
        InvalidFold = 8,
        NothingToUndo = 9,
        NoFolds = 10,
        NoGuide = 11,
        /// <summary>[T5] Book ID that is not a book (or not a shelf book for BuyBook) — takes the v2 UnknownModel value.</summary>
        UnknownBook = 12,
        AlreadyOwned = 13,
        /// <summary>[T5] The BOSS pages cannot be read yet (R-010).</summary>
        NotAvailable = 14,
        /// <summary>[T5] RestoreChapter after a won boss night (R-023).</summary>
        NoRetry = 15,
    }
}
