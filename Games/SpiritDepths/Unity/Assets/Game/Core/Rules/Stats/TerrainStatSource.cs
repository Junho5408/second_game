using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Stats
{
    /// <summary>
    /// R-005 stage 5 (R-003): a water-element creature standing on shallow water gets AGI + balance.waterAgiBonus.
    /// Order <see cref="RuleOrder.Terrain"/> (500). Installed by the session (P04). Stateless.
    /// </summary>
    public sealed class TerrainStatSource : IStatModifierSource
    {
        /// <summary>Element ID that benefits from water (R-003 "물 속성").</summary>
        private const string WaterElementId = "water";

        private const int NoChangePercent = 100;

        public int Order => RuleOrder.Terrain;

        public StatStage Stage => StatStage.Terrain;

        public int AddFor(World w, Creature c, StatKind stat)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (stat != StatKind.Agi || w.Floor == null) return 0;
            if (!string.Equals(c.ElementId, WaterElementId, StringComparison.Ordinal)) return 0;
            if (!w.Floor.Grid.InBounds(c.Pos) || w.Floor.Grid[c.Pos] != Tile.Water) return 0;
            return w.Content.Balance.Get("waterAgiBonus");
        }

        public int PercentFor(World w, Creature c, StatKind stat) => NoChangePercent;
    }
}
