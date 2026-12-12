#if !UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;

namespace SpiritDepths.Tests.Bot
{
    /// <summary>
    /// SPIRITDEPTHS-051: the shared Sim run set <see cref="SimRunCache{T}"/> — every index played exactly once and stored at its own
    /// index whatever the start order, built once for all readers, and a change to a shared run is caught on the next read (no
    /// hidden cross-test state). dotnet only, like the Sims that use it.
    /// </summary>
    public sealed class SimRunCacheTests
    {
        private sealed class Box
        {
            internal int Value;
            internal readonly List<int> List = new List<int>();
            internal readonly Dictionary<string, int> Counts = new Dictionary<string, int>();
            internal int? Maybe;
        }

        private static Box Make(int i)
        {
            var b = new Box { Value = i, Maybe = i % 2 == 0 ? (int?)null : i };
            b.List.Add(i * 10);
            b.Counts["k"] = i;
            return b;
        }

        [Test]
        public void EveryIndexRunsOnce_StoredAtItsIndex_BuiltOnceForAllReaders()
        {
            int calls = 0;
            var order = new List<int> { 4, 2, 0, 1, 3 };
            var cache = new SimRunCache<Box>("test", 5, i =>
            {
                Interlocked.Increment(ref calls);
                return Make(i);
            }, order);
            Assert.AreEqual(0, calls, "lazy: nothing runs before the first read");
            IReadOnlyList<Box> a = cache.Items;
            IReadOnlyList<Box> b = cache.Items;
            Assert.AreEqual(5, calls);
            Assert.AreEqual(5, a.Count);
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(i, a[i].Value);
                Assert.AreSame(a[i], b[i]);
            }
            Assert.GreaterOrEqual(cache.BuildMilliseconds, 0);
        }

        [Test]
        public void TheListIsReadOnly()
        {
            var cache = new SimRunCache<Box>("test", 3, Make);
            var list = (IList<Box>)cache.Items;
            Assert.IsTrue(list.IsReadOnly);
            Assert.Throws<NotSupportedException>(() => list[0] = Make(9));
        }

        [TestCase("value")]
        [TestCase("list")]
        [TestCase("dictionary")]
        [TestCase("nullable")]
        public void AChangedSharedRunFailsTheNextRead(string what)
        {
            var cache = new SimRunCache<Box>("test", 3, Make);
            Box b = cache.Items[1];
            if (what == "value") b.Value = 7;
            else if (what == "list") b.List.Add(1);
            else if (what == "dictionary") b.Counts["k"] = 99;
            else b.Maybe = null;
            var ex = Assert.Throws<AssertionException>(() => _ = cache.Items);
            StringAssert.Contains("run 1 was changed", ex.Message);
        }

        [Test]
        public void TheOrderMustBeAPermutation()
        {
            var dup = new SimRunCache<Box>("test", 3, Make, new List<int> { 0, 0, 1 });
            Assert.Throws<ArgumentException>(() => _ = dup.Items);
            var shortOrder = new SimRunCache<Box>("test", 3, Make, new List<int> { 0, 1 });
            Assert.Throws<ArgumentException>(() => _ = shortOrder.Items);
        }

        [Test]
        public void ARunThatThrowsIsNamedForEveryReader()
        {
            // Review 051 W-1: one crash fails every reader of the shared set — each sees the cache name, the run index and the cause.
            var cache = new SimRunCache<Box>("crashy", 5, i => i == 3 ? throw new FormatException("bad save") : Make(i));
            for (int reader = 0; reader < 2; reader++)
            {
                Exception e = Assert.Catch<Exception>(() => _ = cache.Items);
                StringAssert.Contains("crashy run 3 threw", e.ToString());
                StringAssert.Contains("bad save", e.ToString());
            }
        }
    }
}
#endif
