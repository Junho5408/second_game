using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Geometry;
using Origami.Core.Recognition;

namespace Origami.Tests.Catalog
{
    // The complete v3 catalogue [T9, ORIGAMI-050] — the only place that asserts the total model count (25) and the full book page
    // table (ARCHITECTURE §15.9 rule 3). CONTENT §1 (catalogue), §3.1 (books), §4.1 (pairs), §4.2 (위 N겹), §4.3 (J/T rows), §5 (prices);
    // F-009 AC-01·AC-02·AC-03·AC-07, F-011 AC-05 (catalogue part), F-016 AC-01 (cat·dog example).
    // Recognition values are CONTENT grid values (`balance_check.py recog`, grid 0.004) ±0.01 (FEATURE common notation).
    public class CatalogCompleteTests
    {
        private const double Tol = 0.01;
        private const double PairMax = 0.81;   // F-009 AC-02: content gate 0.80 + calculation tolerance

        private static Vec2 V(double x, double y) => new Vec2(x, y);
        private static IReadOnlyList<FoldStep> Ref(string id) => ModelCatalog.Find(id).Steps;
        private static FoldStep WithLayers(FoldStep s, int layers) => FoldStep.Fold(s.Grab, s.Drop, s.Mountain, layers);
        private static IReadOnlyList<string> Sellable => BookCatalog.ModelIdsOf(BookIds.Shelf);
        private static IEnumerable<string> SellablePlusDragon => Sellable.Concat(new[] { ModelIds.Dragon });

        // ------------------------------------------------------------------------------------------------ CONTENT §1

        // (order, id, name, book, base price, difficulty ★ (§4.4), actions, folds, creases, 위 N겹 steps, mountain steps, outline area (§4.1))
        private static readonly (int, string, string, string, int, int, int, int, int, int, int, double)[] Section1 =
        {
            (1, "plane", "종이비행기", "B1", 6, 3, 6, 5, 1, 0, 0, 0.845),
            (2, "house", "집", "B1", 8, 2, 5, 3, 2, 0, 0, 1.500),
            (3, "envelope", "편지봉투", "B1", 5, 1, 3, 2, 1, 0, 0, 3.004),
            (4, "hat", "고깔모자", "B1", 5, 1, 3, 2, 1, 0, 0, 1.361),
            (5, "pencil", "연필", "B2", 10, 1, 4, 4, 0, 0, 0, 1.448),
            (6, "rocket", "로켓", "B2", 9, 2, 4, 3, 1, 0, 0, 1.689),
            (7, "crown", "왕관", "B2", 11, 2, 4, 3, 1, 0, 0, 1.073),
            (8, "cup", "컵", "B2", 12, 1, 4, 4, 0, 0, 0, 0.685),
            (9, "rabbit", "토끼", "B3", 15, 2, 4, 3, 1, 0, 0, 1.671),
            (10, "fox", "여우", "B3", 16, 1, 4, 4, 0, 0, 0, 0.960),
            (11, "cat", "고양이", "B3", 17, 1, 4, 4, 0, 0, 1, 1.605),
            (12, "dog", "강아지 얼굴", "B3", 18, 3, 6, 4, 2, 0, 0, 1.477),
            (13, "sailboat", "돛단배", "B4", 20, 1, 3, 2, 1, 1, 0, 2.262),
            (14, "fish", "물고기", "B4", 22, 1, 4, 3, 1, 0, 0, 0.754),
            (15, "whale", "고래", "B4", 24, 2, 4, 3, 1, 0, 0, 1.173),
            (16, "boat", "통통배", "B4", 28, 3, 5, 5, 0, 0, 0, 1.107),
            (17, "icecream", "아이스크림", "B5", 26, 2, 5, 3, 2, 0, 0, 1.843),
            (18, "tie", "넥타이", "B5", 28, 3, 5, 3, 2, 0, 0, 1.396),
            (19, "penguin", "펭귄", "B5", 30, 1, 4, 3, 1, 0, 0, 2.048),
            (20, "bird", "새", "B5", 34, 2, 5, 4, 1, 0, 1, 1.046),
            (21, "blintz", "방석", "B6", 30, 2, 6, 4, 2, 0, 0, 2.008),
            (22, "tulip", "튤립", "B6", 36, 3, 5, 5, 0, 2, 0, 1.488),
            (23, "star", "별", "B6", 44, 3, 10, 8, 2, 4, 0, 3.157),
            (24, "cicada", "매미", "B6", 52, 4, 10, 8, 2, 2, 2, 0.690),
            (25, "dragon", "미완의 종이 용", "BOSS", 0, 4, 8, 7, 1, 0, 2, 0.662),
        };

