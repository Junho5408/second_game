using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Folding;

namespace Origami.Tests.Catalog
{
    // C-320 BookIds / BookDefinition / BookCatalog [T3, ORIGAMI-044] — CONTENT §3.1·§3.2·§5, D-310, D-311, D-314, R-010, R-013, R-015.
    // Only B1 is asserted with page literals; the other books are asserted with the formula (C-320: T6·T7~T9 add models later).
    public class BookCatalogTests
    {
        private static readonly string[] AllBookIds = { "B1", "B2", "B3", "B4", "B5", "B6", "BOSS" };

        // ------------------------------------------------------------------------------------------------ BookIds

        [Test]
        public void BookIds_ConstantsAndShelf()
        {
            Assert.AreEqual("B1", BookIds.B1);
            Assert.AreEqual("B2", BookIds.B2);
            Assert.AreEqual("B3", BookIds.B3);
            Assert.AreEqual("B4", BookIds.B4);
            Assert.AreEqual("B5", BookIds.B5);
            Assert.AreEqual("B6", BookIds.B6);
            Assert.AreEqual("BOSS", BookIds.Boss);
            CollectionAssert.AreEqual(new[] { "B1", "B2", "B3", "B4", "B5", "B6" }, BookIds.Shelf);
            Assert.Throws<NotSupportedException>(() => ((IList<string>)BookIds.Shelf).Add("B7"));
        }

        [TestCase("B1", true, true)]
        [TestCase("B6", true, true)]
        [TestCase("BOSS", false, true)]
        [TestCase(null, false, false)]
        [TestCase("", false, false)]
        [TestCase("B7", false, false)]
        [TestCase("B0", false, false)]
        [TestCase("b1", false, false)]
        [TestCase("boss", false, false)]
        [TestCase(" B1", false, false)]
        public void BookIds_IsShelfBookAndIsKnown(string id, bool shelf, bool known)
        {
            Assert.AreEqual(shelf, BookIds.IsShelfBook(id));
            Assert.AreEqual(known, BookIds.IsKnown(id));
        }

        // ------------------------------------------------------------------------------------------------ book rows (CONTENT §3.1·§3.2, D-310)

        [Test]
        public void Books_MatchContentTable()
        {
            var expected = new[]
            {
                (1, "B1", "첫걸음", 0, true, true, "접었다 펴기, 자국 자석", (string)null),
                (2, "B2", "문방구", 30, false, true, "반 접은 직사각형, 모서리를 가운데 선으로", (string)null),
                (3, "B3", "동물 얼굴", 60, false, true, "삼각형 기본형, 기준 자국", "S4"),
                (4, "B4", "바다", 100, false, true, "위 1겹만 접기, 연 기본형 맛보기", (string)null),
                (5, "B5", "연 접기", 200, false, true, "연 기본형, 기준점에 맞춘 꼭짓점", (string)null),
                (6, "B6", "여름밤", 200, false, true, "방석 기본형, 다이아몬드 기본형, 위 1·2겹", (string)null),
                (7, "BOSS", "마지막 쪽", 0, false, false, "", "S10"),
            };
            Assert.AreEqual(expected.Length, BookCatalog.Books.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                var (order, id, name, price, owned, sellable, teaches, margin) = expected[i];
                var b = BookCatalog.Books[i];
                Assert.AreEqual(order, b.Order, id);
                Assert.AreEqual(id, b.Id);
                Assert.AreEqual(name, b.DisplayName, id);
                Assert.AreEqual(price, b.Price, id);
                Assert.AreEqual(owned, b.InitiallyOwned, id);
                Assert.AreEqual(sellable, b.Sellable, id);
                Assert.AreEqual(teaches, b.Teaches, id);
                Assert.AreEqual(margin, b.MarginBeatId, id);
                Assert.IsFalse(b.DisplayName.Contains("「") || b.DisplayName.Contains("」"), id + ": no 「」 in catalogue strings");
                Assert.AreSame(b, BookCatalog.Find(id), id);
            }
            // CONTENT §3.1: the shelf books cost 590 together (B2..B6).
            Assert.AreEqual(590, BookCatalog.ShelfBooks.Sum(b => b.Price));
        }

        [Test]
        public void Books_ColorsAreDistinctRgbHex()
        {
            var colors = BookCatalog.Books.Select(b => b.ColorHex).ToList();
            foreach (var c in colors)
            {
                Assert.IsNotNull(c);
                Assert.AreEqual(7, c.Length, c);
                Assert.AreEqual('#', c[0], c);
                Assert.IsTrue(c.Skip(1).All(ch => (ch >= '0' && ch <= '9') || (ch >= 'A' && ch <= 'F')), c);
            }
            Assert.AreEqual(colors.Count, colors.Distinct(StringComparer.OrdinalIgnoreCase).Count(), "A3-13: 7 different colours");
        }

