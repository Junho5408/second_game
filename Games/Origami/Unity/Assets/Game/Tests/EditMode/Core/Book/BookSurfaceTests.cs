using System.Collections.Generic;
using NUnit.Framework;
using Origami.Core.Book;
using Origami.Tests.Folding;
using Origami.Tests.Game;

namespace Origami.Tests.Book
{
    // C-321 (v3; the v2 members are [shim T5→T11], ARCHITECTURE §15.6): pins the public surface of Origami.Core.Book.
    public class BookSurfaceTests
    {
        [Test]
        public void Namespace_ContainsOnlyContractTypes()
        {
            SurfaceAssert.NamespaceHasOnly(typeof(BookPages).Assembly, "Origami.Core.Book",
                "BookContents", "BookPage", "BookPages", "ContentsEntry", "CoverInfo", "StepDiagram");
        }

        [Test]
        public void BookPages_Surface()
        {
            var t = typeof(BookPages);
            Assert.IsTrue(t.IsAbstract && t.IsSealed, "static class");
            SurfaceAssert.Is(t, "static BookPage Get(Int32,IEnumerable`1)", "static BookPage Get(String,Int32,IEnumerable`1)");
            ShimAssert.IsShim(t, "Get", typeof(int), typeof(IEnumerable<string>));
            ShimAssert.IsNotShim(t, "Get", typeof(string), typeof(int), typeof(IEnumerable<string>));
        }

        [Test]
        public void BookPage_Surface()
        {
            var t = typeof(BookPage);
            Assert.IsTrue(t.IsSealed);
            SurfaceAssert.Is(t,
                "Int32 Index {get;}", "BookPageKind Kind {get;}", "String ModelId {get;}", "Boolean Sealed {get;}",
                "Int32 StepNumber {get;}", "Int32 StepTotal {get;}", "String StepLabel {get;}", "StepDiagram Diagram {get;}",
                "CoverInfo Cover {get;}", "PaperState CompleteShape {get;}", "IReadOnlyList`1 Contents {get;}",
                "String BookId {get;}", "BookContents Book {get;}", "String NoteBeatId {get;}");
        }

        [Test]
        public void BookContents_Surface()
        {
            var t = typeof(BookContents);
            Assert.IsTrue(t.IsSealed);
            Assert.AreEqual(0, t.GetConstructors().Length, "no public constructor");
            SurfaceAssert.Is(t,
                "String BookId {get;}", "String Name {get;}", "String Teaches {get;}", "Int32 Price {get;}", "Boolean Owned {get;}",
                "Boolean Buyable {get;}", "String MarginBeatId {get;}", "String ColorHex {get;}", "IReadOnlyList`1 Entries {get;}");
        }

        [Test]
        public void StepDiagram_Surface()
        {
            var t = typeof(StepDiagram);
            Assert.IsTrue(t.IsSealed);
            SurfaceAssert.Is(t,
                "FoldStep Step {get;}", "PaperState Before {get;}", "PaperState After {get;}", "Int32 BeforeFolds {get;}",
                "Int32 BeforeCreases {get;}", "Vec2 LineA {get;}", "Vec2 LineB {get;}", "SnapKind Magnet {get;}",
                "IReadOnlyList`1 Anchors {get;}", "String Text {get;}");
        }

        [Test]
        public void CoverInfo_Surface()
        {
            var t = typeof(CoverInfo);
            Assert.IsTrue(t.IsSealed);
            SurfaceAssert.Is(t,
                "String ModelId {get;}", "String Name {get;}", "PaperState Silhouette {get;}", "Double RotationDeg {get;}",
                "Int32 Difficulty {get;}", "Int32 ActionCount {get;}", "String Techniques {get;}", "Int32 BasePrice {get;}",
                "Int32 PagePrice {get;}", "Boolean Owned {get;}", "Boolean Buyable {get;}");
            ShimAssert.IsShim(t, "PagePrice");
            ShimAssert.IsShim(t, "Owned");
            ShimAssert.IsShim(t, "Buyable");
            ShimAssert.IsNotShim(t, "BasePrice");
        }

        [Test]
        public void ContentsEntry_Surface()
        {
            var t = typeof(ContentsEntry);
            Assert.IsTrue(t.IsSealed);
            SurfaceAssert.Is(t,
                "String ModelId {get;}", "String Name {get;}", "Boolean Owned {get;}", "Int32 PagePrice {get;}", "Int32 CoverPage {get;}",
                "PaperState Silhouette {get;}", "Double RotationDeg {get;}");
            ShimAssert.IsShim(t, "Owned");
            ShimAssert.IsShim(t, "PagePrice");
            ShimAssert.IsNotShim(t, "CoverPage");
        }
    }
}
