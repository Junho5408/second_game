using System;
using System.Collections.Generic;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// room_pond (CONTENT §7.2): k of the N floor cells become shallow water as one 4-connected blob, k uniform in
    /// [ceil(N·minPct/100), floor(N·maxPct/100)]. The blob starts at a uniform cell and grows by a uniform choice among the
    /// floor cells orthogonally next to it (candidates listed in (y, x) order each step).
    /// </summary>
    internal sealed class PondRoomPainter : IRoomPainter
    {
        internal const string Id = "room_pond";

        private static readonly IReadOnlyList<Dir> Orthogonal = Array.AsReadOnly(new[] { Dir.N, Dir.E, Dir.S, Dir.W });

        public string RoomTypeId => Id;

        public void Paint(PaintContext ctx, RoomInfo room)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (room == null) throw new ArgumentNullException(nameof(room));
            List<Pos> cells = ctx.FloorCells(room);
            if (cells.Count == 0) return;
            int k = GrassRoomPainter.PercentCount(ctx, cells.Count, ctx.Param(Id, "minPct"), ctx.Param(Id, "maxPct"));
            if (k <= 0) return;
            ctx.Grid.SetTile(PaintContext.TakeRandom(ctx.Rng, cells), Tile.Water);
            var frontier = new List<Pos>();
            for (int placed = 1; placed < k; placed++)
            {
                frontier.Clear();
                for (int i = 0; i < cells.Count; i++)
                {
                    if (TouchesWater(ctx, cells[i])) frontier.Add(cells[i]);
                }
                if (frontier.Count == 0) return;
                Pos p = frontier[ctx.Rng.Below(frontier.Count)];
                cells.Remove(p);
                ctx.Grid.SetTile(p, Tile.Water);
            }
        }

        private static bool TouchesWater(PaintContext ctx, Pos p)
        {
            for (int i = 0; i < Orthogonal.Count; i++)
            {
                Pos n = p.Step(Orthogonal[i]);
                if (ctx.Grid.InBounds(n) && ctx.Grid[n] == Tile.Water) return true;
            }
            return false;
        }
    }
}
