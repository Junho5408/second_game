using System;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// A normal floor did not pass the R-020 constraints within rooms.json layout.maxAttempts attempts (AD-03).
    /// A bug signal — the Sim tests make sure it never happens with the shipped content.
    /// </summary>
    public sealed class GenerationFailedException : InvalidOperationException
    {
        public GenerationFailedException(int floor, int attempts, string lastViolation)
            : base("floor " + floor + " failed the generation constraints " + attempts + " times; last: " + (lastViolation ?? "(none)"))
        {
            Floor = floor;
            Attempts = attempts;
        }

        public int Floor { get; }

        public int Attempts { get; }
    }
}