        [Test]
        public void Catalogue_Is25Models_24SellablePlusDragon_InContentSection1Order()
        {
            var models = ModelCatalog.Models;
            Assert.AreEqual(25, models.Count, "CONTENT C-1: 25 models");
            Assert.AreEqual(24, models.Count(m => m.Sellable), "24 sellable (6 books × 4)");
            Assert.AreEqual(ModelIds.Dragon, models.Single(m => !m.Sellable).Id, "the only unsold model is the dragon");
            Assert.AreEqual(ModelIds.Dragon, models.Last().Id, "dragon is last");
            CollectionAssert.AreEqual(Section1.Select(r => r.Item2).ToArray(), models.Select(m => m.Id).ToArray());
            // The catalogue is the books' models concatenated in book order (A3-1).
            CollectionAssert.AreEqual(BookCatalog.Books.SelectMany(b => b.Models).Select(m => m.Id).ToArray(), models.Select(m => m.Id).ToArray());
            CollectionAssert.AreEqual(models.Take(24).Select(m => m.Id).ToArray(), Sellable.ToArray(), "ModelIdsOf(shelf) = 24 sellable");
            CollectionAssert.AllItemsAreUnique(models.Select(m => m.Id).ToArray());
            CollectionAssert.AreEqual(models.Select(m => m.Id).ToArray(), ModelCatalog.Recognition.ModelIds.ToArray(), "recognition catalogue");

            foreach (var (order, id, name, book, basePrice, diff, actions, folds, creases, layered, mountains, area) in Section1)
            {
                var m = ModelCatalog.Find(id);
                Assert.IsNotNull(m, id);
                Assert.AreSame(m, models[order - 1], id);
                Assert.AreEqual(order, m.Order, id);
                Assert.AreEqual(order - 1, ModelCatalog.IndexOf(id), id);
                Assert.AreEqual(name, m.DisplayName, id);
                Assert.AreEqual(book, m.BookId, id);
                Assert.AreEqual(book, BookCatalog.BookOf(id), id);
                Assert.AreEqual(book != BookIds.Boss, m.Sellable, id);
                Assert.AreEqual(basePrice, m.BasePrice, id);
                Assert.AreEqual(diff, m.Difficulty, id + " ★ (CONTENT §4.4)");
                Assert.AreEqual(actions, m.ActionCount, id);
                Assert.AreEqual(folds, m.FoldCount, id);
                Assert.AreEqual(creases, m.Steps.Count(s => s.Kind == FoldStepKind.Crease), id);
                Assert.AreEqual(folds, m.Steps.Count(s => s.Kind == FoldStepKind.Fold), id);
                Assert.AreEqual(layered, m.Steps.Count(s => s.Layers != 0), id + " 위 N겹");
                Assert.AreEqual(mountains, m.Steps.Count(s => s.Mountain), id + " 산접기");
                Assert.AreEqual(actions, m.StepTexts.Count, id + " one text per step");
                Assert.AreEqual(area, Outline.FromState(m.ReferenceState).Area, Tol, id + " outline area (CONTENT §4.1)");
            }
        }

        // ------------------------------------------------------------------------------------------------ CONTENT §3.1

