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
    // B3 「동물 얼굴」 [T7, ORIGAMI-048] — CONTENT §1·§2·§3.1·§3.4·§4.1·§4.4, D-312 tests ①~⑤, F-009 AC-02 (B3 part).
    // rabbit, fox, cat are new; dog is the v2 sequence letter for letter (CONTENT C-1) and now sits after them (cover 20).
    // Expected values are CONTENT literals (6-digit values ±1e-4). Page numbers are CONTENT §3.1 literals (§15.9 rule 3).
    public class Book3CatalogTests
    {
        private const double Lit = 1e-4;       // CONTENT 6-digit literals
        private const double LineKeep = 1e-5;  // D-312 ②: the magnet does not move the fold line of an exact input
        private const double SimTol = 0.01;    // F-009 AC-02 / CONTENT §4 ±0.01
        private const double SimMax = 0.81;    // F-009 AC-02 bound (content threshold 0.80 + computation tolerance)

        private static BookDefinition B3 => BookCatalog.Find(BookIds.B3);
        private static ModelDefinition M(string id) => B3.Models.Single(m => m.Id == id);
        private static Vec2 V(double x, double y) => new Vec2(x, y);

        // ------------------------------------------------------------------------------------------------ CONTENT §3.1 (B3 layout)

        [Test]
        public void B3Layout_28Pages_CoversOfContentSection31()
        {
            var b = B3;
            Assert.AreEqual(28, b.PageCount);
            Assert.AreEqual(60, b.Price);
            Assert.AreEqual("동물 얼굴", b.DisplayName);
            Assert.AreEqual("S4", b.MarginBeatId, "CONTENT §3.4: the S4 note on B3's contents page");
            CollectionAssert.AreEqual(new[] { "rabbit", "fox", "cat", "dog" }, b.Models.Select(m => m.Id).ToArray());
            Assert.AreEqual(BookPageKind.Contents, b.KindOf(0));
            Assert.AreEqual(BookPageKind.Symbols, b.KindOf(1));
            foreach (var (id, cover, complete) in new[] { ("rabbit", 2, 7), ("fox", 8, 13), ("cat", 14, 19), ("dog", 20, 27) })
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
            Assert.AreEqual(26, b.ClampToSpread(27));
            Assert.AreEqual(26, b.ClampToSpread(99));
            foreach (var id in new[] { ModelIds.Rabbit, ModelIds.Fox, ModelIds.Cat, ModelIds.Dog })
                Assert.AreEqual(BookIds.B3, BookCatalog.BookOf(id), id);
        }

        // ------------------------------------------------------------------------------------------------ CONTENT §1 / §4.4

        [Test]
        public void B3Models_MatchContentSection1()
        {
            // (id, name, base, difficulty ★ (§4.4 책 난이도), actions, folds, mountain folds, free steps (§1 "자유 단계"), overview)
            var expected = new[]
            {
                ("rabbit", "토끼", 15, 2, 4, 3, 0, 2, "삼각형 → 가운데 자국 → 두 꼭짓점을 바깥으로(귀)"),
                ("fox", "여우", 16, 1, 4, 4, 0, 3, "삼각형 → 두 꼭짓점을 안쪽으로(귀) → 직각 꼭짓점을 긴 변 가운데로"),
                ("cat", "고양이", 17, 1, 4, 4, 1, 3, "삼각형 → 직각 꼭짓점 산접기 → 두 꼭짓점을 안쪽으로(귀)"),
                ("dog", "강아지 얼굴", 18, 3, 6, 4, 0, 2, "삼각형 → 자국 둘 → 귀 둘 → 턱"),
            };
            int firstOrder = BookCatalog.Books.TakeWhile(b => b.Id != BookIds.B3).Sum(b => b.Models.Count) + 1;
            for (int i = 0; i < expected.Length; i++)
            {
                var (id, name, basePrice, diff, actions, folds, mountains, free, overview) = expected[i];
                var m = B3.Models[i];
                Assert.AreEqual(id, m.Id);
                Assert.AreEqual(firstOrder + i, m.Order, id + " catalogue order (B1 → B6, CONTENT §1)");
                Assert.AreEqual(9 + i, m.Order, id + " CONTENT §1 순서");
                Assert.AreEqual(name, m.DisplayName, id);
                Assert.AreEqual(BookIds.B3, m.BookId, id);
                Assert.IsTrue(m.Sellable, id);
                Assert.AreEqual(basePrice, m.BasePrice, id);
                Assert.AreEqual(diff, m.Difficulty, id);
                Assert.AreEqual(actions, m.ActionCount, id);
                Assert.AreEqual(folds, m.FoldCount, id);
                Assert.AreEqual(0.0, m.CoverRotationDeg, 1e-12, id);
                Assert.AreEqual(overview, m.Techniques, id);
                Assert.AreEqual(m.Steps.Count, m.StepTexts.Count, id);
                Assert.IsTrue(m.Steps.All(s => s.Layers == 0), id + ": not a 위 N겹 model (CONTENT §1, §4.2)");
                Assert.AreEqual(mountains, m.Steps.Count(s => s.Mountain), id + " mountain folds");
                Assert.AreEqual(free, Section2[id].Magnets.Count(c => c == '-'), id + " free steps");
                Assert.AreSame(m, ModelCatalog.Find(id), id);
            }
        }

        // ------------------------------------------------------------------------------------------------ CONTENT §2 (D-312 ①~③)

        // Kinds: F fold, M mountain fold, C crease.
        private static readonly Dictionary<string, (string Kinds, string Magnets, double[][] Lines, string[] Texts)> Section2 =
            new Dictionary<string, (string, string, double[][], string[])>
            {
                ["rabbit"] = ("FCFF", "PP--",
                    new[] { L(-1, 1, 1, -1), L(-1, -1, 0, 0), L(-1, 0.6, 0.1, -0.1), L(-0.022222, -0.022222, 0.6, -1) },
                    new[]
                    {
                        "대각선으로 반 접어 삼각형을 만들어요.",
                        "삼각형을 반으로 접었다 펴서 가운데 자국을 만들어요. 두 귀를 똑같이 세울 기준선이에요.",
                        "왼쪽 위 꼭짓점을 바깥으로 접어 귀를 세워요. 접는 선은 짧은 변 위 꼭짓점에서 4cm인 곳부터 긴 변 가운데를 1.4cm 지난 곳까지예요.",
                        "오른쪽 꼭짓점도 가운데 자국을 사이에 두고 똑같이 접어요. 토끼 완성!",
                    }),
                ["fox"] = ("FFFF", "P---",
                    new[] { L(-1, 1, 1, -1), L(-1, 0.1, -0.4, 0.4), L(0.4, -0.4, 0.1, -1), L(0, -1, -1, 0) },
                    new[]
                    {
                        "대각선으로 반 접어 삼각형을 만들어요.",
                        "왼쪽 위 꼭짓점을 안쪽 아래로 접어 귀를 만들어요. 접는 선은 짧은 변 위 꼭짓점에서 9cm인 곳부터 긴 변 위 꼭짓점에서 8.5cm인 곳까지예요.",
                        "오른쪽 꼭짓점도 똑같이 안쪽으로 접어요.",
                        "직각 꼭짓점을 긴 변 한가운데까지 접어 올려 얼굴을 만들어요. 여우 완성!",
                    }),
                ["cat"] = ("FMFF", "P---",
                    new[] { L(-1, 1, 1, -1), L(-0.4, -1, -1, -0.4), L(-1, 0.4, -0.64, 0.64), L(0.64, -0.64, 0.4, -1) },
                    new[]
                    {
                        "대각선으로 반 접어 삼각형을 만들어요.",
                        "직각 꼭짓점을 뒤로 산접기해요. 접는 선은 두 짧은 변 위, 꼭짓점에서 6cm인 곳을 지나요.",
                        "왼쪽 위 꼭짓점을 안쪽으로 접어 귀를 만들어요. 접는 선은 짧은 변 위 꼭짓점에서 6cm인 곳부터 긴 변 위 꼭짓점에서 5.1cm인 곳까지예요.",
                        "오른쪽 꼭짓점도 똑같이 접어요. 고양이 완성!",
                    }),
                ["dog"] = ("FCCFFF", "PPP--P",
                    new[]
                    {
                        L(-1, 1, 1, -1), L(-1, -1, 0, 0), L(0, -1, -1, 0), L(-1, 0.42, -0.033333, 0.033333), L(0.033333, -0.033333, 0.42, -1),
                        L(-0.5, -1, -1, -0.5),
                    },
                    new[]
                    {
                        "대각선으로 반 접어 삼각형을 만들어요. 긴 변이 강아지 머리 윗선이에요.",
                        "삼각형을 반으로 접었다 펴서 가운데 자국을 만들어요.",
                        "아래 꼭짓점을 긴 변 가운데에 맞춰 접었다 펴서 가로 자국을 만들어요.",
                        "왼쪽 꼭짓점을 바깥 아래로 접어 귀를 만들어요. 접는 선은 짧은 변 위 꼭짓점에서 5.8cm 지점부터 긴 변 가운데 바로 옆(0.5cm)까지.",
                        "오른쪽 귀도 똑같이.",
                        "아래 꼭짓점을 두 자국이 만나는 점까지 접어 올려 턱을 만들어요.",
                    }),
            };

        private static double[] L(double ax, double ay, double bx, double by) => new[] { ax, ay, bx, by };

        [Test]
        public void B3Steps_ActionsAndDropPointsMatchContentSection2()
        {
            // (grab, drop) per step, CONTENT §2 "동작" column. Drops are the table literals, written exactly (D-312).
            var expected = new Dictionary<string, Vec2[][]>
            {
                ["rabbit"] = new[]
                {
                    P(V(1, 1), V(-1, -1)), P(V(-1, 1), V(1, -1)), P(V(-1, 1), V(-1.362353, 0.430588)), P(V(1, -1), V(0.430588, -1.362353)),
                },
                ["fox"] = new[] { P(V(1, 1), V(-1, -1)), P(V(-1, 1), V(-0.28, -0.44)), P(V(1, -1), V(-0.44, -0.28)), P(V(-1, -1), V(0, 0)) },
                ["cat"] = new[]
                {
                    P(V(1, 1), V(-1, -1)), P(V(-1, -1), V(-0.4, -0.4)), P(V(-1, 1), V(-0.446154, 0.169231)), P(V(1, -1), V(0.169231, -0.446154)),
                },
                ["dog"] = new[]
                {
                    P(V(1, 1), V(-1, -1)), P(V(-1, 1), V(1, -1)), P(V(-1, -1), V(0, 0)), P(V(-1, 1), V(-1.4, 0)), P(V(1, -1), V(0, -1.4)),
                    P(V(-1, -1), V(-0.5, -0.5)),
                },
            };
            foreach (var kv in expected)
            {
                var m = M(kv.Key);
                Assert.AreEqual(kv.Value.Length, m.Steps.Count, kv.Key);
                for (int i = 0; i < kv.Value.Length; i++)
                {
                    string what = kv.Key + " step " + (i + 1);
                    char k = Section2[kv.Key].Kinds[i];
                    Close(kv.Value[i][0], m.Steps[i].Grab, 1e-12, what + " grab");
                    Close(kv.Value[i][1], m.Steps[i].Drop, 1e-12, what + " drop");
                    Assert.AreEqual(k == 'C' ? FoldStepKind.Crease : FoldStepKind.Fold, m.Steps[i].Kind, what);
                    Assert.AreEqual(k == 'M', m.Steps[i].Mountain, what + " mountain");
                }
            }
        }

        [Test]
        public void B3Steps_LinesMagnetsAndTextsMatchContentSection2()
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
        public void B3Models_ExactReference_AndMagnetSnappedInput_AreStar3Of100()
        {
            var all = BookCatalog.Books.SelectMany(b => b.Models).ToList();
            var catalogue = new RecognitionCatalog(all.Select(x => new KeyValuePair<string, PaperState>(x.Id, x.ReferenceState)));
            var candidates = BookCatalog.ModelIdsOf(BookIds.Shelf);
            foreach (var m in B3.Models)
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

        [Test]
        public void B3Models_NotRecognisedWhileB3IsNotOwned()
        {
            // R-013 / CONTENT §4 J-12 v3: with only B1 (and B2) as candidates the exact B3 models are crumpled paper (≤ 0.772 < 0.85)
            var all = BookCatalog.Books.SelectMany(b => b.Models).ToList();
            var catalogue = new RecognitionCatalog(all.Select(x => new KeyValuePair<string, PaperState>(x.Id, x.ReferenceState)));
            var candidates = BookCatalog.ModelIdsOf(new[] { BookIds.B1, BookIds.B2 });
            foreach (var m in B3.Models)
                Assert.IsFalse(Recognizer.Recognize(m.ReferenceState, candidates, catalogue).IsPiece, m.Id);
        }

        // CONTENT §4.1 values involving a B3 model ("가장 닮은 작품" and "가까운 쌍 상위 12"; `balance_check.py recog`, grid 0.004).
        private static readonly (string A, string B, double Value)[] Section41Pairs =
        {
            ("rabbit", "cat", 0.744), ("fox", "bird", 0.722), ("cat", "dog", 0.772), ("rabbit", "tie", 0.734),
        };

        private static readonly Dictionary<string, (string Nearest, double Value)> Section41Nearest =
            new Dictionary<string, (string, double)>
            {
                ["rabbit"] = ("cat", 0.744), ["fox"] = ("bird", 0.722), ["cat"] = ("dog", 0.772), ["dog"] = ("cat", 0.772),
            };

        private static double Sim(RecognitionCatalog c, ModelDefinition a, ModelDefinition b) =>
            Math.Max(c.Score(a.ReferenceState, b.Id), c.Score(b.ReferenceState, a.Id));

        [Test]
        public void B3Models_SimilarityToEveryOtherModel_IsContentSection41AndBelow081()
        {
            var all = BookCatalog.Books.SelectMany(b => b.Models).ToList();
            var byId = all.ToDictionary(x => x.Id);
            var catalogue = new RecognitionCatalog(all.Select(x => new KeyValuePair<string, PaperState>(x.Id, x.ReferenceState)));
            foreach (var m in B3.Models)
            {
                double best = 0;
                foreach (var other in all.Where(o => o.Id != m.Id))
                {
                    double v = Sim(catalogue, m, other);
                    Assert.Less(v, SimMax, m.Id + " vs " + other.Id + " (F-009 AC-02)");
                    best = Math.Max(best, v);
                }
                // the §4.1 nearest model (when it is already in the books — bird arrives with B5) and its value ±0.01;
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
        public void B3Model_ReferenceStateIsTheEngineResultOfTheSteps()
        {
            foreach (var m in B3.Models)
            {
                var s = PaperState.Initial;
                foreach (var step in m.Steps) s = FoldPlanner.Apply(s, step);
                Assert.AreEqual(s.Facets.Count, m.ReferenceState.Facets.Count, m.Id);
                Assert.AreEqual(s.Creases.Count, m.ReferenceState.Creases.Count, m.Id);
                Assert.AreEqual(s.TotalArea(), m.ReferenceState.TotalArea(), 1e-9, m.Id);
            }
            // CONTENT §3.2 "공통 앞부분": all four start with the triangle; rabbit·dog step 2 = the centre crease
            foreach (var m in B3.Models)
            {
                Close(V(1, 1), m.Steps[0].Grab, 0.0, m.Id + " step 1 grab");
                Close(V(-1, -1), m.Steps[0].Drop, 0.0, m.Id + " step 1 drop");
            }
            Close(M("dog").Steps[1].Grab, M("rabbit").Steps[1].Grab, 0.0, "rabbit 2 = dog 2 grab");
            Close(M("dog").Steps[1].Drop, M("rabbit").Steps[1].Drop, 0.0, "rabbit 2 = dog 2 drop");
            Assert.AreEqual(FoldStepKind.Crease, M("rabbit").Steps[1].Kind);
        }

        // ------------------------------------------------------------------------------------------------ helpers

        private static Vec2[] P(Vec2 g, Vec2 d) => new[] { g, d };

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
