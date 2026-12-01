namespace SpiritDepths.Core.Events
{
    /// <summary>Why a status ended.</summary>
    public enum RemoveReason
    {
        Expired,
        Water,
        Soaked,
        Damage,
        Item,
        Shrine,
        Revive,
        Recruit,
        Phase,
    }
}
