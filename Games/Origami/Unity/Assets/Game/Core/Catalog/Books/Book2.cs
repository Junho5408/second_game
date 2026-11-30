namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// B2 「문방구」 (D-310, CONTENT §3.1·§3.2). Models pencil, rocket, crown, cup are added by T7 in this file only
    /// (ARCHITECTURE §15.8, BUG-042-2); until then the book has no model.
    /// </summary>
    internal static class Book2
    {
        internal static BookDraft Create() => new BookDraft("B2", "문방구", 30, "반 접은 직사각형, 모서리를 가운데 선으로", null, "#3E6E8C",
            new ModelDraft[0]);
    }
}
