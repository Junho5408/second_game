namespace SpiritDepths.Core.Session
{
    /// <summary>State of the save slot (F-019): none, resumable, or a save that cannot be continued (delete only).</summary>
    public enum SaveSlotStatus
    {
        None,
        Resumable,
        Incompatible,
    }
}
