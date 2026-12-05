using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// Room painter (IC-12): paints the terrain of one room during step ③ of R-020, keyed by the rooms.json room type id
    /// (= behaviour id, DS-10). Stateless; every roll comes from <see cref="PaintContext.Rng"/> (Gen stream).
    /// Painters only change Floor cells of the room interior (stairs and doors stay untouched).
    /// </summary>
    public interface IRoomPainter
    {
        string RoomTypeId { get; }

        void Paint(PaintContext ctx, RoomInfo room);
    }
}
