using System;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Tests.Folding;

namespace Origami.Tests.Catalog
{
    // C-120 + C-320 [T3]: pins the public surface (INTERFACE_CONTRACTS — a change needs a contract change request).
    public class CatalogSurfaceTests
    {
        [Test]
        public void Namespaces_ContainOnlyContractTypes()
        {
            var asm = typeof(Origami.Core.Folding.FoldPlanner).Assembly;
            SurfaceAssert.NamespaceHasOnly(asm, "Origami.Core.Catalog", "BookCatalog", "BookDefinition", "BookIds", "BookLayout", "BookPageKind", "EndingCatalog", "EndingDefinition", "EndingIds", "InteractTargets", "ModelCatalog", "ModelDefinition", "ModelIds");
            // C-320 / CODING_CONVENTION v3: the per-book model files are internal (no public type).
            SurfaceAssert.NamespaceHasOnly(asm, "Origami.Core.Catalog.Books");
        }

        [Test]
        public void BookIds_Surface()
        {
            var t = typeof(BookIds);
            Assert.IsTrue(t.IsSealed && t.IsPublic);
            SurfaceAssert.Is(t,
                "const String B1",
                "const String B2",
                "const String B3",
                "const String B4",
                "const String B5",
                "const String B6",
                "const String Boss",
                "static Boolean IsKnown(String)",
                "static Boolean IsShelfBook(String)",
                "static IReadOnlyList`1 Shelf {get;}");
        }

        [Test]
        public void BookDefinition_Surface()
        {
            var t = typeof(BookDefinition);
            Assert.IsTrue(t.IsSealed && t.IsPublic);
            Assert.AreEqual(0, t.GetConstructors().Length, "no public constructor");
            SurfaceAssert.Is(t,
                "BookPageKind KindOf(Int32)",
                "Boolean Contains(String)",
                "Boolean InitiallyOwned {get;}",
                "Boolean Sellable {get;}",
                "IReadOnlyList`1 Models {get;}",
                "Int32 ClampToSpread(Int32)",
                "Int32 CoverPage(String)",
                "Int32 Order {get;}",
                "Int32 PageCount {get;}",
                "Int32 Price {get;}",
                "Int32 StepAt(Int32)",
                "String ColorHex {get;}",
                "String DisplayName {get;}",
                "String Id {get;}",
                "String MarginBeatId {get;}",
                "String ModelAt(Int32)",
                "String Teaches {get;}",
                "const Int32 ContentsPage",
                "const Int32 SymbolsPage");
        }

        [Test]
        public void BookCatalog_Surface()
        {
            var t = typeof(BookCatalog);
            Assert.IsTrue(t.IsSealed && t.IsAbstract && t.IsPublic, "static class");
            SurfaceAssert.Is(t,
                "static BookDefinition Find(String)",
                "static IReadOnlyList`1 Books {get;}",
                "static IReadOnlyList`1 ModelIdsOf(IEnumerable`1)",
                "static IReadOnlyList`1 PopularBookByDay {get;}",
                "static IReadOnlyList`1 ShelfBooks {get;}",
                "static String BookOf(String)",
                "static String PopularBookId(Int32)");
        }

        [Test]
        public void BookLayout_Surface()
        {
            var t = typeof(BookLayout);
            Assert.IsTrue(t.IsSealed && t.IsPublic);
            SurfaceAssert.Is(t,
                "const Int32 ContentsPage",
                "const Int32 SymbolsPage",
                "static BookPageKind KindOf(Int32)",
                "static Int32 ClampToSpread(Int32)",
                "static Int32 CoverPage(String)",
                "static Int32 PageCount {get;}",
                "static Int32 StepAt(Int32)",
                "static String ModelAt(Int32)");
        }

        [Test]
        public void BookPageKind_Values() => SurfaceAssert.EnumIs(typeof(BookPageKind), "Contents=0", "Symbols=1", "Cover=2", "Step=3", "Complete=4", "Note=5");

