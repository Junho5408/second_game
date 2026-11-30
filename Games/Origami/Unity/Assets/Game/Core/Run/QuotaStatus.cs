namespace Origami.Core.Run
{
    /// <summary>Quota result of one night (C-331, R-022).</summary>
    public enum QuotaStatus
    {
        /// <summary>Not a quota night.</summary>
        None = 0,
        /// <summary>Money ≥ quota: the quota was taken.</summary>
        Paid = 1,
        /// <summary>Money &lt; quota: the run ends (QuotaFailed), money is not taken.</summary>
        Failed = 2,
    }
}
