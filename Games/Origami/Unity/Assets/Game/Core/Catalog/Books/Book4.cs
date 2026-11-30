namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// B4 「바다」 (D-310, CONTENT §3.1·§3.2). Models sailboat, fish, whale, boat are added by T8 in this file only
    /// (ARCHITECTURE §15.8, BUG-042-2); until then the book has no model.
    /// </summary>
    internal static class Book4
    {
        internal static BookDraft Create() => new BookDraft("B4", "바다", 100, "위 1겹만 접기, 연 기본형 맛보기", null, "#2E7D6B",
            new ModelDraft[0]);
    }
}
