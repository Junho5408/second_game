using System;

namespace SpiritDepths.Core.Query
{
    /// <summary>
    /// One item of an inspected cell (F-020 아이템). <see cref="DisplayName"/> is the shown name (Session <c>Texts.ItemName</c>,
    /// AD-46 ④: an unidentified kind shows its assigned colour/glyph — "붉은 이슬"). <see cref="Description"/> of an unidentified
    /// kind is <see cref="InfoQuery.UnidentifiedDescription"/> only — never the real effect (R-023, CONTENT §14 정보 누출 금지).
    /// <see cref="ItemId"/> is the real content id (Runtime needs it for the sprite template; the UI shows
    /// <see cref="DisplayName"/> and <see cref="Description"/>, never a name derived from the id).
    /// </summary>
    public sealed class ItemInfo
    {
        internal ItemInfo(string itemId, string displayName, string description, int count, bool identified)
        {
            ItemId = itemId ?? throw new ArgumentNullException(nameof(itemId));
            DisplayName = displayName;
            Description = description;
            Count = count;
            Identified = identified;
        }

        public string ItemId { get; }

        public string DisplayName { get; }

        public string Description { get; }

        /// <summary>Stack size. 0 on a remembered (not visible) cell: the memory keeps only the top kind, not its count.</summary>
        public int Count { get; }

        /// <summary>False only for an unidentified dew/charm kind (R-023).</summary>
        public bool Identified { get; }
    }
}
