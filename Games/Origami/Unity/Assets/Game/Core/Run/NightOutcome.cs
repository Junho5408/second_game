using System.Collections.Generic;
using Origami.Core.Economy;

namespace Origami.Core.Run
{
    /// <summary>
    /// Result of <see cref="NightRules.Settle"/> (C-331): sales, quota, money and what the next morning is. Immutable.
    /// Story beats, snapshots and records are updated by the caller (<c>OrigamiGame</c>, C-350).
    /// </summary>
    public sealed class NightOutcome
    {
        internal NightOutcome(int settledDay, IReadOnlyList<PricedSale> sales, int total, QuotaOutcome quota, int moneyAfter,
            RunEndReason endReason, int nextDay)
        {
            SettledDay = settledDay;
            Sales = sales;
            Total = total;
            Quota = quota;
            MoneyAfter = moneyAfter;
            EndReason = endReason;
            NextDay = nextDay;
        }

        /// <summary>The day whose night was settled, 1..12.</summary>
        public int SettledDay { get; }

        /// <summary>Priced sales in display order (read-only).</summary>
        public IReadOnlyList<PricedSale> Sales { get; }

        /// <summary>Sum of the <see cref="Sales"/> prices.</summary>
        public int Total { get; }

        /// <summary>Never null (Status None on a non-quota night).</summary>
        public QuotaOutcome Quota { get; }

        /// <summary>Money after sales and the quota (F-011 AC-07 "정산 후 돈").</summary>
        public int MoneyAfter { get; }

        /// <summary>None, QuotaFailed or Bankrupt.</summary>
        public RunEndReason EndReason { get; }

        /// <summary>QuotaFailed → <see cref="SettledDay"/>; otherwise SettledDay + 1 (night 12 → 13).</summary>
        public int NextDay { get; }

        /// <summary>SettledDay == 12 and the run goes on: the next morning is the boss eve (day 13).</summary>
        public bool ReachedBossEve => SettledDay == RuleConstants.WorkDays && EndReason == RunEndReason.None;
    }
}
