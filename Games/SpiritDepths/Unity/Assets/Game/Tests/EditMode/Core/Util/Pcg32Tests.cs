using System;
using NUnit.Framework;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Tests.Util
{
    public class Pcg32Tests
    {
        /// <summary>
        /// IC-01 contract vector (fixed by P01): the first five NextUInt() of Seeds.Create(1, StreamKind.Progress).
        /// Changing these values changes every seeded result — contract change (INTERFACE_CONTRACTS, 계약 변경 절차 3).
        /// Cross-checked with an independent Python implementation of the IC-01 formulas.
        /// </summary>
        [Test]
        public void IC01_Pcg32Vector()
        {
            Pcg32 g = Seeds.Create(1, StreamKind.Progress);
            Assert.AreEqual(4287295518u, g.NextUInt());
            Assert.AreEqual(2615265064u, g.NextUInt());
            Assert.AreEqual(2056376942u, g.NextUInt());
            Assert.AreEqual(3340756421u, g.NextUInt());
            Assert.AreEqual(198121774u, g.NextUInt());
        }

        /// <summary>O'Neill's pcg32-demo reference: pcg32_srandom_r(42, 54) → 0xa15c02b7 0x7b47f409 0xba1d3330 0x83d2f293 0xbfa4784b 0xcbed606e.</summary>
        [Test]
        public void IC01_Pcg32MatchesReferenceImplementation()
        {
            Pcg32 g = Pcg32.Seed(42, 54);
            uint[] expected = { 0xa15c02b7u, 0x7b47f409u, 0xba1d3330u, 0x83d2f293u, 0xbfa4784bu, 0xcbed606eu };
            foreach (uint e in expected) Assert.AreEqual(e, g.NextUInt());
        }

        [Test]
        public void IC01_SeedsCreateFixedValues()
        {
            Pcg32 p = Seeds.Create(1, StreamKind.Progress);
            Assert.AreEqual(0x3e2bcff10a5dbe3dUL, p.State);
            Assert.AreEqual(0x74698ad6e50a050bUL, p.Inc);

            Pcg32 gen = Seeds.Create(12345, StreamKind.Gen, 3, 2);
            Assert.AreEqual(0x76de02e0fbe40ca9UL, gen.State);
            Assert.AreEqual(2881449743u, gen.NextUInt());
            Assert.AreEqual(3424922374u, gen.NextUInt());
            Assert.AreEqual(3999455202u, gen.NextUInt());

            // Negative a is cast to uint (IC-01 formula).
            Pcg32 cos = Seeds.Create(0xFFFFFFFFu, StreamKind.Cosmetic, -1, 7);
            Assert.AreEqual(2088679724u, cos.NextUInt());
            Assert.AreEqual(110141479u, cos.NextUInt());
            Assert.AreEqual(2330269990u, cos.NextUInt());
        }

        [Test]
        public void IC01_SeedsStreamsDiffer()
        {
            uint a = Seeds.Create(7, StreamKind.Gen, 1, 0).NextUInt();
            Assert.AreNotEqual(a, Seeds.Create(7, StreamKind.Gen, 1, 1).NextUInt());
            Assert.AreNotEqual(a, Seeds.Create(7, StreamKind.Gen, 2, 0).NextUInt());
            Assert.AreNotEqual(a, Seeds.Create(7, StreamKind.Setup).NextUInt());
            Assert.AreNotEqual(a, Seeds.Create(8, StreamKind.Gen, 1, 0).NextUInt());
            Assert.AreEqual(a, Seeds.Create(7, StreamKind.Gen, 1, 0).NextUInt());
        }

        [Test]
        public void IC01_Pcg32RestoreAndClone()
        {
            Pcg32 g = Seeds.Create(99, StreamKind.Progress);
            g.NextUInt();
            Pcg32 restored = new Pcg32(g.State, g.Inc);
            Pcg32 clone = g.Clone();
            uint next = g.NextUInt();
            Assert.AreEqual(next, restored.NextUInt());
            Assert.AreEqual(next, clone.NextUInt());
            Assert.Throws<ArgumentException>(() => new Pcg32(1, 2));
        }

        [Test]
        public void IC01_BelowMatchesDocumentedAlgorithm()
        {
            Pcg32 g = Seeds.Create(1, StreamKind.Progress);
            Pcg32 reference = g.Clone();
            for (int i = 0; i < 200; i++)
            {
                int n = 1 + i * 7919 % 1000003;
                uint threshold = unchecked(0u - (uint)n) % (uint)n;
                uint r;
                do r = reference.NextUInt(); while (r < threshold);
                Assert.AreEqual((int)(r % (uint)n), g.NextBelow(n));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => g.NextBelow(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => g.NextBelow(-5));
        }

        [Test]
        public void IC01_BelowRejectsRawValuesUnderThreshold()
        {
            // State 0 / inc 1 outputs 0 twice (old = 0, then old = 1 → xorshift 0). For n = 3 the threshold is
            // (2^32 − 3) % 3 = 1, so both zeros are rejected and the third output decides.
            var g = new Pcg32(0, 1);
            var reference = new Pcg32(0, 1);
            Assert.AreEqual(0u, reference.NextUInt());
            Assert.AreEqual(0u, reference.NextUInt());
            uint third = reference.NextUInt();
            Assert.AreEqual((int)(third % 3u), g.NextBelow(3));
            Assert.AreEqual(reference.State, g.State);
        }
    }
}
