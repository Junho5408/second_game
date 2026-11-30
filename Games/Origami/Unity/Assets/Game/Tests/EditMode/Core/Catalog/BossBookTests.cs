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
    // BOSS 「마지막 쪽」 + dragon [T6, ORIGAMI-047] — CONTENT §1 (row 25), §2 `dragon`, §3.1·§3.2·§3.4, §4.3 T-02, D-310~D-312, A3-12, A3-14.
    // Expected values are CONTENT literals (6-digit values ±1e-4); t-points use the exact formulas of D-312.
    public class BossBookTests
    {
        private const double Lit = 1e-4;       // CONTENT 6-digit literals
        private const double LineKeep = 1e-5;  // D-312 ②: the magnet does not move the fold line of an exact input
        private static readonly double T = Math.Sqrt(2) - 1;

        private static BookDefinition Boss => BookCatalog.Find(BookIds.Boss);
        private static ModelDefinition Dragon => Boss.Models.Single(m => m.Id == ModelIds.Dragon);
        private static Vec2 V(double x, double y) => new Vec2(x, y);

        // ------------------------------------------------------------------------------------------------ book (CONTENT §3.1·§3.2)

        [Test]
        public void BossBook_Layout_12PagesNoteSymbolsDragonCover2()
        {
            var b = Boss;
            Assert.AreEqual("마지막 쪽", b.DisplayName);
            Assert.AreEqual(7, b.Order);
            Assert.AreEqual(0, b.Price);
            Assert.IsFalse(b.InitiallyOwned);
            Assert.IsFalse(b.Sellable);
            Assert.AreEqual("S10", b.MarginBeatId);
            CollectionAssert.AreEqual(new[] { "dragon" }, b.Models.Select(m => m.Id).ToArray());
            Assert.AreEqual(12, b.PageCount, "CONTENT §3.1: 12 pages, 6 spreads");
            Assert.AreEqual(BookPageKind.Note, b.KindOf(0), "A3-12: page 0 is the master's note");
            Assert.AreEqual(BookPageKind.Symbols, b.KindOf(1));
            Assert.AreEqual(2, b.CoverPage("dragon"));
            Assert.AreEqual(BookPageKind.Cover, b.KindOf(2));
            for (int p = 3; p <= 10; p++)
            {
                Assert.AreEqual(BookPageKind.Step, b.KindOf(p), "page " + p);
                Assert.AreEqual(p - 2, b.StepAt(p), "page " + p);
                Assert.AreEqual("dragon", b.ModelAt(p), "page " + p);
            }
            Assert.AreEqual(BookPageKind.Complete, b.KindOf(11));
            Assert.AreEqual(10, b.ClampToSpread(11));
            Assert.AreEqual(10, b.ClampToSpread(99));
            Assert.AreEqual(0, b.ClampToSpread(-5));
        }

        // ------------------------------------------------------------------------------------------------ model (CONTENT §1 row 25)

        [Test]
        public void Dragon_MatchesContentSection1()
        {
            var m = Dragon;
            Assert.AreEqual("dragon", ModelIds.Dragon);
            Assert.AreEqual("미완의 종이 용", m.DisplayName);
            Assert.AreEqual(BookIds.Boss, m.BookId);
            Assert.IsFalse(m.Sellable, "not sold");
            Assert.AreEqual(0, m.BasePrice, "D-311: dragon 0");
            Assert.AreEqual(4, m.Difficulty, "CONTENT §4.4 ★★★★");
            Assert.AreEqual(8, m.ActionCount);
            Assert.AreEqual(7, m.FoldCount);
            Assert.AreEqual(0.0, m.CoverRotationDeg, 1e-12);
            Assert.AreEqual("연 → 겹연 → 대각선으로 반 산접기 → 머리(산)·꼬리(골)", m.Techniques);
            Assert.AreEqual(2, m.Steps.Count(s => s.Mountain), "산접기 2");
            Assert.IsTrue(m.Steps.All(s => s.Layers == 0), "no 위 N겹 step");
        }

        [Test]
        public void Dragon_IsTheLastCatalogueModel_AndOnlyInTheBossPages()
        {
            var models = ModelCatalog.Models;
            Assert.AreEqual("dragon", models[models.Count - 1].Id, "CONTENT §1: dragon last (R-012 tie order)");
            Assert.AreEqual(models.Count, Dragon.Order);
            Assert.AreSame(Dragon, ModelCatalog.Find("dragon"));
            Assert.AreEqual(BookIds.Boss, BookCatalog.BookOf("dragon"));
            CollectionAssert.DoesNotContain(BookCatalog.ModelIdsOf(BookIds.Shelf).ToArray(), "dragon", "R-013: never a shelf candidate");
            CollectionAssert.AreEqual(new[] { "dragon" }, BookCatalog.ModelIdsOf(new[] { BookIds.Boss }).ToArray());
            var withBoss = BookCatalog.ModelIdsOf(new[] { BookIds.B1, BookIds.Boss });
            Assert.AreEqual("dragon", withBoss[withBoss.Count - 1], "A3-11: owned + BOSS, dragon last");
        }

        // ------------------------------------------------------------------------------------------------ CONTENT §2 (D-312 ①~③)

        [Test]
        public void Dragon_ActionsAndDropPointsMatchContentSection2()
        {
            // (grab, drop, mountain) per step, CONTENT §2 "동작" column; t-points are the D-312 formulas
            var expected = new (Vec2 G, Vec2 D, bool Mountain, FoldStepKind Kind)[]
            {
                (V(1, -1), V(-1, 1), false, FoldStepKind.Crease),
                (V(-1, 1), V(T, T), false, FoldStepKind.Fold),
                (V(1, -1), V(T, T), false, FoldStepKind.Fold),
                (V(1, 2 * T - 1), V(1 - 2 * T, 1 - 2 * T), false, FoldStepKind.Fold),
                (V(2 * T - 1, 1), V(1 - 2 * T, 1 - 2 * T), false, FoldStepKind.Fold),
                (V(T, -T), V(-T, T), true, FoldStepKind.Fold),
                (V(-1, -1), V(-0.1, -0.1), true, FoldStepKind.Fold),
                (V(1, 1), V(0.1, 0.1), false, FoldStepKind.Fold),
            };
            var m = Dragon;
            Assert.AreEqual(expected.Length, m.Steps.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                string what = "dragon step " + (i + 1);
                Close(expected[i].G, m.Steps[i].Grab, 1e-15, what + " grab");
                Close(expected[i].D, m.Steps[i].Drop, 1e-15, what + " drop");
                Assert.AreEqual(expected[i].Mountain, m.Steps[i].Mountain, what);
                Assert.AreEqual(expected[i].Kind, m.Steps[i].Kind, what);
                Assert.AreEqual(0, m.Steps[i].Layers, what);
            }
        }

        [Test]
        public void Dragon_LinesMagnetsAndTextsMatchContentSection2()
        {
            var lines = new[]
            {
                L(1, 1, -1, -1), L(-1, -1, 2 * T - 1, 1), L(1, 2 * T - 1, -1, -1), L(1, 1, T, -T), L(-T, T, 1, 1), L(1, 1, -1, -1),
                L(-0.55, -0.55, -0.736396, -0.363604), L(0.363604, 0.736396, 0.55, 0.55),
            };
            const string magnets = "PMPMPPMM";
            var texts = new[]
            {
                "오른쪽 아래 모서리를 왼쪽 위 모서리에 맞춰 대각선으로 접었다 펴요.",
                "왼쪽 변을 대각선 자국에 맞춰 접어요. 접는 선은 왼쪽 아래 모서리에서 시작해요.",
                "아래쪽 변도 대각선 자국에 맞춰 접어요. 연 기본형이에요.",
                "오른쪽 옆 꼭짓점을 대각선 자국 위로 접어요. 이번 접는 선은 위 꼭짓점(오른쪽 위 모서리)에서 시작해요.",
                "위쪽 옆 꼭짓점도 같은 점으로 접어요. 길쭉한 겹연이 돼요.",
                "겹연을 대각선 자국을 따라 뒤로 반 산접기해요. 4단계 접는 선 끝을 맞은편 끝에 맞춰요.",
                "아래 꼭짓점을 뒤로 산접기해 머리를 만들어요. 끝은 대각선 자국 위, 종이 한가운데 1.4cm 앞이에요.",
                "위 꼭짓점을 앞으로 접어 꼬리를 만들어요. 끝은 대각선 자국 위, 한가운데 1.4cm 앞이에요. 스승의 용 완성!",
            };
            var m = Dragon;
            CollectionAssert.AreEqual(texts, m.StepTexts);
            for (int i = 0; i < m.Steps.Count; i++)
            {
                string what = "dragon step " + (i + 1);
                var before = m.StateBeforeStep(i + 1);
                var step = m.Steps[i];
                Assert.IsTrue(LineOnPaper.TryGet(before, step.Grab, step.Drop, out var a, out var b), what + " line");
                var l = lines[i];
                LineIs(a, b, V(l[0], l[1]), V(l[2], l[3]), Lit, what);

                var snap = DropSnap.Snap(before, step.Grab, step.Drop);
                char mag = magnets[i];
                var kind = mag == 'P' ? SnapKind.Point : mag == 'L' ? SnapKind.Line : mag == 'M' ? SnapKind.Mark : SnapKind.None;
                Assert.AreEqual(kind, snap.Kind, what + " magnet");
                Assert.IsTrue(LineOnPaper.TryGet(before, step.Grab, snap.Point, out var sa, out var sb), what + " snapped line");
                LineIs(sa, sb, a, b, LineKeep, what + " snapped");
            }
        }

        [Test]
        public void Dragon_ReferenceStateIsTheEngineResultOfTheSteps()
        {
            var s = PaperState.Initial;
            foreach (var step in Dragon.Steps) s = FoldPlanner.Apply(s, step);
            Assert.AreEqual(s.Facets.Count, Dragon.ReferenceState.Facets.Count);
            Assert.AreEqual(s.Creases.Count, Dragon.ReferenceState.Creases.Count);
            Assert.AreEqual(s.TotalArea(), Dragon.ReferenceState.TotalArea(), 1e-9);
        }

        // ------------------------------------------------------------------------------------------------ recognition (R-013, §4.1, §4.3)

        [Test]
        public void Dragon_ExactReference_IsCrumpledForShelfCandidates_AndDragonStar3WithBoss()
        {
            // F-009 AC-07 (with the models in the books now; T9 repeats it with all 24): R-013 — dragon only in boss phase 2.
            var shelf = BookCatalog.ModelIdsOf(BookIds.Shelf);
            var r = Recognizer.Recognize(Dragon.ReferenceState, shelf, ModelCatalog.Recognition);
            Assert.IsFalse(r.IsPiece, "dragon shape without the dragon as candidate → crumpled paper");
            var withBoss = BookCatalog.ModelIdsOf(BookIds.Shelf.Concat(new[] { BookIds.Boss }));
            var d = Recognizer.Recognize(Dragon.ReferenceState, withBoss, ModelCatalog.Recognition);
            Assert.AreEqual("dragon", d.ModelId);
            Assert.AreEqual(Grade.Star3, d.Grade);
            Assert.AreEqual(100, d.Percent);
        }

        [Test]
        public void Dragon_ScoresBelowTheMarginAgainstEveryOtherModel()
        {
            // CONTENT §4.1 row 25: the dragon's closest model is bird 0.632 — every pair with the dragon stays < 0.81 (F-009 AC-02).
            foreach (var other in ModelCatalog.Models.Where(o => o.Id != "dragon"))
            {
                Assert.Less(ModelCatalog.Recognition.Score(Dragon.ReferenceState, other.Id), 0.81, "dragon vs " + other.Id);
                Assert.Less(ModelCatalog.Recognition.Score(other.ReferenceState, "dragon"), 0.81, other.Id + " vs dragon");
            }
        }

        [Test]
        public void ContentT02_DragonTailMisplaced_IsDragonStar1Of0888()
        {
            // CONTENT §4.3 T-02 = F-016 AC-05 "용 ★1": dragon steps 1~7, then the tail to (−0.1, −0.1) instead of (0.1, 0.1).
            var s = PaperState.Initial;
            for (int i = 0; i < 7; i++) s = FoldPlanner.Apply(s, Dragon.Steps[i]);
            s = FoldPlanner.Apply(s, FoldStep.Fold(V(1, 1), V(-0.1, -0.1), false, 0));
            var candidates = BookCatalog.ModelIdsOf(new[] { BookIds.B1, BookIds.Boss });
            var r = Recognizer.Recognize(s, candidates, ModelCatalog.Recognition);
            Assert.AreEqual("dragon", r.ModelId);
            Assert.AreEqual(Grade.Star1, r.Grade);
            Assert.AreEqual(0.888, r.Score, 0.01);
        }

        // ------------------------------------------------------------------------------------------------ helpers

        private static double[] L(double ax, double ay, double bx, double by) => new[] { ax, ay, bx, by };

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
