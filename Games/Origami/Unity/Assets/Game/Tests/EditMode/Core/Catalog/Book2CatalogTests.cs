using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Recognition;
using static Origami.Tests.Game.GameScenarios;

namespace Origami.Tests.Catalog
{
    // B2 「문방구」 [T7, ORIGAMI-048] — CONTENT §1·§2·§3.1·§4.1·§4.4, D-312 tests ①~⑥, F-008 AC-04 (pencil · cup), F-009 AC-02 (B2 part).
    // Expected values are CONTENT literals (6-digit values ±1e-4); cup steps 3·4 are the Python `repr` values (1e-9).
    // Page numbers are CONTENT §3.1 literals (ARCHITECTURE §15.9 rule 3 allows book-local literals).
    public class Book2CatalogTests
    {
        private const double Lit = 1e-4;       // CONTENT 6-digit literals
        private const double LineKeep = 1e-5;  // D-312 ②: the magnet does not move the fold line of an exact input
        private const double SimTol = 0.01;    // F-009 AC-02 / CONTENT §4 ±0.01
        private const double SimMax = 0.81;    // F-009 AC-02 bound (content threshold 0.80 + computation tolerance)
        private static readonly double T = Math.Sqrt(2) - 1;

        private static BookDefinition B2 => BookCatalog.Find(BookIds.B2);
        private static ModelDefinition M(string id) => B2.Models.Single(m => m.Id == id);
        private static Vec2 V(double x, double y) => new Vec2(x, y);

        // ------------------------------------------------------------------------------------------------ CONTENT §3.1 (B2 layout)

        [Test]
        public void B2Layout_26Pages_CoversOfContentSection31()
        {
            var b = B2;
            Assert.AreEqual(26, b.PageCount);
            Assert.AreEqual(30, b.Price);
            Assert.AreEqual("문방구", b.DisplayName);
            CollectionAssert.AreEqual(new[] { "pencil", "rocket", "crown", "cup" }, b.Models.Select(m => m.Id).ToArray());
            Assert.AreEqual(BookPageKind.Contents, b.KindOf(0));
            Assert.AreEqual(BookPageKind.Symbols, b.KindOf(1));
            foreach (var (id, cover, complete) in new[] { ("pencil", 2, 7), ("rocket", 8, 13), ("crown", 14, 19), ("cup", 20, 25) })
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
            Assert.AreEqual(24, b.ClampToSpread(25));
            Assert.AreEqual(24, b.ClampToSpread(99));
            Assert.AreEqual(BookIds.B2, BookCatalog.BookOf(ModelIds.Pencil));
            Assert.AreEqual(BookIds.B2, BookCatalog.BookOf(ModelIds.Cup));
        }

        // ------------------------------------------------------------------------------------------------ CONTENT §1 / §4.4

        [Test]
        public void B2Models_MatchContentSection1()
        {
            // (id, name, base, difficulty ★ (§4.4 책 난이도), actions, folds, free steps (§1 "자유 단계"), overview)
            var expected = new[]
            {
                ("pencil", "연필", 10, 1, 4, 4, 2, "반 → 오른쪽 모서리 둘을 가로 가운데로 → 왼쪽 끝 3cm"),
                ("rocket", "로켓", 9, 2, 4, 3, 0, "가운데 자국 → 오른쪽 위 모서리만 → 비스듬한 변 둘을 자국으로"),
                ("crown", "왕관", 11, 2, 4, 3, 2, "반 → 가운데 자국 → 아래 모서리 둘을 위쪽 변 너머로"),
                ("cup", "컵", 12, 1, 4, 4, 1, "삼각형 → 두 꼭짓점을 맞은편 변으로 → 직각 꼭짓점을 위로"),
            };
            int firstOrder = BookCatalog.Books.TakeWhile(b => b.Id != BookIds.B2).Sum(b => b.Models.Count) + 1;
            for (int i = 0; i < expected.Length; i++)
            {
                var (id, name, basePrice, diff, actions, folds, free, overview) = expected[i];
                var m = B2.Models[i];
                Assert.AreEqual(id, m.Id);
                Assert.AreEqual(firstOrder + i, m.Order, id + " catalogue order (B1 → B6, CONTENT §1)");
                Assert.AreEqual(5 + i, m.Order, id + " CONTENT §1 순서");
                Assert.AreEqual(name, m.DisplayName, id);
                Assert.AreEqual(BookIds.B2, m.BookId, id);
                Assert.IsTrue(m.Sellable, id);
                Assert.AreEqual(basePrice, m.BasePrice, id);
                Assert.AreEqual(diff, m.Difficulty, id);
                Assert.AreEqual(actions, m.ActionCount, id);
                Assert.AreEqual(folds, m.FoldCount, id);
                Assert.AreEqual(0.0, m.CoverRotationDeg, 1e-12, id);
                Assert.AreEqual(overview, m.Techniques, id);
                Assert.AreEqual(m.Steps.Count, m.StepTexts.Count, id);
                Assert.IsTrue(m.Steps.All(s => s.Layers == 0), id + ": not a 위 N겹 model (CONTENT §1, §4.2)");
                Assert.IsTrue(m.Steps.All(s => !s.Mountain), id + ": no mountain fold");
                Assert.AreEqual(free, Section2[id].Magnets.Count(c => c == '-'), id + " free steps");
                Assert.AreSame(m, ModelCatalog.Find(id), id);
            }
        }