        [Test]
        public void Books_PageTableIsContentSection3_1()
        {
            // (book, name, price, (model, cover page)…, pages, spreads)
            var expected = new[]
            {
                ("B1", "첫걸음", 0, new[] { ("plane", 2), ("house", 10), ("envelope", 17), ("hat", 22) }, 27, 14),
                ("B2", "문방구", 30, new[] { ("pencil", 2), ("rocket", 8), ("crown", 14), ("cup", 20) }, 26, 13),
                ("B3", "동물 얼굴", 60, new[] { ("rabbit", 2), ("fox", 8), ("cat", 14), ("dog", 20) }, 28, 14),
                ("B4", "바다", 100, new[] { ("sailboat", 2), ("fish", 7), ("whale", 13), ("boat", 19) }, 26, 13),
                ("B5", "연 접기", 200, new[] { ("icecream", 2), ("tie", 9), ("penguin", 16), ("bird", 22) }, 29, 15),
                ("B6", "여름밤", 200, new[] { ("blintz", 2), ("tulip", 10), ("star", 17), ("cicada", 29) }, 41, 21),
                ("BOSS", "마지막 쪽", 0, new[] { ("dragon", 2) }, 12, 6),
            };
            Assert.AreEqual(expected.Length, BookCatalog.Books.Count, "7 books");
            for (int i = 0; i < expected.Length; i++)
            {
                var (id, name, price, covers, pages, spreads) = expected[i];
                var b = BookCatalog.Books[i];
                Assert.AreEqual(id, b.Id);
                Assert.AreEqual(name, b.DisplayName, id);
                Assert.AreEqual(price, b.Price, id);
                CollectionAssert.AreEqual(covers.Select(c => c.Item1).ToArray(), b.Models.Select(m => m.Id).ToArray(), id);
                foreach (var (model, cover) in covers)
                {
                    Assert.AreEqual(cover, b.CoverPage(model), id + " / " + model);
                    Assert.AreEqual(BookPageKind.Cover, b.KindOf(cover), id + " / " + model);
                }
                Assert.AreEqual(pages, b.PageCount, id + " pages");
                Assert.AreEqual(spreads, (b.PageCount + 1) / 2, id + " spreads");
                Assert.AreEqual(2 * (spreads - 1), b.ClampToSpread(int.MaxValue), id + " last spread");
                Assert.AreEqual(BookPageKind.Complete, b.KindOf(pages - 1), id + ": the last page completes the last model");
            }
            Assert.AreEqual(590, BookCatalog.ShelfBooks.Sum(b => b.Price), "CONTENT §3.1: 가격 합 590");
            Assert.AreEqual(24, BookCatalog.ShelfBooks.Sum(b => b.Models.Count));
            Assert.IsTrue(BookCatalog.ShelfBooks.All(b => b.Models.Count == 4), "6 books × 4");
        }

        // ------------------------------------------------------------------------------------------------ F-009 AC-02 (CONTENT §4.1)

        private static double Pair(string a, string b) =>
            Math.Max(ModelCatalog.Recognition.Score(ModelCatalog.ReferenceState(a), b), ModelCatalog.Recognition.Score(ModelCatalog.ReferenceState(b), a));

        // CONTENT §4.1 "가장 닮은 작품 · 일치도" per model
        private static readonly (string, string, double)[] Nearest =
        {
            ("plane", "boat", 0.558), ("house", "crown", 0.709), ("envelope", "star", 0.768), ("hat", "bird", 0.656),
            ("pencil", "boat", 0.721), ("rocket", "pencil", 0.704), ("crown", "house", 0.709), ("cup", "fish", 0.771),
            ("rabbit", "cat", 0.744), ("fox", "bird", 0.722), ("cat", "dog", 0.772), ("dog", "cat", 0.772),
            ("sailboat", "penguin", 0.757), ("fish", "cup", 0.771), ("whale", "bird", 0.767), ("boat", "pencil", 0.721),
            ("icecream", "blintz", 0.699), ("tie", "tulip", 0.772), ("penguin", "sailboat", 0.757), ("bird", "whale", 0.767),
            ("blintz", "penguin", 0.727), ("tulip", "tie", 0.772), ("star", "envelope", 0.768), ("cicada", "cup", 0.742),
            ("dragon", "bird", 0.632),
        };

        // CONTENT §4.1 "가까운 쌍 상위 12"
        private static readonly (string, string, double)[] Top12 =
        {
            ("tie", "tulip", 0.772), ("cat", "dog", 0.772), ("cup", "fish", 0.771), ("envelope", "star", 0.768), ("whale", "bird", 0.767),
            ("sailboat", "penguin", 0.757), ("rabbit", "cat", 0.744), ("cup", "cicada", 0.742), ("rabbit", "tie", 0.734),
            ("penguin", "blintz", 0.727), ("fox", "bird", 0.722), ("pencil", "boat", 0.721),
        };

