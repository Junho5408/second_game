using System;
using Origami.Core.Catalog;
using Origami.Core.Geometry;

namespace Origami.Core.Room
{
    /// <summary>Interaction candidate (C-180, C-380, R-004).</summary>
    public static class Interaction
    {
        // = Economy.BossDay (Room references only Geometry and Catalog, ARCHITECTURE §15.2; a Room test checks it).
        private const int BossDay = 13;

        private static readonly string[] TieOrder =
            { InteractTargets.Table, InteractTargets.Bookshelf, InteractTargets.Counter, InteractTargets.Bed, InteractTargets.Door };

        /// <summary>= <see cref="Nearest(Vec2, int)"/>(position, 1) (a work day: the bed is a candidate).</summary>
        public static string Nearest(Vec2 position) => Nearest(position, 1);

        /// <summary>
        /// [T5] The target whose interaction point is within <see cref="RoomLayout.InteractRange"/> (≤ 1.2 m) of
        /// <paramref name="position"/> (world x, z) and nearest. Candidates: table, bookshelf, counter, bed (not on day 13), door.
        /// Ties (distances rounded to 9 decimals) go to table &gt; bookshelf &gt; counter &gt; bed &gt; door. Null when none is in range.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">day ∉ 1..13.</exception>
        public static string Nearest(Vec2 position, int day)
        {
            if (day < 1 || day > BossDay) throw new ArgumentOutOfRangeException(nameof(day), day, "day 1..13");
            string best = null;
            double bestKey = 0;
            foreach (var t in TieOrder)
            {
                if (day == BossDay && string.Equals(t, InteractTargets.Bed, StringComparison.Ordinal)) continue;
                double key = Math.Round(Vec2.Distance(position, RoomLayout.InteractPoint(t)), 9, MidpointRounding.ToEven);
                if (!(key <= RoomLayout.InteractRange)) continue;   // also NaN
                if (best == null || key < bestKey)
                {
                    best = t;
                    bestKey = key;
                }
            }
            return best;
        }
    }
}
