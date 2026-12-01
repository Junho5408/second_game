namespace SpiritDepths.Core.Events
{
    /// <summary>Why Travel/Rest stopped. 1..7 = the F-023 stop condition numbers.</summary>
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
    }
}
