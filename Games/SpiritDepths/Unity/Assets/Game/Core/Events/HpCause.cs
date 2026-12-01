namespace SpiritDepths.Core.Events
{
    /// <summary>Cause of an HP change (HpChangedEvent, damage listeners).</summary>
    public enum HpCause
    {
        Attack,
        Burn,
        Regrowth,
        Trap,
        Light,
        NaturalRegen,
        Heal,
        Drain,
        LevelUp,
        Evolve,
        Revive,
        Shrine,
        Dew,
        Recruit,
    }
}
