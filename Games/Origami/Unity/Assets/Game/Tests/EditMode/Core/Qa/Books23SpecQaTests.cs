using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Geometry;
using Origami.Core.Recognition;

namespace Origami.Tests.Qa
{
    // QA ORIGAMI-048: black-box checks of B2 「문방구」 / B3 「동물 얼굴」 against CONTENT_SPECS §1, §2, §3.1, §4.1, §4.4.
    // The fold sequences below are an independent QA transcription of the CONTENT §2 "동작" column (cup 3·4 = the
    // balance_check.py REF values, D-312). They are applied with the engine from the blank sheet, NOT taken from the catalogue.
    public class Books23SpecQaTests
    {
        private static readonly double T = Math.Sqrt(2) - 1;
        private static readonly string[] Ids = { "pencil", "rocket", "crown", "cup", "rabbit", "fox", "cat", "dog" };

        private static Vec2 V(double x, double y) => new Vec2(x, y);
        private static FoldStep F(double gx, double gy, double dx, double dy, bool m = false) => FoldStep.Fold(V(gx, gy), V(dx, dy), m);
        private static FoldStep Cr(double gx, double gy, double dx, double dy) => FoldStep.Crease(V(gx, gy), V(dx, dy));

        private static readonly Dictionary<string, FoldStep[]> Spec = new Dictionary<string, FoldStep[]>
        {
            ["pencil"] = new[] { F(-1, 1, -1, -1), F(1, 0, 0.5, -0.5), F(1, -1, 0.5, -0.5), F(-1, 0, -0.4, 0) },
            ["rocket"] = new[] { Cr(-1, 1, 1, 1), F(1, 1, 0, 0), F(-1, 0, 0, -T), F(1, 0, 0, -T) },
            ["crown"] = new[] { F(-1, 1, -1, -1), Cr(-1, 0, 1, 0), F(-1, -1, -0.6, 0.2), F(1, -1, 0.6, 0.2) },
            ["cup"] = new[]
            {
                F(1, 1, -1, -1), F(-1, 1, -0.17, -1), F(1, -1, -1.0, -0.17222500000000007),
                F(-1, -1, -0.17224236271461257, -0.16686360645793874),
            },
            ["rabbit"] = new[] { F(1, 1, -1, -1), Cr(-1, 1, 1, -1), F(-1, 1, -1.362353, 0.430588), F(1, -1, 0.430588, -1.362353) },
            ["fox"] = new[] { F(1, 1, -1, -1), F(-1, 1, -0.28, -0.44), F(1, -1, -0.44, -0.28), F(-1, -1, 0, 0) },
            ["cat"] = new[] { F(1, 1, -1, -1), F(-1, -1, -0.4, -0.4, true), F(-1, 1, -0.446154, 0.169231), F(1, -1, 0.169231, -0.446154) },
            ["dog"] = new[] { F(1, 1, -1, -1), Cr(-1, 1, 1, -1), Cr(-1, -1, 0, 0), F(-1, 1, -1.4, 0), F(1, -1, 0, -1.4), F(-1, -1, -0.5, -0.5) },
        };

        // CONTENT §1: (order, book, base price, ★ (§4.4 책 난이도), actions, folds)
        private static readonly Dictionary<string, (int Order, string Book, int Base, int Star, int Actions, int Folds)> Table1 =
            new Dictionary<string, (int, string, int, int, int, int)>
            {
                ["pencil"] = (5, "B2", 10, 1, 4, 4), ["rocket"] = (6, "B2", 9, 2, 4, 3), ["crown"] = (7, "B2", 11, 2, 4, 3),
                ["cup"] = (8, "B2", 12, 1, 4, 4), ["rabbit"] = (9, "B3", 15, 2, 4, 3), ["fox"] = (10, "B3", 16, 1, 4, 4),
                ["cat"] = (11, "B3", 17, 1, 4, 4), ["dog"] = (12, "B3", 18, 3, 6, 4),
            };

