using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Geometry;
using Origami.Core.Recognition;

namespace Origami.Tests.Catalog
{
    // B4 「바다」 [T8, ORIGAMI-049] — F-007 AC-01 (B4 example), CONTENT §1·§2·§3.1·§4.1·§4.2·§4.4, D-310~D-312.
    // Expected values are CONTENT literals (6-digit values ±1e-4) or the exact t = √2 − 1 expressions of D-312.
    // fish has the D16 landmark crease (step 3, DECISIONS 2026-11-30 "v3 대조 판정 3", CONTENT §0 C-3).
    public class Book4CatalogTests
    {
        private const double Lit = 1e-4;       // CONTENT 6-digit literals
        private const double LineKeep = 1e-5;  // D-312 ②: the magnet does not move the fold line of an exact input
        private const double PairTol = 0.01;   // D-312 ⑤: CONTENT §4.1 grid value ±0.01
        private const double PairMax = 0.81;   // F-009 AC-02 test bound
        private static readonly double T = Math.Sqrt(2) - 1;

        private static BookDefinition B4 => BookCatalog.Find("B4");
        private static ModelDefinition M(string id) => B4.Models.Single(m => m.Id == id);
        private static Vec2 V(double x, double y) => new Vec2(x, y);

        // ------------------------------------------------------------------------------------------------ F-007 AC-01 (B4)

        [Test]
        public void F007_AC01_B4Layout()
        {
            var b = B4;
            Assert.AreEqual(26, b.PageCount, "F-007 AC-01: B4 26쪽");
            Assert.AreEqual(2 + b.Models.Sum(m => m.ActionCount + 2), b.PageCount);
            CollectionAssert.AreEqual(new[] { "sailboat", "fish", "whale", "boat" }, b.Models.Select(m => m.Id).ToArray());
            Assert.AreEqual(BookPageKind.Contents, b.KindOf(0));
            Assert.AreEqual(BookPageKind.Symbols, b.KindOf(1));
            // (model, cover, complete) — CONTENT §3.1: sailboat 2, fish 7, whale 13, boat 19
            foreach (var (id, cover, complete) in new[] { ("sailboat", 2, 6), ("fish", 7, 12), ("whale", 13, 18), ("boat", 19, 25) })
            {
                Assert.AreEqual(cover, b.CoverPage(id), id);
                Assert.AreEqual(BookPageKind.Cover, b.KindOf(cover), id);
                Assert.AreEqual(BookPageKind.Complete, b.KindOf(complete), id);
                for (int p = cover; p <= complete; p++) Assert.AreEqual(id, b.ModelAt(p), id + " page " + p);
                for (int p = cover + 1; p < complete; p++)
                {
                    Assert.AreEqual(BookPageKind.Step, b.KindOf(p), id + " page " + p);
                    Assert.AreEqual(p - cover, b.StepAt(p), id + " page " + p);
                }
            }
        }

        [TestCase(-1, 0)]
        [TestCase(3, 2)]
        [TestCase(7, 6)]
        [TestCase(13, 12)]
        [TestCase(19, 18)]
        [TestCase(25, 24)]
        [TestCase(26, 24)]
        [TestCase(99, 24)]
        public void F007_AC04_B4ClampToSpread(int page, int expected) => Assert.AreEqual(expected, B4.ClampToSpread(page));

        // ------------------------------------------------------------------------------------------------ CONTENT §1 / §4.4

