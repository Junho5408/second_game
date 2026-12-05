using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// Boss floors (R-019, R-026, CONTENT §10, DS-12): the hand-made bosses.json map, no rolls. Symbols: '#' wall, '.' floor,
    /// 'P' pillar (wall), 'B' boss start (floor), '&lt;' arrival stairs, 'x' cell of the stairs that appear after the boss
    /// (floor until then), 'w' shallow water. The boss (level = species boss.displayLevel, "sleeping" — R-017 boss states
    /// sleeping/hunting) starts on 'B' with next action = arrival + 1.0. No spawn deck, respawn off.
    /// </summary>
    internal static class BossFloors
    {
        internal static FloorState Build(World w, FloorDef def)
        {
            BossDef boss = w.Content.BossForFloor(def.Floor) ?? throw new InvalidOperationException("floor " + def.Floor + " has no bosses.json entry");
            TileGrid grid = ParseMap(boss);
            var f = new FloorState(def.Floor, def.RegionId, FloorKind.Boss, grid)
            {
                Arrival = boss.ArrivalCell,
                StairsDown = null,
                BossStairsCell = boss.StairsCell,
                SpawnDeck = null,
                InitialWildCount = 0,
                ArrivalTime = w.Now,
                RespawnEnabled = false,
                RespawnsDone = 0,
            };
            f.Diagnostics.Attempts = 1;
            SpeciesDef species = w.Content.Species(boss.SpeciesId);
            SpawnRules.CreateWild(w, species.Id, species.BossDisplayLevel, boss.BossCell, WildAiState.Sleeping, w.Now, false);
            return f;
        }

        /// <summary>The bosses.json map as tiles (rows = y, columns = x).</summary>
        internal static TileGrid ParseMap(BossDef boss)
        {
            int h = boss.MapRows.Count;
            int width = h == 0 ? 0 : boss.MapRows[0].Length;
            var grid = new TileGrid(width, h, Tile.Wall);
            for (int y = 0; y < h; y++)
            {
                string row = boss.MapRows[y];
                if (row.Length != width) throw new InvalidOperationException("boss map row " + y + " has length " + row.Length + " != " + width);
                for (int x = 0; x < width; x++) grid.SetTile(new Pos(x, y), TileOf(row[x]));
            }
            return grid;
        }

        internal static Tile TileOf(char c)
        {
            switch (c)
            {
                case '#':
                case 'P':
                    return Tile.Wall;
                case '.':
                case 'B':
                case 'x':
                    return Tile.Floor;
                case '<':
                    return Tile.StairsUp;
                case 'w':
                    return Tile.Water;
                default:
                    throw new InvalidOperationException("unknown boss map symbol '" + c + "'");
            }
        }
    }
}