        [Test]
        public void ShelfBooks_AreB1ToB6InOrder()
        {
            CollectionAssert.AreEqual(BookIds.Shelf, BookCatalog.ShelfBooks.Select(b => b.Id).ToArray());
            for (int i = 0; i < 6; i++) Assert.AreSame(BookCatalog.Books[i], BookCatalog.ShelfBooks[i]);
            CollectionAssert.AreEqual(AllBookIds, BookCatalog.Books.Select(b => b.Id).ToArray());
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("B7")]
        [TestCase("b1")]
        [TestCase("Boss")]
        [TestCase("plane")]
        public void Find_UnknownIsNull(string id) => Assert.IsNull(BookCatalog.Find(id));

        [Test]
        public void Lists_AreReadOnly()
        {
            Assert.Throws<NotSupportedException>(() => ((IList<BookDefinition>)BookCatalog.Books).Add(null));
            Assert.Throws<NotSupportedException>(() => ((IList<BookDefinition>)BookCatalog.ShelfBooks).Add(null));
            Assert.Throws<NotSupportedException>(() => ((IList<string>)BookCatalog.PopularBookByDay).Add("B1"));
            Assert.Throws<NotSupportedException>(() => ((IList<ModelDefinition>)BookCatalog.Find("B1").Models).Add(null));
            Assert.Throws<NotSupportedException>(() => ((IList<string>)BookCatalog.ModelIdsOf(new[] { "B1" })).Add("x"));
        }

        // ------------------------------------------------------------------------------------------------ T3 book contents (C-320)

        [Test]
        public void T3Contents_B1Complete_V2ModelsInTheirV3Books_OthersEmpty()
        {
            CollectionAssert.AreEqual(new[] { "plane", "house", "envelope", "hat" }, Ids("B1"));
            // CONTENT C-1: dog is in B3 (its last model), tulip and cicada in B6 (tulip before cicada). T7/T9 add the others.
            Assert.AreEqual("dog", Ids("B3").Last());
            CollectionAssert.IsSubsetOf(new[] { "tulip", "cicada" }, Ids("B6"));
            Assert.Less(Array.IndexOf(Ids("B6"), "tulip"), Array.IndexOf(Ids("B6"), "cicada"));
            // No other book holds a v2 model; BOSS holds nothing but (from T6) the dragon (A3-14).
            CollectionAssert.IsSubsetOf(Ids("BOSS"), new[] { "dragon" });
            foreach (var b in BookCatalog.Books)
                foreach (var v2 in new[] { "plane", "house", "dog", "tulip", "cicada" })
                    Assert.AreEqual(b.Id == BookCatalog.BookOf(v2), b.Contains(v2), b.Id + " / " + v2);
        }

        private static string[] Ids(string book) => BookCatalog.Find(book).Models.Select(m => m.Id).ToArray();

        // ------------------------------------------------------------------------------------------------ page layout (R-010, D-310)

        [Test]
        public void PageCount_IsTwoPlusSumOfActionsPlusTwo_ForEveryBook()
        {
            foreach (var b in BookCatalog.Books)
                Assert.AreEqual(2 + b.Models.Sum(m => m.ActionCount + 2), b.PageCount, b.Id);
            Assert.AreEqual(27, BookCatalog.Find("B1").PageCount, "F-007 AC-01");
            Assert.AreEqual(BookDefinition.ContentsPage, 0);
            Assert.AreEqual(BookDefinition.SymbolsPage, 1);
        }

        [Test]
        public void EveryPage_KindModelStepFollowTheLayout_ForEveryBook()
        {
            foreach (var b in BookCatalog.Books)
            {
                Assert.AreEqual(b.Id == "BOSS" ? BookPageKind.Note : BookPageKind.Contents, b.KindOf(0), b.Id);
                Assert.AreEqual(BookPageKind.Symbols, b.KindOf(1), b.Id);
                Assert.IsNull(b.ModelAt(0));
                Assert.IsNull(b.ModelAt(1));
                Assert.AreEqual(0, b.StepAt(0));
                Assert.AreEqual(0, b.StepAt(1));
                int p = 2;
                foreach (var m in b.Models)
                {
                    string what = b.Id + "/" + m.Id;
                    Assert.AreEqual(p, b.CoverPage(m.Id), what);
                    Assert.AreEqual(BookPageKind.Cover, b.KindOf(p), what);
                    Assert.AreEqual(m.Id, b.ModelAt(p), what);
                    Assert.AreEqual(0, b.StepAt(p), what);
                    for (int s = 1; s <= m.ActionCount; s++)
                    {
                        Assert.AreEqual(BookPageKind.Step, b.KindOf(p + s), what + " step " + s);
                        Assert.AreEqual(s, b.StepAt(p + s), what + " step " + s);
                        Assert.AreEqual(m.Id, b.ModelAt(p + s), what + " step " + s);
                    }
                    int complete = p + m.ActionCount + 1;
                    Assert.AreEqual(BookPageKind.Complete, b.KindOf(complete), what);
                    Assert.AreEqual(m.Id, b.ModelAt(complete), what);
                    Assert.AreEqual(0, b.StepAt(complete), what);
                    p = complete + 1;
                }
                Assert.AreEqual(b.PageCount, p, b.Id);
            }
        }

