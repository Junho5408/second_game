using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Media;

namespace SpiritDepths.Tests.Media
{
    /// <summary>
    /// SPIRITDEPTHS-066 (IC-20a <see cref="Autotile"/>, PRESENTATION P-40 / P-43 / P-44 / P-46, DS-33 piece names): the pure piece choice,
    /// the §1.7 cell hash and the variant shares. The board's use of them (which piece a map cell gets) is the PlayMode tests' (GP/Board).
    /// </summary>
    public class AutotileTests
    {
        // ------------------------------------------------------------------ P-43 walls

        [TestCase(false, false, false, "face_single")]
        [TestCase(false, true, false, "face_right")]   // DS-33: face_right = only the left neighbour is a face (the right end)
        [TestCase(true, false, false, "face_left")]    // face_left = only the right neighbour is a face (the left end)
        [TestCase(true, true, false, "face_mid")]
        [TestCase(true, true, true, "face_mid_alt")]
        [TestCase(false, false, true, "face_single")]  // the 50 % variant exists for the middle face only
        public void P43_FacePieces(bool faceRight, bool faceLeft, bool alt, string expected) =>
            Assert.AreEqual(expected, Autotile.WallPiece(false, faceLeft, faceRight, 0, alt));

        [Test]
        public void P43_AC01_TopPieceNumberIsTheMask()
        {
            for (int mask = 0; mask < 16; mask++)
            {
                Assert.AreEqual("top_" + mask, Autotile.WallPiece(true, false, false, mask, false), "mask " + mask);
                Assert.AreEqual(mask == 0 ? "top_0_alt" : "top_" + mask, Autotile.WallPiece(true, true, true, mask, true), "alt, mask " + mask);
            }
            Assert.AreEqual(1, Autotile.North);
            Assert.AreEqual(2, Autotile.East);
            Assert.AreEqual(4, Autotile.South);
            Assert.AreEqual(8, Autotile.West);
        }