        // ------------------------------------------------------------------------------------------------ CONTENT §2 (D-312 ①~③, ⑥)

        private static readonly Dictionary<string, (string Kinds, string Magnets, double[][] Lines, string[] Texts)> Section2 =
            new Dictionary<string, (string, string, double[][], string[])>
            {
                ["pencil"] = ("FFFF", "P-P-",
                    new[] { L(-1, 0, 1, 0), L(0.5, 0, 1, -0.5), L(1, -0.5, 0.5, -1), L(-0.7, -1, -0.7, 0) },
                    new[]
                    {
                        "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요. 가로로 긴 직사각형이 돼요.",
                        "오른쪽 위 모서리를 접어 내려요. 접는 선은 위쪽 변의 오른쪽 끝에서 5cm인 곳과 오른쪽 변 한가운데를 지나요.",
                        "오른쪽 아래 모서리도 같은 점(첫 모서리 끝)으로 접어 올려요. 연필 끝이 뾰족해져요.",
                        "왼쪽 끝을 3cm 접어 넣어 지우개 쪽을 만들어요. 연필 완성!",
                    }),
                ["rocket"] = ("CFFF", "PMMM",
                    new[] { L(0, -1, 0, 1), L(0, 1, 1, 0), L(-2 * T, -1, 0, 1), L(0, 1, 2 * T, -1) },
                    new[]
                    {
                        "왼쪽 변을 오른쪽 변에 맞춰 반으로 접었다가 펴요. 가운데 세로 자국이 생겨요.",
                        "오른쪽 위 모서리만 가운데 자국 위, 종이 한가운데로 접어요. 왼쪽 위 모서리는 그대로!",
                        "왼쪽 변 가운데를 가운데 자국 위로 접어요. 접는 선은 위쪽 변 가운데에서 비스듬히 내려가요.",
                        "오른쪽 비스듬한 변도 가운데 자국에 맞춰 접어요. 로켓 완성!",
                    }),
                ["crown"] = ("FCFF", "PP--",
                    new[] { L(-1, 0, 1, 0), L(0, -1, 0, 0), L(1, -1, -1, -0.333333), L(1, -0.333333, 0, -0.666667) },
                    new[]
                    {
                        "위쪽 변을 아래쪽 변에 맞춰 반으로 접어요. 가로로 긴 직사각형이 돼요.",
                        "왼쪽 변을 오른쪽 변에 맞춰 접었다 펴서 가운데 세로 자국을 만들어요. 왕관의 가운데 선이에요.",
                        "왼쪽 아래 모서리를 위쪽 변 너머로 접어 올려요. 끝은 가운데 자국에서 6cm, 위쪽 변 위로 2cm에 놓아요(접는 선은 오른쪽 아래 모서리를 지나요).",
                        "오른쪽 아래 모서리도 똑같이 가운데 자국 반대쪽 6cm, 위쪽 변 위로 2cm에 놓아요. 왕관 완성!",
                    }),
                ["cup"] = ("FFFF", "P-PL",
                    new[]
                    {
                        L(-1, 1, 1, -1), L(-1, -0.172225, -0.171572, 0.171572), L(1 - 2 * T, 2 * T - 1, -0.171303, -1),
                        L(-0.170004, -0.996862, -1, -0.172225),
                    },
                    new[]
                    {
                        "대각선으로 반 접어 삼각형을 만들어요. 긴 변이 컵 입구예요.",
                        "왼쪽 위 꼭짓점을 아래쪽 변 위, 직각 꼭짓점에서 8.3cm인 곳으로 접어 내려요.",
                        "오른쪽 꼭짓점을 왼쪽 변 위, 2단계 접는 선이 끝나는 점에 맞춰 접어요.",
                        "직각 꼭짓점을 접어 올려요. 접는 선은 두 덮개 끝(아래쪽 변 위·왼쪽 변 위의 두 점)을 지나요. 컵 완성!",
                    }),
            };

