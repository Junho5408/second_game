using System;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;

namespace Origami.Tests.Economy
{
    // C-330 [T5] SalesCounts — pieces sold per model (R-020, input of the boss demand list R-025).
    public class SalesCountsTests
    {
        [Test]
        public void Empty_AllZero()
        {
            foreach (var m in ModelCatalog.Models) Assert.AreEqual(0, SalesCounts.Empty.Get(m.Id), m.Id);
            Assert.AreEqual(0, SalesCounts.Empty.Sum);
        }

        [Test]
        public void EveryCatalogueModel_HasItsOwnCounter_AndSumAddsThem()
        {
            var models = ModelCatalog.Models;
            var s = SalesCounts.Empty;
            int sum = 0;
            for (int i = 0; i < models.Count; i++)
            {
                s = s.With(models[i].Id, i + 1);
                sum += i + 1;
            }
            for (int i = 0; i < models.Count; i++) Assert.AreEqual(i + 1, s.Get(models[i].Id), models[i].Id);
            Assert.AreEqual(sum, s.Sum);
        }

        [Test]
        public void Get_UnknownOrNull_IsZero()
        {
            var s = SalesCounts.Empty.With(ModelIds.House, 3);
            Assert.AreEqual(0, s.Get("unicorn"));
            Assert.AreEqual(0, s.Get(null));
            Assert.AreEqual(0, s.Get("House"), "Ordinal");
        }

        [Test]
        public void With_Increment_AreImmutable()
        {
            var a = SalesCounts.Empty.With(ModelIds.Plane, 2);
            var b = a.Increment(ModelIds.Plane).Increment(ModelIds.Tulip);
            Assert.AreEqual(0, SalesCounts.Empty.Get(ModelIds.Plane));
            Assert.AreEqual(2, a.Get(ModelIds.Plane));
            Assert.AreEqual(2, a.Sum);
            Assert.AreEqual(3, b.Get(ModelIds.Plane));
            Assert.AreEqual(1, b.Get(ModelIds.Tulip));
            Assert.AreEqual(4, b.Sum);
            Assert.AreEqual(0, b.With(ModelIds.Plane, 0).Get(ModelIds.Plane));
            Assert.AreEqual(1, b.With(ModelIds.Plane, 0).Sum);
        }

        [Test]
        public void With_InvalidArguments()
        {
            Assert.Throws<ArgumentException>(() => SalesCounts.Empty.With("unicorn", 1));
            Assert.Throws<ArgumentException>(() => SalesCounts.Empty.With(null, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => SalesCounts.Empty.With(ModelIds.Plane, -1));
            Assert.Throws<ArgumentException>(() => SalesCounts.Empty.Increment("unicorn"));
            Assert.Throws<ArgumentException>(() => SalesCounts.Empty.Increment(null));
        }

        [Test]
        public void Equality_IsByValue()
        {
            var a = SalesCounts.Empty.Increment(ModelIds.House);
            var b = SalesCounts.Empty.With(ModelIds.House, 1);
            Assert.AreNotSame(a, b);
            Assert.IsTrue(a.Equals(b));
            Assert.IsTrue(a.Equals((object)b));
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.IsFalse(a.Equals(SalesCounts.Empty));
            Assert.IsFalse(a.Equals(SalesCounts.Empty.With(ModelIds.Plane, 1)), "same sum, other model");
            Assert.IsFalse(a.Equals(null));
            Assert.IsFalse(a.Equals((object)"x"));
            Assert.IsTrue(SalesCounts.Empty.Equals(SalesCounts.Empty.With(ModelIds.Plane, 0)));
        }
    }
}
