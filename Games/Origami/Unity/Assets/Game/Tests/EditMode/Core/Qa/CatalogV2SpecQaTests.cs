using System;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Recognition;

namespace Origami.Tests.Qa
{
    // QA ORIGAMI-009: the five v2 models vs CONTENT_SPECS §1 (model table), §3 / F-007 AC-01 (book layout), §5 (popular days).
    // v3 migration (ORIGAMI-046): the transcribed sequences stay; values (tulip 36 · cicada 52, ★ difficulty of CONTENT §4.4), books
    // (B1 · B3 · B6), catalogue order (books first: dog before tulip), B1 = 27 pages and the popular-book table are v3.
    public class CatalogV2SpecQaTests
    {
        // id, name, actions, folds, base, book, difficulty, outline area, cover rotation
        static readonly object[][] Table =
        {
            new object[] { "plane", "종이비행기", 6, 5, 6, "B1", 3, 0.845, 0.0 },
            new object[] { "house", "집", 5, 3, 8, "B1", 2, 1.500, 0.0 },
            new object[] { "dog", "강아지 얼굴", 6, 4, 18, "B3", 3, 1.477, 0.0 },
            new object[] { "tulip", "튤립", 5, 5, 36, "B6", 3, 1.488, 45.0 },
            new object[] { "cicada", "매미", 10, 8, 52, "B6", 4, 0.690, 45.0 },
        };

        [TestCaseSource(nameof(Table))]
        public void Content1_ModelRow(string id, string name, int actions, int folds, int basePrice, string book, int difficulty,
            double area, double rot)
        {
            var m = ModelCatalog.Find(id);
            Assert.That(m, Is.Not.Null);
            Assert.That(ModelCatalog.Models[m.Order - 1], Is.SameAs(m));
            Assert.That(ModelCatalog.IndexOf(id), Is.EqualTo(m.Order - 1));
            Assert.That(m.DisplayName, Is.EqualTo(name));
            Assert.That(m.ActionCount, Is.EqualTo(actions));
            Assert.That(m.FoldCount, Is.EqualTo(folds));
            Assert.That(m.Steps.Count(s => s.Kind == FoldStepKind.Crease), Is.EqualTo(actions - folds));
            Assert.That(m.StepTexts.Count, Is.EqualTo(actions));
            Assert.That(m.BasePrice, Is.EqualTo(basePrice));
            Assert.That(m.BookId, Is.EqualTo(book));
            Assert.That(BookCatalog.BookOf(id), Is.EqualTo(book));
            Assert.That(m.Difficulty, Is.EqualTo(difficulty));
            Assert.That(m.CoverRotationDeg, Is.EqualTo(rot));
            Assert.That(Outline.FromState(ModelCatalog.ReferenceState(id)).Area, Is.EqualTo(area).Within(0.01));
            CollectionAssert.AreEqual(ModelCatalog.Models.Select(x => x.Id), ModelCatalog.Recognition.ModelIds);
        }

        [Test]
        public void Catalogue_OrderOfTheFiveModels_BooksFirst()
        {
            var order = new[] { "plane", "house", "dog", "tulip", "cicada" }.Select(ModelCatalog.IndexOf).ToArray();
            Assert.That(order, Is.Ordered.Ascending, "B1 (plane, house) → B3 (dog) → B6 (tulip, cicada)");
            Assert.That(order[0], Is.EqualTo(0));
            Assert.That(order[1], Is.EqualTo(1));
        }