        private static double[] L(double ax, double ay, double bx, double by) => new[] { ax, ay, bx, by };

        [Test]
        public void B2Steps_ActionsAndDropPointsMatchContentSection2()
        {
            // (grab, drop) per step, CONTENT §2 "동작" column (cup 3·4 = Python repr values, checked separately to 1e-9)
            var expected = new Dictionary<string, Vec2[][]>
            {
                ["pencil"] = new[] { P(V(-1, 1), V(-1, -1)), P(V(1, 0), V(0.5, -0.5)), P(V(1, -1), V(0.5, -0.5)), P(V(-1, 0), V(-0.4, 0)) },
                ["rocket"] = new[] { P(V(-1, 1), V(1, 1)), P(V(1, 1), V(0, 0)), P(V(-1, 0), V(0, -T)), P(V(1, 0), V(0, -T)) },
                ["crown"] = new[] { P(V(-1, 1), V(-1, -1)), P(V(-1, 0), V(1, 0)), P(V(-1, -1), V(-0.6, 0.2)), P(V(1, -1), V(0.6, 0.2)) },
                ["cup"] = new[]
                {
                    P(V(1, 1), V(-1, -1)), P(V(-1, 1), V(-0.17, -1)), P(V(1, -1), V(-1, -0.172225)), P(V(-1, -1), V(-0.172242, -0.166864)),
                },
            };
            foreach (var kv in expected)
            {
                var m = M(kv.Key);
                Assert.AreEqual(kv.Value.Length, m.Steps.Count, kv.Key);
                for (int i = 0; i < kv.Value.Length; i++)
                {
                    string what = kv.Key + " step " + (i + 1);
                    Close(kv.Value[i][0], m.Steps[i].Grab, 1e-12, what + " grab");
                    Close(kv.Value[i][1], m.Steps[i].Drop, Lit, what + " drop");
                    Assert.AreEqual(Section2[kv.Key].Kinds[i] == 'C' ? FoldStepKind.Crease : FoldStepKind.Fold, m.Steps[i].Kind, what);
                }
            }
            // literal values are written exactly (D-312 "리터럴 그대로"; rocket uses the formula −t like plane)
            Assert.AreEqual(-T, M("rocket").Steps[2].Drop.Y, 0.0);
            Assert.AreEqual(-0.4, M("pencil").Steps[3].Drop.X, 0.0);
            Assert.AreEqual(-0.17, M("cup").Steps[1].Drop.X, 0.0);
        }

        [Test]
        public void Cup_Steps3And4_ArePythonSnapfixValues_D312()
        {
            // cd Games/Origami/Docs/design && python3 -I -c "import balance_check as bc; print(bc.REF['cup'])"
            // → step 3 (1, -1) → (-1.0, -0.17222500000000007), step 4 (-1, -1) → (-0.17224236271461257, -0.16686360645793874)
            var cup = M("cup");
            Close(V(-1.0, -0.17222500000000007), cup.Steps[2].Drop, 1e-9, "cup step 3 drop");
            Close(V(-0.17224236271461257, -0.16686360645793874), cup.Steps[3].Drop, 1e-9, "cup step 4 drop");

            // ...and they are the points the R-021 magnet gives for the prototype inputs (CONTENT §0 C-5, Python _snapfix):
            // step 3 prototype (-1, -0.17) → P (end of the step 2 fold line), step 4 prototype = reflection of C in the
            // line through (on(C, A, 0.42), on(C, B, 0.42)) → L.
            var s3 = DropSnap.Snap(cup.StateBeforeStep(3), cup.Steps[2].Grab, V(-1, -0.17));
            Assert.AreEqual(SnapKind.Point, s3.Kind);
            Close(cup.Steps[2].Drop, s3.Point, 1e-9, "step 3 magnet point");
            var proto4 = Reflect(V(-1, -1), V(-1, -1 + 2 * 0.42), V(-1 + 2 * 0.42, -1));
            var s4 = DropSnap.Snap(cup.StateBeforeStep(4), cup.Steps[3].Grab, proto4);
            Assert.AreEqual(SnapKind.Line, s4.Kind);
            Close(cup.Steps[3].Drop, s4.Point, 1e-9, "step 4 magnet point");
        }

        [Test]
        public void B2Steps_LinesMagnetsAndTextsMatchContentSection2()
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

