using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Origami.Core.Catalog
{
    /// <summary>Book IDs (C-320 [T3], CONTENT §3.1). The shelf holds B1..B6; BOSS is the boss pages (not on the shelf, not sold).</summary>
    public static class BookIds
    {
        public const string B1 = "B1", B2 = "B2", B3 = "B3", B4 = "B4", B5 = "B5", B6 = "B6", Boss = "BOSS";

        private static readonly IReadOnlyList<string> ShelfList = new ReadOnlyCollection<string>(new[] { B1, B2, B3, B4, B5, B6 });

        /// <summary>B1..B6, the shelf from the left.</summary>
        public static IReadOnlyList<string> Shelf => ShelfList;

        /// <summary>True only for B1..B6 (Ordinal). null, "", BOSS and unknown values → false.</summary>
        public static bool IsShelfBook(string id)
        {
            if (id == null) return false;
            for (int i = 0; i < ShelfList.Count; i++)
                if (string.Equals(ShelfList[i], id, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary><see cref="IsShelfBook"/> or BOSS.</summary>
        public static bool IsKnown(string id) => IsShelfBook(id) || string.Equals(id, Boss, StringComparison.Ordinal);
    }
}
