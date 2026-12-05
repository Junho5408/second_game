using System;
using System.Collections.Generic;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// room_pillars (CONTENT §7.2): when the interior is at least minInner × minInner, pillarsMin..pillarsMax 1×1 wall pillars
    /// (count = one uniform roll). Pillars never stand next to a door and never split the room (each pillar is undone and its
    /// cell dropped when the interior stops being 8-connected). Smaller rooms stay empty.
    /// </summary>
    internal sealed class PillarsRoomPainter : IRoomPainter
    {
        internal const string Id = "room_pillars";

        public string RoomTypeId => Id;

        public void Paint(PaintContext ctx, RoomInfo room)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (room == null) throw new ArgumentNullException(nameof(room));
            int minInner = ctx.Param(Id, "minInner");
            if (room.W < minInner || room.H < minInner) return;
            int lo = ctx.Param(Id, "pillarsMin");
            int hi = ctx.Param(Id, "pillarsMax");
            int count = lo + ctx.Rng.Below(hi - lo + 1);
            List<Pos> candidates = ctx.FloorCells(room);
            candidates.RemoveAll(ctx.IsNextToDoor);
            int placed = 0;
            while (placed < count && candidates.Count > 0)
            {
                Pos p = PaintContext.TakeRandom(ctx.Rng, candidates);
                ctx.Grid.SetTile(p, Tile.Wall);
                if (ctx.IsInteriorConnected(room))
                {
                    placed++;
                    continue;
                }
                ctx.Grid.SetTile(p, Tile.Floor); // "모든 바닥 연결 유지"
            }
        }
    }
}
