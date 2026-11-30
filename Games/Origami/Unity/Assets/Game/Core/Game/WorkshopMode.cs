namespace Origami.Core.Game
{
    /// <summary>
    /// Workshop mode (C-151, C-351, R-003). Seated and Boss additionally have a "book open" flag (<see cref="GameSnapshot.BookOpen"/>).
    /// </summary>
    public enum WorkshopMode
    {
        Walking = 1,
        Seated = 2,
        Bookshelf = 3,
        Counter = 4,
        SleepConfirm = 5,
        /// <summary>Run over; only <see cref="OrigamiGame.NewRun"/> is accepted.</summary>
        Ended = 6,
        /// <summary>
        /// [T6] Boss night (R-025): the seated folding view; folding, book and Finish/Discard commands as seated, no StandUp /
        /// Interact / BuyBook / SkipGuide. Has a "book open" flag like Seated.
        /// </summary>
        Boss = 7,
    }
}
