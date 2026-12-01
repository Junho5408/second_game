namespace SpiritDepths.Core.State
{
    /// <summary>
    /// Floor generation slot (IC-12; P07 DungeonGenerator, P04 FallbackFloorBuilder). The bare default (CreateBare) does
    /// nothing in SetupRun and throws InvalidOperationException("floor builder not installed") in Build.
    /// </summary>
    public interface IFloorBuilder
    {
        /// <summary>Run setup (Setup stream): GenState decks, guarantees, lamp floor, drop decks, unidentified names.</summary>
        void SetupRun(World w);

        /// <summary>Generate floor <paramref name="floor"/> (Gen stream, retries included). Generated wilds are added to the world.</summary>
        FloorState Build(World w, int floor);
    }
}
