namespace Origami.Core.Economy
{
    /// <summary>
    /// Why the run ended (C-330, A3-9). The v2 value 1 (Completed, 7 days done) was deleted and is left empty.
    /// </summary>
    public enum RunEndReason
    {
        /// <summary>Run in progress.</summary>
        None = 0,
        /// <summary>Money &lt; paper cost at the start of a new day (R-017) → BAD-1.</summary>
        Bankrupt = 2,
        /// <summary>money &lt; quota on a quota night (R-022) → BAD-1.</summary>
        QuotaFailed = 3,
        /// <summary>all lamps went out on the boss night (R-025) → BAD-2.</summary>
        BossLost = 4,
        /// <summary>the dragon was completed ★2 or better on the boss night (R-025) → GOOD/TRUE.</summary>
        BossWon = 5,
    }
}
