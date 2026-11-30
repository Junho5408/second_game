using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Economy;
using Origami.Core.Run;

namespace Origami.Core.Game
{
    /// <summary>Night settlement (C-351, D-322, R-016). Immutable.</summary>
    public sealed class SettlementResult
    {
        internal SettlementResult(int settledDay, IList<SaleLine> lines, int total, QuotaOutcome quota, int moneyAfter,
            RunEndReason endReason, int nextDay, string nextPopularBookId)
        {
            SettledDay = settledDay;
            Lines = new ReadOnlyCollection<SaleLine>(new List<SaleLine>(lines));
            Total = total;
            Quota = quota;
            MoneyAfter = moneyAfter;
            EndReason = endReason;
            NextDay = nextDay;
            NextPopularBookId = nextPopularBookId;
        }

        /// <summary>The day whose night was settled (1..12).</summary>
        public int SettledDay { get; }

        /// <summary>Sold pieces in display order (empty when nothing was displayed).</summary>
        public IReadOnlyList<SaleLine> Lines { get; }

        /// <summary>Σ prices.</summary>
        public int Total { get; }

        /// <summary>[T5] Quota step (Status None on a non-quota night; never null).</summary>
        public QuotaOutcome Quota { get; }

        /// <summary>Money after the sales and the quota (F-011 AC-07 "정산 후 돈").</summary>
        public int MoneyAfter { get; }

        /// <summary>None when the run continues, QuotaFailed, or Bankrupt (new day with money &lt; 2).</summary>
        public RunEndReason EndReason { get; }

        /// <summary>[T5] QuotaFailed → the settled day; otherwise the settled day + 1 (night 12 → 13).</summary>
        public int NextDay { get; }

        /// <summary>[T5] Popular book of <see cref="NextDay"/> when the run continues and NextDay ≤ 12; otherwise null.</summary>
        public string NextPopularBookId { get; }
    }
}
