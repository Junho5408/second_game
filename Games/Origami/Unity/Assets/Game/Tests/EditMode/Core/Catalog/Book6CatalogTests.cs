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
    // B6 「여름밤」 [T9, ORIGAMI-050] — F-007 AC-01 (B6 part), CONTENT §1·§2·§3.1·§4.1·§4.2·§4.4, D-310~D-312.
    // Book order blintz, tulip, star, cicada. tulip and cicada are the v2 sequences letter for letter (CONTENT C-1);
    // blintz = the blintz base (BookAuthoring.Blintz), star = blintz + four 위 1겹 flaps (Python _flapout, drop (±0.88, ±0.88)).
    // Expected values are CONTENT literals (6-digit values ±1e-4); pair values are CONTENT §4.1 grid values ±0.01.
    public class Book6CatalogTests
    {
        private const double Lit = 1e-4;       // CONTENT 6-digit literals
        private const double LineKeep = 1e-5;  // D-312 ②: the magnet does not move the fold line of an exact input
        private const double PairTol = 0.01;   // D-312 ⑤: CONTENT §4.1 grid value ±0.01
        private const double PairMax = 0.81;   // F-009 AC-02 test bound

        private static BookDefinition B6 => BookCatalog.Find("B6");
        private static ModelDefinition M(string id) => B6.Models.Single(m => m.Id == id);
        private static Vec2 V(double x, double y) => new Vec2(x, y);

        // ------------------------------------------------------------------------------------------------ F-007 AC-01 (B6)

        [Test]
        public void F007_AC01_B6Layout()
        {
            var b = B6;
            Assert.AreEqual(41, b.PageCount, "CONTENT §3.1: B6 41쪽");
            Assert.AreEqual(21, (b.PageCount + 1) / 2, "CONTENT §3.1: 펼침 21");
            Assert.AreEqual(2 + b.Models.Sum(m => m.ActionCount + 2), b.PageCount);
            CollectionAssert.AreEqual(new[] { "blintz", "tulip", "star", "cicada" }, b.Models.Select(m => m.Id).ToArray());
            Assert.AreEqual(BookPageKind.Contents, b.KindOf(0));
            Assert.AreEqual(BookPageKind.Symbols, b.KindOf(1));
            // (model, cover, complete) — CONTENT §3.1: blintz 2, tulip 10, star 17, cicada 29
            foreach (var (id, cover, complete) in new[] { ("blintz", 2, 9), ("tulip", 10, 16), ("star", 17, 28), ("cicada", 29, 40) })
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
        [TestCase(10, 10)]
        [TestCase(17, 16)]
        [TestCase(29, 28)]
        [TestCase(40, 40)]
        [TestCase(41, 40)]
        [TestCase(99, 40)]
        public void F007_AC04_B6ClampToSpread(int page, int expected) => Assert.AreEqual(expected, B6.ClampToSpread(page));

        // ------------------------------------------------------------------------------------------------ CONTENT §1 / §4.4

        [Test]
        public void B6Models_MatchContentSection1()
        {
            // (id, name, base, difficulty ★ (§4.4), actions, folds, 위 N겹 steps, mountain steps, cover rotation, overview)
            var expected = new[]
            {
                ("blintz", "방석", 30, 2, 6, 4, 0, 0, 0.0, "두 대각선 자국 → 네 모서리를 한가운데로"),
                ("tulip", "튤립", 36, 3, 5, 5, 2, 0, 45.0, "다이아몬드 기본형 → 위 2겹 꽃잎 둘"),
                ("star", "별", 44, 3, 10, 8, 4, 0, 0.0, "방석 → 덮개 넷을 위 1겹씩 바깥으로(뿔)"),
                ("cicada", "매미", 52, 4, 10, 8, 2, 2, 45.0, "다이아몬드 → 자국 둘 → 위 2겹 날개 둘 → 머리 → 옆 둘 산접기"),
            };
            int first = ModelCatalog.Models.ToList().FindIndex(m => m.Id == "blintz");
            Assert.AreEqual(20, first, "CONTENT §1: blintz is catalogue #21");
            for (int i = 0; i < expected.Length; i++)
            {
                var (id, name, basePrice, diff, actions, folds, layered, mountains, rotation, overview) = expected[i];
                var m = B6.Models[i];
                Assert.AreEqual(id, m.Id);
                Assert.AreEqual(first + i + 1, m.Order, id + ": catalogue order follows the book order");
                Assert.AreSame(m, ModelCatalog.Find(id), id);
                Assert.AreEqual(name, m.DisplayName, id);
                Assert.AreEqual("B6", m.BookId, id);
                Assert.AreEqual("B6", BookCatalog.BookOf(id), id);
                Assert.IsTrue(m.Sellable, id);
                Assert.AreEqual(basePrice, m.BasePrice, id);
                Assert.AreEqual(diff, m.Difficulty, id);
                Assert.AreEqual(actions, m.ActionCount, id);
                Assert.AreEqual(folds, m.FoldCount, id);
                Assert.AreEqual(rotation, m.CoverRotationDeg, 1e-12, id);
                Assert.AreEqual(overview, m.Techniques, id);
                Assert.AreEqual(m.Steps.Count, m.StepTexts.Count, id);
                Assert.AreEqual(layered, m.Steps.Count(s => s.Layers != 0), id + ": 위 N겹 steps");
                Assert.AreEqual(mountains, m.Steps.Count(s => s.Mountain), id + ": mountain folds");
            }
            Assert.AreEqual("blintz", ModelIds.Blintz);
            Assert.AreEqual("star", ModelIds.Star);
        }

        // ------------------------------------------------------------------------------------------------ CONTENT §2 (D-312 ①~③)

        private const string BlintzBase1 = "왼쪽 아래 모서리를 오른쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.";
        private const string BlintzBase2 = "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 접었다 펴요. 두 자국이 만나는 점이 종이 한가운데예요.";
        private const string BlintzBase3 = "왼쪽 아래 모서리를 한가운데 점으로 접어요.";
        private const string BlintzBase4 = "오른쪽 아래 모서리도 한가운데로.";
        private const string BlintzBase5 = "오른쪽 위 모서리도 한가운데로.";

        private static readonly Vec2[][] BlintzActions =
        {
            P(V(-1, -1), V(1, 1)), P(V(1, -1), V(-1, 1)), P(V(-1, -1), V(0, 0)), P(V(1, -1), V(0, 0)), P(V(1, 1), V(0, 0)), P(V(-1, 1), V(0, 0)),
        };

        private static readonly double[][] BlintzLines =
        {
            L(1, -1, -1, 1), L(1, 1, -1, -1), L(0, -1, -1, 0), L(1, 0, 0, -1), L(0, 1, 1, 0), L(-1, 0, 0, 1),
        };

        // (kinds C/F, magnets P/L/M/−, layers per step, mountain per step, actions, lines, texts)
        private static readonly Dictionary<string, (string Kinds, string Magnets, string Layers, string Mountain, Vec2[][] Actions, double[][] Lines, string[] Texts)> Section2 =
            new Dictionary<string, (string, string, string, string, Vec2[][], double[][], string[])>
            {
                ["blintz"] = ("CCFFFF", "PPPPPP", "000000", "------", BlintzActions, BlintzLines,
                    new[] { BlintzBase1, BlintzBase2, BlintzBase3, BlintzBase4, BlintzBase5, "왼쪽 위 모서리도 한가운데로. 방석 완성!" }),
                ["tulip"] = ("FFFFF", "PPP-L", "00022", "-----",
                    new[]
                    {
                        P(V(1, 1), V(-1, -1)), P(V(-1, 1), V(-1, -1)), P(V(1, -1), V(-1, -1)), P(V(-1, -1), V(0.689655, -0.275862)),
                        P(V(-1, -1), V(-0.275862, 0.689655)),
                    },
                    new[] { L(-1, 1, 1, -1), L(-1, 0, 0, 0), L(0, 0, 0, -1), L(0, -1, -0.428572, 0), L(0.386473, -0.594203, -1, 0) },
                    new[]
                    {
                        "대각선으로 반 접어 삼각형을 만들어요.",
                        "왼쪽 위 꼭짓점을 직각 꼭짓점에 맞춰 접어요.",
                        "오른쪽 꼭짓점도 같은 점으로. 작은 정사각형(다이아몬드 기본형)이 돼요.",
                        "맨 위 덮개(2겹)만 집어서 끝을 오른쪽 바깥으로 접어 꽃잎을 만들어요. 접는 선은 오른쪽 아래 꼭짓점에서 가운데 대각선 위 (−0.3,−0.3)(꼭짓점 C에서 대각선을 따라 9.9cm)을 지나요. 아래 바닥은 그대로!",
                        "남은 덮개(2겹)도 똑같이. 접는 선은 왼쪽 위 꼭짓점과, 첫 꽃잎 접는 선이 대각선과 만난 점을 지나요.",
                    }),
                ["star"] = ("CCFFFFFFFF", "PPPPPP---L", "0000001111", "----------",
                    BlintzActions.Concat(new[]
                    {
                        P(V(0, 0), V(-0.88, 0.88)), P(V(0, 0), V(0.88, 0.88)), P(V(0, 0), V(0.88, -0.88)), P(V(0, 0), V(-0.88, -0.88)),
                    }).ToArray(),
                    BlintzLines.Concat(new[]
                    {
                        L(0.06, 0.94, -0.94, -0.06), L(0.94, -0.06, -0.06, 0.94), L(-0.06, -0.94, 0.94, 0.06), L(-0.94, 0.06, 0.06, -0.94),
                    }).ToArray(),
                    new[]
                    {
                        BlintzBase1, BlintzBase2, BlintzBase3, BlintzBase4, BlintzBase5,
                        "왼쪽 위 모서리도 한가운데로. 방석 기본형이에요.",
                        "가운데에서 맨 위 1겹(마지막에 접은 덮개)만 집어 끝을 왼쪽 위 바깥으로 접어 별의 첫 뿔을 만들어요. 접는 선은 덮개 바깥 변과 나란히, 변에서 0.85cm 안쪽이에요.",
                        "다음 덮개도 맨 위 1겹만 집어 오른쪽 위 바깥으로 똑같이 접어요.",
                        "다음 덮개는 오른쪽 아래 바깥으로.",
                        "마지막 덮개는 왼쪽 아래 바깥으로. 별 완성!",
                    }),
                ["cicada"] = ("FFFCCFFFFF", "PPPPP-LPPP", "0000022000", "--------MM",
                    new[]
                    {
                        P(V(1, 1), V(-1, -1)), P(V(-1, 1), V(-1, -1)), P(V(1, -1), V(-1, -1)), P(V(-1, 0), V(0, -1)), P(V(-1, 0), V(0, 0)),
                        P(V(-1, -1), V(0.453858, -0.108926)), P(V(-1, -1), V(-0.108926, 0.453858)), P(V(-1, -1), V(-0.38, -0.38)),
                        P(V(-1, 0), V(-0.5, -0.5)), P(V(0, -1), V(-0.5, -0.5)),
                    },
                    new[]
                    {
                        L(-1, 1, 1, -1), L(-1, 0, 0, 0), L(0, 0, 0, -1), L(-1, -1, 0, 0), L(-0.5, -1, -0.5, 0), L(0, -1, -0.612903, 0),
                        L(0.150257, -0.704996, -1, 0), L(-0.38, -1, -1, -0.38), L(-0.94, -0.44, -0.139167, 0.360833),
                        L(0.360833, -0.139167, -0.44, -0.94),
                    },
                    new[]
                    {
                        "대각선으로 반 접어 삼각형.",
                        "왼쪽 위 꼭짓점을 직각 꼭짓점 C에 맞춰요.",
                        "오른쪽 꼭짓점도 C로. 다이아몬드 기본형.",
                        "다이아몬드를 대각선으로 반 접었다 펴서 몸통 가운데 자국을 만들어요.",
                        "왼쪽 변을 오른쪽 변에 맞춰 접었다 펴서 세로 자국을 만들어요. 두 자국이 가운데 (−0.5,−0.5)에서 만나요(9·10단계 기준점).",
                        "맨 위 덮개(2겹)만 집어 끝 C를 오른쪽 바깥으로 접어 날개를 만들어요. 접는 선은 오른쪽 아래 꼭짓점에서 대각선 자국 위 (−0.38,−0.38)(C에서 대각선을 따라 8.8cm)을 지나요. 아래 바닥은 그대로!",
                        "남은 덮개(2겹)로 반대쪽 날개. 접는 선은 왼쪽 위 꼭짓점과, 첫 날개 선이 대각선 자국과 만난 점을 지나요.",
                        "머리: 바닥에 남은 C 끝을 두 날개 선이 만난 점까지 접어 올려요.",
                        "왼쪽 옆 꼭짓점을 뒤로 접어 두 자국이 만나는 가운데 점에 맞춰요.",
                        "오른쪽 옆도 뒤로 같은 점에 맞춰요. 매미 완성!",
                    }),
            };

        private static double[] L(double ax, double ay, double bx, double by) => new[] { ax, ay, bx, by };
        private static Vec2[] P(Vec2 g, Vec2 d) => new[] { g, d };

        [Test]
        public void B6Steps_ActionsLayersAndDropPointsMatchContentSection2()
        {
            foreach (var kv in Section2)
            {
                var m = M(kv.Key);
                var (kinds, _, layers, mountain, actions, _, _) = kv.Value;
                Assert.AreEqual(actions.Length, m.Steps.Count, kv.Key);
                for (int i = 0; i < actions.Length; i++)
                {
                    string what = kv.Key + " step " + (i + 1);
                    Close(actions[i][0], m.Steps[i].Grab, 1e-12, what + " grab");
                    Close(actions[i][1], m.Steps[i].Drop, 1e-12, what + " drop");
                    Assert.AreEqual(kinds[i] == 'C' ? FoldStepKind.Crease : FoldStepKind.Fold, m.Steps[i].Kind, what);
                    Assert.AreEqual(layers[i] - '0', m.Steps[i].Layers, what + " layers (0 = 전체)");
                    Assert.AreEqual(mountain[i] == 'M', m.Steps[i].Mountain, what + " mountain");
                }
            }
        }

        [Test]
        public void Star_IsTheBlintzBasePlusFourTop1Flaps()
        {
            // CONTENT §3.2: star 1~6 = blintz 1~6 (the same step pictures are reused).
            var blintz = M("blintz");
            var star = M("star");
            for (int i = 0; i < blintz.Steps.Count; i++)
            {
                Assert.AreEqual(blintz.Steps[i].Kind, star.Steps[i].Kind, "step " + (i + 1));
                Assert.AreEqual(blintz.Steps[i].Grab, star.Steps[i].Grab, "step " + (i + 1));
                Assert.AreEqual(blintz.Steps[i].Drop, star.Steps[i].Drop, "step " + (i + 1));
                Assert.AreEqual(blintz.Steps[i].Layers, star.Steps[i].Layers, "step " + (i + 1));
            }
            // tulip 1~3 = cicada 1~3 (diamond base)
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(M("tulip").Steps[i].Grab, M("cicada").Steps[i].Grab, "diamond step " + (i + 1));
                Assert.AreEqual(M("tulip").Steps[i].Drop, M("cicada").Steps[i].Drop, "diamond step " + (i + 1));
            }
            // The blintz base outline is the diamond |x| + |y| ≤ 1 (area 2; CONTENT §4.1 윤곽 넓이 2.008 on the grid);
            // the star's flaps stick out of it (CONTENT §4.1 윤곽 넓이 3.157).
            Assert.AreEqual(2.0, Outline.FromState(blintz.ReferenceState).Area, 0.01);
            Assert.AreEqual(3.157, Outline.FromState(star.ReferenceState).Area, 0.01);
        }

        [Test]
        public void B6Steps_LinesMagnetsAndTextsMatchContentSection2()
        {
            foreach (var kv in Section2)
            {
                var m = M(kv.Key);
                var (kinds, magnets, _, _, _, lines, texts) = kv.Value;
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
        public void B6Models_ExactReferenceIsStar3Of100_AlsoAfterTheMagnets()
        {
            // D-312 ④: Ref(m) → m ★3 100 %, and folding the book with every drop through R-021 gives the same result.
            // tulip and cicada keep their v2 6-digit drop literals (CONTENT C-1, D-111): the step-5/7 line magnet moves such a drop by
            // < 1e-5 along the same fold line, which can cost the last percent (tulip snapped = ★3 99 %) — for those two the snapped
            // check is model + ★3 + score ±0.01; blintz and star (exact drops) must stay at 100 % after the magnets too.
            var catalogue = Catalogue();
            var candidates = BookCatalog.ModelIdsOf(BookIds.Shelf);
            foreach (var m in B6.Models)
            {
                bool v2Literal = m.Id == "tulip" || m.Id == "cicada";
                foreach (var (state, how) in new[] { (m.ReferenceState, "exact"), (Snapped(m), "snapped") })
                {
                    var r = Recognizer.Recognize(state, candidates, catalogue);
                    Assert.AreEqual(m.Id, r.ModelId, m.Id + " " + how);
                    Assert.AreEqual(Grade.Star3, r.Grade, m.Id + " " + how);
                    if (how == "exact" || !v2Literal)
                    {
                        Assert.AreEqual(100, r.Percent, m.Id + " " + how);
                        Assert.AreEqual(1.0, r.Score, 0.005, m.Id + " " + how);
                    }
                    else
                    {
                        Assert.AreEqual(1.0, r.Score, 0.01, m.Id + " " + how);
                    }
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

        // CONTENT §4.1 pair values (`balance_check.py recog`, `_pair_table`: max of both directions, grid 0.004) of each B6 model
        // against every other catalogue model.
        private static readonly Dictionary<string, Dictionary<string, double>> Pairs = new Dictionary<string, Dictionary<string, double>>
        {
            ["blintz"] = Row("plane=0.362 house=0.608 envelope=0.642 hat=0.354 pencil=0.677 rocket=0.617 crown=0.480 cup=0.341 rabbit=0.563 fox=0.464 cat=0.578 dog=0.517 sailboat=0.616 fish=0.375 whale=0.379 boat=0.549 icecream=0.699 tie=0.619 penguin=0.727 bird=0.404 tulip=0.705 star=0.636 cicada=0.343 dragon=0.304"),
            ["tulip"] = Row("plane=0.453 house=0.561 envelope=0.494 hat=0.438 pencil=0.669 rocket=0.677 crown=0.460 cup=0.459 rabbit=0.685 fox=0.611 cat=0.653 dog=0.611 sailboat=0.569 fish=0.506 whale=0.464 boat=0.587 icecream=0.662 tie=0.772 penguin=0.637 bird=0.525 blintz=0.705 star=0.464 cicada=0.453 dragon=0.404"),
            ["star"] = Row("plane=0.250 house=0.431 envelope=0.768 hat=0.394 pencil=0.459 rocket=0.499 crown=0.317 cup=0.217 rabbit=0.500 fox=0.304 cat=0.502 dog=0.461 sailboat=0.633 fish=0.239 whale=0.339 boat=0.351 icecream=0.557 tie=0.442 penguin=0.648 bird=0.329 blintz=0.636 tulip=0.464 cicada=0.219 dragon=0.210"),
            ["cicada"] = Row("plane=0.483 house=0.411 envelope=0.230 hat=0.392 pencil=0.439 rocket=0.391 crown=0.423 cup=0.742 rabbit=0.403 fox=0.666 cat=0.428 dog=0.451 sailboat=0.305 fish=0.666 whale=0.428 boat=0.550 icecream=0.374 tie=0.468 penguin=0.337 bird=0.503 blintz=0.343 tulip=0.453 star=0.219 dragon=0.476"),
        };

        private static Dictionary<string, double> Row(string row) =>
            row.Split(' ').Select(kv => kv.Split('=')).ToDictionary(p => p[0], p => double.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));

        [Test]
        public void B6Models_PairScoresMatchContentSection4_1_AndStayBelow081()
        {
            var catalogue = Catalogue();
            var all = BookCatalog.Books.SelectMany(b => b.Models).ToList();
            int checkedPairs = 0;
            foreach (var m in B6.Models)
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
            Assert.AreEqual(4 * 24, checkedPairs, "each B6 model against the 24 other catalogue models");
        }

        [Test]
        public void B6Models_NearestNeighbourIsContentSection4_1()
        {
            // CONTENT §4.1 "가장 닮은 작품 · 일치도"
            var catalogue = Catalogue();
            var all = BookCatalog.Books.SelectMany(b => b.Models).ToList();
            foreach (var (id, nearest, value) in new[] { ("blintz", "penguin", 0.727), ("tulip", "tie", 0.772), ("star", "envelope", 0.768), ("cicada", "cup", 0.742) })
            {
                var m = M(id);
                double v = Math.Max(catalogue.Score(m.ReferenceState, nearest), catalogue.Score(ModelCatalog.Find(nearest).ReferenceState, id));
                Assert.AreEqual(value, v, PairTol, id + " – " + nearest);
                double max = all.Where(o => o.Id != id)
                    .Max(o => Math.Max(catalogue.Score(m.ReferenceState, o.Id), catalogue.Score(o.ReferenceState, id)));
                Assert.AreEqual(value, max, PairTol, id + ": the nearest model's value is the row maximum");
            }
        }

        [Test]
        public void B6_TopNLayersAreNeeded_ContentSection4_2()
        {
            // CONTENT §4.2: tulip with 전체 겹 petals → 0.396 vs tulip (not recognised); star with 전체 겹 flaps → invalid
            // ("접는 선이 종이 밖이에요"); cicada with 전체 겹 wings → invalid ("접히는 부분이 없어요").
            var catalogue = Catalogue();
            var tulip = FullLayers(M("tulip"), out var tulipError);
            Assert.AreEqual(FoldError.None, tulipError, "tulip all-layers sequence is valid");
            Assert.AreEqual(0.396, catalogue.Score(tulip, "tulip"), PairTol);
            Assert.Less(catalogue.Score(tulip, "tulip"), 0.85);
            FullLayers(M("star"), out var starError);
            Assert.AreEqual(FoldError.LineOutsidePaper, starError);
            FullLayers(M("cicada"), out var cicadaError);
            Assert.AreEqual(FoldError.NothingToFold, cicadaError);
        }

        /// <summary>Applies the model's sequence with every 위 N겹 step changed to 전체 겹; stops at the first invalid step.</summary>
        internal static PaperState FullLayers(ModelDefinition m, out FoldError error)
        {
            var s = PaperState.Initial;
            foreach (var step in m.Steps)
            {
                var plan = step.Kind == FoldStepKind.Crease
                    ? FoldPlanner.PlanCrease(s, step.Grab, step.Drop, 0)
                    : FoldPlanner.PlanFold(s, step.Grab, step.Drop, step.Mountain, 0);
                if (!plan.Valid)
                {
                    error = plan.Error;
                    return s;
                }
                s = plan.Result;
            }
            error = FoldError.None;
            return s;
        }

        [Test]
        public void B6Model_ReferenceStateIsTheEngineResultOfTheSteps()
        {
            foreach (var m in B6.Models)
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
