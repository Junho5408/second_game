using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Util
{
    public class RngStreamTests
    {
        private static RngStream Progress(uint seed = 1) => new RngStream(StreamKind.Progress, Seeds.Create(seed, StreamKind.Progress));

        [Test]
        public void IC01_RngStreamUnforcedRolls()
        {
            // Seeds.Create(1, Progress) first outputs → 1 + NextBelow(100) (cross-checked with the Python reference).
            RngStream s = Progress();
            Assert.AreEqual(19, s.D100());
            Assert.AreEqual(65, s.D100());
            Assert.AreEqual(43, s.D100());

            RngStream v = Progress(2);
            for (int i = 0; i < 200; i++)
            {
                int x = v.Variance();
                Assert.IsTrue(x >= 90 && x <= 110, "variance " + x);
                int d = v.D100();
                Assert.IsTrue(d >= 1 && d <= 100, "d100 " + d);
            }
        }

        [Test]
        public void AD17_ForcedD100AndVarianceDoNotAdvancePrng()
        {
            RngStream s = Progress();
            ulong before = s.Core.State;
            s.Force(96, 100);
            Assert.AreEqual(2, s.ForcedRemaining);
            Assert.AreEqual(96, s.D100());
            Assert.AreEqual(100, s.Variance());
            Assert.AreEqual(0, s.ForcedRemaining);
            Assert.AreEqual(before, s.Core.State);
            Assert.AreEqual(19, s.D100()); // back to the PRNG, which was not advanced
        }

        [Test]
        public void AD17_ForcedValuesAreNotUsedByBelowOrPick()
        {
            RngStream s = Progress();
            RngStream reference = Progress();
            s.Force(50);
            Assert.AreEqual(reference.Below(10), s.Below(10));
            Assert.AreEqual(reference.Pick(new List<string> { "a", "b", "c" }), s.Pick(new List<string> { "a", "b", "c" }));
            Assert.AreEqual(1, s.ForcedRemaining);
            Assert.IsTrue(s.Chance(50));
            Assert.AreEqual(0, s.ForcedRemaining);
        }

        [Test]
        public void AD17_ChanceConsumesARollEvenAt100()
        {
            RngStream s = Progress();
            s.Force(100, 100);
            Assert.IsTrue(s.Chance(100));
            Assert.AreEqual(1, s.ForcedRemaining);
            Assert.IsFalse(s.Chance(99));
            ulong before = s.Core.State;
            Assert.IsTrue(s.Chance(100));
            Assert.AreNotEqual(before, s.Core.State);
        }

        [TestCase(0)]
        [TestCase(101)]
        [TestCase(-3)]
        public void AD17_ForcedD100OutOfRangeThrows(int value)
        {
            RngStream s = Progress();
            s.Force(value);
            Assert.Throws<InvalidOperationException>(() => s.D100());
        }

        [TestCase(89)]
        [TestCase(111)]
        [TestCase(50)]
        public void AD17_ForcedVarianceOutOfRangeThrows(int value)
        {
            RngStream s = Progress();
            s.Force(value);
            Assert.Throws<InvalidOperationException>(() => s.Variance());
        }

        [TestCase(StreamKind.Gen)]
        [TestCase(StreamKind.Setup)]
        [TestCase(StreamKind.Cosmetic)]
        public void AD17_ForceOnlyOnProgressStream(StreamKind kind)
        {
            var s = new RngStream(kind, Seeds.Create(1, kind));
            Assert.Throws<InvalidOperationException>(() => s.Force(50));
        }

        [Test]
        public void IC01_ForceAppendsAndClearForced()
        {
            RngStream s = Progress();
            s.Force(10);
            s.Force(20, 30);
            Assert.AreEqual(3, s.ForcedRemaining);
            Assert.AreEqual(10, s.D100());
            s.ClearForced();
            Assert.AreEqual(0, s.ForcedRemaining);
            s.Force(42);
            Assert.AreEqual(42, s.D100());
        }

        [Test]
        public void IC01_PickEmptyListThrows()
        {
            Assert.Throws<ArgumentException>(() => Progress().Pick(new List<int>()));
        }
    }
}