        [Test]
        public void ClampToSpread_FollowsR010_ForEveryBook()
        {
            foreach (var b in BookCatalog.Books)
            {
                int last = b.PageCount - 1;
                int lastSpread = last - last % 2;
                Assert.AreEqual(0, b.ClampToSpread(-1), b.Id);
                Assert.AreEqual(0, b.ClampToSpread(int.MinValue), b.Id);
                Assert.AreEqual(0, b.ClampToSpread(0), b.Id);
                Assert.AreEqual(0, b.ClampToSpread(1), b.Id);
                Assert.AreEqual(lastSpread, b.ClampToSpread(last), b.Id);
                Assert.AreEqual(lastSpread, b.ClampToSpread(99), b.Id);
                Assert.AreEqual(lastSpread, b.ClampToSpread(int.MaxValue), b.Id);
                for (int q = 0; q <= last; q++) Assert.AreEqual(q - q % 2, b.ClampToSpread(q), b.Id + " " + q);
            }
        }

        [Test]
        public void PageArguments_OutOfRangeThrow_ForEveryBook()
        {
            foreach (var b in BookCatalog.Books)
            {
                foreach (int p in new[] { -1, b.PageCount, int.MinValue, int.MaxValue })
                {
                    Assert.Throws<ArgumentOutOfRangeException>(() => b.KindOf(p), b.Id + " " + p);
                    Assert.Throws<ArgumentOutOfRangeException>(() => b.ModelAt(p), b.Id + " " + p);
                    Assert.Throws<ArgumentOutOfRangeException>(() => b.StepAt(p), b.Id + " " + p);
                }
            }
        }

        [Test]
        public void CoverPage_And_Contains_UnknownOrForeignModel()
        {
            var b1 = BookCatalog.Find("B1");
            Assert.IsTrue(b1.Contains("plane"));
            Assert.IsFalse(b1.Contains("tulip"));
            Assert.IsFalse(b1.Contains("Plane"), "Ordinal");
            Assert.IsFalse(b1.Contains(null));
            Assert.IsFalse(b1.Contains(""));
            Assert.Throws<ArgumentException>(() => b1.CoverPage("tulip"));
            Assert.Throws<ArgumentException>(() => b1.CoverPage("unicorn"));
            Assert.Throws<ArgumentException>(() => b1.CoverPage(null));
            Assert.Throws<ArgumentException>(() => BookCatalog.Find("BOSS").CoverPage("plane"));
        }

        // ------------------------------------------------------------------------------------------------ BookOf, ModelIdsOf (R-013, A3-11)

        [Test]
        public void BookOf_IsTheBookThatContainsTheModel()
        {
            Assert.AreEqual("B1", BookCatalog.BookOf("plane"));
            Assert.AreEqual("B1", BookCatalog.BookOf("house"));
            Assert.AreEqual("B1", BookCatalog.BookOf("envelope"));
            Assert.AreEqual("B1", BookCatalog.BookOf("hat"));
            Assert.AreEqual("B3", BookCatalog.BookOf("dog"));
            Assert.AreEqual("B6", BookCatalog.BookOf("tulip"));
            Assert.AreEqual("B6", BookCatalog.BookOf("cicada"));
            Assert.IsNull(BookCatalog.BookOf(null));
            Assert.IsNull(BookCatalog.BookOf(""));
            Assert.IsNull(BookCatalog.BookOf("unicorn"));
            Assert.IsNull(BookCatalog.BookOf("Plane"));
            foreach (var b in BookCatalog.Books)
                foreach (var m in b.Models)
                {
                    Assert.AreEqual(b.Id, BookCatalog.BookOf(m.Id), m.Id);
                    Assert.AreEqual(b.Id, m.BookId, m.Id);
                    Assert.AreEqual(b.Id != "BOSS", m.Sellable, m.Id);
                }
        }

