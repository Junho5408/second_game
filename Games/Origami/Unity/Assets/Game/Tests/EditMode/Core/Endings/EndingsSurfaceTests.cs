using System;
using NUnit.Framework;
using Origami.Core.Endings;
using Origami.Tests.Folding;

namespace Origami.Tests.Endings
{
    // C-335: pins the public surface of Origami.Core.Endings (INTERFACE_CONTRACTS — a change needs a contract change request).
    public class EndingsSurfaceTests
    {
        [Test]
        public void Namespace_ContainsOnlyContractTypes()
        {
            SurfaceAssert.NamespaceHasOnly(typeof(EndingRules).Assembly, "Origami.Core.Endings",
                "EndingCatalog", "EndingDefinition", "EndingIds", "EndingResult", "EndingRules", "RetryKind");
        }

        [Test]
        public void EndingIds_Surface()
        {
            var t = typeof(EndingIds);
            Assert.IsTrue(t.IsSealed && t.IsAbstract, "static");
            SurfaceAssert.Is(t, "const String Debt", "const String FoldedNight", "const String RisingDragon", "const String Dawn");
        }

        [Test]
        public void RetryKind_Values() => SurfaceAssert.EnumIs(typeof(RetryKind), "None=0", "Chapter=1", "LastNight=2");

        [Test]
        public void EndingDefinition_Surface()
        {
            var t = typeof(EndingDefinition);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            SurfaceAssert.Is(t,
                "String Id {get;}", "Int32 Priority {get;}", "String DisplayName {get;}", "String Text {get;}", "RetryKind Retry {get;}");
        }

        [Test]
        public void EndingCatalog_Surface()
        {
            var t = typeof(EndingCatalog);
            Assert.IsTrue(t.IsSealed && t.IsAbstract, "static");
            SurfaceAssert.Is(t,
                "const String EpilogueText",
                "static IReadOnlyList`1 Endings {get;}",
                "static EndingDefinition Find(String)");
        }

        [Test]
        public void EndingResult_Surface()
        {
            var t = typeof(EndingResult);
            Assert.IsTrue(t.IsSealed && !t.IsAbstract);
            Assert.IsTrue(typeof(IEquatable<EndingResult>).IsAssignableFrom(t));
            SurfaceAssert.Is(t,
                "String EndingId {get;}", "Boolean Epilogue {get;}",
                "Boolean Equals(EndingResult)", "Boolean Equals(Object)", "Int32 GetHashCode()");
        }

        [Test]
        public void EndingRules_Surface()
        {
            var t = typeof(EndingRules);
            Assert.IsTrue(t.IsSealed && t.IsAbstract, "static");
            SurfaceAssert.Is(t, "static EndingResult Evaluate(RunEndReason,Int32,Int32,Grade,Int32)");
        }
    }
}
