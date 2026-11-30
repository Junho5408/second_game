using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Origami.Core.Catalog
{
    /// <summary>Interaction target IDs (C-120, C-320, R-004).</summary>
    public static class InteractTargets
    {
        public const string Table = "table", Bookshelf = "bookshelf", Counter = "counter", Bed = "bed";

        /// <summary>
        /// [T5] The door: a Runtime / <c>ScreenFlow</c> target (re-reading letters, F-015), not an <c>OrigamiGame</c> target —
        /// it is not in <see cref="All"/> and <see cref="IsValid"/>(Door) is false, so <c>Interact(door)</c> = UnknownTarget (R-019, A3-5).
        /// </summary>
        public const string Door = "door";

        private static readonly IReadOnlyList<string> AllTargets =
            new ReadOnlyCollection<string>(new[] { Table, Bookshelf, Counter, Bed });

        /// <summary>table, bookshelf, counter, bed (R-004 tie order; the door, last in the tie order, is not listed).</summary>
        public static IReadOnlyList<string> All => AllTargets;

        /// <summary>Ordinal membership in <see cref="All"/>; null and <see cref="Door"/> → false.</summary>
        public static bool IsValid(string target)
        {
            if (target == null) return false;
            foreach (var t in AllTargets)
                if (string.Equals(t, target, StringComparison.Ordinal)) return true;
            return false;
        }
    }
}
