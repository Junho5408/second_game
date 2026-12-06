using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Gen
{
    /// <summary>A room while a floor attempt is being laid out (interior rectangle X, Y, W, H; the wall ring is one cell
    /// around it). Mutable during the attempt only.</summary>
    internal sealed class PlanRoom
    {
        internal PlanRoom(RoomRole role, string typeId, int w, int h, int minSize)
        {
            Role = role;
            TypeId = typeId;
            W = w;
            H = h;
            MinSize = minSize;
        }

        internal RoomRole Role { get; }

        /// <summary>rooms.json room type id (painter id).</summary>
        internal string TypeId { get; }

        internal int X { get; set; }

        internal int Y { get; set; }

        internal int W { get; set; }

        internal int H { get; set; }

        /// <summary>Smallest interior side allowed for this role (layout shrinking stops here).</summary>
        internal int MinSize { get; }

        internal int Row { get; set; }

        internal int Slot { get; set; }

        internal RoomInfo Info { get; set; }

        internal int RingW => W + 2;

        internal int RingH => H + 2;

        internal int RingLeft => X - 1;

        internal int RingRight => X + W;

        internal int RingTop => Y - 1;

        internal int RingBottom => Y + H;

        internal bool Contains(Pos p) => p.X >= X && p.X < X + W && p.Y >= Y && p.Y < Y + H;
    }
}
