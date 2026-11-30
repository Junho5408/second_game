using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Economy;

namespace Origami.Core.Run
{
    /// <summary>
    /// Pure night rules (C-331): display price tags (R-015 order, saturation, popular book) and the night settlement
    /// (R-016 steps 1-4, R-017, R-022). Deterministic, no state.
    /// </summary>
    public static class NightRules
    {
        /// <summary>
        /// R-015 prices of the display in slot order. For slot i, k = number of items in slots 1..i with the same ModelId
        /// (Ordinal, grade ignored); Popular = BookId == <paramref name="popularBookId"/> (Ordinal; null → never popular);
        /// Price = <c>Pricing.SalePrice(BasePrice, Grade, Popular, k)</c>. Appending never changes earlier slots (A3-7).
        /// Returns a read-only copy.
        /// </summary>
        /// <exception cref="ArgumentNullException">display or one of its items is null.</exception>
        public static IReadOnlyList<PricedSale> Price(IReadOnlyList<SaleItem> display, string popularBookId)
        {
            if (display == null) throw new ArgumentNullException(nameof(display));
            var result = new List<PricedSale>(display.Count);
            var copies = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < display.Count; i++)
            {
                var item = display[i];
                if (item == null) throw new ArgumentNullException(nameof(display), "display item " + i + " is null");
                copies.TryGetValue(item.ModelId, out int k);
                k++;
                copies[item.ModelId] = k;
                bool popular = popularBookId != null && string.Equals(item.BookId, popularBookId, StringComparison.Ordinal);
                result.Add(new PricedSale(item, k, popular, Pricing.SalePrice(item.BasePrice, item.Grade, popular, k)));
            }
            return new ReadOnlyCollection<PricedSale>(result);
        }

        /// <summary>
        /// Settles the night of <paramref name="day"/> (R-016):
        /// 1 sales: m = money + Σ Price(display).
        /// 2 quota night (<see cref="RunCalendar.QuotaOn"/> ≠ null): m ≥ Q → Paid, m −= Q; m &lt; Q → Failed, EndReason QuotaFailed,
        ///   NextDay = day, money is not taken, stop.
        /// 3 day 12 → NextDay 13 (boss eve), no bankruptcy check, stop.
        /// 4 otherwise NextDay = day + 1; m &lt; PaperCost → Bankrupt (R-017).
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">day ∉ 1..12, or money &lt; 0.</exception>
        /// <exception cref="ArgumentNullException">display or one of its items is null.</exception>
        public static NightOutcome Settle(int day, int money, IReadOnlyList<SaleItem> display, string popularBookId)
        {
            if (day < 1 || day > RuleConstants.WorkDays) throw new ArgumentOutOfRangeException(nameof(day), day, "work day 1..12");
            if (money < 0) throw new ArgumentOutOfRangeException(nameof(money), money, "money < 0");
            if (display == null) throw new ArgumentNullException(nameof(display));

            // 1 sales
            var sales = Price(display, popularBookId);
            int total = 0;
            foreach (var s in sales) total += s.Price;
            int m = money + total;

            // 2 quota
            var quota = RunCalendar.QuotaOn(day);
            QuotaOutcome quotaOutcome;
            if (quota == null)
            {
                quotaOutcome = new QuotaOutcome(QuotaStatus.None, null, m, 0);
            }
            else if (m >= quota.Amount)
            {
                quotaOutcome = new QuotaOutcome(QuotaStatus.Paid, quota, m, 0);
                m -= quota.Amount;
            }
            else
            {
                quotaOutcome = new QuotaOutcome(QuotaStatus.Failed, quota, m, quota.Amount - m);
                return new NightOutcome(day, sales, total, quotaOutcome, m, RunEndReason.QuotaFailed, day);
            }

            // 3 night 12 → boss eve, no bankruptcy check
            if (day == RuleConstants.WorkDays)
                return new NightOutcome(day, sales, total, quotaOutcome, m, RunEndReason.None, RuleConstants.BossDay);

            // 4 new day + bankruptcy check (R-017)
            var reason = m < RuleConstants.PaperCost ? RunEndReason.Bankrupt : RunEndReason.None;
            return new NightOutcome(day, sales, total, quotaOutcome, m, reason, day + 1);
        }
    }
}