        [Test]
        public void B4Models_MatchContentSection1()
        {
            // (id, name, base, difficulty ★ (§4.4), actions, folds, 위 N겹 steps, mountain steps, overview)
            var expected = new[]
            {
                ("sailboat", "돛단배", 20, 1, 3, 2, 1, 0, "삼각형 → 가운데 자국 → 위 1겹만 긴 변 너머로(돛)"),
                ("fish", "물고기", 22, 1, 4, 3, 0, 0, "네 겹 정사각형 → 대각선 자국 → 모서리를 반대쪽 모서리 너머로(꼬리)"),
                ("whale", "고래", 24, 2, 4, 3, 0, 0, "연 기본형 → 대각선으로 반"),
                ("boat", "통통배", 28, 3, 5, 5, 0, 0, "집의 지붕(자국 없이) → 아래 모서리 둘을 안쪽으로(뱃머리)"),
            };
            int first = ModelCatalog.Models.ToList().FindIndex(m => m.Id == "sailboat");
            Assert.GreaterOrEqual(first, 0);
            for (int i = 0; i < expected.Length; i++)
            {
                var (id, name, basePrice, diff, actions, folds, layered, mountains, overview) = expected[i];
                var m = B4.Models[i];
                Assert.AreEqual(id, m.Id);
                Assert.AreEqual(first + i + 1, m.Order, id + ": catalogue order follows the book order");
                Assert.AreSame(m, ModelCatalog.Find(id), id);
                Assert.AreEqual(name, m.DisplayName, id);
                Assert.AreEqual("B4", m.BookId, id);
                Assert.AreEqual("B4", BookCatalog.BookOf(id), id);
                Assert.IsTrue(m.Sellable, id);
                Assert.AreEqual(basePrice, m.BasePrice, id);
                Assert.AreEqual(diff, m.Difficulty, id);
                Assert.AreEqual(actions, m.ActionCount, id);
                Assert.AreEqual(folds, m.FoldCount, id);
                Assert.AreEqual(0.0, m.CoverRotationDeg, 1e-12, id);
                Assert.AreEqual(overview, m.Techniques, id);
                Assert.AreEqual(m.Steps.Count, m.StepTexts.Count, id);
                Assert.AreEqual(layered, m.Steps.Count(s => s.Layers != 0), id + ": 위 N겹 steps");
                Assert.AreEqual(mountains, m.Steps.Count(s => s.Mountain), id + ": mountain folds");
            }
            Assert.AreEqual("sailboat", ModelIds.Sailboat);
            Assert.AreEqual("fish", ModelIds.Fish);
            Assert.AreEqual("whale", ModelIds.Whale);
            Assert.AreEqual("boat", ModelIds.Boat);
        }

        [Test]
        public void Fish_HasTheLandmarkCrease_DecisionRuling3()
        {
            // D16 / DECISIONS "v3 대조 판정 3": 3 folds + 1 crease (the small square's diagonal C–(0,0), step 3)
            var fish = M("fish");
            Assert.AreEqual(1, fish.Steps.Count(s => s.Kind == FoldStepKind.Crease));
            Assert.AreEqual(FoldStepKind.Crease, fish.Steps[2].Kind);
        }

        // ------------------------------------------------------------------------------------------------ CONTENT §2 (D-312 ①~③)

