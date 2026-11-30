namespace Origami.Core.Economy
{
    /// <summary>Why the run ended (C-130; v3 values 3..5 added by C-330, A3-9).</summary>
    public enum RunEndReason
    {
        /// <summary>Run in progress.</summary>
        None = 0,
        /// <summary>Slept on day 7 (R-016).</summary>
        Completed = 1,
        /// <summary>Money &lt; paper cost at the start of a new day (R-017).</summary>
        Bankrupt = 2,
        /// <summary>v3 (T4): money &lt; quota on a quota night (R-022) → BAD-1.</summary>
        QuotaFailed = 3,
        /// <summary>v3 (T4): all lamps went out on the boss night (R-025) → BAD-2.</summary>
        BossLost = 4,
        /// <summary>v3 (T4): the dragon was completed ★2 or better on the boss night (R-025) → GOOD/TRUE.</summary>
        BossWon = 5,
    }
}