        [Test]
        public void F009_AC02_All300PairsBelow081_AndContentSection4_1ValuesMatch()
        {
            var ids = ModelCatalog.Models.Select(m => m.Id).ToArray();
            var sym = new Dictionary<(string, string), double>();
            for (int i = 0; i < ids.Length; i++)
                for (int j = i + 1; j < ids.Length; j++)
                {
                    double ab = ModelCatalog.Recognition.Score(ModelCatalog.ReferenceState(ids[i]), ids[j]);
                    double ba = ModelCatalog.Recognition.Score(ModelCatalog.ReferenceState(ids[j]), ids[i]);
                    Assert.Less(ab, PairMax, ids[i] + " vs " + ids[j]);
                    Assert.Less(ba, PairMax, ids[j] + " vs " + ids[i]);
                    sym[(ids[i], ids[j])] = sym[(ids[j], ids[i])] = Math.Max(ab, ba);
                }
            Assert.AreEqual(300 * 2, sym.Count, "300 pairs");
            Assert.AreEqual(0.772, sym.Values.Max(), Tol, "CONTENT §4.1: 최대 0.772");

            Assert.AreEqual(25, Nearest.Length);
            CollectionAssert.AreEqual(ids, Nearest.Select(n => n.Item1).ToArray());
            foreach (var (a, b, v) in Nearest)
            {
                Assert.AreEqual(v, sym[(a, b)], Tol, a + " – " + b + " (가장 닮은 작품)");
                Assert.AreEqual(v, ids.Where(x => x != a).Max(x => sym[(a, x)]), Tol, a + ": row maximum");
            }
            foreach (var (a, b, v) in Top12) Assert.AreEqual(v, sym[(a, b)], Tol, a + " – " + b + " (상위 12)");
            // the 13th pair is not above the 12th by more than the tolerance (the top-12 list is the top of the 300)
            var top = sym.Where(kv => string.CompareOrdinal(kv.Key.Item1, kv.Key.Item2) < 0).Select(kv => kv.Value).OrderByDescending(x => x).ToArray();
            Assert.LessOrEqual(top[12], 0.721 + Tol, "13th pair");
        }

        // ------------------------------------------------------------------------------------------------ F-009 AC-01 (CONTENT §4 J/T rows)

        private static RecognitionResult Judge(IEnumerable<FoldStep> steps, IEnumerable<string> candidates) =>
            Recognizer.Recognize(FoldPlanner.ApplyAll(steps), candidates, ModelCatalog.Recognition);

        private static void AssertPiece(RecognitionResult r, string model, Grade grade, double score, string id)
        {
            Assert.IsTrue(r.IsPiece, id);
            Assert.AreEqual(model, r.ModelId, id);
            Assert.AreEqual(model, r.BestModelId, id);
            Assert.AreEqual(grade, r.Grade, id);
            Assert.AreEqual(score, r.Score, Tol, id);
        }

        private static void AssertCrumpled(RecognitionResult r, string best, double score, string id)
        {
            Assert.IsFalse(r.IsPiece, id);
            Assert.IsNull(r.ModelId, id);
            Assert.AreEqual(Grade.None, r.Grade, id);
            Assert.AreEqual(best, r.BestModelId, id + " best candidate");
            Assert.AreEqual(score, r.BestScore, Tol, id);
        }

        [Test]
        public void F009_AC01_J01v3_And_J13v3_EveryModelReferenceIsItselfStar3_AlsoFlipped()
        {
            // J-01 v3: each of the 25 reference sequences → that model · 1.000 → ★3 (candidates = all shelf books, + dragon).
            // J-13 v3: + one Flip → the same result.
            foreach (var m in ModelCatalog.Models)
            {
                AssertPiece(Judge(m.Steps, SellablePlusDragon), m.Id, Grade.Star3, 1.0, "J-01 " + m.Id);
                AssertPiece(Judge(m.Steps.Concat(new[] { FoldStep.Flip() }), SellablePlusDragon), m.Id, Grade.Star3, 1.0, "J-13 " + m.Id);
            }
        }

