namespace Origami.Core.Economy
{
    /// <summary>
    /// Why the run ended (C-330, A3-9). The v2 value <see cref="Completed"/> (7 days done) is no longer produced by any rule.
    /// </summary>
    public enum RunEndReason
    {
        /// <summary>Run in progress.</summary>
        None = 0,
        /// <summary>
        /// v2 only (7-day run, rule removed in v3 — never produced, named by no Core / Runtime code or Core test logic). To be
        /// deleted (A3-9, value 1 left empty): ORIGAMI-047 moved <c>GT/Endings/EndingRulesTests</c> to <c>(RunEndReason)1</c>; the
        /// last reference is the surface pin in <c>GT/Economy/EconomySurfaceTests</c> (outside ORIGAMI-047's file scope), which must
        /// drop "Completed=1" in the same commit as this member.
        /// </summary>
        Completed = 1,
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
