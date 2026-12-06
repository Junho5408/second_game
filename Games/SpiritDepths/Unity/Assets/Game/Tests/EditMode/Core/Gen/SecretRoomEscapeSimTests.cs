#if !UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>
    /// [Sim] F-011 AC-10 — R-020 "비밀 방 탈출 보장" (design 034·035, F-013 AC-28): on every generated normal floor with a secret
    /// room, ① the secret door is a non-corner cell of the secret room's surrounding ring and lies at distance 1 from a floor
    /// cell inside the room, ② the secret room's floor cells all reach one another on foot (the room sealed — the door hidden),
    /// ③ with the secret door counted as passable, every secret-room floor cell is reachable on foot from the entrance.
    /// Seeds 1..200 (starter = seed mod 3, like GenSimTests) × floors 1..4·6..9 (floor 1 never has a secret room — F-011 AC-04 —
    /// so it only adds to the count of floors checked). dotnet only:
    /// <c>dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim</c>.
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public class SecretRoomEscapeSimTests
    {
        private const int SeedCount = 200;

        private sealed class Result
        {
            internal int Floors;
            internal int SecretFloors;
            internal readonly List<string> Violations = new List<string>();
        }

        [Test]
        public void F011_AC10_ASecretRoomIsAlwaysEscapable()
        {
            _ = GenFixtures.Db; // load content once before the parallel loop
            var results = new Result[SeedCount + 1];
            Parallel.For(1, SeedCount + 1, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
                i => results[i] = Check((uint)i));

            int floors = 0, secret = 0;
            var all = new List<string>();
            for (int i = 1; i <= SeedCount; i++)
            {
                floors += results[i].Floors;
                secret += results[i].SecretFloors;
                all.AddRange(results[i].Violations);
            }
            TestContext.WriteLine("[Sim] F-011 AC-10: seeds 1–" + SeedCount + " × floors 1–4·6–9 = " + floors + " floors checked, "
                                  + secret + " with a secret room, violations " + all.Count);
            Assert.AreEqual(SeedCount * GenFixtures.NormalFloors.Length, floors);
            Assert.Greater(secret, 0, "the Sim must see secret rooms");
            if (all.Count > 0)
                Assert.Fail("F-011 AC-10: " + all.Count + " problems, first: " + string.Join(" | ", all.GetRange(0, Math.Min(5, all.Count))));
        }

        private static Result Check(uint seed)
        {
            var res = new Result();
            List<FloorTrace> trace = GenFixtures.Trace(seed, GenFixtures.StarterFor(seed), 9);
            foreach (int fl in GenFixtures.NormalFloors)
            {
                FloorState f = trace[fl - 1].Floor;
                res.Floors++;
                RoomInfo room = null;
                foreach (RoomInfo r in f.Diagnostics.Rooms)
                {
                    if (r.Role == RoomRole.Secret) room = r;
                }
                if (room == null) continue;
                res.SecretFloors++;
                foreach (string v in Escape(f, room)) res.Violations.Add("seed " + seed + " floor " + fl + ": " + v);
            }
            return res;
        }

        /// <summary>The three R-020 escape conditions for one floor's secret room.</summary>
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

            // ② the sealed room: every floor cell reaches every other (walk from one; the hidden door blocks)
            if (inner.Count > 0)
            {
                bool[,] sealedReach = Walk(g, inner[0], secretDoorPassable: false);
                foreach (Pos c in inner)
                {
                    if (!sealedReach[c.X, c.Y]) p.Add("secret room cell " + c + " cut off from " + inner[0] + " inside the sealed room");
                }
            }

            // ③ door counted as passable: every floor cell of the room is reachable from the entrance
            bool[,] fromEntrance = Walk(g, f.Arrival, secretDoorPassable: true);
            foreach (Pos c in inner)
            {
                if (!fromEntrance[c.X, c.Y]) p.Add("secret room cell " + c + " unreachable from the entrance through the door");
            }
            return p;
        }

        /// <summary>Own 8-direction walk (R-003: diagonals free of corner rules); impassable tiles (walls) block, hidden secret
        /// doors block unless <paramref name="secretDoorPassable"/>.</summary>
        private static bool[,] Walk(TileGrid g, Pos start, bool secretDoorPassable)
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
                    Tile t = g[n];
                    if (!Tiles.Passable(t) && !(t == Tile.SecretDoor && secretDoorPassable)) continue;
                    seen[n.X, n.Y] = true;
                    queue.Enqueue(n);
                }
            }
            return seen;
        }

        private static bool Inside(RoomInfo r, Pos c) => c.X >= r.X && c.X < r.X + r.W && c.Y >= r.Y && c.Y < r.Y + r.H;
    }

    /// <summary>The F-011 AC-10 checker itself (not Sim — runs in verify_core): it passes the valid hand floor with a secret
    /// room and reports each broken escape condition.</summary>
    public class SecretRoomEscapeCheckTests
    {
        private static List<string> Check(HandFloor h)
        {
            FloorState f = h.Build();
            RoomInfo room = null;
            foreach (RoomInfo r in f.Diagnostics.Rooms)
            {
                if (r.Role == RoomRole.Secret) room = r;
            }
            return SecretRoomEscapeSimTests.Escape(f, room);
        }

        private static bool Has(List<string> problems, string text) => problems.Exists(s => s.Contains(text));

        [Test]
        public void TheValidHandFloorEscapes()
        {
            CollectionAssert.IsEmpty(Check(HandFloor.Valid().WithSecret()));
        }

        /// <summary>Secret room interior (2,20)–(5,23), ring x 1..6 / y 19..24, door (3,19).</summary>
        [TestCase("corner", "corner")]
        [TestCase("split", "cut off")]
        [TestCase("doorBehindPillars", "distance 1")]
        [TestCase("twoDoors", "secret doors 2")]
        public void EachBrokenConditionIsReported(string what, string expected)
        {
            HandFloor h = HandFloor.Valid().WithSecret();
            switch (what)
            {
                case "corner":
                    h.Grid.SetTile(new Pos(3, 19), Tile.Wall);
                    h.Grid.SetTile(new Pos(1, 19), Tile.SecretDoor);
                    break;
                case "split":
                    for (int y = 20; y <= 23; y++) h.Grid.SetTile(new Pos(4, y), Tile.Wall);
                    break;
                case "doorBehindPillars":
                    for (int x = 2; x <= 4; x++) h.Grid.SetTile(new Pos(x, 20), Tile.Wall);
                    break;
                case "twoDoors":
                    h.Grid.SetTile(new Pos(1, 21), Tile.SecretDoor);
                    break;
            }

            List<string> problems = Check(h);

            Assert.IsTrue(Has(problems, expected), string.Join(" | ", problems));
        }
    }
}
#endif