        [Test]
        public void F009_AC01_J12v3_ModelOfAnUnownedBookIsCrumpled()
        {
            // J-12 v3: owning every shelf book but the model's own, the exact model is no candidate → crumpled; the best owned model
            // scores at most the §4.1 maximum 0.772.
            foreach (var m in ModelCatalog.Models.Where(x => x.Sellable))
            {
                var owned = BookIds.Shelf.Where(b => b != m.BookId);
                var r = Recognizer.Recognize(m.ReferenceState, BookCatalog.ModelIdsOf(owned), ModelCatalog.Recognition);
                Assert.IsFalse(r.IsPiece, "J-12 " + m.Id);
                Assert.AreEqual(Grade.None, r.Grade, "J-12 " + m.Id);
                Assert.AreNotEqual(m.Id, r.BestModelId, "J-12 " + m.Id);
                Assert.LessOrEqual(r.BestScore, 0.772 + Tol, "J-12 " + m.Id);
            }
        }

        [Test]
        public void F009_AC01_J02ToJ18_V3RowsWithAll24Owned()
        {
            // CONTENT §4.3: the v2 J inputs measured again with the 24 sellable models as candidates.
            var c = Sellable;
            var p = Ref(ModelIds.Plane);
            var hf = Ref(ModelIds.House).Where(s => s.Kind == FoldStepKind.Fold).ToArray();
            var dg = Ref(ModelIds.Dog);
            var ci = Ref(ModelIds.Cicada);
            double x0 = 2 * Math.Tan(Math.PI / 8);
            FoldStep[] Var(double dy) => new[] { hf[0], FoldStep.Fold(V(-1, 0), V(-0.6, -0.8 + dy)), FoldStep.Fold(V(1, 0), V(0.6, -0.8 + dy)) };

            AssertPiece(Judge(new[] { FoldStep.Fold(V(-1, -1), V(-1, 1)), FoldStep.Fold(V(-1, 0), V(-0.6, 0.8)), FoldStep.Fold(V(1, 0), V(0.6, 0.8)) }, c),
                ModelIds.House, Grade.Star3, 1.000, "J-02");
            AssertPiece(Judge(new[] { p[2], p[1], p[4], p[3], FoldStep.Fold(V(x0, -1), V(-x0, -1)) }, c), ModelIds.Plane, Grade.Star3, 1.000, "J-03");
            AssertPiece(Judge(Var(0.01), c), ModelIds.House, Grade.Star3, 0.992, "J-04");
            AssertPiece(Judge(Var(0.06), c), ModelIds.House, Grade.Star2, 0.951, "J-05");
            AssertPiece(Judge(Var(0.15), c), ModelIds.House, Grade.Star1, 0.892, "J-06");
            AssertCrumpled(Judge(p.Take(3).Concat(new[] { FoldStep.Fold(V(-1, 0), V(0, -0.3)), FoldStep.Fold(V(1, 0), V(0, -0.3)), p[5] }), c),
                ModelIds.Plane, 0.804, "J-07");
            AssertCrumpled(Judge(hf.Take(2), c), ModelIds.House, 0.783, "J-08");
            AssertCrumpled(Judge(hf.Take(1), c), ModelIds.House, 0.728, "J-09");
            AssertCrumpled(Judge(dg.Take(3).Concat(dg.Skip(5)), c), ModelIds.Cat, 0.823, "J-10");
            AssertCrumpled(Judge(ci.Take(8), c), ModelIds.Fox, 0.702, "J-11");
            AssertCrumpled(Judge(Ref(ModelIds.Tulip).Select(s => WithLayers(s, 0)), c), ModelIds.Fish, 0.719, "J-14");
            AssertCrumpled(Judge(ci.Take(5).Concat(new[] { WithLayers(ci[5], 0) }).Concat(ci.Skip(8)), c), ModelIds.Cup, 0.708, "J-15");
            AssertPiece(Judge(hf, c), ModelIds.House, Grade.Star3, 1.000, "J-16");
            AssertPiece(Judge(ci.Take(5).Concat(new[] { WithLayers(ci[5], 1), WithLayers(ci[6], 1) }).Concat(ci.Skip(7)), c),
                ModelIds.Cicada, Grade.Star3, 1.000, "J-17");
            AssertCrumpled(Judge(ci.Take(7).Concat(ci.Skip(8)), c), ModelIds.Fox, 0.792, "J-18");
        }

