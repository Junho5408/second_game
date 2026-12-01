using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// The current floor (IC-07, DS-20 FLOOR). Traps and piles are kept in (y, x) cell order; a pile's stacks are bottom → top.
    /// <see cref="Remembered"/> and <see cref="RememberedTopItem"/> are read-only views indexed by <see cref="TileGrid.Index"/>
    /// (IC-07 lists them as arrays; they are exposed read-only so Runtime cannot write them).
    /// </summary>
    public sealed class FloorState
    {
        private readonly bool[] _remembered;
        private readonly string[] _rememberedTop;
        private readonly List<TrapState> _traps = new List<TrapState>();
        private readonly List<ItemPile> _piles = new List<ItemPile>();
        private int _shrineCheckedVersion = -1;
        private bool _shrineUsed;

        internal FloorState(int number, string regionId, FloorKind kind, TileGrid grid)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            Number = number;
            RegionId = regionId;
            Kind = kind;
            _remembered = new bool[grid.Width * grid.Height];
            _rememberedTop = new string[grid.Width * grid.Height];
            Remembered = Array.AsReadOnly(_remembered);
            RememberedTopItem = Array.AsReadOnly(_rememberedTop);
            Traps = _traps.AsReadOnly();
            Piles = _piles.AsReadOnly();
            Diagnostics = new FloorDiagnostics();
        }

        public int Number { get; internal set; }

        public string RegionId { get; internal set; }

        public FloorKind Kind { get; internal set; }

        public bool IsTestRoom { get; internal set; }

        public TileGrid Grid { get; }

        /// <summary>Cell index → remembered (R-004 memory).</summary>
        public IReadOnlyList<bool> Remembered { get; }

        /// <summary>Cell index → top item last seen there; null = none.</summary>
        public IReadOnlyList<string> RememberedTopItem { get; }

        /// <summary>(y, x) order.</summary>
        public IReadOnlyList<TrapState> Traps { get; }

        /// <summary>(y, x) order; each pile bottom → top.</summary>
        public IReadOnlyList<ItemPile> Piles { get; }

        /// <summary>Entrance (arrival cell).</summary>
        public Pos Arrival { get; internal set; }

        /// <summary>Normal floors; null = none.</summary>
        public Pos? StairsDown { get; internal set; }

        /// <summary>Boss floor: where the stairs appear after victory; null = none.</summary>
        public Pos? BossStairsCell { get; internal set; }

        /// <summary>The shrine was used = a dried spring tile exists (not stored separately, DS-20).
        /// Cached per <see cref="TileGrid.Version"/> (the grid scan runs only after a tile change).</summary>
        public bool ShrineUsed
        {
            get
            {
                if (_shrineCheckedVersion == Grid.Version) return _shrineUsed;
                _shrineUsed = false;
                for (int y = 0; y < Grid.Height && !_shrineUsed; y++)
                {
                    for (int x = 0; x < Grid.Width; x++)
                    {
                        if (Grid[new Pos(x, y)] != Tile.SpringDry) continue;
                        _shrineUsed = true;
                        break;
                    }
                }
                _shrineCheckedVersion = Grid.Version;
                return _shrineUsed;
            }
        }

        /// <summary>Spawn deck of this floor; null = none (boss floor, test room without respawn).</summary>
        public Deck SpawnDeck { get; internal set; }

        public int InitialWildCount { get; internal set; }

        public GameTime ArrivalTime { get; internal set; }

        public bool RespawnEnabled { get; internal set; }

        public int RespawnsDone { get; internal set; }

        public FloorDiagnostics Diagnostics { get; internal set; }

        /// <summary>Trap on <paramref name="p"/>; none → null.</summary>
        public TrapState TrapAt(Pos p)
        {
            for (int i = 0; i < _traps.Count; i++)
            {
                if (_traps[i].Cell == p) return _traps[i];
            }
            return null;
        }

        /// <summary>Pile on <paramref name="p"/>; none → null.</summary>
        public ItemPile PileAt(Pos p)
        {
            for (int i = 0; i < _piles.Count; i++)
            {
                if (_piles[i].Cell == p) return _piles[i];
            }
            return null;
        }

        public bool IsRemembered(Pos p) => Grid.InBounds(p) && _remembered[Grid.Index(p)];

        // ---- internal mutation API (AD-21) ----

        internal void SetRemembered(Pos p, bool value) => _remembered[Grid.Index(p)] = value;

        internal void SetRememberedTopItem(Pos p, string itemId) => _rememberedTop[Grid.Index(p)] = itemId;

        /// <summary>Adds a trap in (y, x) order. A cell already holding a trap → <see cref="InvalidOperationException"/>.</summary>
        internal TrapState AddTrap(Pos cell, string trapId, bool hidden)
        {
            if (!Grid.InBounds(cell)) throw new ArgumentOutOfRangeException(nameof(cell));
            if (TrapAt(cell) != null) throw new InvalidOperationException("a trap already lies at " + cell);
            var t = new TrapState(cell, trapId, hidden);
            _traps.Insert(InsertIndex(_traps, cell, tr => tr.Cell), t);
            return t;
        }

        internal bool RemoveTrap(Pos cell)
        {
            for (int i = 0; i < _traps.Count; i++)
            {
                if (_traps[i].Cell != cell) continue;
                _traps.RemoveAt(i);
                return true;
            }
            return false;
        }

        /// <summary>Places items on top of the cell's pile (R-022: LIFO; the same kind on top merges). Creates the pile if needed.</summary>
        internal ItemPile PutItem(Pos cell, string itemId, int count)
        {
            if (!Grid.InBounds(cell)) throw new ArgumentOutOfRangeException(nameof(cell));
            // Validate before creating a pile so a rejected call leaves no empty pile behind (review W2).
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count), "count must be >= 1");
            ItemPile pile = PileAt(cell);
            if (pile == null)
            {
                pile = new ItemPile(cell);
                _piles.Insert(InsertIndex(_piles, cell, p => p.Cell), pile);
            }
            pile.Push(itemId, count);
            return pile;
        }

        /// <summary>Takes <paramref name="count"/> from the top stack of the cell; the pile disappears when empty.</summary>
        internal void TakeTopItem(Pos cell, int count)
        {
            ItemPile pile = PileAt(cell);
            if (pile == null) throw new InvalidOperationException("no items at " + cell);
            pile.TakeTop(count);
            if (pile.Stacks.Count == 0) _piles.Remove(pile);
        }

        private static int InsertIndex<T>(List<T> list, Pos cell, Func<T, Pos> cellOf)
        {
            int i = 0;
            while (i < list.Count && Pos.CompareYX(cellOf(list[i]), cell) < 0) i++;
            return i;
        }
    }
}
