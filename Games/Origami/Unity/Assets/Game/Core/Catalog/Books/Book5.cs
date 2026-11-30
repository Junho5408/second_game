namespace Origami.Core.Catalog.Books
{
    /// <summary>
    /// B5 「연 접기」 (D-310, CONTENT §3.1·§3.2; price 200, CONTENT C-7). Models icecream, tie, penguin, bird are added by T8 in this
    /// file only (ARCHITECTURE §15.8, BUG-042-2); until then the book has no model.
    /// </summary>
    internal static class Book5
    {
        internal static BookDraft Create() => new BookDraft("B5", "연 접기", 200, "연 기본형, 기준점에 맞춘 꼭짓점", null, "#7A4E8C",
            new ModelDraft[0]);
    }
}