        [Test]
        public void F009_AC01_T01_T02_V3TestStates()
        {
            var b1 = BookCatalog.ModelIdsOf(new[] { BookIds.B1 });
            // T-01 (F-010 AC-03): half fold once, B1 only → crumpled, nearest house 0.728
            AssertCrumpled(Judge(new[] { FoldStep.Fold(V(-1, 1), V(-1, -1)) }, b1), ModelIds.House, 0.728, "T-01");
            // T-02 (F-016 AC-05): dragon steps 1~7 + tail to (−0.1, −0.1), B1 + dragon → dragon ★1 0.888
            var d = Ref(ModelIds.Dragon);
            AssertPiece(Judge(d.Take(7).Concat(new[] { FoldStep.Fold(V(1, 1), V(-0.1, -0.1)) }), b1.Concat(new[] { ModelIds.Dragon })),
                ModelIds.Dragon, Grade.Star1, 0.888, "T-02");
        }

        // ------------------------------------------------------------------------------------------------ F-009 AC-03

        private static PaperState Transform(PaperState s, Func<Vec2, Vec2> tf) =>
            new PaperState(s.Facets.Select(f => new Facet(f.World.Select(tf), f.Paper, f.Layer, f.FrontUp)), s.Creases);

        [Test]
        public void F009_AC03_All25_TranslatedRotatedMirroredRawStatesScoreOne()
        {
            var tfs = new Dictionary<string, Func<Vec2, Vec2>>
            {
                ["translate (+0.3, −0.2)"] = q => V(q.X + 0.3, q.Y - 0.2),
                ["rotate 90°"] = q => V(-q.Y, q.X),
                ["mirror"] = q => V(-q.X, q.Y),
            };
            foreach (var m in ModelCatalog.Models)
                foreach (var kv in tfs)
                {
                    var raw = Transform(m.ReferenceState, kv.Value);
                    Assert.AreEqual(1.0, ModelCatalog.Recognition.Score(raw, m.Id), Tol, m.Id + " " + kv.Key);
                    var r = Recognizer.Recognize(raw, SellablePlusDragon, ModelCatalog.Recognition);
                    Assert.AreEqual(m.Id, r.ModelId, m.Id + " " + kv.Key);
                    Assert.AreEqual(Grade.Star3, r.Grade, m.Id + " " + kv.Key);
                }
        }

        // ------------------------------------------------------------------------------------------------ F-009 AC-07

        [Test]
        public void F009_AC07_DragonIsOnlyRecognisedWhenItIsACandidate()
        {
            var dragon = ModelCatalog.ReferenceState(ModelIds.Dragon);
            var without = Recognizer.Recognize(dragon, Sellable, ModelCatalog.Recognition);
            Assert.AreEqual(24, Sellable.Count);
            Assert.IsFalse(Sellable.Contains(ModelIds.Dragon));
            // CONTENT §4.1: nearest bird 0.632; fish is 0.630 on the grid, so the exact engine may name either (within ±0.01)
            Assert.IsFalse(without.IsPiece, "dragon vs 24");
            Assert.IsNull(without.ModelId, "dragon vs 24");
            Assert.AreEqual(Grade.None, without.Grade, "dragon vs 24");
            CollectionAssert.Contains(new[] { ModelIds.Bird, ModelIds.Fish }, without.BestModelId, "dragon vs 24 best candidate");
            Assert.AreEqual(0.632, without.BestScore, Tol, "dragon vs 24 best score");
            var with = Recognizer.Recognize(dragon, SellablePlusDragon, ModelCatalog.Recognition);
            AssertPiece(with, ModelIds.Dragon, Grade.Star3, 1.0, "dragon vs 24 + dragon");
            Assert.AreEqual(100, with.Percent);
        }

        // ------------------------------------------------------------------------------------------------ CONTENT §4.2

