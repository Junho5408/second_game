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
    // B5 「연 접기」 [T8, ORIGAMI-049] — F-007 AC-01 (B5 part), CONTENT §1·§2·§3.1·§4.1·§4.4, D-310~D-312.
    // Expected values are CONTENT literals (6-digit values ±1e-4) or the exact t = √2 − 1 expressions of D-312
    // (kite base drop point (t, t), CONTENT §0 C-5). No B5 model has a 위 N겹 step (CONTENT §1).
    public class Book5CatalogTests
    {
        private const double Lit = 1e-4;       // CONTENT 6-digit literals
        private const double LineKeep = 1e-5;  // D-312 ②: the magnet does not move the fold line of an exact input
        private const double PairTol = 0.01;   // D-312 ⑤: CONTENT §4.1 grid value ±0.01
        private const double PairMax = 0.81;   // F-009 AC-02 test bound
        private static readonly double T = Math.Sqrt(2) - 1;

        private static BookDefinition B5 => BookCatalog.Find("B5");
        private static ModelDefinition M(string id) => B5.Models.Single(m => m.Id == id);
        private static Vec2 V(double x, double y) => new Vec2(x, y);

        // ------------------------------------------------------------------------------------------------ F-007 AC-01 (B5)

        [Test]
        public void F007_AC01_B5Layout()
        {
            var b = B5;
            Assert.AreEqual(29, b.PageCount, "CONTENT §3.1: B5 29쪽");
            Assert.AreEqual(2 + b.Models.Sum(m => m.ActionCount + 2), b.PageCount);
            CollectionAssert.AreEqual(new[] { "icecream", "tie", "penguin", "bird" }, b.Models.Select(m => m.Id).ToArray());
            Assert.AreEqual(BookPageKind.Contents, b.KindOf(0));
            Assert.AreEqual(BookPageKind.Symbols, b.KindOf(1));
            // (model, cover, complete) — CONTENT §3.1: icecream 2, tie 9, penguin 16, bird 22
            foreach (var (id, cover, complete) in new[] { ("icecream", 2, 8), ("tie", 9, 15), ("penguin", 16, 21), ("bird", 22, 28) })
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
        [TestCase(9, 8)]
        [TestCase(16, 16)]
        [TestCase(23, 22)]
        [TestCase(28, 28)]
        [TestCase(29, 28)]
        [TestCase(99, 28)]
        public void F007_AC04_B5ClampToSpread(int page, int expected) => Assert.AreEqual(expected, B5.ClampToSpread(page));

        // ------------------------------------------------------------------------------------------------ CONTENT §1 / §4.4

        [Test]
        public void B5Models_MatchContentSection1()
        {
            // (id, name, base, difficulty ★ (§4.4), actions, folds, 위 N겹 steps, mountain steps, overview)
            var expected = new[]
            {
                ("icecream", "아이스크림", 26, 2, 5, 3, 0, 0, "연 기본형 → 가로 자국 → 위 꼭짓점을 두 자국의 교차점으로"),
                ("tie", "넥타이", 28, 3, 5, 3, 0, 0, "연 기본형 → 가로 자국 → 위 꼭짓점을 아래 꼭짓점 가까이로"),
                ("penguin", "펭귄", 30, 1, 4, 3, 0, 0, "연 기본형 → 아래 꼭짓점을 한가운데 너머로(부리)"),
                ("bird", "새", 34, 2, 5, 4, 0, 1, "연 기본형 → 대각선으로 반 → 아래 꼭짓점 산접기(머리)"),
            };
            int first = ModelCatalog.Models.ToList().FindIndex(m => m.Id == "icecream");
            Assert.GreaterOrEqual(first, 0);
            for (int i = 0; i < expected.Length; i++)
            {
                var (id, name, basePrice, diff, actions, folds, layered, mountains, overview) = expected[i];
                var m = B5.Models[i];
                Assert.AreEqual(id, m.Id);
                Assert.AreEqual(first + i + 1, m.Order, id + ": catalogue order follows the book order");
                Assert.AreSame(m, ModelCatalog.Find(id), id);
                Assert.AreEqual(name, m.DisplayName, id);
                Assert.AreEqual("B5", m.BookId, id);
                Assert.AreEqual("B5", BookCatalog.BookOf(id), id);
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
            Assert.AreEqual("icecream", ModelIds.IceCream);
            Assert.AreEqual("tie", ModelIds.Tie);
            Assert.AreEqual("penguin", ModelIds.Penguin);
            Assert.AreEqual("bird", ModelIds.Bird);
        }

        // ------------------------------------------------------------------------------------------------ CONTENT §2 (D-312 ①~③)

        private static readonly Dictionary<string, (string Kinds, string Magnets, Vec2[][] Actions, double[][] Lines, string[] Texts)> Section2 =
            new Dictionary<string, (string, string, Vec2[][], double[][], string[])>
            {
                ["icecream"] = ("CFFCF", "PMPPP",
                    new[] { P(V(1, -1), V(-1, 1)), P(V(-1, 1), V(T, T)), P(V(1, -1), V(T, T)), P(V(1, 1), V(-1, -1)), P(V(1, 1), V(0, 0)) },
                    new[] { L(1, 1, -1, -1), L(-1, -1, 2 * T - 1, 1), L(1, 2 * T - 1, -1, -1), L(-T, T, T, -T), L(0, 1, 1, 0) },
                    new[]
                    {
                        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
                        "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
                        "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
                        "위 꼭짓점(오른쪽 위 모서리)을 아래 꼭짓점에 맞춰 접었다 펴요. 가로지르는 자국이 대각선 자국과 만나는 점이 다음 단계의 기준점이에요.",
                        "위 꼭짓점을 두 자국이 만나는 점까지 접어 내려요. 아이스크림 완성!",
                    }),
                ["tie"] = ("CFFCF", "PMPPM",
                    new[] { P(V(1, -1), V(-1, 1)), P(V(-1, 1), V(T, T)), P(V(1, -1), V(T, T)), P(V(1, 1), V(-1, -1)), P(V(1, 1), V(-0.8, -0.8)) },
                    new[] { L(1, 1, -1, -1), L(-1, -1, 2 * T - 1, 1), L(1, 2 * T - 1, -1, -1), L(-T, T, T, -T), L(-0.355635, 0.555635, 0.555635, -0.355635) },
                    new[]
                    {
                        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
                        "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
                        "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
                        "위 꼭짓점을 아래 꼭짓점에 맞춰 접었다 펴서 가로지르는 자국을 만들어요.",
                        "위 꼭짓점을 대각선 자국을 따라 아래 꼭짓점 2.8cm 앞까지 접어 내려요. 접는 선은 가로 자국보다 1.4cm 위에 나란히 지나요. 넥타이 완성!",
                    }),
                ["penguin"] = ("CFFF", "PMPM",
                    new[] { P(V(1, -1), V(-1, 1)), P(V(-1, 1), V(T, T)), P(V(1, -1), V(T, T)), P(V(-1, -1), V(0.2, 0.2)) },
                    new[] { L(1, 1, -1, -1), L(-1, -1, 2 * T - 1, 1), L(1, 2 * T - 1, -1, -1), L(-0.151472, -0.648528, -0.648528, -0.151472) },
                    new[]
                    {
                        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
                        "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
                        "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
                        "아래 꼭짓점을 대각선 자국을 따라 접어 올려 부리를 만들어요. 끝은 대각선 자국 위, 종이 한가운데에서 2.8cm 더 간 곳이에요. 펭귄 완성!",
                    }),
                ["bird"] = ("CFFFF", "PMPPM",
                    new[]
                    {
                        P(V(1, -1), V(-1, 1)), P(V(-1, 1), V(T, T)), P(V(1, -1), V(T, T)), P(V(1, 2 * T - 1), V(2 * T - 1, 1)),
                        P(V(-1, -1), V(0.1, 0.1)),
                    },
                    new[] { L(1, 1, -1, -1), L(-1, -1, 2 * T - 1, 1), L(1, 2 * T - 1, -1, -1), L(1, 1, -1, -1), L(-0.45, -0.45, -0.677817, -0.222183) },
                    new[]
                    {
                        "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
                        "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
                        "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
                        "연을 대각선 자국을 따라 반으로 접어요. 오른쪽 옆 꼭짓점을 위쪽 옆 꼭짓점에 맞춰요.",
                        "아래 꼭짓점을 뒤로 산접기해 머리를 만들어요. 끝은 대각선 자국 위, 종이 한가운데에서 1.4cm 더 간 곳이에요. 새 완성!",
                    }),
            };

        // §2: every B5 step is 전체 겹; the only mountain fold is bird step 5 (CONTENT §1 산접기 column)
        private static bool MountainOf(string id, int step) => id == "bird" && step == 5;

        private static double[] L(double ax, double ay, double bx, double by) => new[] { ax, ay, bx, by };
        private static Vec2[] P(Vec2 g, Vec2 d) => new[] { g, d };

        [Test]
        public void B5Steps_ActionsAndDropPointsMatchContentSection2()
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
                    Assert.AreEqual(0, m.Steps[i].Layers, what + ": 전체 겹");
                    Assert.AreEqual(MountainOf(kv.Key, i + 1), m.Steps[i].Mountain, what + " mountain");
                }
            }
        }

        [Test]
        public void B5Models_KiteBaseDropPointsAreTheExactT_D312()
        {
            // D-312 / CONTENT §0 C-5: every B5 model starts with the kite base Cr(B, A), F(A, (t, t)), F(B, (t, t)) whose drop point
            // is the exact expression t = √2 − 1 (bit-equal), = Python repr(TQ) 0.41421356237309515 — not the 6-digit 0.414214.
            foreach (var m in B5.Models)
            {
                Assert.AreEqual(FoldStepKind.Crease, m.Steps[0].Kind, m.Id);
                foreach (int i in new[] { 1, 2 })
                {
                    Assert.AreEqual(T, m.Steps[i].Drop.X, m.Id + " step " + (i + 1));
                    Assert.AreEqual(T, m.Steps[i].Drop.Y, m.Id + " step " + (i + 1));
                    Assert.AreEqual(0.41421356237309515, m.Steps[i].Drop.X, 1e-15, m.Id);
                }
            }
            // bird step 4 = kite folded in half: side corner (1, 2t − 1) → (2t − 1, 1), Python 2·TQ − 1 = −0.1715728752538097
            var bird = M("bird");
            Assert.AreEqual(2 * T - 1, bird.Steps[3].Grab.Y);
            Assert.AreEqual(2 * T - 1, bird.Steps[3].Drop.X);
            Assert.AreEqual(-0.1715728752538097, bird.Steps[3].Grab.Y, 1e-15);
        }

        [Test]
        public void B5Steps_LinesMagnetsAndTextsMatchContentSection2()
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

        // ------------------------------------------------------------------------------------------------ CONTENT §4 (D-312 ④⑤)

        private static RecognitionCatalog Catalogue() =>
            new RecognitionCatalog(BookCatalog.Books.SelectMany(b => b.Models).Select(x => new KeyValuePair<string, PaperState>(x.Id, x.ReferenceState)));

        [Test]
        public void B5Models_ExactReferenceIsStar3Of100_AlsoAfterTheMagnets()
        {
            // D-312 ④: Ref(m) → m ★3 100 %, and folding the book with every drop through R-021 gives the same result.
            var catalogue = Catalogue();
            var candidates = BookCatalog.ModelIdsOf(BookIds.Shelf);
            foreach (var m in B5.Models)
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

        // CONTENT §4.1 pair values (`balance_check.py recog`, `_pair_table`: max of both directions, grid 0.004) of each B5 model
        // against every catalogue model. Pairs are checked for the models present in the catalogue (T7·T6·T9 add the rest).
        private static readonly Dictionary<string, Dictionary<string, double>> Pairs = new Dictionary<string, Dictionary<string, double>>
        {
            ["icecream"] = Row("plane=0.383 house=0.548 envelope=0.589 hat=0.491 pencil=0.628 rocket=0.681 crown=0.434 cup=0.371 rabbit=0.620 fox=0.510 cat=0.647 dog=0.648 sailboat=0.592 fish=0.409 whale=0.472 boat=0.526 tie=0.636 penguin=0.676 bird=0.499 blintz=0.699 tulip=0.662 star=0.557 cicada=0.374 dragon=0.346"),
            ["tie"] = Row("plane=0.432 house=0.539 envelope=0.465 hat=0.480 pencil=0.661 rocket=0.670 crown=0.432 cup=0.491 rabbit=0.734 fox=0.628 cat=0.667 dog=0.668 sailboat=0.584 fish=0.540 whale=0.492 boat=0.609 icecream=0.636 penguin=0.654 bird=0.589 blintz=0.619 tulip=0.772 star=0.442 cicada=0.468 dragon=0.467"),
            ["penguin"] = Row("plane=0.371 house=0.527 envelope=0.662 hat=0.487 pencil=0.648 rocket=0.618 crown=0.394 cup=0.334 rabbit=0.656 fox=0.469 cat=0.720 dog=0.652 sailboat=0.757 fish=0.368 whale=0.469 boat=0.507 icecream=0.676 tie=0.654 bird=0.487 blintz=0.727 tulip=0.637 star=0.648 cicada=0.337 dragon=0.323"),
            ["bird"] = Row("plane=0.460 house=0.416 envelope=0.337 hat=0.656 pencil=0.510 rocket=0.475 crown=0.378 cup=0.509 rabbit=0.610 fox=0.722 cat=0.639 dog=0.657 sailboat=0.462 fish=0.611 whale=0.767 boat=0.489 icecream=0.499 tie=0.589 penguin=0.487 blintz=0.404 tulip=0.525 star=0.329 cicada=0.503 dragon=0.632"),
        };

        private static Dictionary<string, double> Row(string row) =>
            row.Split(' ').Select(kv => kv.Split('=')).ToDictionary(p => p[0], p => double.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));

        [Test]
        public void B5Models_PairScoresMatchContentSection4_1_AndStayBelow081()
        {
            var catalogue = Catalogue();
            var all = BookCatalog.Books.SelectMany(b => b.Models).ToList();
            int checkedPairs = 0;
            foreach (var m in B5.Models)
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
        public void B5Models_NearestNeighbourIsContentSection4_1()
        {
            // CONTENT §4.1 "가장 닮은 작품 · 일치도" (only once that model is in the catalogue)
            var catalogue = Catalogue();
            var ids = new HashSet<string>(BookCatalog.Books.SelectMany(b => b.Models).Select(x => x.Id));
            foreach (var (id, nearest, value) in new[] { ("icecream", "blintz", 0.699), ("tie", "tulip", 0.772), ("penguin", "sailboat", 0.757), ("bird", "whale", 0.767) })
            {
                if (!ids.Contains(nearest)) continue;
                double v = Math.Max(catalogue.Score(M(id).ReferenceState, nearest), catalogue.Score(ModelCatalog.Find(nearest).ReferenceState, id));
                Assert.AreEqual(value, v, PairTol, id + " – " + nearest);
            }
        }

        [Test]
        public void B5Model_ReferenceStateIsTheEngineResultOfTheSteps()
        {
            foreach (var m in B5.Models)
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
