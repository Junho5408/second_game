using System;
using System.Collections.Generic;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// room_grass (CONTENT §7.2): k of the N floor cells become tall grass, k uniform in [ceil(N·minPct/100), floor(N·maxPct/100)]
    /// (one roll), cells chosen uniformly one by one.
    /// </summary>
    internal sealed class GrassRoomPainter : IRoomPainter
    {
        internal const string Id = "room_grass";

        public string RoomTypeId => Id;

        public void Paint(PaintContext ctx, RoomInfo room)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (room == null) throw new ArgumentNullException(nameof(room));
            List<Pos> cells = ctx.FloorCells(room);
            int k = PercentCount(ctx, cells.Count, ctx.Param(Id, "minPct"), ctx.Param(Id, "maxPct"));
            for (int i = 0; i < k && cells.Count > 0; i++) ctx.Grid.SetTile(PaintContext.TakeRandom(ctx.Rng, cells), Tile.TallGrass);
        }

        /// <summary>Uniform count in [ceil(n·lo/100), floor(n·hi/100)] (hi bound raised to the low one if they cross).</summary>
        internal static int PercentCount(PaintContext ctx, int n, int loPct, int hiPct)
        {
            int lo = (n * loPct + IntPercent - 1) / IntPercent;
            int hi = n * hiPct / IntPercent;
            if (hi < lo) hi = lo;
            return lo + ctx.Rng.Below(hi - lo + 1);
        }

        private const int IntPercent = 100;
    }
}
