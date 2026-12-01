using System.Collections.Generic;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Content
{
    /// <summary>bosses.json entry (DS-12). Cells are derived from the map: B = BossCell, &lt; = ArrivalCell, x = StairsCell.</summary>
    public sealed class BossDef
    {
        public BossDef(string speciesId, int floor, IReadOnlyList<string> mapRows, Pos bossCell, Pos arrivalCell, Pos? stairsCell, int phase2HpPct, IReadOnlyList<ItemCount> reward, int killExp, bool victory, string phase2SelfStatusId, int phase2SelfStatusTurns, string phase2ForcedMoveId, bool phase2ClearStatuses, IReadOnlyList<Pos> expectedAllyCells)
        {
            SpeciesId = speciesId;
            Floor = floor;
            MapRows = ContentLists.Of(mapRows);
            BossCell = bossCell;
            ArrivalCell = arrivalCell;
            StairsCell = stairsCell;
            Phase2HpPct = phase2HpPct;
            Reward = ContentLists.Of(reward);
            KillExp = killExp;
            Victory = victory;
            Phase2SelfStatusId = phase2SelfStatusId;
            Phase2SelfStatusTurns = phase2SelfStatusTurns;
            Phase2ForcedMoveId = phase2ForcedMoveId;
            Phase2ClearStatuses = phase2ClearStatuses;
            ExpectedAllyCells = ContentLists.Of(expectedAllyCells);
        }

        public string SpeciesId { get; }

        public int Floor { get; }

        public IReadOnlyList<string> MapRows { get; }

        public Pos BossCell { get; }

        public Pos ArrivalCell { get; }

        /// <summary>Stairs after the kill; null when the map has no x.</summary>
        public Pos? StairsCell { get; }

        public int Phase2HpPct { get; }

        /// <summary>Stack order (last = top).</summary>
        public IReadOnlyList<ItemCount> Reward { get; }

        public int KillExp { get; }

        public bool Victory { get; }

        /// <summary>Null when none.</summary>
        public string Phase2SelfStatusId { get; }

        public int Phase2SelfStatusTurns { get; }

        /// <summary>Null when none.</summary>
        public string Phase2ForcedMoveId { get; }

        public bool Phase2ClearStatuses { get; }

        /// <summary>Test expectation (R-019).</summary>
        public IReadOnlyList<Pos> ExpectedAllyCells { get; }
    }
}
