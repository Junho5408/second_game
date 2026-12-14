namespace SpiritDepths.Core.Events
{
    /// <summary>Why Travel/Rest/Approach stopped. 1..7 = the F-023 stop condition numbers; 12·13 = IC-19b (SPIRITDEPTHS-059).</summary>
    public enum AutoStopReason
    {
        NewWildSeen = 1,
        WildAdjacent = 2,
        PartyHurt = 3,
        LightBand = 4,
        GrowthOrChoice = 5,
        TrapEvent = 6,
        NoStep = 7,
        Arrived,
        RestFull,
        RestLimit,
        Interrupted,

        /// <summary>Approach condition A (R-031 ③): the target fainted, became an ally, left party vision or the floor.</summary>
        TargetLost = 12,

        /// <summary>Rest (R-010): a wild in party vision is awake (its AI is not Sleeping).</summary>
        AwakeWild = 13,
    }
}