        // CONTENT §4.1 "가장 닮은 작품 · 일치도" for every model whose row or nearest involves a B2/B3 model.
        private static readonly (string Id, string Nearest, double Value)[] Nearest41 =
        {
            ("house", "crown", 0.709), ("pencil", "boat", 0.721), ("rocket", "pencil", 0.704), ("crown", "house", 0.709),
            ("cup", "fish", 0.771), ("rabbit", "cat", 0.744), ("fox", "bird", 0.722), ("cat", "dog", 0.772), ("dog", "cat", 0.772),
            ("fish", "cup", 0.771), ("boat", "pencil", 0.721),
        };

        // CONTENT §4.1 "가까운 쌍 상위 12" pairs with a B2/B3 model.
        private static readonly (string A, string B, double Value)[] Top12 =
        {
            ("cat", "dog", 0.772), ("cup", "fish", 0.771), ("rabbit", "cat", 0.744), ("cup", "cicada", 0.742),
            ("rabbit", "tie", 0.734), ("fox", "bird", 0.722), ("pencil", "boat", 0.721),
        };

        private static PaperState Play(IEnumerable<FoldStep> steps) => FoldPlanner.ApplyAll(steps);
        private static RecognitionCatalog Cat => ModelCatalog.Recognition;
        private static IEnumerable<string> AllIds => ModelCatalog.Models.Select(m => m.Id);

        private static double Sim(string a, string b) =>
            Math.Max(Cat.Score(ModelCatalog.ReferenceState(a), b), Cat.Score(ModelCatalog.ReferenceState(b), a));