        private static readonly Dictionary<string, (string Kinds, string Magnets, Vec2[][] Actions, double[][] Lines, string[] Texts)> Section2 =
            new Dictionary<string, (string, string, Vec2[][], double[][], string[])>
            {
                ["sailboat"] = ("FCF", "PP-",
                    new[] { P(V(1, 1), V(-1, -1)), P(V(-1, 1), V(1, -1)), P(V(-1, -1), V(0.36, 0.36)) },
                    new[] { L(-1, 1, 1, -1), L(-1, -1, 0, 0), L(0.36, -1, -1, 0.36) },
                    new[]
                    {
                        "대각선으로 반 접어 삼각형을 만들어요. 긴 변이 배 바닥이에요.",
                        "삼각형을 반으로 접었다 펴서 가운데 자국(돛대)을 만들어요.",
                        "맨 위 1겹만 집어 직각 꼭짓점을 가운데 자국을 따라 긴 변 너머로 접어요. 접는 선은 두 짧은 변 위, 꼭짓점에서 13.6cm인 곳을 지나요. 아래 겹은 그대로 — 돛단배 완성!",
                    }),
                ["fish"] = ("FFCF", "PPP-",
                    new[] { P(V(-1, 1), V(-1, -1)), P(V(1, -1), V(-1, -1)), P(V(-1, 0), V(0, -1)), P(V(-1, -1), V(0.3, 0.3)) },
                    new[] { L(-1, 0, 1, 0), L(0, 0, 0, -1), L(-1, -1, 0, 0), L(0, -0.7, -0.7, 0) },
                    new[]
                    {
                        "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요.",
                        "오른쪽 변을 왼쪽 변에 맞춰 한 번 더 반으로 접어요. 작은 정사각형이 돼요.",
                        "작은 정사각형의 왼쪽 위 모서리를 오른쪽 아래 모서리에 맞춰 접었다 펴요. 왼쪽 아래에서 오른쪽 위로 가는 대각선 자국이 꼬리의 가운데 선이에요.",
                        "왼쪽 아래 모서리를 대각선 자국을 따라 반대쪽 모서리 너머까지 접어 꼬리를 만들어요. 접는 선은 오른쪽 변의 아래에서 3cm, 위쪽 변의 왼쪽에서 3cm인 곳을 지나요. 물고기 완성!",
                    }),
                ["whale"] = ("CFFF", "PMPP",
                    new[] { P(V(1, -1), V(-1, 1)), P(V(-1, 1), V(T, T)), P(V(1, -1), V(T, T)), P(V(1, 2 * T - 1), V(2 * T - 1, 1)) },
                    new[] { L(1, 1, -1, -1), L(-1, -1, 2 * T - 1, 1), L(1, 2 * T - 1, -1, -1), L(1, 1, -1, -1) },
                    new[]
                    {
                        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요. 왼쪽 아래에서 오른쪽 위로 가는 자국이 생겨요.",
                        "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
                        "아래쪽 변도 대각선 자국에 맞춰 접어요. 모서리 끝이 첫 모서리 끝과 만나요. 연 모양(연 기본형)이에요.",
                        "연을 대각선 자국을 따라 반으로 접어요. 오른쪽 옆 꼭짓점을 위쪽 옆 꼭짓점에 맞춰요. 고래 완성!",
                    }),
                ["boat"] = ("FFFFF", "P----",
                    new[]
                    {
                        P(V(-1, 1), V(-1, -1)), P(V(-1, 0), V(-0.6, -0.8)), P(V(1, 0), V(0.6, -0.8)), P(V(-1, -1), V(-0.35, -0.35)),
                        P(V(1, -1), V(0.35, -0.35)),
                    },
                    new[] { L(-1, 0, 1, 0), L(-1, -0.5, 0, 0), L(0, 0, 1, -0.5), L(-0.35, -1, -0.9, -0.45), L(0.9, -0.45, 0.35, -1) },
                    new[]
                    {
                        "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요. 가로로 긴 직사각형이 돼요.",
                        "왼쪽 위 모서리를 접어 내려요. 끝을 왼쪽 변에서 4cm, 아래쪽 변에서 2cm인 곳에 놓아요(접는 선은 위쪽 변 가운데를 지나요).",
                        "오른쪽 위 모서리도 똑같이 접어 내려요. 지붕 모양이 돼요.",
                        "왼쪽 아래 모서리를 안쪽 위로 접어 뱃머리를 만들어요. 접는 선은 아래쪽 변의 왼쪽 끝에서 6.5cm인 곳을 지나 대각선 방향으로 가요.",
                        "오른쪽 아래 모서리도 똑같이 접어요. 통통배 완성!",
                    }),
            };

        // §2 "겹" column: only sailboat step 3 is 위 1겹 (fish·boat are 전체 겹, CONTENT §0 C-6)
        private static int LayersOf(string id, int step) => id == "sailboat" && step == 3 ? 1 : 0;

        private static double[] L(double ax, double ay, double bx, double by) => new[] { ax, ay, bx, by };
        private static Vec2[] P(Vec2 g, Vec2 d) => new[] { g, d };

