using System;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Map
{
    /// <summary>
    /// Terrain of one floor (IC-06). Named TileGrid, not Grid: Runtime files also import UnityEngine (CS0104, AD-20).
    /// Indexing outside the grid throws <see cref="ArgumentOutOfRangeException"/>; check <see cref="InBounds"/> first.
    /// </summary>
    public sealed class TileGrid
    {
        private readonly Tile[] _tiles;

        public TileGrid(int width, int height, Tile fill)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width), "width must be > 0");
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height), "height must be > 0");
            Width = width;
            Height = height;
            _tiles = new Tile[checked(width * height)];
            for (int i = 0; i < _tiles.Length; i++) _tiles[i] = fill;
        }

        private TileGrid(TileGrid other)
        {
            Width = other.Width;
            Height = other.Height;
            _tiles = (Tile[])other._tiles.Clone();
            Version = other.Version;
        }

        public int Width { get; }

        public int Height { get; }

        /// <summary>+1 on every <see cref="SetTile"/> call (vision cache invalidation).</summary>
        public int Version { get; private set; }

        public bool InBounds(Pos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        /// <summary>y × Width + x. Outside the grid → <see cref="ArgumentOutOfRangeException"/>.</summary>
        public int Index(Pos p)
        {
            if (!InBounds(p)) throw new ArgumentOutOfRangeException(nameof(p), "cell " + p + " is outside the " + Width + "x" + Height + " grid");
            return p.Y * Width + p.X;
        }

        /// <summary>Inverse of <see cref="Index"/>.</summary>
        public Pos PosOf(int index)
        {
            if (index < 0 || index >= _tiles.Length) throw new ArgumentOutOfRangeException(nameof(index));
            return new Pos(index % Width, index / Width);
        }

        public Tile this[Pos p] => _tiles[Index(p)];

        public void SetTile(Pos p, Tile t)
        {
            _tiles[Index(p)] = t;
            Version++;
        }

        /// <summary>Independent copy (same tiles and Version).</summary>
        public TileGrid Clone() => new TileGrid(this);
    }
}
