using System;
using NUnit.Framework;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Map
{
    public class FovTests
    {
        // Measured 305,385 mutually visible pairs with these seeds; the bound only rules out a degenerate FOV.
        private const int MutualPairsLowerBound = 150000;

        [Test]
        public void F003_AC05_SightRadiusIsCircular()
        {
            // Room(21,21), hero (11,11), radius d² ≤ 72 (R-004).
            TileGrid g = MapGrids.Room(21, 21);
            bool[] vis = MapGrids.Vision(g, new Pos(11, 11));
            Assert.IsTrue(MapGrids.At(g, vis, 19, 11), "(19,11) d²=64");
            Assert.IsTrue(MapGrids.At(g, vis, 17, 17), "(17,17) d²=72");
            Assert.IsTrue(MapGrids.At(g, vis, 18, 15), "(18,15) d²=65");
            Assert.IsFalse(MapGrids.At(g, vis, 20, 11), "(20,11) d²=81");
            Assert.IsFalse(MapGrids.At(g, vis, 18, 16), "(18,16) d²=74");
        }

        [Test]
        public void R004_VisibleCellsNeverExceedRadius()
        {
            TileGrid g = MapGrids.Room(21, 21);
            var origin = new Pos(11, 11);
            bool[] vis = MapGrids.Vision(g, origin);
            int count = 0;
            for (int i = 0; i < vis.Length; i++)
            {
                if (!vis[i]) continue;
                count++;
                Assert.IsTrue(Pos.DistSq(g.PosOf(i), origin) <= 72, g.PosOf(i).ToString());
            }
            // Open room, nothing blocks: every cell with d² ≤ 72 is visible. Count of lattice points with dx²+dy² ≤ 72 = 225.
            Assert.AreEqual(225, count);
        }

        [Test]
        public void R004_ClosedDoorBlocksSightButIsItselfVisible()
        {
            TileGrid g = MapGrids.Parse(
                "#########",
                "#...+...#",
                "#########");
            bool[] vis = MapGrids.Vision(g, new Pos(1, 1));
            Assert.IsTrue(MapGrids.At(g, vis, 3, 1));
            Assert.IsTrue(MapGrids.At(g, vis, 4, 1), "the closed door cell itself is visible");
            Assert.IsFalse(MapGrids.At(g, vis, 5, 1), "behind the closed door");
            Assert.IsFalse(MapGrids.At(g, vis, 7, 1));
        }

        [Test]
        public void R004_OccupiedDoorIsOpenForSight()
        {
            TileGrid g = MapGrids.Parse(
                "#########",
                "#...+...#",
                "#########");
            bool[] vis = MapGrids.Vision(g, new Pos(1, 1), 72, new TerrainBlocker(g, new Pos(4, 1)));
            Assert.IsTrue(MapGrids.At(g, vis, 5, 1));
            Assert.IsTrue(MapGrids.At(g, vis, 7, 1));
        }

        [Test]
        public void R004_TallGrassBlocksSightButIsItselfVisible()
        {
            TileGrid g = MapGrids.Parse(
                "#########",
                "#..\"....#",
                "#########");
            bool[] vis = MapGrids.Vision(g, new Pos(1, 1));
            Assert.IsTrue(MapGrids.At(g, vis, 3, 1), "grass cell itself is visible");
            Assert.IsFalse(MapGrids.At(g, vis, 4, 1), "behind tall grass");
            Assert.IsFalse(MapGrids.At(g, vis, 7, 1));
        }

        [Test]
        public void R004_ShortGrassWaterAndAshDoNotBlock()
        {
            TileGrid g = MapGrids.Parse(
                "#########",
                "#.,~:*o.#",
                "#########");
            bool[] vis = MapGrids.Vision(g, new Pos(1, 1));
            Assert.IsTrue(MapGrids.At(g, vis, 7, 1));
        }

        [Test]
        public void R004_HiddenSecretDoorBlocksSight()
        {
            TileGrid g = MapGrids.Parse(
                "#######",
                "#..S..#",
                "#######");
            bool[] vis = MapGrids.Vision(g, new Pos(1, 1));
            Assert.IsTrue(MapGrids.At(g, vis, 3, 1));
            Assert.IsFalse(MapGrids.At(g, vis, 4, 1));
        }

        [Test]
        public void R004_WallHidesTheCellsBehindIt()
        {
            // A pillar straight east of the origin hides the cell right behind it.
            TileGrid g = MapGrids.Room(9, 3);
            g.SetTile(new Pos(3, 2), Tile.Wall);
            bool[] vis = MapGrids.Vision(g, new Pos(1, 2));
            Assert.IsTrue(MapGrids.At(g, vis, 3, 2), "the wall itself is visible");
            Assert.IsFalse(MapGrids.At(g, vis, 4, 2));
            Assert.IsFalse(MapGrids.At(g, vis, 6, 2));
            Assert.IsTrue(MapGrids.At(g, vis, 4, 1));
        }

        [Test]
        public void R004_RoomWallsAtObliqueAnglesAreVisible()
        {
            // Review R4: "막는 칸 자체는 보임" for blockers off the axes — the room's corner and side walls seen at an angle
            // are revealed even though the symmetric floor test alone would not reveal them.
            TileGrid g = MapGrids.Room(7, 3);
            var origin = new Pos(1, 2);
            bool[] vis = MapGrids.Vision(g, origin);
            Assert.IsTrue(MapGrids.At(g, vis, 8, 0), "far corner (d² = 53)");
            Assert.IsTrue(MapGrids.At(g, vis, 7, 0), "top wall at an angle");
            Assert.IsTrue(MapGrids.At(g, vis, 8, 4), "far bottom corner");
            Assert.IsTrue(MapGrids.At(g, vis, 8, 2), "far side wall straight ahead");
            Assert.IsTrue(MapGrids.At(g, vis, 0, 0), "near corner");
            for (int i = 0; i < vis.Length; i++)
            {
                if (vis[i]) Assert.IsTrue(Pos.DistSq(g.PosOf(i), origin) <= 72, g.PosOf(i).ToString());
            }
        }

        [Test]
        public void R004_GridEdgeIsSafe()
        {
            // No border walls: the scan must stop at the grid edge without throwing.
            var g = new TileGrid(5, 4, Tile.Floor);
            bool[] vis = MapGrids.Vision(g, new Pos(0, 0));
            Assert.IsTrue(MapGrids.At(g, vis, 4, 3));
            Assert.IsTrue(MapGrids.At(g, vis, 0, 0));
        }

        [Test]
        public void IC06_FovValidatesArguments()
        {
            TileGrid g = MapGrids.Room(3, 3);
            Assert.Throws<ArgumentException>(() => Fov.Compute(g, new TerrainBlocker(g), new Pos(1, 1), 72, new bool[3]));
            Assert.Throws<ArgumentOutOfRangeException>(() => Fov.Compute(g, new TerrainBlocker(g), new Pos(9, 9), 72, new bool[25]));
            var vis = new bool[25];
            for (int i = 0; i < vis.Length; i++) vis[i] = true;
            Fov.Compute(g, new TerrainBlocker(g), new Pos(1, 1), 0, vis);
            int count = 0;
            foreach (bool b in vis) count += b ? 1 : 0;
            Assert.AreEqual(1, count, "the buffer is cleared first; radius 0 sees only the origin");
        }

        [Test]
        public void AD14_SightIsSymmetricOn100RandomMaps()
        {
            // 100 random 18×18 maps (walls, tall grass, closed doors, hidden secret doors, open floor), fixed seeds.
            // For every pair of non-blocking cells A, B: A sees B ⇔ B sees A (R-004, AD-14).
            const int size = 18;
            int checkedPairs = 0;
            int mutualPairs = 0;
            for (int map = 0; map < 100; map++)
            {
                Pcg32 rng = Seeds.Create((uint)(1000 + map), StreamKind.Gen);
                var g = new TileGrid(size, size, Tile.Wall);
                for (int y = 1; y < size - 1; y++)
                {
                    for (int x = 1; x < size - 1; x++)
                    {
                        int r = rng.NextBelow(100);
                        Tile t = r < 18 ? Tile.Wall : r < 24 ? Tile.TallGrass : r < 28 ? Tile.Door : r < 30 ? Tile.SecretDoor : r < 34 ? Tile.Water : Tile.Floor;
                        g.SetTile(new Pos(x, y), t);
                    }
                }
                var blocker = new TerrainBlocker(g);
                int n = size * size;
                var vis = new bool[n][];
                for (int i = 0; i < n; i++)
                {
                    Pos p = g.PosOf(i);
                    if (blocker.BlocksSight(p)) continue;
                    vis[i] = MapGrids.Vision(g, p, 72, blocker);
                }
                for (int a = 0; a < n; a++)
                {
                    if (vis[a] == null) continue;
                    for (int b = a + 1; b < n; b++)
                    {
                        if (vis[b] == null) continue;
                        if (vis[a][b] != vis[b][a])
                            Assert.Fail("map " + map + ": " + g.PosOf(a) + " sees " + g.PosOf(b) + " = " + vis[a][b] + " but reverse = " + vis[b][a]);
                        checkedPairs++;
                        if (vis[a][b]) mutualPairs++;
                    }
                }
            }
            Assert.Greater(checkedPairs, 100000);
            // Review W5: a degenerate FOV (nothing visible) is trivially symmetric, so also require many mutually visible pairs.
            TestContext.WriteLine("checked pairs " + checkedPairs + ", mutually visible " + mutualPairs);
            Assert.Greater(mutualPairs, MutualPairsLowerBound);
        }
    }
}
