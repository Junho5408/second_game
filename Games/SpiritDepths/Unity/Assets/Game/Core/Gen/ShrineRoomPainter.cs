using System;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>room_shrine (CONTENT §8): one spring tile at the room centre ((X + (W−1)/2, Y + (H−1)/2), integer division).
    /// No rolls.</summary>
    internal sealed class ShrineRoomPainter : IRoomPainter
    {
        internal const string Id = "room_shrine";

        public string RoomTypeId => Id;

        public void Paint(PaintContext ctx, RoomInfo room)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (room == null) throw new ArgumentNullException(nameof(room));
            ctx.Grid.SetTile(Center(room), Tile.Spring);
        }

        internal static Pos Center(RoomInfo room) => new Pos(room.X + (room.W - 1) / 2, room.Y + (room.H - 1) / 2);
    }
}