        [Test]
        public void B4Steps_ActionsAndDropPointsMatchContentSection2()
        {
            foreach (var kv in Section2)
            {
                var m = M(kv.Key);
                var (kinds, _, actions, _, _) = kv.Value;
                Assert.AreEqual(actions.Length, m.Steps.Count, kv.Key);
                for (int i = 0; i < actions.Length; i++)
                {
                    string what = kv.Key + " step " + (i + 1);
                    Close(actions[i][0], m.Steps[i].Grab, 1e-12, what + " grab");
                    Close(actions[i][1], m.Steps[i].Drop, 1e-12, what + " drop");
                    Assert.AreEqual(kinds[i] == 'C' ? FoldStepKind.Crease : FoldStepKind.Fold, m.Steps[i].Kind, what);
                    Assert.AreEqual(LayersOf(kv.Key, i + 1), m.Steps[i].Layers, what + " layers");
                    Assert.IsFalse(m.Steps[i].Mountain, what + ": valley");
                }
            }
        }

        [Test]
        public void Whale_KiteDropPointsAreTheExactT_D312()
        {
            // D-312 / CONTENT §0 C-5: (t, t) and the kite side corners (1, 2t − 1)·(2t − 1, 1) are the exact expressions,
            // bit-equal to t = √2 − 1, and equal to Python repr(TQ) = 0.41421356237309515 / 2·TQ − 1 = −0.1715728752538097.
            var w = M("whale");
            Assert.AreEqual(T, w.Steps[1].Drop.X);
            Assert.AreEqual(T, w.Steps[1].Drop.Y);
            Assert.AreEqual(T, w.Steps[2].Drop.X);
            Assert.AreEqual(T, w.Steps[2].Drop.Y);
            Assert.AreEqual(0.41421356237309515, w.Steps[1].Drop.X, 1e-15);
            Assert.AreEqual(2 * T - 1, w.Steps[3].Grab.Y);
            Assert.AreEqual(2 * T - 1, w.Steps[3].Drop.X);
            Assert.AreEqual(-0.1715728752538097, w.Steps[3].Grab.Y, 1e-15);
        }

        [Test]
        public void B4Steps_LinesMagnetsAndTextsMatchContentSection2()
        {
            foreach (var kv in Section2)
            {
                var m = M(kv.Key);
                var (kinds, magnets, _, lines, texts) = kv.Value;
                Assert.AreEqual(kinds.Length, m.Steps.Count, kv.Key);
                CollectionAssert.AreEqual(texts, m.StepTexts, kv.Key);
                for (int i = 0; i < m.Steps.Count; i++)
                {
                    string what = kv.Key + " step " + (i + 1);
                    var before = m.StateBeforeStep(i + 1);
                    var step = m.Steps[i];
                    Assert.IsTrue(LineOnPaper.TryGet(before, step.Grab, step.Drop, out var a, out var b), what + " line");
                    var l = lines[i];
                    LineIs(a, b, V(l[0], l[1]), V(l[2], l[3]), Lit, what);

                    // ② exact input: magnet kind = CONTENT "자석" column, and the snapped drop keeps the same fold line
                    var snap = DropSnap.Snap(before, step.Grab, step.Drop);
                    char mag = magnets[i];
                    var kind = mag == 'P' ? SnapKind.Point : mag == 'L' ? SnapKind.Line : mag == 'M' ? SnapKind.Mark : SnapKind.None;
                    Assert.AreEqual(kind, snap.Kind, what + " magnet");
                    Assert.IsTrue(LineOnPaper.TryGet(before, step.Grab, snap.Point, out var sa, out var sb), what + " snapped line");
                    LineIs(sa, sb, a, b, LineKeep, what + " snapped");
                }
            }
        }

        // ------------------------------------------------------------------------------------------------ CONTENT §4 (D-312 ④⑤⑦)

        private static RecognitionCatalog Catalogue() =>
            new RecognitionCatalog(BookCatalog.Books.SelectMany(b => b.Models).Select(x => new KeyValuePair<string, PaperState>(x.Id, x.ReferenceState)));

