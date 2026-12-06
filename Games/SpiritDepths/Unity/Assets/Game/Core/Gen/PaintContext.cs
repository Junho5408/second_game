using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// What a room painter may use (IC-12): the floor's grid, the attempt's Gen stream, content, the floor row, and placement
    /// helpers. Created by the generator for one attempt; painters keep no reference to it.
    /// </summary>
    public sealed class PaintContext
    {
        internal PaintContext(TileGrid grid, RngStream rng, ContentDb content, FloorDef floor)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            Rng = rng ?? throw new ArgumentNullException(nameof(rng));
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Floor = floor ?? throw new ArgumentNullException(nameof(floor));
        }

        public TileGrid Grid { get; }

        /// <summary>The floor generation stream of this attempt (R-001).</summary>
        public RngStream Rng { get; }

        public ContentDb Content { get; }

        public FloorDef Floor { get; }

        /// <summary>rooms.json params value of a room type (DS-10). Missing key → <see cref="KeyNotFoundException"/>.</summary>
        public int Param(string roomTypeId, string key)
        {
            RoomTypeDef def = Content.RoomType(roomTypeId);
            if (!def.Params.TryGetValue(key, out int v)) throw new KeyNotFoundException("room type " + roomTypeId + " has no param '" + key + "'");
            return v;
        }

        /// <summary>The room's interior cells whose tile is <see cref="Tile.Floor"/>, in (y, x) order (a fresh list).</summary>
        public List<Pos> FloorCells(RoomInfo room)
        {
            if (room == null) throw new ArgumentNullException(nameof(room));
            var list = new List<Pos>(room.W * room.H);
            for (int y = room.Y; y < room.Y + room.H; y++)
            {
                for (int x = room.X; x < room.X + room.W; x++)
                {
                    var p = new Pos(x, y);
                    if (Grid[p] == Tile.Floor) list.Add(p);
                }
            }
            return list;
        }

        /// <summary>True when one of the 8 neighbours of <paramref name="p"/> is a door or a secret door.</summary>
        public bool IsNextToDoor(Pos p)
        {
            for (int i = 0; i < Dirs.All.Count; i++)
            {
                Pos n = p.Step(Dirs.All[i]);
                if (!Grid.InBounds(n)) continue;
                Tile t = Grid[n];
                if (t == Tile.Door || t == Tile.SecretDoor) return true;
            }
            return false;
        }

        /// <summary>All passable interior cells of the room form one 8-connected group (R-003 diagonal moves).</summary>
        public bool IsInteriorConnected(RoomInfo room)
        {
            if (room == null) throw new ArgumentNullException(nameof(room));
            int total = 0;
            Pos? start = null;
            for (int y = room.Y; y < room.Y + room.H; y++)
            {
                for (int x = room.X; x < room.X + room.W; x++)
                {
                    var p = new Pos(x, y);
                    if (!Tiles.Passable(Grid[p])) continue;
                    total++;
                    if (!start.HasValue) start = p;
                }
            }
            if (!start.HasValue) return true;
            var seen = new bool[room.W * room.H];
            var queue = new List<Pos> { start.Value };
            seen[(start.Value.Y - room.Y) * room.W + (start.Value.X - room.X)] = true;
            for (int head = 0; head < queue.Count; head++)
            {
                Pos c = queue[head];
                for (int i = 0; i < Dirs.All.Count; i++)
                {
                    Pos n = c.Step(Dirs.All[i]);
                    if (n.X < room.X || n.Y < room.Y || n.X >= room.X + room.W || n.Y >= room.Y + room.H) continue;
                    int k = (n.Y - room.Y) * room.W + (n.X - room.X);
                    if (seen[k] || !Tiles.Passable(Grid[n])) continue;
                    seen[k] = true;
                    queue.Add(n);
                }
            }
            return queue.Count == total;
        }

        /// <summary>Removes and returns a uniformly chosen element (one Below roll).</summary>
        internal static Pos TakeRandom(RngStream rng, List<Pos> cells)
        {
            int i = rng.Below(cells.Count);
            Pos p = cells[i];
            cells.RemoveAt(i);
            return p;
        }
    }
}