        [Test]
        public void TopNLayerModels_AreExactlyTheFourOfContentSection4_2_AndEachLayerStepIsNeeded()
        {
            var layered = ModelCatalog.Models.Where(m => m.Steps.Any(s => s.Layers != 0)).Select(m => m.Id).ToArray();
            CollectionAssert.AreEqual(new[] { "sailboat", "tulip", "star", "cicada" }, layered);
            // (id, steps with 위 N겹 → n)
            var steps = new Dictionary<string, (int Step, int Layers)[]>
            {
                ["sailboat"] = new[] { (3, 1) },
                ["tulip"] = new[] { (4, 2), (5, 2) },
                ["star"] = new[] { (7, 1), (8, 1), (9, 1), (10, 1) },
                ["cicada"] = new[] { (6, 2), (7, 2) },
            };
            foreach (var kv in steps)
            {
                var m = ModelCatalog.Find(kv.Key);
                var got = m.Steps.Select((s, i) => (Step: i + 1, s.Layers)).Where(x => x.Layers != 0).ToArray();
                CollectionAssert.AreEqual(kv.Value, got, kv.Key);
            }
            // All-layers replacement: sailboat 0.495 · tulip 0.396 (< 0.85, not that model), star · cicada invalid.
            foreach (var (id, score) in new[] { ("sailboat", 0.495), ("tulip", 0.396) })
            {
                var s = Book6CatalogTests.FullLayers(ModelCatalog.Find(id), out var e);
                Assert.AreEqual(FoldError.None, e, id);
                double v = ModelCatalog.Recognition.Score(s, id);
                Assert.AreEqual(score, v, Tol, id);
                Assert.Less(v, 0.85, id);
                Assert.AreNotEqual(id, Recognizer.Recognize(s, SellablePlusDragon, ModelCatalog.Recognition).ModelId, id);
            }
            Book6CatalogTests.FullLayers(ModelCatalog.Find("star"), out var starError);
            Assert.AreEqual(FoldError.LineOutsidePaper, starError, "star: 접는 선이 종이 밖이에요");
            Book6CatalogTests.FullLayers(ModelCatalog.Find("cicada"), out var cicadaError);
            Assert.AreEqual(FoldError.NothingToFold, cicadaError, "cicada: 접히는 부분이 없어요");
        }

        // ------------------------------------------------------------------------------------------------ F-016 AC-01 (C-355)

        [Test]
        public void F016_AC01_CatDogDemandExample()
        {
            var sales = SalesCounts.Empty.With("house", 3).With("plane", 3).With("cat", 5).With("dog", 5).With("tulip", 1);
            CollectionAssert.AreEqual(new[] { "cat", "dog", "plane", "house" }, BossRules.DemandList(sales).ToArray());
        }

        // ------------------------------------------------------------------------------------------------ F-011 AC-05 (CONTENT §5)