        [Test]
        public void B4Models_ExactReferenceIsStar3Of100_AlsoAfterTheMagnets()
        {
            // D-312 ④: Ref(m) → m ★3 100 %, and folding the book with every drop through R-021 gives the same result.
            var catalogue = Catalogue();
            var candidates = BookCatalog.ModelIdsOf(BookIds.Shelf);
            foreach (var m in B4.Models)
            {
                foreach (var (state, how) in new[] { (m.ReferenceState, "exact"), (Snapped(m), "snapped") })
                {
                    var r = Recognizer.Recognize(state, candidates, catalogue);
                    Assert.AreEqual(m.Id, r.ModelId, m.Id + " " + how);
                    Assert.AreEqual(Grade.Star3, r.Grade, m.Id + " " + how);
                    Assert.AreEqual(100, r.Percent, m.Id + " " + how);
                    Assert.AreEqual(1.0, r.Score, 0.005, m.Id + " " + how);
                }
            }
        }

        private static PaperState Snapped(ModelDefinition m)
        {
            var s = PaperState.Initial;
            foreach (var step in m.Steps)
            {
                var d = DropSnap.Snap(s, step.Grab, step.Drop).Point;
                var snapped = step.Kind == FoldStepKind.Crease
                    ? FoldStep.Crease(step.Grab, d, step.Layers)
                    : FoldStep.Fold(step.Grab, d, step.Mountain, step.Layers);
                s = FoldPlanner.Apply(s, snapped);
            }
            return s;
        }

        // CONTENT §4.1 pair values (`balance_check.py recog`, `_pair_table`: max of both directions, grid 0.004) of each B4 model
        // against every catalogue model. Pairs are checked for the models present in the catalogue (T7·T6·T9 add the rest).
        private static readonly Dictionary<string, Dictionary<string, double>> Pairs = new Dictionary<string, Dictionary<string, double>>
        {
            ["sailboat"] = Row("plane=0.324 house=0.455 envelope=0.647 hat=0.484 pencil=0.569 rocket=0.595 crown=0.335 cup=0.303 rabbit=0.700 fox=0.425 cat=0.681 dog=0.628 fish=0.333 whale=0.495 boat=0.437 icecream=0.592 tie=0.584 penguin=0.757 bird=0.462 blintz=0.616 tulip=0.569 star=0.633 cicada=0.305 dragon=0.293"),
            ["fish"] = Row("plane=0.460 house=0.448 envelope=0.251 hat=0.501 pencil=0.489 rocket=0.436 crown=0.400 cup=0.771 rabbit=0.451 fox=0.706 cat=0.468 dog=0.510 sailboat=0.333 whale=0.505 boat=0.574 icecream=0.409 tie=0.540 penguin=0.368 bird=0.611 blintz=0.375 tulip=0.506 star=0.239 cicada=0.666 dragon=0.630"),
            ["whale"] = Row("plane=0.465 house=0.392 envelope=0.347 hat=0.651 pencil=0.476 rocket=0.460 crown=0.370 cup=0.415 rabbit=0.593 fox=0.610 cat=0.611 dog=0.610 sailboat=0.495 fish=0.505 boat=0.446 icecream=0.472 tie=0.492 penguin=0.469 bird=0.767 blintz=0.379 tulip=0.464 star=0.339 cicada=0.428 dragon=0.564"),
            ["boat"] = Row("plane=0.558 house=0.684 envelope=0.368 hat=0.373 pencil=0.721 rocket=0.602 crown=0.633 cup=0.578 rabbit=0.518 fox=0.543 cat=0.536 dog=0.552 sailboat=0.437 fish=0.574 whale=0.446 icecream=0.526 tie=0.609 penguin=0.507 bird=0.489 blintz=0.549 tulip=0.587 star=0.351 cicada=0.550 dragon=0.400"),
        };

        private static Dictionary<string, double> Row(string row) =>
            row.Split(' ').Select(kv => kv.Split('=')).ToDictionary(p => p[0], p => double.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));

