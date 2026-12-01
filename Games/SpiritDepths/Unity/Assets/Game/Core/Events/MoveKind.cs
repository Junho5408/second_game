namespace SpiritDepths.Core.Events
{
    /// <summary>How a creature moved: Step (normal move), Swap (place swap), Teleport, Place (arrival placement, R-019).</summary>
    public enum MoveKind
    {
        Step,
        Swap,
        Teleport,
        Place,
    }
}