        [TestCase(-1)]
        [TestCase(16)]
        public void P43_TopMaskOutOfRangeThrows(int mask)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Autotile.WallPiece(true, false, false, mask, false));
            Assert.Throws<ArgumentOutOfRangeException>(() => Autotile.ShorePiece(mask));
            Assert.DoesNotThrow(() => Autotile.WallPiece(false, false, false, mask, false), "a face ignores the mask");
        }

        [TestCase(false, false, "eave_single")]
        [TestCase(false, true, "eave_left")]
        [TestCase(true, false, "eave_right")]
        [TestCase(true, true, "eave_mid")]
        public void P43_EavePieces(bool left, bool right, string expected) => Assert.AreEqual(expected, Autotile.EavePiece(left, right));

        [TestCase(true, false, 0, "door_front_closed")]
        [TestCase(true, false, 1, "door_front_half")]
        [TestCase(true, false, 2, "door_front_open")]
        [TestCase(false, true, 0, "door_side_closed")]
        [TestCase(false, true, 1, "door_side_half")]
        [TestCase(false, true, 2, "door_side_open")]
        [TestCase(false, false, 0, "door_front_closed")]   // any other shape → front
        [TestCase(true, true, 2, "door_front_open")]
        public void P43_AC03_DoorPieces(bool leftRight, bool upDown, int state, string expected) =>
            Assert.AreEqual(expected, Autotile.DoorPiece(leftRight, upDown, state));

        [TestCase(-1)]
        [TestCase(3)]
        public void P43_DoorStateOutOfRangeThrows(int state) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => Autotile.DoorPiece(true, false, state));

        [Test]
        public void DS33_EveryPieceNameIsARegionPiece()
        {
            var names = new HashSet<string>(SpriteKeys.TileNames3D);
            for (int m = 0; m < 16; m++)
            {
                Assert.IsTrue(names.Contains(Autotile.WallPiece(true, false, false, m, false)));
                Assert.IsTrue(names.Contains(Autotile.ShorePiece(m)));
            }
            foreach (bool a in new[] { false, true })
            {
                foreach (bool b in new[] { false, true })
                {
                    Assert.IsTrue(names.Contains(Autotile.WallPiece(false, a, b, 0, true)));
                    Assert.IsTrue(names.Contains(Autotile.WallPiece(false, a, b, 0, false)));
                    Assert.IsTrue(names.Contains(Autotile.EavePiece(a, b)));
                    for (int s = 0; s < 3; s++) Assert.IsTrue(names.Contains(Autotile.DoorPiece(a, b, s)));
                }
            }
            Assert.IsTrue(names.Contains(Autotile.WallPiece(true, false, false, 0, true)));
        }

        // ------------------------------------------------------------------ P-44 shores

        [Test]
        public void P44_ShorePieceNumberIsTheLandMask()
        {
            for (int m = 0; m < 16; m++) Assert.AreEqual("shore_" + m, Autotile.ShorePiece(m));
        }

        // ------------------------------------------------------------------ §1.7 hash, P-46 variants

        [Test]
        public void P46_CellHashIsFnv1aOfSeedFloorXy()
        {
            // FNV-1a 32 of the 16 little-endian bytes (computed independently: offset 2166136261, prime 16777619).
            Assert.AreEqual(1768495365u, Autotile.CellHash(0u, 0, 0, 0));
            Assert.AreEqual(716318726u, Autotile.CellHash(1u, 3, 4, 5));
            Assert.AreEqual(2809941677u, Autotile.CellHash(7u, 1, -1, 2));
            Assert.AreEqual(Autotile.CellHash(9u, 2, 5, 6), Autotile.CellHash(9u, 2, 5, 6), "the same cell → the same hash");
            Assert.AreNotEqual(Autotile.CellHash(9u, 2, 5, 6), Autotile.CellHash(9u, 3, 5, 6), "another floor");
            Assert.AreNotEqual(Autotile.CellHash(9u, 2, 5, 6), Autotile.CellHash(10u, 2, 5, 6), "another run");
        }

        [TestCase(1u)]
        [TestCase(77u)]
        [TestCase(123456789u)]
        public void P46_AC01_FloorVariantShares(uint seed)
        {
            // The P-46 AC-01 test map: 40 × 40 floor cells — 40 ± 5 % / 40 ± 5 % / 15 ± 4 %, decorations 5 ± 2 %.
            var n = new int[4];
            for (int y = 0; y < 40; y++)
            {
                for (int x = 0; x < 40; x++) n[Autotile.FloorVariant(Autotile.CellHash(seed, 3, x, y))]++;
            }
            const double cells = 1600;
            Assert.That(n[0] / cells, Is.InRange(0.35, 0.45), "variant 0");
            Assert.That(n[1] / cells, Is.InRange(0.35, 0.45), "variant 1");
            Assert.That(n[2] / cells, Is.InRange(0.11, 0.19), "variant 2");
            Assert.That(n[3] / cells, Is.InRange(0.03, 0.07), "decorations");
        }

        [Test]
        public void P46_FloorVariantBoundaries()
        {
            // Every hash maps to 0..3, and all four occur.
            var seen = new HashSet<int>();
            for (uint h = 0; h < 5000; h++)
            {
                int v = Autotile.FloorVariant(h * 2654435761u);
                Assert.That(v, Is.InRange(0, 3));
                seen.Add(v);
                Assert.That(Autotile.FloorDecoration(h), Is.InRange(0, Autotile.FloorDecorations - 1));
                Assert.That(Autotile.WallDecoration(h), Is.InRange(-1, Autotile.WallDecorations - 1));
            }
            Assert.AreEqual(4, seen.Count);
        }

        [TestCase(1u)]
        [TestCase(99u)]
        public void P46_AC04_GrassVariantsHalfEach(uint seed)
        {
            int one = 0;
            for (int y = 0; y < 40; y++)
            {
                for (int x = 0; x < 40; x++)
                {
                    uint h = Autotile.CellHash(seed, 2, x, y);
                    Assert.AreEqual(Autotile.Alt(h) ? 1 : 0, Autotile.GrassVariant(h));
                    one += Autotile.GrassVariant(h);
                }
            }
            Assert.That(one / 1600.0, Is.InRange(0.45, 0.55));
        }

        [Test]
        public void P46_WallDecorationShare()
        {
            int decorated = 0;
            var kinds = new int[2];
            for (int y = 0; y < 40; y++)
            {
                for (int x = 0; x < 40; x++)
                {
                    int d = Autotile.WallDecoration(Autotile.CellHash(5u, 7, x, y));
                    if (d < 0) continue;
                    decorated++;
                    kinds[d]++;
                }
            }
            Assert.That(decorated / 1600.0, Is.InRange(0.05, 0.11), "8 % of the faces");
            Assert.Greater(kinds[0], 0);
            Assert.Greater(kinds[1], 0);
        }

        // ------------------------------------------------------------------ P-40 baked grid

        private const uint Light = 0x9A9080FFu, Mid = 0x7A7060FFu, Dark = 0x302820FFu;

        /// <summary>A 4×4 picture of <see cref="Light"/> with one inner <see cref="Dark"/> pixel; the right column / bottom row painted
        /// <paramref name="right"/> / <paramref name="bottom"/> when given.</summary>
        private static uint[] Tile(uint? right, uint? bottom)
        {
            var px = new uint[16];
            for (int i = 0; i < 16; i++) px[i] = Light;
            px[5] = Dark;
            for (int y = 0; y < 4; y++)
            {
                if (right.HasValue) px[y * 4 + 3] = right.Value;
            }
            for (int x = 0; x < 4; x++)
            {
                if (bottom.HasValue) px[12 + x] = bottom.Value;
            }
            return px;
        }

        [Test]
        public void P40_BakedEdgeIsTheDarkestUniformLine()
        {
            Assert.IsTrue(Autotile.HasBakedEdge(Tile(Dark, Dark), 4, 4, true));
            Assert.IsTrue(Autotile.HasBakedEdge(Tile(Dark, Dark), 4, 4, false));
            Assert.IsFalse(Autotile.HasBakedEdge(Tile(null, null), 4, 4, true), "a plain picture");
            Assert.IsFalse(Autotile.HasBakedEdge(Tile(Mid, null), 4, 4, true), "uniform but not the darkest colour");
            uint[] broken = Tile(Dark, null);
            broken[7] = Light;   // one pixel of the column differs
            Assert.IsFalse(Autotile.HasBakedEdge(broken, 4, 4, true), "not one colour");
            Assert.IsFalse(Autotile.HasBakedEdge(Tile(0u, null), 4, 4, true), "transparent is no line");
            Assert.IsFalse(Autotile.HasBakedEdge(null, 4, 4, true));
        }

        [Test]
        public void P40_WithoutBakedEdgesCopiesTheNeighbourLine()
        {
            uint[] fixedPx = Autotile.WithoutBakedEdges(Tile(Dark, Dark), 4, 4);
            Assert.IsFalse(Autotile.HasBakedEdge(fixedPx, 4, 4, true));
            Assert.IsFalse(Autotile.HasBakedEdge(fixedPx, 4, 4, false));
            for (int y = 0; y < 3; y++) Assert.AreEqual(fixedPx[y * 4 + 2], fixedPx[y * 4 + 3], "row " + y);
            for (int x = 0; x < 4; x++) Assert.AreEqual(fixedPx[8 + x], fixedPx[12 + x], "column " + x);
            uint[] plain = Tile(Mid, null);
            CollectionAssert.AreEqual(plain, Autotile.WithoutBakedEdges(plain, 4, 4), "nothing baked → the same pixels");
            Assert.AreNotSame(plain, Autotile.WithoutBakedEdges(plain, 4, 4), "always a copy");
            Assert.IsNull(Autotile.WithoutBakedEdges(null, 4, 4));
        }
    }
}
