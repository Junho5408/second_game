namespace Origami.Core.Catalog
{
    /// <summary>Kind of a book page (C-120, C-320, R-010).</summary>
    public enum BookPageKind
    {
        Contents = 0,
        Symbols = 1,
        Cover = 2,
        Step = 3,
        Complete = 4,

        /// <summary>[T3] Page 0 of the BOSS pages: the master's note (S10) instead of a contents page (A3-12).</summary>
        Note = 5,
    }
}
