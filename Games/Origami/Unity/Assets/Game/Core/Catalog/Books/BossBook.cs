namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// BOSS 「마지막 쪽」 (D-310, CONTENT §3.1·§3.4, A3-12): not on the shelf, not sold (price 0), readable without owning it;
    /// page 0 is the master's note (S10). The dragon is added by T6 in this file only (A3-14, BUG-042-2); until then it has no model.
    /// </summary>
    internal static class BossBook
    {
        internal static BookDraft Create() => new BookDraft("BOSS", "마지막 쪽", 0, "", "S10", "#5A1E1E", new ModelDraft[0]);
    }
}
