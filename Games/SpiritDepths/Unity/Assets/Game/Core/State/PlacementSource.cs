namespace SpiritDepths.Core.State
{
    /// <summary>Where a generated item came from (diagnostics): random / guarantee / floor fruit / lamp / special room / secret room.
    /// JSON: lower-case name.</summary>
    public enum PlacementSource
    {
        Random,
        Guarantee,
        Fruit,
        Lamp,
        Special,
        Secret,
    }
}
