using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Catalog;
using Origami.Core.Economy;

namespace Origami.Core.Game
{
    /// <summary>
    /// Test start state (C-360, D-360, A3-8): FEATURE "공통 표기" <c>Day(d, M, 책)</c> / <c>Eve(M, 책, 판매 수)</c>, used with
    /// <c>new OrigamiGame(setup)</c>. Core / PlayMode tests and debug tools only — the game path never uses it. Immutable.
    /// </summary>
    public sealed class RunSetup
    {
        /// <param name="day">Morning of day 1..13 (13 = boss eve).</param>
        /// <param name="money">Money ≥ 0.</param>
        /// <param name="ownedBookIds">Shelf books, B1 included, no duplicates (stored in book Order).</param>
        /// <param name="salesCounts">Optional pieces sold per model; each model must be a sellable model of an owned book.</param>
        /// <exception cref="ArgumentOutOfRangeException">day ∉ 1..13, or money &lt; 0.</exception>
        /// <exception cref="ArgumentNullException">ownedBookIds is null.</exception>
        /// <exception cref="ArgumentException">
        /// B1 missing, an ID that is not B1..B6, a duplicate book; a sold model that is not a model of an owned book, a duplicate
        /// model, or a count &lt; 0.
        /// </exception>
        public RunSetup(int day, int money, IEnumerable<string> ownedBookIds, IEnumerable<KeyValuePair<string, int>> salesCounts = null)
        {
            if (day < 1 || day > RuleConstants.BossDay) throw new ArgumentOutOfRangeException(nameof(day), day, "day 1..13");
            if (money < 0) throw new ArgumentOutOfRangeException(nameof(money), money, "money < 0");
            if (ownedBookIds == null) throw new ArgumentNullException(nameof(ownedBookIds));

            var owned = new bool[BookCatalog.Books.Count];
            foreach (var id in ownedBookIds)
            {
                if (!BookIds.IsShelfBook(id)) throw new ArgumentException("not a shelf book: " + (id ?? "null"), nameof(ownedBookIds));
                int i = RunData.BookIndex(id);
                if (owned[i]) throw new ArgumentException("duplicate book " + id, nameof(ownedBookIds));
                owned[i] = true;
            }
            if (!owned[RunData.BookIndex(BookIds.B1)]) throw new ArgumentException("B1 is always owned", nameof(ownedBookIds));
            var books = new List<string>();
            for (int i = 0; i < owned.Length; i++)
                if (owned[i]) books.Add(BookCatalog.Books[i].Id);

            var sales = SalesCounts.Empty;
            if (salesCounts != null)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var candidates = new HashSet<string>(BookCatalog.ModelIdsOf(books), StringComparer.Ordinal);
                foreach (var kv in salesCounts)
                {
                    if (kv.Key == null || !candidates.Contains(kv.Key))
                        throw new ArgumentException("not a model of an owned book: " + (kv.Key ?? "null"), nameof(salesCounts));
                    if (!seen.Add(kv.Key)) throw new ArgumentException("duplicate model " + kv.Key, nameof(salesCounts));
                    if (kv.Value < 0) throw new ArgumentException("count < 0 for " + kv.Key, nameof(salesCounts));
                    sales = sales.With(kv.Key, kv.Value);
                }
            }

            Day = day;
            Money = money;
            OwnedBookIds = new ReadOnlyCollection<string>(books);
            Sales = sales;
        }

        public int Day { get; }
        public int Money { get; }

        /// <summary>Owned books in book Order.</summary>
        public IReadOnlyList<string> OwnedBookIds { get; }

        /// <summary>Sold pieces per model (Empty when none were given).</summary>
        public SalesCounts Sales { get; }
    }
}