        [Test]
        public void Catalogue_UnknownIds()
        {
            Assert.That(ModelCatalog.Find("unicorn"), Is.Null);
            Assert.That(ModelCatalog.Find(null), Is.Null);
            Assert.That(ModelCatalog.IndexOf("Plane"), Is.EqualTo(-1), "IDs are lower-case, ordinal");
            Assert.Throws<ArgumentException>(() => ModelCatalog.ReferenceState("unicorn"));
            Assert.Throws<ArgumentOutOfRangeException>(() => ModelCatalog.StateBeforeStep("plane", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ModelCatalog.StateBeforeStep("plane", 8));
            Assert.That(ModelCatalog.StateBeforeStep("plane", 1).Facets.Count, Is.EqualTo(1));
        }

        // ---- F-007 AC-01 (B1, CONTENT §3.1) -----------------------------------------------------------

        [Test]
        public void F007_AC01_PageLayoutAllPages_B1()
        {
            var b1 = BookCatalog.Find("B1");
            Assert.That(b1.PageCount, Is.EqualTo(27));
            Assert.That(b1.KindOf(0), Is.EqualTo(BookPageKind.Contents));
            Assert.That(b1.KindOf(1), Is.EqualTo(BookPageKind.Symbols));
            Assert.That(b1.ModelAt(0), Is.Null);
            Assert.That(b1.ModelAt(1), Is.Null);
            var ranges = new (string id, int cover, int complete)[] { ("plane", 2, 9), ("house", 10, 16), ("envelope", 17, 21), ("hat", 22, 26) };
            int expectNext = 2;
            foreach (var (id, cover, complete) in ranges)
            {
                Assert.That(cover, Is.EqualTo(expectNext));
                Assert.That(b1.CoverPage(id), Is.EqualTo(cover), id);
                for (int p = cover; p <= complete; p++)
                {
                    Assert.That(b1.ModelAt(p), Is.EqualTo(id), "page " + p);
                    var kind = p == cover ? BookPageKind.Cover : p == complete ? BookPageKind.Complete : BookPageKind.Step;
                    Assert.That(b1.KindOf(p), Is.EqualTo(kind), "page " + p);
                    Assert.That(b1.StepAt(p), Is.EqualTo(kind == BookPageKind.Step ? p - cover : 0), "page " + p);
                }
                Assert.That(complete - cover - 1, Is.EqualTo(ModelCatalog.Find(id).ActionCount));
                expectNext = complete + 1;
            }
            Assert.That(expectNext, Is.EqualTo(27));
            Assert.Throws<ArgumentOutOfRangeException>(() => b1.KindOf(27));
            Assert.Throws<ArgumentOutOfRangeException>(() => b1.KindOf(-1));
            Assert.Throws<ArgumentException>(() => b1.CoverPage("unicorn"));
            Assert.Throws<ArgumentException>(() => b1.CoverPage("tulip"), "tulip is in B6");
        }

        [Test]
        public void F007_AC01_V2ModelsInB3AndB6_FollowTheSameFrame()
        {
            foreach (var (book, id) in new[] { ("B3", "dog"), ("B6", "tulip"), ("B6", "cicada") })
            {
                var b = BookCatalog.Find(book);
                int cover = b.CoverPage(id);
                int n = ModelCatalog.Find(id).ActionCount;
                Assert.That(b.KindOf(cover), Is.EqualTo(BookPageKind.Cover), id);
                for (int step = 1; step <= n; step++) Assert.That(b.StepAt(cover + step), Is.EqualTo(step), id + " step " + step);
                Assert.That(b.KindOf(cover + n + 1), Is.EqualTo(BookPageKind.Complete), id);
            }
            Assert.That(BookCatalog.Find("B6").CoverPage("cicada") - BookCatalog.Find("B6").CoverPage("tulip"),
                Is.GreaterThanOrEqualTo(5 + 2), "cicada after tulip in B6 (CONTENT §3.1 order)");
        }

        [TestCase(-1, 0)]
        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(17, 16)]
        [TestCase(20, 20)]
        [TestCase(25, 24)]
        [TestCase(26, 26)]
        [TestCase(99, 26)]
        [TestCase(int.MinValue, 0)]
        [TestCase(int.MaxValue, 26)]
        public void F007_ClampToSpread_B1(int page, int expected) =>
            Assert.That(BookCatalog.Find("B1").ClampToSpread(page), Is.EqualTo(expected));

        // ---- CONTENT §5 popular-by-day (R-015 v3: popular books) --------------------------------------

        [Test]
        public void Content5_PopularBookByDay()
        {
            var expected = new[] { "B1", "B2", "B1", "B3", "B2", "B4", "B3", "B5", "B4", "B6", "B5", "B6" };
            CollectionAssert.AreEqual(expected, BookCatalog.PopularBookByDay);
            for (int d = 1; d <= 12; d++) Assert.That(BookCatalog.PopularBookId(d), Is.EqualTo(expected[d - 1]));
            Assert.That(BookCatalog.PopularBookId(13), Is.Null);
            Assert.Throws<ArgumentOutOfRangeException>(() => BookCatalog.PopularBookId(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => BookCatalog.PopularBookId(14));
        }

        // CONTENT §5 price table rows of the five models recomputed from the catalogue base prices (R-015 formula, first copy;
        // GAME_RULES GRADE_PCT 150/100/60, popular 150). Columns: ★3/★2/★1 normal, ★3/★2/★1 popular.
        [Test]
        public void Content5_PriceTableFromCatalogueBasePrices()
        {
            var rows = new (string id, int[] prices)[]
            {
                ("plane", new[] { 9, 6, 3, 13, 9, 5 }), ("house", new[] { 12, 8, 4, 18, 12, 7 }), ("dog", new[] { 27, 18, 10, 40, 27, 16 }),
                ("tulip", new[] { 54, 36, 21, 81, 54, 32 }), ("cicada", new[] { 78, 52, 31, 117, 78, 46 }),
            };
            int[] gradePct = { 150, 100, 60 };
            foreach (var (id, prices) in rows)
            {
                int b = ModelCatalog.Find(id).BasePrice;
                for (int c = 0; c < 6; c++)
                    Assert.That(b * gradePct[c % 3] * (c < 3 ? 100 : 150) / 10000, Is.EqualTo(prices[c]), $"{id} col {c}");
            }
        }
    }
}
