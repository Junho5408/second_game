using System;
using System.Collections.Generic;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Map
{
    /// <summary>Map test helpers: ASCII grids (DS-20 tile letters) and a terrain-only sight blocker.</summary>
    internal static class MapGrids
    {
        /// <summary>Rows of DS-20 letters: # wall . floor + door " tall grass , short grass ~ water S secret door …</summary>
        internal static TileGrid Parse(params string[] rows)
        {
            var g = new TileGrid(rows[0].Length, rows.Length, Tile.Floor);
            for (int y = 0; y < rows.Length; y++)
            {
                if (rows[y].Length != rows[0].Length) throw new ArgumentException("ragged row " + y);
                for (int x = 0; x < rows[y].Length; x++) g.SetTile(new Pos(x, y), FromChar(rows[y][x]));
            }
            return g;
        }

        /// <summary>FEATURE_SPECS Room(w, h): interior (1,1)..(w,h) floor, border walls.</summary>
        internal static TileGrid Room(int w, int h)
        {
            var g = new TileGrid(w + 2, h + 2, Tile.Wall);
            for (int y = 1; y <= h; y++)
            {
                for (int x = 1; x <= w; x++) g.SetTile(new Pos(x, y), Tile.Floor);
            }
            return g;
        }

        internal static Tile FromChar(char c)
        {
            switch (c)
            {
                case '#': return Tile.Wall;
                case '.': return Tile.Floor;
                case '+': return Tile.Door;
                case '"': return Tile.TallGrass;
                case ',': return Tile.ShortGrass;
                case '~': return Tile.Water;
                case '<': return Tile.StairsUp;
                case '>': return Tile.StairsDown;
                case 'S': return Tile.SecretDoor;
                case '*': return Tile.Spring;
                case 'o': return Tile.SpringDry;
                case ':': return Tile.Ash;
                default: throw new ArgumentException("unknown tile letter " + c);
            }
        }

        internal static bool[] Vision(TileGrid g, Pos origin, int radiusSq = 72, ISightBlocker blocker = null)
        {
            var vis = new bool[g.Width * g.Height];
            Fov.Compute(g, blocker ?? new TerrainBlocker(g), origin, radiusSq, vis);
            return vis;
        }

        internal static bool At(TileGrid g, bool[] vis, int x, int y) => vis[g.Index(new Pos(x, y))];
    }

    /// <summary>Terrain-only blocker: walls, hidden secret doors, tall grass, and doors unless listed as open (occupied).</summary>
    internal sealed class TerrainBlocker : ISightBlocker
    {
        private readonly TileGrid _grid;
        private readonly HashSet<Pos> _openDoors = new HashSet<Pos>();

        internal TerrainBlocker(TileGrid grid, params Pos[] openDoors)
        {
            _grid = grid;
            foreach (Pos p in openDoors) _openDoors.Add(p);
        }

        public bool BlocksSight(Pos p)
        {
            Tile t = _grid[p];
            if (t == Tile.Door && _openDoors.Contains(p)) return false;
            return Tiles.BlocksSightBase(t);
        }
    }
}
