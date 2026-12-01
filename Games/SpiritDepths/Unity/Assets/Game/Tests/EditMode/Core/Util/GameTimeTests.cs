using System;
using NUnit.Framework;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Util
{
    public class GameTimeTests
    {
        [Test]
        public void IC01_GameTimeQuartersAndTurns()
        {
            Assert.AreEqual(150, GameTime.FromDouble(37.5).Quarters);
            Assert.AreEqual(8, GameTime.FromTurns(2).Quarters);
            Assert.AreEqual(0, GameTime.Zero.Quarters);
            Assert.AreEqual(4, GameTime.QuartersPerTurn);
            Assert.AreEqual(37.5, new GameTime(150).AsDouble);
        }

        [TestCase(150, "37.5")]
        [TestCase(8, "2")]
        [TestCase(1, "0.25")]
        [TestCase(3, "0.75")]
        [TestCase(0, "0")]
        [TestCase(-1, "-0.25")]
        [TestCase(-6, "-1.5")]
        public void IC01_GameTimeToString(int quarters, string expected)
        {
            Assert.AreEqual(expected, new GameTime(quarters).ToString());
        }

        [Test]
        public void IC01_GameTimeToStringIsCultureFree()
        {
            var saved = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                var comma = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
                comma.NumberFormat.NumberDecimalSeparator = ",";
                System.Globalization.CultureInfo.CurrentCulture = comma;
                Assert.AreEqual("37.5", new GameTime(150).ToString());
                Assert.AreEqual(150, GameTime.FromDouble(37.5).Quarters);
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = saved;
            }
        }

        [TestCase(0.1)]
        [TestCase(1.3)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void IC01_GameTimeFromDoubleRejectsNonQuarter(double turns)
        {
            Assert.Throws<ArgumentException>(() => GameTime.FromDouble(turns));
        }

        [Test]
        public void IC01_GameTimeArithmeticAndComparison()
        {
            GameTime a = GameTime.FromDouble(1.25);
            GameTime b = GameTime.FromDouble(0.5);
            Assert.AreEqual(GameTime.FromDouble(1.75), a + b);
            Assert.AreEqual(GameTime.FromDouble(0.75), a - b);
            Assert.IsTrue(b < a);
            Assert.IsTrue(a > b);
            Assert.IsTrue(a >= GameTime.FromDouble(1.25));
            Assert.IsTrue(b <= a);
            Assert.IsTrue(a != b);
            Assert.IsTrue(a == new GameTime(5));
            Assert.IsTrue(a.Equals((object)new GameTime(5)));
            Assert.AreEqual(new GameTime(5).GetHashCode(), a.GetHashCode());
            Assert.Less(b.CompareTo(a), 0);
            Assert.AreEqual(0, a.CompareTo(new GameTime(5)));
        }

        [TestCase(8, true, 2, 8)]
        [TestCase(9, false, 2, 12)]
        [TestCase(11, false, 2, 12)]
        [TestCase(0, true, 0, 0)]
        [TestCase(-1, false, -1, 0)]
        [TestCase(-5, false, -2, -4)]
        public void IC01_GameTimeWholeFloorCeil(int quarters, bool whole, int floorTurns, int ceilQuarters)
        {
            var t = new GameTime(quarters);
            Assert.AreEqual(whole, t.IsWhole);
            Assert.AreEqual(floorTurns, t.FloorTurns);
            Assert.AreEqual(ceilQuarters, t.CeilWhole().Quarters);
        }
    }
}
