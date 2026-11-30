using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Geometry;
using Origami.Core.Recognition;

namespace Origami.Tests.Qa
{
    /// <summary>
    /// QA ORIGAMI-050: independent checks of the two new B6 models. The step table is QA's own transcription of CONTENT §2
    /// (`blintz`, `star`: grab → drop, layers, mountain), not taken from BookAuthoring. Extra edge cases: a partly finished star
    /// (blintz + 0..3 flaps) is never the star, and the exact star/blintz fold lines (perpendicular bisector of grab/drop)
    /// pass through the CONTENT §2 line endpoints.
    /// </summary>
    public class B6BlintzStarQaTests
    {
        private static Vec2 V(double x, double y) => new Vec2(x, y);

        // CONTENT §2 blintz steps 1–6 (also star 1–6)
        private static readonly FoldStep[] BlintzSpec =
        {
            FoldStep.Crease(V(-1, -1), V(1, 1)),
            FoldStep.Crease(V(1, -1), V(-1, 1)),
            FoldStep.Fold(V(-1, -1), V(0, 0)),
            FoldStep.Fold(V(1, -1), V(0, 0)),
            FoldStep.Fold(V(1, 1), V(0, 0)),
            FoldStep.Fold(V(-1, 1), V(0, 0)),
        };

        // CONTENT §2 star steps 7–10 (위 1겹) with their fold-line endpoints
        private static readonly (FoldStep step, Vec2 a, Vec2 b)[] StarFlapsSpec =
        {
            (FoldStep.Fold(V(0, 0), V(-0.88, 0.88), false, 1), V(0.06, 0.94), V(-0.94, -0.06)),
            (FoldStep.Fold(V(0, 0), V(0.88, 0.88), false, 1), V(0.94, -0.06), V(-0.06, 0.94)),
            (FoldStep.Fold(V(0, 0), V(0.88, -0.88), false, 1), V(-0.06, -0.94), V(0.94, 0.06)),
            (FoldStep.Fold(V(0, 0), V(-0.88, -0.88), false, 1), V(-0.94, 0.06), V(0.06, -0.94)),
        };

        private static FoldStep[] StarSpec => BlintzSpec.Concat(StarFlapsSpec.Select(f => f.step)).ToArray();

        private static void AssertSameSteps(FoldStep[] expected, System.Collections.Generic.IReadOnlyList<FoldStep> actual, string id)
        {
            Assert.AreEqual(expected.Length, actual.Count, id + " step count");
            for (int i = 0; i < expected.Length; i++)
            {
                var e = expected[i];
                var a = actual[i];
                string at = id + " step " + (i + 1);
                Assert.AreEqual(e.Kind, a.Kind, at);
                Assert.AreEqual(e.Grab.X, a.Grab.X, 1e-9, at + " grab x");
                Assert.AreEqual(e.Grab.Y, a.Grab.Y, 1e-9, at + " grab y");
                Assert.AreEqual(e.Drop.X, a.Drop.X, 1e-9, at + " drop x");
                Assert.AreEqual(e.Drop.Y, a.Drop.Y, 1e-9, at + " drop y");
                Assert.AreEqual(e.Mountain, a.Mountain, at + " mountain");
                Assert.AreEqual(e.Layers, a.Layers, at + " layers");
            }
        }

        [Test]
        public void CatalogueSteps_EqualQaTranscriptionOfContentSection2()
        {
            AssertSameSteps(BlintzSpec, ModelCatalog.Find("blintz").Steps, "blintz");
            AssertSameSteps(StarSpec, ModelCatalog.Find("star").Steps, "star");
        }

        [Test]
        public void StarFlapFoldLines_PassThroughContentEndpoints()
        {
            // Fold line = perpendicular bisector of grab and drop: |p − grab| = |p − drop| for both CONTENT endpoints.
            foreach (var (s, a, b) in StarFlapsSpec)
                foreach (var p in new[] { a, b })
                {
                    double dg = (p.X - s.Grab.X) * (p.X - s.Grab.X) + (p.Y - s.Grab.Y) * (p.Y - s.Grab.Y);
                    double dd = (p.X - s.Drop.X) * (p.X - s.Drop.X) + (p.Y - s.Drop.Y) * (p.Y - s.Drop.Y);
                    Assert.AreEqual(dg, dd, 1e-9, "(" + p.X + "," + p.Y + ")");
                }
        }

        [Test]
        public void QaTranscription_IsRecognisedStar3Of100_WithB6Owned()
        {
            var b6 = BookCatalog.ModelIdsOf(new[] { "B6" });
            foreach (var (id, steps) in new[] { ("blintz", BlintzSpec), ("star", StarSpec) })
            {
                var r = Recognizer.Recognize(FoldPlanner.ApplyAll(steps), b6, ModelCatalog.Recognition);
                Assert.AreEqual(id, r.ModelId, id);
                Assert.AreEqual(Grade.Star3, r.Grade, id);
                Assert.AreEqual(100, r.Percent, id);
            }
        }

        [Test]
        public void PartlyFinishedStar_IsNeverTheStar()
        {
            // blintz + k flaps (k = 0..3) with all 24 sellable models as candidates: the result is not 별 (only the full 4 flaps are).
            var all = BookCatalog.ModelIdsOf(BookIds.Shelf);
            for (int k = 0; k < 4; k++)
            {
                var steps = BlintzSpec.Concat(StarFlapsSpec.Take(k).Select(f => f.step));
                var r = Recognizer.Recognize(FoldPlanner.ApplyAll(steps), all, ModelCatalog.Recognition);
                Assert.AreNotEqual("star", r.ModelId, "blintz + " + k + " flaps");
                if (k == 0) Assert.AreEqual("blintz", r.ModelId, "blintz + 0 flaps is the blintz");
            }
        }
    }
}
