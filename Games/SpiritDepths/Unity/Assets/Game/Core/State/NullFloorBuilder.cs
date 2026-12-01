using System;

namespace SpiritDepths.Core.State
{
    /// <summary>Bare default for <see cref="RuleSet.Floors"/>: SetupRun does nothing, Build throws (the session installs
    /// FallbackFloorBuilder, P04; the generator replaces it, P07).</summary>
    internal sealed class NullFloorBuilder : IFloorBuilder
    {
        public void SetupRun(World w)
        {
        }

        public FloorState Build(World w, int floor)
        {
            throw new InvalidOperationException("floor builder not installed");
        }
    }
}
