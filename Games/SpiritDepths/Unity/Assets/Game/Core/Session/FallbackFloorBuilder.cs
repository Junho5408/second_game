using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// Temporary floor builder before the generator (P04, IC-09c). Floor n = a 9×9 room (11×11 grid with the outer ring of
    /// walls): entrance (up stairs) at (1,1), down stairs at (9,9) — except on the last floor of floors.json (R-019 "10층은
    /// 없음"). No wilds, items or traps; respawn off. Region and kind come from floors.json (unknown floor → first region,
    /// Normal). SetupRun does nothing. Stateless.
    /// </summary>
    public sealed class FallbackFloorBuilder : IFloorBuilder
    {
        /// <summary>Interior size of the room.</summary>
        public const int RoomSize = 9;

        /// <summary>Width of the wall ring around the room.</summary>
        private const int Border = 1;

        public void SetupRun(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
        }

        public FloorState Build(World w, int floor)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (floor < 1) throw new ArgumentOutOfRangeException(nameof(floor), "floor must be >= 1");
            ContentDb db = w.Content;
            FloorDef def = null;
            int lastFloor = 0;
            for (int i = 0; i < db.Floors.Count; i++)
            {
                if (db.Floors[i].Floor == floor) def = db.Floors[i];
                if (db.Floors[i].Floor > lastFloor) lastFloor = db.Floors[i].Floor;
            }
            string region = def != null ? def.RegionId : db.Regions[0].Id;
            FloorKind kind = def != null ? def.Kind : FloorKind.Normal;

            int side = RoomSize + Border + Border;
            var grid = new TileGrid(side, side, Tile.Wall);
            for (int y = Border; y <= RoomSize; y++)
            {
                for (int x = Border; x <= RoomSize; x++) grid.SetTile(new Pos(x, y), Tile.Floor);
            }
            var arrival = new Pos(Border, Border);
            grid.SetTile(arrival, Tile.StairsUp);
            var f = new FloorState(floor, region, kind, grid)
            {
                Arrival = arrival,
                ArrivalTime = w.Now,
                RespawnEnabled = false,
            };
            if (floor < lastFloor)
            {
                var stairs = new Pos(RoomSize, RoomSize);
                grid.SetTile(stairs, Tile.StairsDown);
                f.StairsDown = stairs;
            }
            return f;
        }
    }
}
