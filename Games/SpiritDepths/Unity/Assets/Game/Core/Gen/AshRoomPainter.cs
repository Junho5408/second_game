using System;
using System.Collections.Generic;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>room_ash (CONTENT §7.2): decoration only — every floor cell of the room becomes an ash tile (rules treat Ash as
    /// floor). No rolls.</summary>
    internal sealed class AshRoomPainter : IRoomPainter
    {
        internal const string Id = "room_ash";

        public string RoomTypeId => Id;

        public void Paint(PaintContext ctx, RoomInfo room)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (room == null) throw new ArgumentNullException(nameof(room));
            List<Pos> cells = ctx.FloorCells(room);
            for (int i = 0; i < cells.Count; i++) ctx.Grid.SetTile(cells[i], Tile.Ash);
        }
    }
}
