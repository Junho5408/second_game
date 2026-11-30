using Origami.Core.Catalog;
using UnityEngine;

namespace Origami.Runtime.Book
{
    /// <summary>
    /// Spine / cover colour of a book (A3-13, CONTENT §3.3): <c>BookDefinition.ColorHex</c> ("#RRGGBB", content-designer literal).
    /// The book screen spines, the shelf spines (World <c>ShelfView</c>), the desk book and the chalkboard icon share it. An owned
    /// book is drawn with the colour itself, a locked one with <see cref="Locked"/> (same hue, darker) so the two states differ by
    /// brightness. Unknown/null IDs or a bad literal → <see cref="Fallback"/>.
    /// </summary>
    internal static class BookColors
    {
        /// <summary>Colour of an unknown book or an unreadable literal (the cloth red #661710).</summary>
        public static readonly Color Fallback = new Color(0x66 / 255f, 0x17 / 255f, 0x10 / 255f, 1f);

        /// <summary>Brightness factor of a locked book (not in the design docs; Scripts/World/README.md).</summary>
        public const float LockedFactor = 0.35f;

        /// <summary>The book's colour (opaque).</summary>
        public static Color Of(string bookId)
        {
            var b = BookCatalog.Find(bookId);
            if (b == null || string.IsNullOrEmpty(b.ColorHex) || !ColorUtility.TryParseHtmlString(b.ColorHex, out var c)) return Fallback;
            c.a = 1f;
            return c;
        }

        /// <summary>The colour darkened by <see cref="LockedFactor"/> (alpha kept).</summary>
        public static Color Locked(Color c) => new Color(c.r * LockedFactor, c.g * LockedFactor, c.b * LockedFactor, c.a);

        /// <summary><see cref="Of"/> when owned, else <see cref="Locked"/>(<see cref="Of"/>).</summary>
        public static Color Shown(string bookId, bool owned) => owned ? Of(bookId) : Locked(Of(bookId));

        /// <summary>Relative luminance (Rec. 709 weights) — tests compare owned/locked brightness with it.</summary>
        public static float Luma(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
    }
}
