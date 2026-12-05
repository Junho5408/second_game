using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>
    /// A hand-built floor 2 (40×30) that satisfies every R-020 constraint, for negative FloorConstraints tests (review R2).
    /// Built with the internal state API (AD-21): no generator involved. Interiors (x, y, w, h):
    /// <code>
    /// E  (2,2,4,4) entrance, arrival (3,3)   N1 (9,2,4,4)   N2 (16,2,4,4)   N3 (23,2,4,4)   X (33,2,4,4) exit, stairs (35,4)
    /// N4 (9,12,4,4)                          S (23,12,4,4) special (room_nest)               N5 (30,12,6,4)
    /// </code>
    /// Corridors: E–N1–N2–N3–X along y = 3; N1–N4 (x = 10) and N3–S (x = 24) down; N4–S and S–N5 along y = 13 → one loop
    /// N1–N2–N3–S–N4. Traps (34,15), (35,12) in N5; random items in N4 + the floor fruit; wilds (25,4) and (31,14).
    /// <see cref="WithSecret"/> adds a secret room (2,20,4,4) reached from E's bottom wall by a corridor ending at a secret door (3,19).
    /// </summary>
    internal sealed class HandFloor
    {
        internal const int Number = 2;

        internal readonly TileGrid Grid = new TileGrid(40, 30, Tile.Wall);
        internal readonly List<RoomInfo> Rooms = new List<RoomInfo>();
        internal readonly List<TrapState> Traps = new List<TrapState>();
        internal readonly List<ItemPlacement> Items = new List<ItemPlacement>();
        internal readonly List<Pos> Wilds = new List<Pos>();

        internal Pos Arrival = new Pos(3, 3);
        internal Pos Stairs = new Pos(35, 4);

        internal static HandFloor Valid()
        {
            var h = new HandFloor();
            h.Room(2, 2, 4, 4, "room_empty", RoomRole.Entrance);
            h.Room(33, 2, 4, 4, "room_empty", RoomRole.Exit);
            h.Room(9, 2, 4, 4, "room_empty", RoomRole.Normal);
            h.Room(16, 2, 4, 4, "room_grass", RoomRole.Normal);
            h.Room(23, 2, 4, 4, "room_empty", RoomRole.Normal);
            h.Room(9, 12, 4, 4, "room_empty", RoomRole.Normal);
            h.Room(30, 12, 6, 4, "room_empty", RoomRole.Normal);
            h.Room(23, 12, 4, 4, "room_nest", RoomRole.Special);
            h.HCorridor(3, 6, 8);
            h.HCorridor(3, 13, 15);
            h.HCorridor(3, 20, 22);
            h.HCorridor(3, 27, 32);
            h.VCorridor(10, 6, 11);
            h.HCorridor(13, 13, 22);
            h.VCorridor(24, 6, 11);
            h.HCorridor(13, 27, 29);
            h.Grid.SetTile(h.Arrival, Tile.StairsUp);
            h.Grid.SetTile(h.Stairs, Tile.StairsDown);
            h.Traps.Add(new TrapState(new Pos(34, 15), "trap_spike", true));
            h.Traps.Add(new TrapState(new Pos(35, 12), "trap_bog", false));
            h.Item(9, 12, "dew_heal", PlacementSource.Random);
            h.Item(12, 15, "charm_map", PlacementSource.Random);
            h.Item(9, 15, "small_glow_fruit", PlacementSource.Random);
            h.Item(12, 12, "glow_fruit", PlacementSource.Fruit);
            h.Wilds.Add(new Pos(25, 4));
            h.Wilds.Add(new Pos(31, 14));
            return h;
        }

        internal HandFloor WithSecret()
        {
            Room(2, 20, 4, 4, "room_secret", RoomRole.Secret);
            Grid.SetTile(new Pos(3, 6), Tile.Door);
            for (int y = 7; y <= 18; y++) Grid.SetTile(new Pos(3, y), Tile.Floor);
            Grid.SetTile(new Pos(3, 19), Tile.SecretDoor);
            Item(4, 22, "nimble_knot", PlacementSource.Secret);
            return this;
        }

        internal void Room(int x, int y, int w, int h, string type, RoomRole role)
        {
            for (int yy = y; yy < y + h; yy++)
            {
                for (int xx = x; xx < x + w; xx++) Grid.SetTile(new Pos(xx, yy), Tile.Floor);
            }
            Rooms.Add(new RoomInfo(x, y, w, h, type, role));
        }

        /// <summary>Doors at (doorLeft, y) and (doorRight, y), floor between them.</summary>
        internal void HCorridor(int y, int doorLeft, int doorRight)
        {
            Grid.SetTile(new Pos(doorLeft, y), Tile.Door);
            Grid.SetTile(new Pos(doorRight, y), Tile.Door);
            for (int x = doorLeft + 1; x < doorRight; x++) Grid.SetTile(new Pos(x, y), Tile.Floor);
        }

        /// <summary>Doors at (x, doorTop) and (x, doorBottom), floor between them.</summary>
        internal void VCorridor(int x, int doorTop, int doorBottom)
        {
            Grid.SetTile(new Pos(x, doorTop), Tile.Door);
            Grid.SetTile(new Pos(x, doorBottom), Tile.Door);
            for (int y = doorTop + 1; y < doorBottom; y++) Grid.SetTile(new Pos(x, y), Tile.Floor);
        }

        internal void Item(int x, int y, string itemId, PlacementSource source) => Items.Add(new ItemPlacement(new Pos(x, y), itemId, source));

        internal FloorState Build()
        {
            var f = new FloorState(Number, "moss", FloorKind.Normal, Grid.Clone()) { Arrival = Arrival, StairsDown = Stairs, RespawnEnabled = true };
            foreach (RoomInfo r in Rooms) f.Diagnostics.AddRoom(r);
            foreach (TrapState t in Traps) f.AddTrap(t.Cell, t.TrapId, t.Hidden);
            foreach (ItemPlacement ip in Items)
            {
                f.PutItem(ip.Cell, ip.ItemId, 1);
                f.Diagnostics.AddPlacement(ip);
            }
            return f;
        }

        /// <summary>FloorConstraints on this floor (content: real data, or an edited copy).</summary>
        internal List<string> Check(ContentDb db = null)
        {
            var errors = new List<string>();
            FloorConstraints.CheckNormal(db ?? GenFixtures.Db, Build(), Wilds, errors);
            return errors;
        }

        /// <summary>The independent test-side checker (GenChecks.R020) on this floor.</summary>
        internal List<string> Independent(ContentDb db = null) => GenChecks.R020(Build(), Wilds, (db ?? GenFixtures.Db).Layout);

        /// <summary>Walking distance from the arrival (Core DistanceField, test use only).</summary>
        internal int WalkFromArrival(Pos p) => WalkDistance.Between(Grid, Arrival, p);
    }
}
