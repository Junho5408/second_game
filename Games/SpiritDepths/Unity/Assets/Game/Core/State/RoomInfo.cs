namespace SpiritDepths.Core.State
{
    /// <summary>A generated room rectangle (diagnostics).</summary>
    public sealed class RoomInfo
    {
        internal RoomInfo(int x, int y, int w, int h, string roomTypeId, RoomRole role)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
            RoomTypeId = roomTypeId;
            Role = role;
        }

        public int X { get; }

        public int Y { get; }

        public int W { get; }

        public int H { get; }

        /// <summary>rooms.json ID; may be null for roles without a type.</summary>
        public string RoomTypeId { get; }

        public RoomRole Role { get; }
    }
}