        // (id, book, base, [normal k1 ★3/★2/★1, k2 ×3, k3 ×3, popular k1 ×3, k2 ×3, k3 ×3]) — CONTENT §5 table cells
        private static readonly (string, string, int, int[])[] PriceTable =
        {
            ("plane", "B1", 6, new[] { 9, 6, 3, 5, 3, 1, 2, 1, 0, 13, 9, 5, 7, 5, 3, 3, 2, 1 }),
            ("house", "B1", 8, new[] { 12, 8, 4, 7, 4, 2, 3, 2, 1, 18, 12, 7, 10, 7, 4, 5, 3, 2 }),
            ("envelope", "B1", 5, new[] { 7, 5, 3, 4, 3, 1, 2, 1, 0, 11, 7, 4, 6, 4, 2, 3, 2, 1 }),
            ("hat", "B1", 5, new[] { 7, 5, 3, 4, 3, 1, 2, 1, 0, 11, 7, 4, 6, 4, 2, 3, 2, 1 }),
            ("pencil", "B2", 10, new[] { 15, 10, 6, 9, 6, 3, 4, 3, 1, 22, 15, 9, 13, 9, 5, 6, 4, 2 }),
            ("rocket", "B2", 9, new[] { 13, 9, 5, 7, 5, 3, 3, 2, 1, 20, 13, 8, 12, 7, 4, 6, 3, 2 }),
            ("crown", "B2", 11, new[] { 16, 11, 6, 9, 6, 3, 4, 3, 1, 24, 16, 9, 14, 9, 5, 7, 4, 2 }),
            ("cup", "B2", 12, new[] { 18, 12, 7, 10, 7, 4, 5, 3, 2, 27, 18, 10, 16, 10, 6, 8, 5, 3 }),
            ("rabbit", "B3", 15, new[] { 22, 15, 9, 13, 9, 5, 6, 4, 2, 33, 22, 13, 19, 13, 7, 9, 6, 3 }),
            ("fox", "B3", 16, new[] { 24, 16, 9, 14, 9, 5, 7, 4, 2, 36, 24, 14, 21, 14, 8, 10, 7, 4 }),
            ("cat", "B3", 17, new[] { 25, 17, 10, 15, 10, 6, 7, 5, 3, 38, 25, 15, 22, 15, 9, 11, 7, 4 }),
            ("dog", "B3", 18, new[] { 27, 18, 10, 16, 10, 6, 8, 5, 3, 40, 27, 16, 24, 16, 9, 12, 8, 4 }),
            ("sailboat", "B4", 20, new[] { 30, 20, 12, 18, 12, 7, 9, 6, 3, 45, 30, 18, 27, 18, 10, 13, 9, 5 }),
            ("fish", "B4", 22, new[] { 33, 22, 13, 19, 13, 7, 9, 6, 3, 49, 33, 19, 29, 19, 11, 14, 9, 5 }),
            ("whale", "B4", 24, new[] { 36, 24, 14, 21, 14, 8, 10, 7, 4, 54, 36, 21, 32, 21, 12, 16, 10, 6 }),
            ("boat", "B4", 28, new[] { 42, 28, 16, 25, 16, 9, 12, 8, 4, 63, 42, 25, 37, 25, 15, 18, 12, 7 }),
            ("icecream", "B5", 26, new[] { 39, 26, 15, 23, 15, 9, 11, 7, 4, 58, 39, 23, 34, 23, 13, 17, 11, 6 }),
            ("tie", "B5", 28, new[] { 42, 28, 16, 25, 16, 9, 12, 8, 4, 63, 42, 25, 37, 25, 15, 18, 12, 7 }),
            ("penguin", "B5", 30, new[] { 45, 30, 18, 27, 18, 10, 13, 9, 5, 67, 45, 27, 40, 27, 16, 20, 13, 8 }),
            ("bird", "B5", 34, new[] { 51, 34, 20, 30, 20, 12, 15, 10, 6, 76, 51, 30, 45, 30, 18, 22, 15, 9 }),
            ("blintz", "B6", 30, new[] { 45, 30, 18, 27, 18, 10, 13, 9, 5, 67, 45, 27, 40, 27, 16, 20, 13, 8 }),
            ("tulip", "B6", 36, new[] { 54, 36, 21, 32, 21, 12, 16, 10, 6, 81, 54, 32, 48, 32, 19, 24, 16, 9 }),
            ("star", "B6", 44, new[] { 66, 44, 26, 39, 26, 15, 19, 13, 7, 99, 66, 39, 59, 39, 23, 29, 19, 11 }),
            ("cicada", "B6", 52, new[] { 78, 52, 31, 46, 31, 18, 23, 15, 9, 117, 78, 46, 70, 46, 27, 35, 23, 13 }),
        };

        [Test]
        public void F011_AC05_CatalogueBasePriceTimesPricingIsEveryCellOfContentSection5()
        {
            var sellable = ModelCatalog.Models.Where(m => m.Sellable).ToArray();
            CollectionAssert.AreEqual(sellable.Select(m => m.Id).ToArray(), PriceTable.Select(r => r.Item1).ToArray(), "rows = sellable models in catalogue order");
            var grades = new[] { Grade.Star3, Grade.Star2, Grade.Star1 };
            int cells = 0;
            foreach (var (id, book, basePrice, values) in PriceTable)
            {
                var m = ModelCatalog.Find(id);
                Assert.AreEqual(book, m.BookId, id);
                Assert.AreEqual(basePrice, m.BasePrice, id);
                int c = 0;
                foreach (bool popular in new[] { false, true })
                    for (int k = 1; k <= 3; k++)
                        foreach (var g in grades)
                        {
                            Assert.AreEqual(values[c], Pricing.SalePrice(m.BasePrice, g, popular, k), id + (popular ? " popular" : " normal") + " k" + k + " " + g);
                            c++;
                            cells++;
                        }
            }
            Assert.AreEqual(24 * 18, cells);
            // dragon is never sold: base price 0
            Assert.AreEqual(0, ModelCatalog.Find(ModelIds.Dragon).BasePrice);
        }
    }
}
