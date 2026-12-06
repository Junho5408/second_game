using System;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// Painters that leave the terrain as plain floor (CONTENT §7.2, §8): room_empty (also the entrance/exit roles),
    /// room_nest, room_vault and room_secret. The nest/vault/secret contents (wilds, items) are placed later in step ③ by the
    /// generator in the R-020 order (traps → items → wilds), reading the same rooms.json params.
    /// </summary>
    internal sealed class PlainRoomPainter : IRoomPainter
    {
        internal PlainRoomPainter(string roomTypeId)
        {
            RoomTypeId = roomTypeId ?? throw new ArgumentNullException(nameof(roomTypeId));
        }

        public string RoomTypeId { get; }

        public void Paint(PaintContext ctx, RoomInfo room)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (room == null) throw new ArgumentNullException(nameof(room));
        }
    }
}
