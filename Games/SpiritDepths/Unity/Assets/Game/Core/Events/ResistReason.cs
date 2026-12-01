namespace SpiritDepths.Core.Events
{
    /// <summary>Why a status was not applied: Immune (element or boss) and DazeImmune (daze immunity window) log "면역"; Weaker (re-apply ignored) has no log.</summary>
    public enum ResistReason
    {
        Immune,
        DazeImmune,
        Weaker,
    }
}
