namespace SpiritDepths.Core.Content
{
    /// <summary>rooms.json layout (DS-10).</summary>
    public sealed class LayoutDef
    {
        public LayoutDef(int mapWidth, int mapHeight, int roomMin, int roomMax, int endRoomMin, int endRoomMax, int minStairsWalk, int minWildWalk, int trapClearance, int maxAttempts)
        {
            MapWidth = mapWidth;
            MapHeight = mapHeight;
            RoomMin = roomMin;
            RoomMax = roomMax;
            EndRoomMin = endRoomMin;
            EndRoomMax = endRoomMax;
            MinStairsWalk = minStairsWalk;
            MinWildWalk = minWildWalk;
            TrapClearance = trapClearance;
            MaxAttempts = maxAttempts;
        }

        public int MapWidth { get; }

        public int MapHeight { get; }

        public int RoomMin { get; }

        public int RoomMax { get; }

        public int EndRoomMin { get; }

        public int EndRoomMax { get; }

        public int MinStairsWalk { get; }

        public int MinWildWalk { get; }

        public int TrapClearance { get; }

        /// <summary>Regeneration limit (AD-03).</summary>
        public int MaxAttempts { get; }
    }
}
