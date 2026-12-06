using System.Collections.Generic;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Query
{
    /// <summary>
    /// What the party knows about one cell (F-020, IC-15) — a snapshot made by <see cref="InfoQuery.Inspect"/>.
    /// <list type="bullet">
    /// <item><see cref="CellVisibility.Visible"/>: terrain, the creature on it, the whole pile (top first), a revealed trap.</item>
    /// <item><see cref="CellVisibility.Remembered"/>: terrain, <see cref="TerrainEffect"/> =
    /// <see cref="InfoQuery.NotVisibleNote"/> ("지금은 보이지 않는다"), the remembered top item only (count 0 = not
    /// remembered), a revealed trap; never a creature (F-020 AC-04).</item>
    /// <item><see cref="CellVisibility.Unknown"/>: <see cref="TerrainName"/> = <see cref="InfoQuery.UnexploredName"/>
    /// ("아직 가 보지 않은 곳"), <see cref="Tile"/> = Wall as a placeholder (the real terrain is not revealed), nothing else.</item>
    /// </list>
    /// A hidden secret door is reported as a wall (R-003 "숨김 상태는 벽처럼 보이고").
    /// </summary>
    public sealed class CellInfo
    {
        internal CellInfo(Pos cell, CellVisibility visibility, Tile tile, string terrainName, string terrainEffect,
            CreatureInfo creature, IReadOnlyList<ItemInfo> items, TrapInfo trap)
        {
            Cell = cell;
            Visibility = visibility;
            Tile = tile;
            TerrainName = terrainName;
            TerrainEffect = terrainEffect;
            Creature = creature;
            Items = items;
            Trap = trap;
        }

        public Pos Cell { get; }

        public CellVisibility Visibility { get; }

        /// <summary>Terrain as the party sees it (hidden secret door → Wall; Unknown → Wall placeholder).</summary>
        public Tile Tile { get; }

        public string TerrainName { get; }

        /// <summary>Rule effect of the terrain ("" when it has none); Remembered → the "not visible now" note.</summary>
        public string TerrainEffect { get; }

        /// <summary>The creature on the cell when it is visible; otherwise null.</summary>
        public CreatureInfo Creature { get; }

        /// <summary>Top first. Remembered → at most the remembered top item. Unknown → empty.</summary>
        public IReadOnlyList<ItemInfo> Items { get; }

        /// <summary>A revealed trap on a visible or remembered cell; otherwise null.</summary>
        public TrapInfo Trap { get; }
    }
}