        [Test]
        public void ModelIdsOf_B1_IsTheFourFirstStepsModels()
        {
            CollectionAssert.AreEqual(new[] { "plane", "house", "envelope", "hat" }, BookCatalog.ModelIdsOf(new[] { "B1" }));
        }

        [Test]
        public void ModelIdsOf_IsCatalogueOrder_IgnoringNullUnknownAndDuplicates()
        {
            var expected = Concat("B1", "B3", "B6");
            Assert.IsTrue(expected.Length > 0);
            CollectionAssert.AreEqual(expected, BookCatalog.ModelIdsOf(new[] { "B6", null, "B1", "B7", "", "b3", "B3", "B6", "B1" }));
            CollectionAssert.AreEqual(Concat(AllBookIds), BookCatalog.ModelIdsOf(AllBookIds.Reverse()));
            CollectionAssert.IsEmpty(BookCatalog.ModelIdsOf(new string[0]));
            CollectionAssert.AreEqual(Concat("B2"), BookCatalog.ModelIdsOf(new[] { "B2" }));
            // catalogue order: dog (B3) comes before tulip (B6) — CONTENT §1 (v2 had tulip before dog)
            var v2 = BookCatalog.ModelIdsOf(new[] { "B6", "B3", "B1" });
            Assert.Less(v2.ToList().IndexOf("dog"), v2.ToList().IndexOf("tulip"));
            Assert.Throws<ArgumentNullException>(() => BookCatalog.ModelIdsOf(null));
        }

        private static string[] Concat(params string[] books) =>
            BookCatalog.Books.Where(b => books.Contains(b.Id)).SelectMany(b => b.Models).Select(m => m.Id).ToArray();

        [Test]
        public void ModelOrder_IsCataloguePosition()
        {
            var all = BookCatalog.Books.SelectMany(b => b.Models).ToList();
            for (int i = 0; i < all.Count; i++) Assert.AreEqual(i + 1, all[i].Order, all[i].Id);
            Assert.AreEqual(all.Count, all.Select(m => m.Id).Distinct(StringComparer.Ordinal).Count(), "model IDs are unique");
            // B1 comes first, so its orders are literals (D-311).
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, BookCatalog.Find("B1").Models.Select(m => m.Order).ToArray());
        }

        // ------------------------------------------------------------------------------------------------ popular book (R-015, D-314)

        [Test]
        public void PopularBookByDay_MatchesR015Table()
        {
            var expected = new[] { "B1", "B2", "B1", "B3", "B2", "B4", "B3", "B5", "B4", "B6", "B5", "B6" };
            CollectionAssert.AreEqual(expected, BookCatalog.PopularBookByDay);
            for (int day = 1; day <= 12; day++) Assert.AreEqual(expected[day - 1], BookCatalog.PopularBookId(day), "day " + day);
            Assert.IsNull(BookCatalog.PopularBookId(13), "boss night: no popular book");
            foreach (var id in expected) Assert.IsTrue(BookIds.IsShelfBook(id));
        }

