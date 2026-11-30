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
    // B1 「첫걸음」 [T3, ORIGAMI-044] — F-007 AC-01 (B1 part), CONTENT §1·§2·§3.1·§4.4, D-310~D-312.
    // Expected values are CONTENT literals (6-digit values ±1e-4). B1 page numbers are literals (ARCHITECTURE §15.9 rule 3).
    public class Book1CatalogTests
    {
        private const double Lit = 1e-4;       // CONTENT 6-digit literals
        private const double LineKeep = 1e-5;  // D-312 ②: the magnet does not move the fold line of an exact input
        private static readonly double T = Math.Sqrt(2) - 1;

        private static BookDefinition B1 => BookCatalog.Find("B1");
        private static ModelDefinition M(string id) => B1.Models.Single(m => m.Id == id);
        private static Vec2 V(double x, double y) => new Vec2(x, y);

        // ------------------------------------------------------------------------------------------------ F-007 AC-01 (B1)

        [Test]
        public void F007_AC01_B1Layout()
        {
            var b = B1;
            Assert.AreEqual(27, b.PageCount);
            CollectionAssert.AreEqual(new[] { "plane", "house", "envelope", "hat" }, b.Models.Select(m => m.Id).ToArray());
            Assert.AreEqual(BookPageKind.Contents, b.KindOf(0));
            Assert.AreEqual(BookPageKind.Symbols, b.KindOf(1));
            // (model, cover, complete): plane 2~9, house 10~16 (same numbers as v2), then envelope, hat (CONTENT §3.1)
            foreach (var (id, cover, complete) in new[] { ("plane", 2, 9), ("house", 10, 16), ("envelope", 17, 21), ("hat", 22, 26) })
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
            Assert.AreEqual(4, b.StepAt(6), "F-007 AC-02: B1 6 = plane step 4");
            Assert.AreEqual(1, b.StepAt(3), "F-007 AC-02: B1 3 = plane step 1");
        }

        [TestCase(-1, 0)]
        [TestCase(0, 0)]
        [TestCase(1, 0)]
        [TestCase(17, 16)]
        [TestCase(16, 16)]
        [TestCase(25, 24)]
        [TestCase(26, 26)]
        [TestCase(27, 26)]
        [TestCase(99, 26)]
        public void F007_AC04_B1ClampToSpread(int page, int expected) => Assert.AreEqual(expected, B1.ClampToSpread(page));

        // ------------------------------------------------------------------------------------------------ CONTENT §1 / §4.4

        [Test]
        public void B1Models_MatchContentSection1()
        {
            // (id, name, base, difficulty ★ (§4.4), actions, folds, rotation, overview)
            var expected = new[]
            {
                ("plane", "종이비행기", 6, 3, 6, 5, "가운데 자국 → 위 모서리 둘 → 비스듬한 변 둘 → 반"),
                ("house", "집", 8, 2, 5, 3, "반 → 자국 둘 → 지붕 둘"),
                ("envelope", "편지봉투", 5, 1, 3, 2, "비행기 1~3단계: 가운데 자국 → 위 모서리 둘 → 뾰족한 오각형"),
                ("hat", "고깔모자", 5, 1, 3, 2, "삼각형 → 가운데 자국 → 직각 꼭짓점을 긴 변 너머로"),
            };
            for (int i = 0; i < expected.Length; i++)
            {
                var (id, name, basePrice, diff, actions, folds, overview) = expected[i];
                var m = B1.Models[i];
                Assert.AreEqual(id, m.Id);
                Assert.AreEqual(i + 1, m.Order, id);
                Assert.AreEqual(name, m.DisplayName, id);
                Assert.AreEqual("B1", m.BookId, id);
                Assert.IsTrue(m.Sellable, id);
                Assert.AreEqual(basePrice, m.BasePrice, id);
                Assert.AreEqual(diff, m.Difficulty, id);
                Assert.AreEqual(actions, m.ActionCount, id);
                Assert.AreEqual(folds, m.FoldCount, id);
                Assert.AreEqual(0.0, m.CoverRotationDeg, 1e-12, id);
                Assert.AreEqual(overview, m.Techniques, id);
                Assert.AreEqual(m.Steps.Count, m.StepTexts.Count, id);
                Assert.IsTrue(m.Steps.All(s => s.Layers == 0), id + ": no 위 N겹 step");
                Assert.IsTrue(m.Steps.All(s => !s.Mountain), id + ": no mountain fold");
            }
            Assert.AreEqual(ModelIds.Envelope, "envelope");
            Assert.AreEqual(ModelIds.Hat, "hat");
        }

        // ------------------------------------------------------------------------------------------------ CONTENT §2 (D-312 ①~③)

        private static readonly Dictionary<string, (string Kinds, string Magnets, double[][] Lines, string[] Texts)> Section2 =
            new Dictionary<string, (string, string, double[][], string[])>
            {
                ["plane"] = ("CFFFFF", "PMPMPP",
                    new[] { L(0, -1, 0, 1), L(-1, 0, 0, 1), L(0, 1, 1, 0), L(-2 * T, -1, 0, 1), L(0, 1, 2 * T, -1), L(0, -1, 0, 1) },
                    new[]
                    {
                        "왼쪽 변을 오른쪽 변에 맞춰 반으로 접었다가 펴요. 가운데 세로 자국이 생겨요. (Ctrl을 누른 채 놓기)",
                        "왼쪽 위 모서리를 가운데 자국 위, 종이 한가운데로 접어요.",
                        "오른쪽 위 모서리도 같은 점(왼쪽 모서리 끝)으로 접어요.",
                        "왼쪽 비스듬한 변을 가운데 자국에 맞춰 접어요. 접는 선은 위 꼭짓점에서 시작해요.",
                        "오른쪽도 똑같이. 모서리를 왼쪽 모서리 끝에 맞춰요.",
                        "가운데 자국을 따라 반으로 접어요.",
                    }),
                ["house"] = ("FCCFF", "PPPLL",
                    new[] { L(-1, 0, 1, 0), L(0, -1, 0, 0), L(1, -0.5, -1, -0.5), L(-1, -0.5, 0, 0), L(0, 0, 1, -0.5) },
                    new[]
                    {
                        "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요. 가로로 긴 직사각형이 돼요.",
                        "왼쪽 변을 오른쪽 변에 맞춰 접었다 펴서 가운데 세로 자국을 만들어요(두 겹 함께).",
                        "아래쪽 변을 위쪽 변에 맞춰 접었다 펴서 가로 자국을 만들어요.",
                        "왼쪽 위 모서리를 접어 내려요. 접는 선이 위쪽 변의 세로 자국 끝과 왼쪽 변의 가로 자국 끝을 지나요.",
                        "오른쪽도 똑같이. 지붕 완성!",
                    }),
                ["envelope"] = ("CFF", "PMP",
                    new[] { L(0, -1, 0, 1), L(-1, 0, 0, 1), L(0, 1, 1, 0) },
                    new[]
                    {
                        "왼쪽 변을 오른쪽 변에 맞춰 반으로 접었다가 펴요. 가운데 세로 자국이 생겨요.",
                        "왼쪽 위 모서리를 가운데 자국 위, 종이 한가운데로 접어요.",
                        "오른쪽 위 모서리도 같은 점(왼쪽 모서리 끝)으로 접어요. 뾰족한 봉투 덮개 완성!",
                    }),
                ["hat"] = ("FCF", "PP-",
                    new[] { L(-1, 1, 1, -1), L(-1, -1, 0, 0), L(0.2, -1, -1, 0.2) },
                    new[]
                    {
                        "대각선으로 반 접어 삼각형을 만들어요. 긴 변이 모자 챙이에요.",
                        "삼각형을 반으로 접었다 펴서 가운데 자국을 만들어요. 모자의 한가운데 선이에요.",
                        "직각 꼭짓점을 가운데 자국을 따라 긴 변 너머로 접어 올려요. 접는 선은 두 짧은 변 위, 꼭짓점에서 12cm인 곳을 지나요. 고깔모자 완성!",
                    }),
            };

        private static double[] L(double ax, double ay, double bx, double by) => new[] { ax, ay, bx, by };

        [Test]
        public void B1Steps_ActionsAndDropPointsMatchContentSection2()
        {
            // (grab, drop) per step, CONTENT §2 "동작" column
            var expected = new Dictionary<string, Vec2[][]>
            {
                ["plane"] = new[]
                {
                    P(V(-1, 1), V(1, 1)), P(V(-1, 1), V(0, 0)), P(V(1, 1), V(0, 0)), P(V(-1, 0), V(0, -T)), P(V(1, 0), V(0, -T)),
                    P(V(-2 * T, -1), V(2 * T, -1)),
                },
                ["house"] = new[] { P(V(-1, 1), V(-1, -1)), P(V(-1, 0), V(1, 0)), P(V(-1, -1), V(-1, 0)), P(V(-1, 0), V(-0.6, -0.8)), P(V(1, 0), V(0.6, -0.8)) },
                ["envelope"] = new[] { P(V(-1, 1), V(1, 1)), P(V(-1, 1), V(0, 0)), P(V(1, 1), V(0, 0)) },
                ["hat"] = new[] { P(V(1, 1), V(-1, -1)), P(V(-1, 1), V(1, -1)), P(V(-1, -1), V(0.2, 0.2)) },
            };
            foreach (var kv in expected)
            {
                var m = M(kv.Key);
                Assert.AreEqual(kv.Value.Length, m.Steps.Count, kv.Key);
                for (int i = 0; i < kv.Value.Length; i++)
                {
                    string what = kv.Key + " step " + (i + 1);
                    Close(kv.Value[i][0], m.Steps[i].Grab, 1e-12, what + " grab");
                    Close(kv.Value[i][1], m.Steps[i].Drop, 1e-12, what + " drop");
                    Assert.AreEqual(Section2[kv.Key].Kinds[i] == 'C' ? FoldStepKind.Crease : FoldStepKind.Fold, m.Steps[i].Kind, what);
                }
            }
        }

        private static Vec2[] P(Vec2 g, Vec2 d) => new[] { g, d };

        [Test]
        public void B1Steps_LinesMagnetsAndTextsMatchContentSection2()
        {
            foreach (var kv in Section2)
            {
                var m = M(kv.Key);
                var (kinds, magnets, lines, texts) = kv.Value;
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

        [Test]
        public void B1Models_ExactReferenceIsStar3Of100_AmongAllCatalogueModels()
        {
            // D-312 ④ (with every model now in the books as candidates): Ref(m) → m ★3, 100 %.
            var all = BookCatalog.Books.SelectMany(b => b.Models).ToList();
            var catalogue = new RecognitionCatalog(all.Select(x => new KeyValuePair<string, PaperState>(x.Id, x.ReferenceState)));
            var candidates = BookCatalog.ModelIdsOf(BookIds.Shelf);
            foreach (var m in B1.Models)
            {
                var r = Recognizer.Recognize(m.ReferenceState, candidates, catalogue);
                Assert.AreEqual(m.Id, r.ModelId, m.Id);
                Assert.AreEqual(Grade.Star3, r.Grade, m.Id);
                Assert.AreEqual(100, r.Percent, m.Id);
                Assert.AreEqual(1.0, r.Score, 0.005, m.Id);
                // the new B1 models are not mistaken for each other: every other model scores below the 0.81 margin (F-009 AC-02)
                foreach (var other in all.Where(o => o.Id != m.Id && (m.Id == "envelope" || m.Id == "hat" || o.Id == "envelope" || o.Id == "hat")))
                    Assert.Less(catalogue.Score(m.ReferenceState, other.Id), 0.81, m.Id + " vs " + other.Id);
            }
        }

        [Test]
        public void B1Model_ReferenceStateIsTheEngineResultOfTheSteps()
        {
            foreach (var m in B1.Models)
            {
                var s = PaperState.Initial;
                foreach (var step in m.Steps) s = FoldPlanner.Apply(s, step);
                Assert.AreEqual(s.Facets.Count, m.ReferenceState.Facets.Count, m.Id);
                Assert.AreEqual(s.Creases.Count, m.ReferenceState.Creases.Count, m.Id);
                Assert.AreEqual(s.TotalArea(), m.ReferenceState.TotalArea(), 1e-9, m.Id);
            }
            // envelope = plane steps 1~3 (CONTENT §3.2 "공통 앞부분"): the same states before every step
            for (int n = 1; n <= 4; n++)
                Assert.AreEqual(M("plane").StateBeforeStep(n).Facets.Count, M("envelope").StateBeforeStep(n).Facets.Count, "step " + n);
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
