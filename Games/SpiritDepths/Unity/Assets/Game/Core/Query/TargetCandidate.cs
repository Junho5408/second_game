using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Query
{
    /// <summary>One aim candidate (F-022): a creature, its cell, its distance from the hero (Chebyshev) and its hp%.</summary>
    public sealed class TargetCandidate
    {
        internal TargetCandidate(int creatureId, Pos cell, int distance, int hpPct)
        {
            CreatureId = creatureId;
            Cell = cell;
            Distance = distance;
            HpPct = hpPct;
        }

        public int CreatureId { get; }

        public Pos Cell { get; }

        /// <summary>Chebyshev distance from the hero (공통 약속 "거리").</summary>
        public int Distance { get; }

        /// <summary>floor(HP × 100 / max HP) (R-015 hp%).</summary>
        public int HpPct { get; }
    }
}