        [TestCase(0)]
        [TestCase(14)]
        [TestCase(-1)]
        [TestCase(int.MinValue)]
        [TestCase(int.MaxValue)]
        public void PopularBookId_OutOfRangeThrows(int day) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => BookCatalog.PopularBookId(day));

        // ------------------------------------------------------------------------------------------------ v3 model instances (D-311, C-1)

        [Test]
        public void V2Models_KeepTheirReferenceSequenceLetterForLetter()
        {
            // CONTENT C-1: plane, house, dog, tulip, cicada are unchanged (names, steps, texts).
            foreach (var id in new[] { "plane", "house", "dog", "tulip", "cicada" })
            {
                var v2 = ModelCatalog.Find(id);
                var v3 = BookCatalog.Find(BookCatalog.BookOf(id)).Models.Single(m => m.Id == id);
                Assert.AreEqual(v2.DisplayName, v3.DisplayName, id);
                Assert.AreEqual(v2.CoverRotationDeg, v3.CoverRotationDeg, id);
                Assert.AreEqual(v2.Steps.Count, v3.Steps.Count, id);
                for (int i = 0; i < v2.Steps.Count; i++)
                {
                    string what = id + " step " + (i + 1);
                    var a = v2.Steps[i];
                    var b = v3.Steps[i];
                    Assert.AreEqual(a.Kind, b.Kind, what);
                    Assert.AreEqual(a.Grab.X, b.Grab.X, 0.0, what);   // bitwise: same expression (D-312 "v2 D-111 그대로")
                    Assert.AreEqual(a.Grab.Y, b.Grab.Y, 0.0, what);
                    Assert.AreEqual(a.Drop.X, b.Drop.X, 0.0, what);
                    Assert.AreEqual(a.Drop.Y, b.Drop.Y, 0.0, what);
                    Assert.AreEqual(a.Mountain, b.Mountain, what);
                    Assert.AreEqual(a.Layers, b.Layers, what);
                }
                CollectionAssert.AreEqual(v2.StepTexts, v3.StepTexts, id);
                Assert.AreEqual(v2.ActionCount, v3.ActionCount, id);
                Assert.AreEqual(v2.FoldCount, v3.FoldCount, id);
                // same reference sequence → the v2 recognition reference matches the v3 reference state exactly
                Assert.AreEqual(1.0, ModelCatalog.Recognition.Score(v3.ReferenceState, id), 1e-9, id);
            }
        }

        [Test]
        public void V2Models_V3Values()
        {
            // CONTENT §1 (base price), §4.4 (book difficulty), D-311 (rotation): (id, name, base, difficulty, actions, folds, rotation)
            var expected = new[]
            {
                ("plane", "종이비행기", 6, 3, 6, 5, 0.0), ("house", "집", 8, 2, 5, 3, 0.0), ("dog", "강아지 얼굴", 18, 3, 6, 4, 0.0),
                ("tulip", "튤립", 36, 3, 5, 5, 45.0), ("cicada", "매미", 52, 4, 10, 8, 45.0),
            };
            foreach (var (id, name, basePrice, diff, actions, folds, rot) in expected)
            {
                var m = BookCatalog.Find(BookCatalog.BookOf(id)).Models.Single(x => x.Id == id);
                Assert.AreEqual(name, m.DisplayName, id);
                Assert.AreEqual(basePrice, m.BasePrice, id);
                Assert.AreEqual(diff, m.Difficulty, id);
                Assert.AreEqual(actions, m.ActionCount, id);
                Assert.AreEqual(folds, m.FoldCount, id);
                Assert.AreEqual(rot, m.CoverRotationDeg, 1e-12, id);
                Assert.IsFalse(string.IsNullOrEmpty(m.Techniques), id);
            }
        }

        [Test]
        public void V3Techniques_AreTheContentOverview()
        {
            // CONTENT §1 "접기 개요" without the designer's "v2 그대로…:" provenance prefix (not player text).
            Assert.AreEqual("가운데 자국 → 위 모서리 둘 → 비스듬한 변 둘 → 반", Model("plane").Techniques);
            Assert.AreEqual("반 → 자국 둘 → 지붕 둘", Model("house").Techniques);
            Assert.AreEqual("삼각형 → 자국 둘 → 귀 둘 → 턱", Model("dog").Techniques);
            Assert.AreEqual("다이아몬드 기본형 → 위 2겹 꽃잎 둘", Model("tulip").Techniques);
            Assert.AreEqual("다이아몬드 → 자국 둘 → 위 2겹 날개 둘 → 머리 → 옆 둘 산접기", Model("cicada").Techniques);
        }

        [Test]
        public void ReferenceState_IsComputedOnceFromTheSteps_AndStateBeforeStepBounds()
        {
            foreach (var m in BookCatalog.Books.SelectMany(b => b.Models))
            {
                var r = m.ReferenceState;
                Assert.IsNotNull(r, m.Id);
                Assert.AreSame(r, m.ReferenceState, m.Id + " cached");
                Assert.AreSame(PaperState.Initial, m.StateBeforeStep(1), m.Id);
                Assert.AreSame(r, m.StateBeforeStep(m.ActionCount + 1), m.Id);
                var s = PaperState.Initial;
                for (int i = 0; i < m.Steps.Count; i++)
                {
                    s = FoldPlanner.Apply(s, m.Steps[i]);
                    Assert.AreEqual(s.Facets.Count, m.StateBeforeStep(i + 2).Facets.Count, m.Id + " step " + (i + 1));
                    Assert.AreEqual(s.Creases.Count, m.StateBeforeStep(i + 2).Creases.Count, m.Id + " step " + (i + 1));
                }
                Assert.Throws<ArgumentOutOfRangeException>(() => m.StateBeforeStep(0), m.Id);
                Assert.Throws<ArgumentOutOfRangeException>(() => m.StateBeforeStep(m.ActionCount + 2), m.Id);
                Assert.Throws<ArgumentOutOfRangeException>(() => m.StateBeforeStep(int.MinValue), m.Id);
            }
        }

        private static ModelDefinition Model(string id) => BookCatalog.Find(BookCatalog.BookOf(id)).Models.Single(m => m.Id == id);
    }
}
