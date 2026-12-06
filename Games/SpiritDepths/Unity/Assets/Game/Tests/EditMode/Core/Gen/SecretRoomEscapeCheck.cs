using System.Collections.Generic;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>
    /// Independent test-side checker for F-011 AC-10 — R-020 "비밀 방 탈출 보장" (design 034·035, F-013 AC-28). Shared by the [Sim]
    /// (<c>SecretRoomEscapeSimTests</c>, dotnet only — compiled out under Unity) and the light tests (<see cref="SecretRoomEscapeTests"/>, verify_core
    /// and Unity EditMode). Its own BFS on purpose (an oracle that does not reuse Core's walk), not wrapped in
    /// <c>#if !UNITY_5_3_OR_NEWER</c> so the light tests compile under Unity (AD-22, review 037 W-6).
    /// </summary>
    internal static class SecretRoomEscapeCheck
    {
        /// <summary>The secret room of a floor (Diagnostics role Secret), or null.</summary>
        internal static RoomInfo SecretRoom(FloorState f)
        {
            RoomInfo room = null;
            foreach (RoomInfo r in f.Diagnostics.Rooms)
            {
                if (r.Role == RoomRole.Secret) room = r;
            }
            return room;
        }

        /// <summary>
        /// The three R-020 escape conditions for one floor's secret room; each problem is one text, empty = escapable:
        /// ① the floor has exactly one secret door, a non-corner cell of the secret room's surrounding ring, at distance 1
        /// from a floor cell inside the room; ② the secret room's floor cells all reach one another on foot over the room's own
        /// cells only (the room sealed — the door hidden; a path that leaves the room does not count, review 037 W-4); ③ with the secret door counted as passable, every secret-room floor cell is reachable on foot
        /// from the entrance (<see cref="FloorState.Arrival"/>).
        /// </summary>
        internal static List<string> Escape(FloorState f, RoomInfo room)
        {
            var p = new List<string>();
            TileGrid g = f.Grid;
            var doors = new List<Pos>();
            var inner = new List<Pos>();
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var c = new Pos(x, y);
                    if (g[c] == Tile.SecretDoor) doors.Add(c);
                    if (Inside(room, c) && Tiles.IsFloorLike(g[c])) inner.Add(c);
                }
            }
            if (inner.Count == 0) p.Add("the secret room has no floor cell");
            if (doors.Count != 1)
            {
                p.Add("secret doors " + doors.Count);
                return p;
            }
            Pos door = doors[0];

            // ① a non-corner ring cell, next to a floor cell of the room
            bool onRing = door.X >= room.X - 1 && door.X <= room.X + room.W && door.Y >= room.Y - 1 && door.Y <= room.Y + room.H && !Inside(room, door);
            bool corner = (door.X == room.X - 1 || door.X == room.X + room.W) && (door.Y == room.Y - 1 || door.Y == room.Y + room.H);
            if (!onRing) p.Add("secret door " + door + " is not on the secret room's ring");
            if (corner) p.Add("secret door " + door + " is a corner of the ring");
            bool besideFloor = false;
            foreach (Pos c in inner) besideFloor |= Pos.Chebyshev(c, door) == 1;
            if (!besideFloor) p.Add("secret door " + door + " is not at distance 1 from a floor cell of the room");

            // ② the sealed room: every floor cell reaches every other (walk from one, confined to the room; the hidden door blocks)
            if (inner.Count > 0)
            {
                bool[,] sealedReach = Walk(g, inner[0], secretDoorPassable: false, within: room);
                foreach (Pos c in inner)
                {
                    if (!sealedReach[c.X, c.Y]) p.Add("secret room cell " + c + " cut off from " + inner[0] + " inside the sealed room");
                }
            }

            // ③ door counted as passable: every floor cell of the room is reachable from the entrance
            bool[,] fromEntrance = Walk(g, f.Arrival, secretDoorPassable: true, within: null);
            foreach (Pos c in inner)
            {
                if (!fromEntrance[c.X, c.Y]) p.Add("secret room cell " + c + " unreachable from the entrance through the door");
            }
            return p;
        }

        /// <summary>Own 8-direction walk (R-003: diagonals free of corner rules); impassable tiles (walls) block, hidden secret
        /// doors block unless <paramref name="secretDoorPassable"/>; <paramref name="within"/> non-null → only that room's
        /// interior cells are entered.</summary>
        internal static bool[,] Walk(TileGrid g, Pos start, bool secretDoorPassable, RoomInfo within)
        {
            var seen = new bool[g.Width, g.Height];
            var queue = new Queue<Pos>();
            seen[start.X, start.Y] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Pos c = queue.Dequeue();
                foreach (Dir d in Dirs.All)
                {
                    Pos n = c.Step(d);
                    if (!g.InBounds(n) || seen[n.X, n.Y]) continue;
                    if (within != null && !Inside(within, n)) continue;
                    Tile t = g[n];
                    if (!Tiles.Passable(t) && !(t == Tile.SecretDoor && secretDoorPassable)) continue;
                    seen[n.X, n.Y] = true;
                    queue.Enqueue(n);
                }
            }
            return seen;
        }

        /// <summary>The cell lies in the room's interior rectangle.</summary>
        internal static bool Inside(RoomInfo r, Pos c) => c.X >= r.X && c.X < r.X + r.W && c.Y >= r.Y && c.Y < r.Y + r.H;
    }
}
