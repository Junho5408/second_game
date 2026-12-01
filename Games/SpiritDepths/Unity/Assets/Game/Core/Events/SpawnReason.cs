namespace SpiritDepths.Core.Events
{
    /// <summary>Why a creature appeared mid-floor (floor-generated creatures are read from World after FloorEntered).</summary>
    public enum SpawnReason
    {
        Respawn,
        Summon,
    }
}
