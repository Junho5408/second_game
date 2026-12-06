using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Gen;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Gen
{
    /// <summary>
    /// Review R2: FloorConstraints must be able to fail. A hand-built valid floor (HandFloor) gets exactly one R-020 violation
    /// per case; the Core checker must name it, and — where it covers the rule — the independent test checker
    /// (GenChecks.R020) must flag it too, so the two checkers cross-check each other.
    /// </summary>
    public class FloorConstraintsTests
    {
        [Test]
        public void R020_HandBuiltFloorPassesBothCheckers()
        {
            CollectionAssert.IsEmpty(HandFloor.Valid().Check());
            CollectionAssert.IsEmpty(HandFloor.Valid().Independent());
            CollectionAssert.IsEmpty(HandFloor.Valid().WithSecret().Check());
            CollectionAssert.IsEmpty(HandFloor.Valid().WithSecret().Independent());
        }

        [TestCase("border", "map border is not wall", false)]
        [TestCase("unreachable", "is not reachable from the entrance", true)]
        [TestCase("noLoop", "room graph has no loop", true)]
        [TestCase("entranceSpecial", "joins the entrance and a special room", true)]
        [TestCase("entranceSpecialDiagonal", "joins the entrance and a special room", true)]
        [TestCase("cornerDoors", "joins the entrance and a special room", true)]
        [TestCase("trapNearDoor", "of the door", true)]
        [TestCase("trapNearStairs", "of the stairs", true)]
        [TestCase("trapOnWall", "trap on Wall", true)]
        [TestCase("trapCount", "traps 1 != 2", false)]
        [TestCase("itemOnTrap", "item on a trap", true)]
        [TestCase("itemOnStairs", "item on StairsDown", true)]
        [TestCase("twoItemsOneCell", "more than one item", true)]
        [TestCase("randomItems", "random items 2", false)]
        [TestCase("noFruit", "floor fruits 0", false)]
        [TestCase("corridorGrass", "corridor cell", false)]
        [TestCase("ringGap", "ring cell", false)]
        [TestCase("roomCount", "normal rooms 4 != 5", false)]
        [TestCase("arrivalOutside", "not the up stairs inside the entrance room", false)]
        [TestCase("secretTwoDoors", "secret room has 2 secret doors", true)]
        [TestCase("secretOpen", "secret room has 0 secret doors", true)]
        [TestCase("guaranteeInSecret", "in the secret room", true)]
        [TestCase("lampInSecret", "in the secret room", true)]
        public void R020_EachViolationIsReported(string which, string message, bool independentCovers)
        {
            HandFloor h = HandFloor.Valid();
            Break(h, which);

            List<string> errors = h.Check();

            Assert.IsTrue(errors.Exists(e => e.Contains(message)), which + " → expected '" + message + "', got: " + string.Join(" | ", errors));
            if (independentCovers) CollectionAssert.IsNotEmpty(h.Independent(), which + ": the independent checker must agree");
        }

        private static void Break(HandFloor h, string which)
        {
            switch (which)
            {
                case "border": h.Grid.SetTile(new Pos(0, 10), Tile.Floor); break;
                case "unreachable": h.Grid.SetTile(new Pos(38, 27), Tile.Floor); break;
                case "noLoop": h.Grid.SetTile(new Pos(24, 8), Tile.Wall); break; // cut the N3–S corridor: the only cycle
                case "entranceSpecial":
                case "entranceSpecialDiagonal":
                    // a corridor from the entrance's bottom wall to the special room's bottom wall; the diagonal case leaves
                    // the cell right under the door rock, so the corridor touches the door only diagonally (R-003 diagonals)
                    h.Grid.SetTile(new Pos(4, 6), Tile.Door);
                    if (which == "entranceSpecial") h.Grid.SetTile(new Pos(4, 7), Tile.Floor);
                    for (int y = 7; y <= 17; y++) h.Grid.SetTile(new Pos(5, y), Tile.Floor);
                    for (int x = 5; x <= 24; x++) h.Grid.SetTile(new Pos(x, 17), Tile.Floor);
                    h.Grid.SetTile(new Pos(24, 16), Tile.Door);
                    break;
                case "cornerDoors":
                    // entrance → corridor → N4's bottom-right corner door (12,16) ⟋ N4's right-wall door (13,15) → corridor → S:
                    // the two doors touch diagonally, so the walk never enters N4 — one corridor joins E and S
                    h.Grid.SetTile(new Pos(4, 6), Tile.Door);
                    for (int y = 7; y <= 17; y++) h.Grid.SetTile(new Pos(5, y), Tile.Floor);
                    for (int x = 5; x <= 12; x++) h.Grid.SetTile(new Pos(x, 17), Tile.Floor);
                    h.Grid.SetTile(new Pos(12, 16), Tile.Door);
                    h.Grid.SetTile(new Pos(13, 15), Tile.Door);
                    for (int x = 14; x <= 21; x++) h.Grid.SetTile(new Pos(x, 15), Tile.Floor);
                    h.Grid.SetTile(new Pos(22, 15), Tile.Door);
                    break;
                case "trapNearDoor": h.Traps[1] = new TrapState(new Pos(31, 13), "trap_bog", false); break;   // door (29,13), distance 2
                case "trapNearStairs": h.Traps[1] = new TrapState(new Pos(35, 2), "trap_bog", false); break;  // stairs (35,4), distance 2
                case "trapOnWall": h.Traps[1] = new TrapState(new Pos(7, 5), "trap_bog", false); break;
                case "trapCount": h.Traps.RemoveAt(1); break;
                case "itemOnTrap": h.Items[0] = new ItemPlacement(new Pos(34, 15), "dew_heal", PlacementSource.Random); break;
                case "itemOnStairs": h.Items[0] = new ItemPlacement(new Pos(35, 4), "dew_heal", PlacementSource.Random); break;
                case "twoItemsOneCell": h.Item(9, 12, "charm_lure", PlacementSource.Special); break;
                case "randomItems": h.Items.RemoveAt(0); break;
                case "noFruit": h.Items.RemoveAt(3); break;
                case "corridorGrass": h.Grid.SetTile(new Pos(7, 3), Tile.TallGrass); break;
                case "ringGap": h.Grid.SetTile(new Pos(8, 4), Tile.Floor); break;
                case "roomCount": h.Rooms.RemoveAt(6); break; // N5 is no longer a room (its cells become "corridor")
                case "arrivalOutside": h.Arrival = new Pos(10, 3); break;
                case "secretTwoDoors": h.WithSecret().Grid.SetTile(new Pos(1, 21), Tile.SecretDoor); break;
                case "secretOpen": h.WithSecret().Grid.SetTile(new Pos(3, 19), Tile.Door); break;
                case "guaranteeInSecret": h.WithSecret().Item(3, 21, "dew_sturdy", PlacementSource.Guarantee); break;
                case "lampInSecret": h.WithSecret().Item(3, 22, "revival_lamp", PlacementSource.Lamp); break;
                default: Assert.Fail("unknown case " + which); break;
            }
        }

        /// <summary>Wild walking distance ≥ minWildWalk (8): a wild 7 steps from the arrival fails, 8 steps passes.</summary>
        [Test]
        public void R020_WildWalkBoundaryIsEight()
        {
            HandFloor h = HandFloor.Valid();
            Pos seven = CellAtWalk(h, 7);
            Pos eight = CellAtWalk(h, 8);

            h.Wilds[0] = seven;
            List<string> near = h.Check();
            Assert.IsTrue(near.Exists(e => e.Contains("steps from the entrance")), string.Join(" | ", near));
            CollectionAssert.IsNotEmpty(h.Independent());

            h.Wilds[0] = eight;
            CollectionAssert.IsEmpty(h.Check());
            CollectionAssert.IsEmpty(h.Independent());
        }

        /// <summary>Entrance → stairs walk ≥ minStairsWalk: with the limit at the floor's own distance it passes, one more fails.</summary>
        [Test]
        public void R020_StairsWalkBoundary()
        {
            HandFloor h = HandFloor.Valid();
            int walk = h.WalkFromArrival(h.Stairs);
            Assert.IsTrue(walk >= 20, "precondition: the hand floor itself is valid (" + walk + ")");

            ContentDb exact = GenFixtures.DbWith("rooms", "layout.minStairsWalk", walk.ToString(System.Globalization.CultureInfo.InvariantCulture));
            ContentDb more = GenFixtures.DbWith("rooms", "layout.minStairsWalk", (walk + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));

            CollectionAssert.IsEmpty(h.Check(exact));
            CollectionAssert.IsEmpty(h.Independent(exact));
            List<string> errors = h.Check(more);
            Assert.IsTrue(errors.Exists(e => e.Contains("stairs walk")), string.Join(" | ", errors));
            CollectionAssert.IsNotEmpty(h.Independent(more));
        }

        private static Pos CellAtWalk(HandFloor h, int steps)
        {
            for (int y = 0; y < h.Grid.Height; y++)
            {
                for (int x = 0; x < h.Grid.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (h.Grid[p] == Tile.Floor && GenFixtures.RoomAtList(h.Rooms, p) != null && h.WalkFromArrival(p) == steps) return p;
                }
            }
            Assert.Fail("no room cell at walk " + steps);
            return default(Pos);
        }

        [Test]
        public void R020_BossFloorMustMatchItsMap()
        {
            PreviewFloor boss = GenPreview.Generate(GenFixtures.Db, GenFixtures.GenRules(), 1, "sparknut", 5)[4];
            World w = GenFixtures.BlankWorld(1, "sparknut");
            CollectionAssert.IsEmpty(FloorConstraints.Check(w, boss.Floor));

            boss.Floor.Grid.SetTile(new Pos(10, 10), Tile.Wall);

            IReadOnlyList<string> errors = FloorConstraints.Check(w, boss.Floor);
            Assert.AreEqual(1, errors.Count, string.Join(" | ", errors));
            StringAssert.Contains("boss map tile", errors[0]);
        }

        [Test]
        public void R020_TestRoomsAreNotGeneratedFloors()
        {
            World w = GenFixtures.BlankWorld(1, "sparknut");
            var f = new FloorState(1, "moss", FloorKind.Normal, new TileGrid(5, 5, Tile.Floor)) { IsTestRoom = true };
            IReadOnlyList<string> errors = FloorConstraints.Check(w, f);
            Assert.AreEqual(1, errors.Count);
        }
    }
}
