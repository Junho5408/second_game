namespace Origami.Core.Run
{
    /// <summary>Quota step (R-016 step 2) of a night settlement (C-331). Immutable.</summary>
    public sealed class QuotaOutcome
    {
        internal QuotaOutcome(QuotaStatus status, QuotaInfo quota, int moneyBefore, int shortfall)
        {
            Status = status;
            Quota = quota;
            MoneyBefore = moneyBefore;
            Shortfall = shortfall;
        }

        public QuotaStatus Status { get; }

        /// <summary>The quota of the night; null when <see cref="Status"/> is None.</summary>
        public QuotaInfo Quota { get; }

        /// <summary>Money after tonight's sales, before the quota (for Failed this equals the money after settlement).</summary>
        public int MoneyBefore { get; }

        /// <summary>Failed: Amount − MoneyBefore (&gt; 0); otherwise 0.</summary>
        public int Shortfall { get; }
    }
}