        [Test]
        public void EndingCatalog_Surface()
        {
            var t = typeof(EndingCatalog);
            Assert.IsTrue(t.IsSealed && t.IsPublic);
            SurfaceAssert.Is(t,
                "static EndingDefinition Find(String)",
                "static IReadOnlyList`1 Endings {get;}");
        }

        [Test]
        public void EndingDefinition_Surface()
        {
            var t = typeof(EndingDefinition);
            Assert.IsTrue(t.IsSealed && t.IsPublic);
            SurfaceAssert.Is(t,
                "Int32 Priority {get;}",
                "String DisplayName {get;}",
                "String Id {get;}",
                "String Text {get;}");
        }

        [Test]
        public void EndingIds_Surface()
        {
            var t = typeof(EndingIds);
            Assert.IsTrue(t.IsSealed && t.IsPublic);
            SurfaceAssert.Is(t,
                "const String EmptyHanded",
                "const String LocalWorkshop",
                "const String Master",
                "const String TulipGarden",
                "const String Tycoon");
        }

        [Test]
        public void InteractTargets_Surface()
        {
            var t = typeof(InteractTargets);
            Assert.IsTrue(t.IsSealed && t.IsPublic);
            SurfaceAssert.Is(t,
                "const String Bed",
                "const String Bookshelf",
                "const String Counter",
                "const String Table",
                "static Boolean IsValid(String)",
                "static IReadOnlyList`1 All {get;}");
        }

        [Test]
        public void ModelCatalog_Surface()
        {
            var t = typeof(ModelCatalog);
            Assert.IsTrue(t.IsSealed && t.IsPublic);
            SurfaceAssert.Is(t,
                "static IReadOnlyList`1 Models {get;}",
                "static IReadOnlyList`1 PopularByDay {get;}",
                "static Int32 IndexOf(String)",
                "static ModelDefinition Find(String)",
                "static PaperState ReferenceState(String)",
                "static PaperState StateBeforeStep(String,Int32)",
                "static RecognitionCatalog Recognition {get;}",
                "static String PopularModelId(Int32)");
        }

        [Test]
        public void ModelDefinition_Surface()
        {
            var t = typeof(ModelDefinition);
            Assert.IsTrue(t.IsSealed && t.IsPublic);
            SurfaceAssert.Is(t,
                "Boolean InitiallyOwned {get;}",
                "Boolean Sellable {get;}",
                "Double CoverRotationDeg {get;}",
                "IReadOnlyList`1 StepTexts {get;}",
                "IReadOnlyList`1 Steps {get;}",
                "Int32 ActionCount {get;}",
                "Int32 BasePrice {get;}",
                "Int32 Difficulty {get;}",
                "Int32 FoldCount {get;}",
                "Int32 Order {get;}",
                "Int32 PagePrice {get;}",
                "PaperState ReferenceState {get;}",
                "PaperState StateBeforeStep(Int32)",
                "String BookId {get;}",
                "String DisplayName {get;}",
                "String Id {get;}",
                "String Techniques {get;}");
        }

        [Test]
        public void ModelIds_Surface()
        {
            var t = typeof(ModelIds);
            Assert.IsTrue(t.IsSealed && t.IsPublic);
            SurfaceAssert.Is(t,
                "const String Bird",
                "const String Blintz",
                "const String Boat",
                "const String Cat",
                "const String Cicada",
                "const String Crown",
                "const String Cup",
                "const String Dog",
                "const String Dragon",
                "const String Envelope",
                "const String Fish",
                "const String Fox",
                "const String Hat",
                "const String House",
                "const String IceCream",
                "const String Pencil",
                "const String Penguin",
                "const String Plane",
                "const String Rabbit",
                "const String Rocket",
                "const String Sailboat",
                "const String Star",
                "const String Tie",
                "const String Tulip",
                "const String Whale");
        }

    }
}
