using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Util
{
    public class PosDirTilesTests
    {
        [Test]
        public void IC01_DirsFixedOrderAndOffsets()
        {
            CollectionAssert.AreEqual(new[] { Dir.N, Dir.NE, Dir.E, Dir.SE, Dir.S, Dir.SW, Dir.W, Dir.NW }, new List<Dir>(Dirs.All));
            int[] dx = { 0, 1, 1, 1, 0, -1, -1, -1 };
            int[] dy = { -1, -1, 0, 1, 1, 1, 0, -1 };
            for (int i = 0; i < 8; i++)
            {
                Assert.AreEqual(i, (int)Dirs.All[i]);
                Assert.AreEqual(dx[i], Dirs.Dx(Dirs.All[i]), "dx " + Dirs.All[i]);
                Assert.AreEqual(dy[i], Dirs.Dy(Dirs.All[i]), "dy " + Dirs.All[i]);
            }
        }

        [Test]
        public void IC01_PosStepDistancesAndText()
        {
            var p = new Pos(3, 2);
            Assert.AreEqual(new Pos(3, 1), p.Step(Dir.N));
            Assert.AreEqual(new Pos(4, 3), p.Step(Dir.SE));
            Assert.AreEqual(new Pos(2, 2), p.Step(Dir.W));
            Assert.AreEqual(3, Pos.Chebyshev(new Pos(0, 0), new Pos(3, -2)));
            Assert.AreEqual(13, Pos.DistSq(new Pos(0, 0), new Pos(3, -2)));
            Assert.AreEqual("(3,2)", p.ToString());
            Assert.IsTrue(p == new Pos(3, 2));
            Assert.IsTrue(p != new Pos(2, 3));
        }

        [Test]
        public void IC01_PosCompareYXSortsRowsFirst()
        {
            var list = new List<Pos> { new Pos(5, 1), new Pos(0, 2), new Pos(2, 1), new Pos(9, 0) };
            list.Sort(Pos.CompareYX);
            CollectionAssert.AreEqual(new[] { new Pos(9, 0), new Pos(2, 1), new Pos(5, 1), new Pos(0, 2) }, list);
        }

        [Test]
        public void IC01_DirsTryBetweenOnlyAdjacent()
        {
            Assert.IsTrue(Dirs.TryBetween(new Pos(3, 3), new Pos(4, 2), out Dir d));
            Assert.AreEqual(Dir.NE, d);
            Assert.IsTrue(Dirs.TryBetween(new Pos(3, 3), new Pos(2, 3), out d));
            Assert.AreEqual(Dir.W, d);
            Assert.IsFalse(Dirs.TryBetween(new Pos(3, 3), new Pos(3, 3), out _));
            Assert.IsFalse(Dirs.TryBetween(new Pos(3, 3), new Pos(5, 3), out _));
        }

        [Test]
        public void IC01_TilesProperties()
        {
            var floorLike = new[] { Tile.Floor, Tile.ShortGrass, Tile.TallGrass, Tile.Water, Tile.Ash, Tile.Spring, Tile.SpringDry };
            foreach (Tile t in (Tile[])Enum.GetValues(typeof(Tile)))
            {
                Assert.AreEqual(t != Tile.Wall && t != Tile.SecretDoor, Tiles.Passable(t), "Passable " + t);
                Assert.AreEqual(Array.IndexOf(floorLike, t) >= 0, Tiles.IsFloorLike(t), "IsFloorLike " + t);
                Assert.AreEqual(t == Tile.Wall || t == Tile.SecretDoor || t == Tile.TallGrass || t == Tile.Door, Tiles.BlocksSightBase(t), "Sight " + t);
                Assert.AreEqual(t == Tile.Wall || t == Tile.SecretDoor || t == Tile.Door, Tiles.BlocksLineBase(t), "Line " + t);
            }
            Assert.AreEqual(12, Enum.GetValues(typeof(Tile)).Length);
        }

        [TestCase(30, 75, 22)]
        [TestCase(7, 70, 4)]
        [TestCase(0, 50, 0)]
        [TestCase(20, 100, 20)]
        public void IC01_IntMathPct(int v, int pct, int expected)
        {
            Assert.AreEqual(expected, IntMath.Pct(v, pct));
        }

        [Test]
        public void IC01_IntMathFloorDivAndClamp()
        {
            Assert.AreEqual(6, IntMath.FloorDiv(110, 16));
            Assert.AreEqual(16, IntMath.FloorDiv(243750000L, 15000000L));
            Assert.AreEqual(-2, IntMath.FloorDiv(-3, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => IntMath.FloorDiv(1, 0));
            Assert.AreEqual(5, IntMath.Clamp(9, 1, 5));
            Assert.AreEqual(1, IntMath.Clamp(-9, 1, 5));
            Assert.AreEqual(3, IntMath.Clamp(3, 1, 5));
        }
    }
}
