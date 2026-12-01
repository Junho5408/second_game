namespace SpiritDepths.Core.Commands
{
    /// <summary>
    /// Rejection reasons (R-029) plus the development-only NotSupported (the command's handler is not installed yet;
    /// must never appear after the P11 completeness test).
    /// </summary>
    public enum RejectReason
    {
        None = 0,
        Blocked,
        Icebound,
        NoTarget,
        OnCooldown,
        NoMove,
        NotRecruitable,
        PartyFull,
        BagFull,
        NothingHere,
        NotOnStairs,
        NoPath,
        EnemyInSight,
        LearnPending,
        ItemChoicePending,
        RunEnded,
        InvalidItemTarget,
        NoChoicePending,
        InvalidChoice,
        NotSupported,
    }
}