        [Test]
        public void B4Models_PairScoresMatchContentSection4_1_AndStayBelow081()
        {
            var catalogue = Catalogue();
            var all = BookCatalog.Books.SelectMany(b => b.Models).ToList();
            int checkedPairs = 0;
            foreach (var m in B4.Models)
            {
                var row = Pairs[m.Id];
                foreach (var o in all.Where(o => o.Id != m.Id))
                {
                    Assert.IsTrue(row.ContainsKey(o.Id), m.Id + " vs " + o.Id + ": pair missing from the CONTENT §4.1 table");
                    double ab = catalogue.Score(m.ReferenceState, o.Id), ba = catalogue.Score(o.ReferenceState, m.Id);
                    Assert.Less(ab, PairMax, m.Id + " vs " + o.Id);
                    Assert.Less(ba, PairMax, o.Id + " vs " + m.Id);
                    Assert.AreEqual(row[o.Id], Math.Max(ab, ba), PairTol, m.Id + " – " + o.Id);
                    checkedPairs++;
                }
            }
            // at least B1 (4) + dog + tulip + cicada + the other B4/B5 models are already in the books
            Assert.GreaterOrEqual(checkedPairs, 4 * (7 + 7));
        }

        [Test]
        public void B4Models_NearestNeighbourIsContentSection4_1()
        {
            // CONTENT §4.1 "가장 닮은 작품 · 일치도" (only once that model is in the catalogue)
            var catalogue = Catalogue();
            var ids = new HashSet<string>(BookCatalog.Books.SelectMany(b => b.Models).Select(x => x.Id));
            foreach (var (id, nearest, value) in new[] { ("sailboat", "penguin", 0.757), ("fish", "cup", 0.771), ("whale", "bird", 0.767), ("boat", "pencil", 0.721) })
            {
                if (!ids.Contains(nearest)) continue;
                double v = Math.Max(catalogue.Score(M(id).ReferenceState, nearest), catalogue.Score(ModelCatalog.Find(nearest).ReferenceState, id));
                Assert.AreEqual(value, v, PairTol, id + " – " + nearest);
            }
        }

        [Test]
        public void Sailboat_OneLayerStepWithAllLayers_IsNotRecognised_ContentSection4_2()
        {
            // CONTENT §4.2 / D-312 ⑦: sailboat step 3 with 전체 겹 instead of 위 1겹 → 0.495 against the sailboat → not a sailboat.
            var sail = M("sailboat");
            var s = PaperState.Initial;
            foreach (var step in sail.Steps)
                s = FoldPlanner.Apply(s, step.Layers != 0 ? FoldStep.Fold(step.Grab, step.Drop, step.Mountain, 0) : step);
            var catalogue = Catalogue();
            Assert.AreEqual(0.495, catalogue.Score(s, "sailboat"), PairTol);
            var r = Recognizer.Recognize(s, BookCatalog.ModelIdsOf(BookIds.Shelf), catalogue);
            Assert.AreNotEqual("sailboat", r.ModelId);
            Assert.IsFalse(r.IsPiece, "crumpled paper (best " + r.BestModelId + " " + r.BestScore + ")");
        }

        [Test]
        public void B4Model_ReferenceStateIsTheEngineResultOfTheSteps()
        {
            foreach (var m in B4.Models)
            {
                var s = PaperState.Initial;
                foreach (var step in m.Steps) s = FoldPlanner.Apply(s, step);
                Assert.AreEqual(s.Facets.Count, m.ReferenceState.Facets.Count, m.Id);
                Assert.AreEqual(s.Creases.Count, m.ReferenceState.Creases.Count, m.Id);
                Assert.AreEqual(4.0, m.ReferenceState.TotalArea(), 1e-9, m.Id);
            }
        }

        // ------------------------------------------------------------------------------------------------ helpers

        private static bool Near(Vec2 a, Vec2 b, double tol) => Math.Abs(a.X - b.X) <= tol && Math.Abs(a.Y - b.Y) <= tol;

        private static void LineIs(Vec2 a, Vec2 b, Vec2 p, Vec2 q, double tol, string what)
        {
            bool ok = (Near(a, p, tol) && Near(b, q, tol)) || (Near(a, q, tol) && Near(b, p, tol));
            Assert.IsTrue(ok, what + ": line " + a + "–" + b + " expected " + p + "–" + q);
        }

        private static void Close(Vec2 expected, Vec2 actual, double tol, string what)
        {
            Assert.That(actual.X, Is.EqualTo(expected.X).Within(tol), what + " x of " + actual);
            Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(tol), what + " y of " + actual);
        }
    }
}