        [Test]
        public void Section1_RowsAndCatalogueOrder()
        {
            // blintz/star (B6) arrive with ORIGAMI-050; B1..B3 order 1..12 is already fixed
            CollectionAssert.IsSubsetOf(Ids, AllIds.ToArray());
            foreach (var id in Ids)
            {
                var e = Table1[id];
                var m = ModelCatalog.Find(id);
                Assert.AreEqual(e.Order, m.Order, id);
                Assert.AreEqual(e.Order - 1, ModelCatalog.IndexOf(id), id);
                Assert.AreEqual(e.Book, m.BookId, id);
                Assert.AreEqual(e.Base, m.BasePrice, id);
                Assert.AreEqual(e.Star, m.Difficulty, id);
                Assert.AreEqual(e.Actions, m.ActionCount, id);
                Assert.AreEqual(e.Folds, m.FoldCount, id);
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void QaTranscription_EqualsCatalogueSteps(string id)
        {
            var m = ModelCatalog.Find(id);
            var spec = Spec[id];
            Assert.AreEqual(spec.Length, m.Steps.Count, id);
            for (int i = 0; i < spec.Length; i++)
            {
                Assert.AreEqual(spec[i].Kind, m.Steps[i].Kind, id + " " + (i + 1));
                Assert.AreEqual(spec[i].Mountain, m.Steps[i].Mountain, id + " " + (i + 1));
                Assert.AreEqual(0, m.Steps[i].Layers, id + " " + (i + 1) + " (not a 위 N겹 model)");
                Assert.AreEqual(spec[i].Grab.X, m.Steps[i].Grab.X, 1e-12); Assert.AreEqual(spec[i].Grab.Y, m.Steps[i].Grab.Y, 1e-12);
                Assert.AreEqual(spec[i].Drop.X, m.Steps[i].Drop.X, 1e-9, id + " drop " + (i + 1));
                Assert.AreEqual(spec[i].Drop.Y, m.Steps[i].Drop.Y, 1e-9, id + " drop " + (i + 1));
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void J01_SpecSequence_IsStar3Of100_AgainstWholeCatalogueIncludingDragon(string id)
        {
            var r = Recognizer.Recognize(Play(Spec[id]), AllIds, Cat);
            Assert.AreEqual(id, r.ModelId, id);
            Assert.AreEqual(Grade.Star3, r.Grade, id);
            Assert.AreEqual(100, r.Percent, id);
        }

        [TestCaseSource(nameof(Ids))]
        public void J13_SpecSequencePlusFlip_IsStillStar3(string id)
        {
            var r = Recognizer.Recognize(Play(Spec[id].Concat(new[] { FoldStep.Flip() })), AllIds, Cat);
            Assert.AreEqual(id, r.ModelId, id);
            Assert.AreEqual(Grade.Star3, r.Grade, id);
        }

        [TestCaseSource(nameof(Ids))]
        public void J12_NotOwnedBook_SpecSequence_IsCrumpled(string id)
        {
            string book = ModelCatalog.Find(id).BookId;
            var owned = BookCatalog.ModelIdsOf(BookIds.Shelf.Where(b => b != book));
            var r = Recognizer.Recognize(Play(Spec[id]), owned, Cat);
            Assert.IsFalse(r.IsPiece, id + " with every shelf book except " + book + " → crumpled; best " + r.BestModelId + " " + r.BestScore);
            Assert.LessOrEqual(r.BestScore, 0.772 + 0.01, id);
        }

        [Test]
        public void Section41_EveryPairWithAB2OrB3Model_BothDirectionsBelow081()
        {
            foreach (var a in Ids)
                foreach (var b in AllIds.Where(x => x != a))
                {
                    Assert.Less(Cat.Score(ModelCatalog.ReferenceState(a), b), 0.81, a + " ref vs " + b);
                    Assert.Less(Cat.Score(ModelCatalog.ReferenceState(b), a), 0.81, b + " ref vs " + a);
                }
        }

        [Test]
        public void Section41_NearestModelAndValue()
        {
            foreach (var (id, nearest, value) in Nearest41)
            {
                Assert.AreEqual(value, Sim(id, nearest), 0.01, id + "–" + nearest);
                var best = AllIds.Where(x => x != id).Select(x => (x, v: Sim(id, x))).OrderByDescending(p => p.v).First();
                Assert.IsTrue(best.x == nearest || best.v - Sim(id, nearest) < 1e-3,
                    id + ": §4.1 nearest " + nearest + " but measured " + best.x + " " + best.v);
            }
            foreach (var (a, b, value) in Top12) Assert.AreEqual(value, Sim(a, b), 0.01, a + "–" + b);
        }

        [Test]
        public void Section31_B2AndB3PageLayout()
        {
            // (book, pages, spreads, covers) — CONTENT §3.1; §3.2: cover, one page per step, complete page
            var rows = new[]
            {
                ("B2", 26, 13, new[] { ("pencil", 2), ("rocket", 8), ("crown", 14), ("cup", 20) }),
                ("B3", 28, 14, new[] { ("rabbit", 2), ("fox", 8), ("cat", 14), ("dog", 20) }),
            };
            foreach (var (bookId, pages, spreads, covers) in rows)
            {
                var b = BookCatalog.Find(bookId);
                Assert.AreEqual(pages, b.PageCount, bookId);
                Assert.AreEqual(spreads, (pages + 1) / 2, bookId);
                Assert.AreEqual(2 * (spreads - 1), b.ClampToSpread(pages + 5), bookId + " last spread");
                Assert.AreEqual(0, b.ClampToSpread(-3), bookId + " first spread");
                CollectionAssert.AreEqual(covers.Select(c => c.Item1).ToArray(), b.Models.Select(m => m.Id).ToArray(), bookId);
                foreach (var (id, cover) in covers)
                {
                    Assert.AreEqual(cover, b.CoverPage(id), id);
                    int complete = cover + Spec[id].Length + 1;
                    Assert.AreEqual(BookPageKind.Cover, b.KindOf(cover), id);
                    Assert.AreEqual(BookPageKind.Complete, b.KindOf(complete), id);
                    for (int s = 1; s <= Spec[id].Length; s++) Assert.AreEqual(s, b.StepAt(cover + s), id + " step page " + s);
                }
                var last = covers[covers.Length - 1];
                Assert.AreEqual(pages, last.Item2 + Spec[last.Item1].Length + 2, bookId + " ends with the last complete page");
            }
        }
    }
}