                    var snap = DropSnap.Snap(before, step.Grab, step.Drop);
                    char mag = magnets[i];
                    var kind = mag == 'P' ? SnapKind.Point : mag == 'L' ? SnapKind.Line : mag == 'M' ? SnapKind.Mark : SnapKind.None;
                    Assert.AreEqual(kind, snap.Kind, what + " magnet");
                    Assert.IsTrue(LineOnPaper.TryGet(before, step.Grab, snap.Point, out var sa, out var sb), what + " snapped line");
                    LineIs(sa, sb, a, b, LineKeep, what + " snapped");
                }
            }
        }

        // ------------------------------------------------------------------------------------------------ D-312 ④ / §4.1 (F-009 AC-02)

        [Test]
        public void B2Models_ExactReference_AndMagnetSnappedInput_AreStar3Of100()
        {
            var all = BookCatalog.Books.SelectMany(b => b.Models).ToList();
            var catalogue = new RecognitionCatalog(all.Select(x => new KeyValuePair<string, PaperState>(x.Id, x.ReferenceState)));
            var candidates = BookCatalog.ModelIdsOf(BookIds.Shelf);
            foreach (var m in B2.Models)
            {
                var r = Recognizer.Recognize(m.ReferenceState, candidates, catalogue);
                Assert.AreEqual(m.Id, r.ModelId, m.Id);
                Assert.AreEqual(Grade.Star3, r.Grade, m.Id);
                Assert.AreEqual(100, r.Percent, m.Id);
                Assert.AreEqual(1.0, r.Score, 0.005, m.Id);

                // every step dropped where the R-021 magnet puts the exact input → the same result
                var snapped = PaperState.Initial;
                foreach (var step in m.Steps)
                {
                    var d = DropSnap.Snap(snapped, step.Grab, step.Drop).Point;
                    var s = step.Kind == FoldStepKind.Crease ? FoldStep.Crease(step.Grab, d, step.Layers) : FoldStep.Fold(step.Grab, d, step.Mountain, step.Layers);
                    snapped = FoldPlanner.Apply(snapped, s);
                }
                var rs = Recognizer.Recognize(snapped, candidates, catalogue);
                Assert.AreEqual(m.Id, rs.ModelId, m.Id + " after magnets");
                Assert.AreEqual(Grade.Star3, rs.Grade, m.Id + " after magnets");
                Assert.AreEqual(100, rs.Percent, m.Id + " after magnets");
            }
        }

        // CONTENT §4.1 values involving a B2 model: "가장 닮은 작품" of each B2 model and the "가까운 쌍 상위 12" pairs, plus the
        // §4.1 nearest values of other models whose nearest is a B2 model (verified with `balance_check.py recog`, grid 0.004).
        private static readonly (string A, string B, double Value)[] Section41Pairs =
        {
            ("pencil", "boat", 0.721), ("rocket", "pencil", 0.704), ("crown", "house", 0.709), ("cup", "fish", 0.771),
            ("cup", "cicada", 0.742),
        };

        private static readonly Dictionary<string, (string Nearest, double Value)> Section41Nearest =
            new Dictionary<string, (string, double)>
            {
                ["pencil"] = ("boat", 0.721), ["rocket"] = ("pencil", 0.704), ["crown"] = ("house", 0.709), ["cup"] = ("fish", 0.771),
            };

        private static double Sim(RecognitionCatalog c, ModelDefinition a, ModelDefinition b) =>
            Math.Max(c.Score(a.ReferenceState, b.Id), c.Score(b.ReferenceState, a.Id));

        [Test]
        public void B2Models_SimilarityToEveryOtherModel_IsContentSection41AndBelow081()
        {
            var all = BookCatalog.Books.SelectMany(b => b.Models).ToList();
            var byId = all.ToDictionary(x => x.Id);
            var catalogue = new RecognitionCatalog(all.Select(x => new KeyValuePair<string, PaperState>(x.Id, x.ReferenceState)));
            foreach (var m in B2.Models)
            {
                double best = 0;
                foreach (var other in all.Where(o => o.Id != m.Id))
                {
                    double v = Sim(catalogue, m, other);
                    Assert.Less(v, SimMax, m.Id + " vs " + other.Id + " (F-009 AC-02)");
                    best = Math.Max(best, v);
                }
                // the §4.1 nearest model (when it is already in the books — boat/fish arrive with B4) and its value ±0.01;
                // no other model is more similar beyond the tolerance
                var (nearest, value) = Section41Nearest[m.Id];
                if (byId.TryGetValue(nearest, out var n))
                {
                    Assert.AreEqual(value, Sim(catalogue, m, n), SimTol, m.Id + " nearest " + nearest);
                    Assert.LessOrEqual(best, value + SimTol, m.Id + ": nothing closer than §4.1 nearest " + nearest);
                }
            }
            foreach (var (a, b, value) in Section41Pairs)
            {
                if (!byId.ContainsKey(a) || !byId.ContainsKey(b)) continue;   // the other book is not filled yet (T8)
                Assert.AreEqual(value, Sim(catalogue, byId[a], byId[b]), SimTol, a + "–" + b);
            }
        }

        [Test]
        public void B2Model_ReferenceStateIsTheEngineResultOfTheSteps()
        {
            foreach (var m in B2.Models)
            {
                var s = PaperState.Initial;
                foreach (var step in m.Steps) s = FoldPlanner.Apply(s, step);
                Assert.AreEqual(s.Facets.Count, m.ReferenceState.Facets.Count, m.Id);
                Assert.AreEqual(s.Creases.Count, m.ReferenceState.Creases.Count, m.Id);
                Assert.AreEqual(s.TotalArea(), m.ReferenceState.TotalArea(), 1e-9, m.Id);
            }
            // CONTENT §3.2 "공통 앞부분": pencil·crown step 1 = half; rocket = plane steps 1·3~5
            var plane = ModelCatalog.Find(ModelIds.Plane);
            int[] planeStep = { 1, 3, 4, 5 };
            for (int i = 0; i < 4; i++)
            {
                Close(plane.Steps[planeStep[i] - 1].Grab, M("rocket").Steps[i].Grab, 0.0, "rocket = plane grab " + planeStep[i]);
                Close(plane.Steps[planeStep[i] - 1].Drop, M("rocket").Steps[i].Drop, 0.0, "rocket = plane drop " + planeStep[i]);
            }
            Close(M("pencil").Steps[0].Drop, M("crown").Steps[0].Drop, 0.0, "pencil 1 = crown 1");
        }

        // ------------------------------------------------------------------------------------------------ F-008 AC-04 (game level)

        [Test]
        public void F008_AC04_BookCandidates_PencilCrumpledUntilB2IsBought_ThenCupToo()
        {
            // AC-02's day-2 morning: day 1 = 6 × Ref(plane), Night → money 42, B2 not owned
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Ref(g, ModelIds.Plane));
            Night(g);
            Assert.AreEqual(2, g.Snapshot.Day);
            Assert.AreEqual(42, g.Snapshot.Money);
            Assert.IsFalse(g.Snapshot.OwnedBookIds.Contains(BookIds.B2));
            int failuresBefore = g.Snapshot.FailureCount;

            Sit(g);
            Take(g);
            Assert.AreEqual(40, g.Snapshot.Money);
            FoldSteps(g, ModelIds.Pencil);
            var crumpled = Finish(g);
            Assert.IsFalse(crumpled.Recognition.IsPiece, "pencil's book B2 not owned → crumpled paper (R-013)");

            Take(g);
            Assert.AreEqual(38, g.Snapshot.Money);
            Ok(g, g.OpenBook(null));
            Ok(g, g.BuyBook(BookIds.B2));
            Assert.AreEqual(8, g.Snapshot.Money);
            FoldSteps(g, ModelIds.Pencil);
            var pencil = Finish(g);
            Assert.AreEqual(ModelIds.Pencil, pencil.Recognition.ModelId);
            Assert.AreEqual(Grade.Star3, pencil.Recognition.Grade);
            Assert.AreEqual(8, g.Snapshot.Money);
            Assert.AreEqual(failuresBefore + 1, g.Snapshot.FailureCount, "one failure: the crumpled pencil");
            Assert.AreEqual(1, g.Snapshot.FailureCount);

            var cup = Ref(g, ModelIds.Cup);
            Assert.AreEqual(ModelIds.Cup, cup.Recognition.ModelId, "another model of the same book is a candidate too");
            Assert.AreEqual(Grade.Star3, cup.Recognition.Grade);
            Assert.AreEqual(6, g.Snapshot.Money);
        }

        // ------------------------------------------------------------------------------------------------ helpers

        private static Vec2[] P(Vec2 g, Vec2 d) => new[] { g, d };

        /// <summary>Python _fl: reflection of p in the line a–b, rounded to 6 digits.</summary>
        private static Vec2 Reflect(Vec2 p, Vec2 a, Vec2 b)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y, len2 = dx * dx + dy * dy;
            double t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / len2;
            double fx = a.X + t * dx, fy = a.Y + t * dy;
            return V(Math.Round(2 * fx - p.X, 6), Math.Round(2 * fy - p.Y, 6));   // Python _fl: _r6
        }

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
