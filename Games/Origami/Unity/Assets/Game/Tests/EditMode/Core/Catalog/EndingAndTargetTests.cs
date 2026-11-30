using NUnit.Framework;
using Origami.Core.Catalog;

namespace Origami.Tests.Catalog
{
    // C-320 InteractTargets (R-004, A3-5). The v2 endings (E-01~E-05, R-018 v2) are gone — v3 endings: Endings/EndingCatalogTests (T4).
    public class EndingAndTargetTests
    {
        [Test]
        public void InteractTargets_OrderAndValidation()
        {
            CollectionAssert.AreEqual(new[] { "table", "bookshelf", "counter", "bed" }, InteractTargets.All);
            CollectionAssert.AreEqual(InteractTargets.All,
                new[] { InteractTargets.Table, InteractTargets.Bookshelf, InteractTargets.Counter, InteractTargets.Bed });
            foreach (var t in InteractTargets.All) Assert.IsTrue(InteractTargets.IsValid(t));
            Assert.IsFalse(InteractTargets.IsValid(null));
            Assert.IsFalse(InteractTargets.IsValid(""));
            Assert.IsFalse(InteractTargets.IsValid("Table"));
            Assert.IsFalse(InteractTargets.IsValid("trash"));
        }

        [Test]
        public void C320_Door_IsARuntimeTarget_NotInAll_NotValid()
        {
            Assert.AreEqual("door", InteractTargets.Door);
            CollectionAssert.DoesNotContain(InteractTargets.All, InteractTargets.Door);
            Assert.IsFalse(InteractTargets.IsValid(InteractTargets.Door), "OrigamiGame.Interact(door) = UnknownTarget (R-019)");
            Assert.IsFalse(InteractTargets.IsValid("Door"));
        }
    }
}
