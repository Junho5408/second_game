using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Map
{
    public class StraightLineTests
    {
        private static void AreCells(IReadOnlyList<Pos> actual, params int[] xy)
        {
            Assert.AreEqual(xy.Length / 2, actual.Count, "cell count");
            for (int i = 0; i < actual.Count; i++) Assert.AreEqual(new Pos(xy[2 * i], xy[2 * i + 1]), actual[i], "cell k=" + (i + 1));
        }

        [Test]
        public void F005_AC17_OffAxisBeamCells_Part()
        {
            // F-005 AC-17 line part only: (1,1) → target (4,2), bolt_line length 6:
            // (2,1)·(3,2)·(4,2)·(5,2)·(6,3)·(7,3). Hit judgement and NoTarget rejection are P05 (Rules/Combat).
            AreCells(StraightLine.Cells(new Pos(1, 1), new Pos(4, 2), 6), 2, 1, 3, 2, 4, 2, 5, 2, 6, 3, 7, 3);
        }

        [Test]
        public void CommonRule_LineRoundsHalfAwayFromZero()
        {
            // dx=2, dy=1: k=1 → 1/2 rounds to 1.
            AreCells(StraightLine.Cells(new Pos(0, 0), new Pos(2, 1), 2), 1, 1, 2, 1);
            // Negative: dy=−1 → −1/2 rounds to −1 (away from zero).
            AreCells(StraightLine.Cells(new Pos(5, 5), new Pos(3, 4), 2), 4, 4, 3, 4);
        }

        [Test]
        public void CommonRule_LineMajorAxisIsYWhenSteeper()
        {
            // |dy| > |dx|: y is the major axis; x = round(k × 1/3).
            AreCells(StraightLine.Cells(new Pos(0, 0), new Pos(1, 3), 4), 0, 1, 1, 2, 1, 3, 1, 4);
            // Going north (negative major).
            AreCells(StraightLine.Cells(new Pos(4, 6), new Pos(4, 3), 3), 4, 5, 4, 4, 4, 3);
        }

        [Test]
        public void CommonRule_LineDiagonalTieUsesX()
        {
            AreCells(StraightLine.Cells(new Pos(2, 2), new Pos(4, 0), 3), 3, 1, 4, 0, 5, -1);
        }

        [Test]
        public void CommonRule_LineDistanceOfCellKIsK()
        {
            IReadOnlyList<Pos> cells = StraightLine.Cells(new Pos(3, 3), new Pos(8, 5), 7);
            for (int k = 1; k <= cells.Count; k++) Assert.AreEqual(k, Pos.Chebyshev(new Pos(3, 3), cells[k - 1]));
        }

        [Test]
        public void IC06_LineToOwnCellIsEmpty()
        {
            Assert.AreEqual(0, StraightLine.Cells(new Pos(1, 1), new Pos(1, 1), 5).Count);
            Assert.AreEqual(0, StraightLine.Cells(new Pos(1, 1), new Pos(3, 1), 0).Count);
        }
    }
}
