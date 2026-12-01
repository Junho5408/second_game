using System;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Content
{
    public class ElementChartTests
    {
        /// <summary>
        /// F-004 AC-13: the 25 cells follow the ring (fixture ring = elements.json ring water → fire → ice → earth → electric):
        /// water→fire, fire→ice, ice→earth, earth→electric, electric→water are 150, the 5 reverse pairs 67, the other 15 cells 100.
        /// Plus the plain row (R-007 table): plain attack is 100 against every element.
        /// </summary>
        [Test]
        public void F004_AC13_ElementChartRing()
        {
            ElementChart chart = FixtureSource.ValidDb().Elements;
            CollectionAssert.AreEqual(new[] { "water", "fire", "ice", "earth", "electric" }, chart.Ring);
            string[] e = { "water", "fire", "ice", "earth", "electric" };
            int[,] expected =
            {
                // defend: water fire ice earth electric   (R-007 table, attack rows)
                { 100, 150, 100, 100, 67 },  // water
                { 67, 100, 150, 100, 100 },  // fire
                { 100, 67, 100, 150, 100 },  // ice
                { 100, 100, 67, 100, 150 },  // earth
                { 150, 100, 100, 67, 100 },  // electric
            };
            int strong = 0, weak = 0, normal = 0;
            for (int a = 0; a < 5; a++)
            {
                for (int d = 0; d < 5; d++)
                {
                    int m = chart.Multiplier(e[a], e[d]);
                    Assert.AreEqual(expected[a, d], m, e[a] + " → " + e[d]);
                    if (m == 150) strong++;
                    else if (m == 67) weak++;
                    else normal++;
                }
                Assert.AreEqual(100, chart.Multiplier("plain", e[a]), "plain → " + e[a]);
            }
            Assert.AreEqual(5, strong);
            Assert.AreEqual(5, weak);
            Assert.AreEqual(15, normal);
        }

        [Test]
        public void IC03_ElementChartRejectsUnknownElements()
        {
            ElementChart chart = FixtureSource.ValidDb().Elements;
            Assert.Throws<ArgumentException>(() => chart.Multiplier("wind", "water"));
            Assert.Throws<ArgumentException>(() => chart.Multiplier("water", "wind"));
            Assert.Throws<ArgumentException>(() => chart.Multiplier(null, "water"));
            // Review L-03: plain does not hide an unknown other side.
            Assert.Throws<ArgumentException>(() => chart.Multiplier("wind", "plain"));
            Assert.Throws<ArgumentException>(() => chart.Multiplier("plain", "wind"));
            Assert.Throws<ArgumentException>(() => chart.Multiplier(null, "plain"));
            Assert.Throws<ArgumentException>(() => chart.Multiplier("plain", null));
            Assert.AreEqual(100, chart.Multiplier("plain", "plain"));
            Assert.AreEqual(100, chart.Multiplier("fire", "plain"));
        }
    }
}
