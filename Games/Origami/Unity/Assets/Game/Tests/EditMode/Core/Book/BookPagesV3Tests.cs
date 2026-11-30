using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Book;
using Origami.Core.Catalog;
using Origami.Core.Folding;
using Origami.Core.Geometry;

namespace Origami.Tests.Book
{
    // C-321 BookPages.Get(book, page, owned books) [T3, ORIGAMI-044] — F-007 AC-02, F-008, CONTENT §2·§3.2, D-313.
    // Carries every property of the v2 BookPagesTests (44-page book) over to v3 page numbers (ARCHITECTURE §15.9):
    // pages outside B1 are located through BookDefinition (A3-15), B1 page numbers are CONTENT §3.1 literals.
    // Does not call the v2 shims (Get(int, …), CoverInfo/ContentsEntry PagePrice·Owned·Buyable — CODING_CONVENTION v3).
    public class BookPagesV3Tests
    {
        private const double Eps = 1e-6;     // paper coordinates
        private const double Lit = 1e-4;     // CONTENT 6-digit literals

        private static readonly string[] NewRun = { "B1" };
        private static readonly string[] AllShelf = { "B1", "B2", "B3", "B4", "B5", "B6" };
        private static readonly string[] None = new string[0];

        private static BookDefinition Book(string id) => BookCatalog.Find(id);
        private static ModelDefinition Model(string id) => Book(BookCatalog.BookOf(id)).Models.Single(m => m.Id == id);
        private static int Cover(string modelId) => Book(BookCatalog.BookOf(modelId)).CoverPage(modelId);
        private static Vec2 V(double x, double y) => new Vec2(x, y);

        private static void Close(Vec2 expected, Vec2 actual, double tol, string what)
        {
            Assert.That(actual.X, Is.EqualTo(expected.X).Within(tol), what + " x of " + actual);
            Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(tol), what + " y of " + actual);
        }

        private static bool Near(Vec2 a, Vec2 b, double tol) => Math.Abs(a.X - b.X) <= tol && Math.Abs(a.Y - b.Y) <= tol;

        private static void LineIs(StepDiagram d, Vec2 p, Vec2 q, double tol, string what)
        {
            bool same = Near(d.LineA, p, tol) && Near(d.LineB, q, tol);
            bool swapped = Near(d.LineA, q, tol) && Near(d.LineB, p, tol);
            Assert.IsTrue(same || swapped, what + ": line " + d.LineA + "–" + d.LineB + " expected " + p + "–" + q);
        }

        // ------------------------------------------------------------------------------------------------ F-007 AC-02

        [Test]
        public void F007_AC02_B1Page6IsPlaneStep4Diagram()
        {
            var page = BookPages.Get("B1", 6, NewRun);
            Assert.AreEqual("B1", page.BookId);
            Assert.AreEqual(6, page.Index);
            Assert.AreEqual(BookPageKind.Step, page.Kind);
            Assert.AreEqual("plane", page.ModelId);
            Assert.IsFalse(page.Sealed);
            Assert.AreEqual(4, page.StepNumber);
            Assert.AreEqual(6, page.StepTotal);
            Assert.AreEqual("4 / 6", page.StepLabel);
            Assert.IsNull(page.Cover);
            Assert.IsNull(page.CompleteShape);
            Assert.IsNull(page.Book);
            Assert.IsNull(page.NoteBeatId);
            Assert.AreEqual(0, page.Contents.Count);

            var d = page.Diagram;
            Assert.IsNotNull(d);
            Assert.AreEqual(2, d.BeforeFolds);
            Assert.AreEqual(1, d.BeforeCreases);
            Assert.AreEqual(3, d.Before.Facets.Count);
            Assert.AreEqual(1, d.Before.Creases.Count);
            Assert.AreEqual(5, d.After.Facets.Count);
            LineIs(d, V(0, 1), V(-0.8284, -1), Lit, "plane 4");
            Assert.AreEqual(FoldStepKind.Fold, d.Step.Kind);
            Close(V(-1, 0), d.Step.Grab, Eps, "grab");
            Close(V(0, -0.4142), d.Step.Drop, Lit, "drop");
            Assert.IsFalse(d.Step.Mountain);
            Assert.AreEqual(0, d.Step.Layers);
            Assert.AreEqual("왼쪽 비스듬한 변을 가운데 자국에 맞춰 접어요. 접는 선은 위 꼭짓점에서 시작해요.", d.Text);
            Assert.AreEqual(SnapKind.Mark, d.Magnet);
            Assert.AreEqual(0, d.Anchors.Count);
            Assert.AreSame(Model("plane").StateBeforeStep(4), d.Before);
            Assert.AreSame(Model("plane").StateBeforeStep(5), d.After);
        }

        [Test]
        public void F007_AC02_B1Page3IsPlaneCreaseStep()
        {
            var page = BookPages.Get("B1", 3, NewRun);
            Assert.AreEqual("plane", page.ModelId);
            Assert.AreEqual(1, page.StepNumber);
            Assert.AreEqual("1 / 6", page.StepLabel);
            Assert.AreEqual(FoldStepKind.Crease, page.Diagram.Step.Kind);
            Assert.AreEqual(0, page.Diagram.BeforeFolds);
            Assert.AreEqual(0, page.Diagram.BeforeCreases);
            Assert.AreSame(PaperState.Initial, page.Diagram.Before);
            LineIs(page.Diagram, V(0, -1), V(0, 1), Eps, "plane 1");
            Assert.AreEqual(
                "왼쪽 변을 오른쪽 변에 맞춰 반으로 접었다가 펴요. 가운데 세로 자국이 생겨요. (Ctrl을 누른 채 놓기)", page.Diagram.Text);
        }

        [Test]
        public void F007_AC02_B6TulipStep4IsTopTwoLayers()
        {
            var page = BookPages.Get("B6", Cover("tulip") + 4, new[] { "B6" });
            Assert.AreEqual("B6", page.BookId);
            Assert.AreEqual("tulip", page.ModelId);
            Assert.AreEqual(4, page.StepNumber);
            Assert.AreEqual("4 / 5", page.StepLabel);
            Assert.AreEqual(2, page.Diagram.Step.Layers);
            Assert.AreEqual(FoldStepKind.Fold, page.Diagram.Step.Kind);
            LineIs(page.Diagram, V(0, -1), V(-0.428572, 0), Lit, "tulip 4");
            Assert.AreEqual(SnapKind.None, page.Diagram.Magnet);
        }

        // ------------------------------------------------------------------------------------------------ locked book (F-007 v3, F-008 v3, CONTENT §3.2)

        [Test]
        public void LockedB2_Page0IsContentsWithPriceAndBuy_Page1Sealed()
        {
            var page = BookPages.Get("B2", 0, NewRun);
            Assert.AreEqual(BookPageKind.Contents, page.Kind);
            Assert.AreEqual("B2", page.BookId);
            Assert.IsFalse(page.Sealed, "page 0 of a locked book is its cover (visible)");
            Assert.IsNull(page.ModelId);
            var c = page.Book;
            Assert.IsNotNull(c);
            Assert.AreEqual("B2", c.BookId);
            Assert.AreEqual("문방구", c.Name);
            Assert.AreEqual("반 접은 직사각형, 모서리를 가운데 선으로", c.Teaches);
            Assert.AreEqual(30, c.Price);
            Assert.IsFalse(c.Owned);
            Assert.IsTrue(c.Buyable);
            Assert.IsNull(c.MarginBeatId);
            Assert.AreEqual(Book("B2").ColorHex, c.ColorHex);
            Assert.AreEqual(Book("B2").Models.Count, c.Entries.Count);
            CollectionAssert.AreEqual(c.Entries, page.Contents);

            var symbols = BookPages.Get("B2", 1, NewRun);
            Assert.AreEqual(BookPageKind.Symbols, symbols.Kind);
            Assert.IsTrue(symbols.Sealed, "봉인됨 — 이 책을 사세요");
            Assert.IsNull(symbols.Book);
            Assert.IsNull(symbols.Diagram);
            Assert.IsNull(symbols.Cover);
            Assert.AreEqual(0, symbols.Contents.Count);
        }

        [Test]
        public void LockedB6_ContentsShowsSilhouettes_AndEveryModelPageIsSealed()
        {
            var b6 = Book("B6");
            var page = BookPages.Get("B6", 0, NewRun);
            var c = page.Book;
            Assert.AreEqual("여름밤", c.Name);
            Assert.AreEqual(200, c.Price);
            Assert.IsFalse(c.Owned);
            Assert.IsTrue(c.Buyable);
            Assert.AreEqual(b6.Models.Count, c.Entries.Count);
            for (int i = 0; i < b6.Models.Count; i++)
            {
                var m = b6.Models[i];
                var e = c.Entries[i];
                Assert.AreEqual(m.Id, e.ModelId);
                Assert.AreEqual(m.DisplayName, e.Name);
                Assert.AreEqual(b6.CoverPage(m.Id), e.CoverPage, m.Id);
                Assert.AreSame(m.ReferenceState, e.Silhouette, m.Id);
                Assert.AreEqual(m.CoverRotationDeg, e.RotationDeg, 1e-12, m.Id);
            }
            Assert.AreEqual(45.0, c.Entries.Single(e => e.ModelId == "tulip").RotationDeg, 1e-12);

            int cover = b6.CoverPage("tulip");
            var coverPage = BookPages.Get("B6", cover, NewRun);
            Assert.AreEqual(BookPageKind.Cover, coverPage.Kind);
            Assert.AreEqual("tulip", coverPage.ModelId);
            Assert.IsTrue(coverPage.Sealed);
            Assert.IsNull(coverPage.Cover);

            var step = BookPages.Get("B6", cover + 1, NewRun);
            Assert.AreEqual(BookPageKind.Step, step.Kind);
            Assert.IsTrue(step.Sealed);
            Assert.IsNull(step.Diagram);
            Assert.AreEqual(1, step.StepNumber);
            Assert.AreEqual(5, step.StepTotal);
            Assert.AreEqual("1 / 5", step.StepLabel);

            var complete = BookPages.Get("B6", cover + 6, NewRun);
            Assert.AreEqual(BookPageKind.Complete, complete.Kind);
            Assert.IsTrue(complete.Sealed);
            Assert.IsNull(complete.CompleteShape);
        }

        [Test]
        public void AfterBuying_TheSameBookPagesHaveDiagrams()
        {
            var owned = new[] { "B1", "B6" };
            int cover = Cover("tulip");
            Assert.IsFalse(BookPages.Get("B6", cover + 1, owned).Sealed);
            Assert.IsNotNull(BookPages.Get("B6", cover + 1, owned).Diagram);
            Assert.AreSame(Model("tulip").Steps[0], BookPages.Get("B6", cover + 1, owned).Diagram.Step);
            Assert.AreSame(Model("tulip").ReferenceState, BookPages.Get("B6", cover + 6, owned).CompleteShape);
            var c = BookPages.Get("B6", 0, owned).Book;
            Assert.IsTrue(c.Owned);
            Assert.IsFalse(c.Buyable);
            Assert.IsFalse(BookPages.Get("B6", 1, owned).Sealed);
        }

        [Test]
        public void B3Contents_AlwaysCarriesTheS4MarginNote()
        {
            Assert.AreEqual("S4", BookPages.Get("B3", 0, NewRun).Book.MarginBeatId, "locked");
            Assert.AreEqual("S4", BookPages.Get("B3", 0, new[] { "B3" }).Book.MarginBeatId, "owned");
            Assert.AreEqual("동물 얼굴", BookPages.Get("B3", 0, NewRun).Book.Name);
            Assert.AreEqual(60, BookPages.Get("B3", 0, NewRun).Book.Price);
            foreach (var b in new[] { "B1", "B2", "B4", "B5", "B6" })
                Assert.IsNull(BookPages.Get(b, 0, AllShelf).Book.MarginBeatId, b);
        }

        // ------------------------------------------------------------------------------------------------ BOSS (A3-12, CONTENT §3.4)

        [Test]
        public void Boss_Page0IsTheMastersNote_ReadableWithoutOwningIt()
        {
            foreach (var owned in new[] { None, NewRun, AllShelf })
            {
                var page = BookPages.Get("BOSS", 0, owned);
                Assert.AreEqual("BOSS", page.BookId);
                Assert.AreEqual(BookPageKind.Note, page.Kind);
                Assert.AreEqual("S10", page.NoteBeatId);
                Assert.IsFalse(page.Sealed);
                var c = page.Book;
                Assert.AreEqual("BOSS", c.BookId);
                Assert.AreEqual("마지막 쪽", c.Name);
                Assert.AreEqual("", c.Teaches);
                Assert.AreEqual(0, c.Price);
                Assert.IsTrue(c.Owned);
                Assert.IsFalse(c.Buyable, "BOSS is not sold");
                Assert.AreEqual("S10", c.MarginBeatId);
                Assert.AreEqual(Book("BOSS").Models.Count, c.Entries.Count);

                var symbols = BookPages.Get("BOSS", 1, owned);
                Assert.AreEqual(BookPageKind.Symbols, symbols.Kind);
                Assert.IsFalse(symbols.Sealed);
                Assert.IsNull(symbols.NoteBeatId);
            }
        }

        // ------------------------------------------------------------------------------------------------ contents, covers, complete pages

        [Test]
        public void B1Contents_ListsTheFourModelsWithCoverPages()
        {
            var page = BookPages.Get("B1", 0, NewRun);
            Assert.AreEqual(BookPageKind.Contents, page.Kind);
            Assert.IsFalse(page.Sealed);
            Assert.IsNull(page.ModelId);
            Assert.IsNull(page.NoteBeatId);
            var c = page.Book;
            Assert.AreEqual("첫걸음", c.Name);
            Assert.AreEqual("접었다 펴기, 자국 자석", c.Teaches);
            Assert.AreEqual(0, c.Price);
            Assert.IsTrue(c.Owned);
            Assert.IsFalse(c.Buyable);
            var expected = new[] { ("plane", "종이비행기", 2), ("house", "집", 10), ("envelope", "편지봉투", 17), ("hat", "고깔모자", 22) };
            Assert.AreEqual(4, page.Contents.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                var e = page.Contents[i];
                Assert.AreSame(c.Entries[i], e);
                Assert.AreEqual(expected[i].Item1, e.ModelId);
                Assert.AreEqual(expected[i].Item2, e.Name);
                Assert.AreEqual(expected[i].Item3, e.CoverPage, e.ModelId);
                Assert.AreSame(Model(e.ModelId).ReferenceState, e.Silhouette, e.ModelId);
            }
        }

        [Test]
        public void Covers_ShowModelData_WhenReadable()
        {
            foreach (var b in BookCatalog.Books)
                foreach (var m in b.Models)
                {
                    var page = BookPages.Get(b.Id, b.CoverPage(m.Id), new[] { b.Id });
                    Assert.AreEqual(BookPageKind.Cover, page.Kind, m.Id);
                    Assert.IsFalse(page.Sealed, m.Id);
                    Assert.IsNull(page.Diagram, m.Id);
                    Assert.AreEqual(0, page.StepNumber, m.Id);
                    Assert.AreEqual("", page.StepLabel, m.Id);
                    var c = page.Cover;
                    Assert.AreEqual(m.Id, c.ModelId);
                    Assert.AreEqual(m.DisplayName, c.Name, m.Id);
                    Assert.AreSame(m.ReferenceState, c.Silhouette, m.Id);
                    Assert.AreEqual(m.CoverRotationDeg, c.RotationDeg, 1e-12, m.Id);
                    Assert.AreEqual(m.Difficulty, c.Difficulty, m.Id);
                    Assert.AreEqual(m.ActionCount, c.ActionCount, m.Id);
                    Assert.AreEqual(m.Techniques, c.Techniques, m.Id);
                    Assert.AreEqual(m.BasePrice, c.BasePrice, m.Id);
                }
            // CONTENT §1·§4.4 literals for the B1 covers and the moved v2 models: (id, name, ★, actions, base, rotation)
            foreach (var (id, name, diff, actions, basePrice, rot) in new[]
                     {
                         ("plane", "종이비행기", 3, 6, 6, 0.0), ("house", "집", 2, 5, 8, 0.0), ("envelope", "편지봉투", 1, 3, 5, 0.0),
                         ("hat", "고깔모자", 1, 3, 5, 0.0), ("dog", "강아지 얼굴", 3, 6, 18, 0.0), ("tulip", "튤립", 3, 5, 36, 45.0),
                         ("cicada", "매미", 4, 10, 52, 45.0),
                     })
            {
                var c = BookPages.Get(BookCatalog.BookOf(id), Cover(id), AllShelf).Cover;
                Assert.AreEqual(name, c.Name, id);
                Assert.AreEqual(diff, c.Difficulty, id);
                Assert.AreEqual(actions, c.ActionCount, id);
                Assert.AreEqual(basePrice, c.BasePrice, id);
                Assert.AreEqual(rot, c.RotationDeg, 1e-12, id);
            }
        }

        [Test]
        public void CompletePages_ShowReferenceState_WhenReadable()
        {
            foreach (var b in BookCatalog.Books)
                foreach (var m in b.Models)
                {
                    int p = b.CoverPage(m.Id) + m.ActionCount + 1;
                    var page = BookPages.Get(b.Id, p, AllShelf);
                    Assert.AreEqual(BookPageKind.Complete, page.Kind, m.Id);
                    Assert.AreEqual(m.Id, page.ModelId);
                    Assert.IsFalse(page.Sealed);
                    Assert.AreSame(m.ReferenceState, page.CompleteShape, m.Id);
                    Assert.AreEqual(0, page.StepNumber);
                    Assert.AreEqual(0, page.StepTotal);
                    Assert.AreEqual("", page.StepLabel);
                    Assert.IsNull(page.Diagram);
                    Assert.IsNull(page.Cover);
                }
            // B1 literals (CONTENT §3.1): plane 9, house 16, envelope 21, hat 26
            foreach (var (p, id) in new[] { (9, "plane"), (16, "house"), (21, "envelope"), (26, "hat") })
                Assert.AreSame(Model(id).ReferenceState, BookPages.Get("B1", p, NewRun).CompleteShape, id);
        }

        // ------------------------------------------------------------------------------------------------ every diagram (CONTENT §2)

        // (kinds C/F, facets before each step (D-103, v2 BookPagesTests), line ends, magnet P/L/M/-) — the v2 models and B1.
        private static readonly double T = Math.Sqrt(2) - 1;

        private static readonly Dictionary<string, (string Kinds, int[] FacetsBefore, string Magnets, double[][] Lines)> Diagrams =
            new Dictionary<string, (string, int[], string, double[][])>
            {
                ["plane"] = ("CFFFFF", new[] { 1, 1, 2, 3, 5, 7 }, "PMPMPP",
                    new[] { L(0, -1, 0, 1), L(-1, 0, 0, 1), L(0, 1, 1, 0), L(-0.828427, -1, 0, 1), L(0, 1, 0.828427, -1), L(0, -1, 0, 1) }),
                ["house"] = ("FCCFF", new[] { 1, 2, 2, 2, 4 }, "PPPLL",
                    new[] { L(-1, 0, 1, 0), L(0, -1, 0, 0), L(1, -0.5, -1, -0.5), L(-1, -0.5, 0, 0), L(0, 0, 1, -0.5) }),
                ["envelope"] = ("CFF", new[] { 1, 1, 2 }, "PMP", new[] { L(0, -1, 0, 1), L(-1, 0, 0, 1), L(0, 1, 1, 0) }),
                ["hat"] = ("FCF", new[] { 1, 2, 2 }, "PP-", new[] { L(-1, 1, 1, -1), L(-1, -1, 0, 0), L(0.2, -1, -1, 0.2) }),
                ["dog"] = ("FCCFFF", new[] { 1, 2, 2, 2, 4, 6 }, "PPP--P",
                    new[] { L(-1, 1, 1, -1), L(-1, -1, 0, 0), L(0, -1, -1, 0), L(-1, 0.42, -0.033333, 0.033333), L(0.033333, -0.033333, 0.42, -1), L(-0.5, -1, -1, -0.5) }),
                ["tulip"] = ("FFFFF", new[] { 1, 2, 4, 6, 8 }, "PPP-L",
                    new[] { L(-1, 1, 1, -1), L(-1, 0, 0, 0), L(0, 0, 0, -1), L(0, -1, -0.428572, 0), L(0.386473, -0.594203, -1, 0) }),
                ["cicada"] = ("FFFCCFFFFF", new[] { 1, 2, 4, 6, 6, 6, 8, 10, 12, 20 }, "PPPPP-LPPP",
                    new[]
                    {
                        L(-1, 1, 1, -1), L(-1, 0, 0, 0), L(0, 0, 0, -1), L(-1, -1, 0, 0), L(-0.5, -1, -0.5, 0), L(0, -1, -0.612903, 0),
                        L(0.150257, -0.704996, -1, 0), L(-0.38, -1, -1, -0.38), L(-0.94, -0.44, -0.139167, 0.360833), L(0.360833, -0.139167, -0.44, -0.94),
                    }),
            };

        private static double[] L(double ax, double ay, double bx, double by) => new[] { ax, ay, bx, by };

        [Test]
        public void AllStepDiagrams_MatchTheCatalogue_AndContentSection2()
        {
            int checkedModels = 0;
            foreach (var b in BookCatalog.Books)
                foreach (var model in b.Models)
                {
                    string id = model.Id;
                    int cover = b.CoverPage(id);
                    int n = model.ActionCount;
                    bool known = Diagrams.TryGetValue(id, out var spec);
                    if (known)
                    {
                        checkedModels++;
                        Assert.AreEqual(spec.Kinds.Length, n, id);
                    }
                    for (int step = 1; step <= n; step++)
                    {
                        string what = b.Id + "/" + id + " step " + step;
                        var page = BookPages.Get(b.Id, cover + step, AllShelf);
                        Assert.AreEqual(BookPageKind.Step, page.Kind, what);
                        Assert.AreEqual(id, page.ModelId, what);
                        Assert.AreEqual(step, page.StepNumber, what);
                        Assert.AreEqual(n, page.StepTotal, what);
                        Assert.AreEqual(step + " / " + n, page.StepLabel, what);
                        var d = page.Diagram;
                        Assert.IsNotNull(d, what);
                        int folds = model.Steps.Take(step - 1).Count(s => s.Kind == FoldStepKind.Fold);
                        int creases = model.Steps.Take(step - 1).Count(s => s.Kind == FoldStepKind.Crease);
                        Assert.AreEqual(folds, d.BeforeFolds, what);
                        Assert.AreEqual(creases, d.BeforeCreases, what);
                        Assert.AreSame(model.StateBeforeStep(step), d.Before, what);
                        Assert.AreSame(model.StateBeforeStep(step + 1), d.After, what);
                        Assert.AreSame(model.Steps[step - 1], d.Step, what);
                        Assert.AreEqual(model.StepTexts[step - 1], d.Text, what);
                        Assert.IsFalse(string.IsNullOrEmpty(d.Text), what);
                        var snap = DropSnap.Snap(d.Before, d.Step.Grab, d.Step.Drop);
                        Assert.AreEqual(snap.Kind, d.Magnet, what);
                        Assert.AreEqual(snap.Kind == SnapKind.Point ? 1 : snap.Kind == SnapKind.Line ? 2 : 0, d.Anchors.Count, what);
                        if (!known) continue;

                        Assert.AreEqual(spec.Kinds[step - 1] == 'C' ? FoldStepKind.Crease : FoldStepKind.Fold, d.Step.Kind, what);
                        Assert.AreEqual(spec.Kinds.Substring(0, step - 1).Count(c => c == 'F'), d.BeforeFolds, what);
                        Assert.AreEqual(spec.FacetsBefore[step - 1], d.Before.Facets.Count, what + " facets before");
                        var l = spec.Lines[step - 1];
                        LineIs(d, V(l[0], l[1]), V(l[2], l[3]), Lit, what);
                        char mag = spec.Magnets[step - 1];
                        var kind = mag == 'P' ? SnapKind.Point : mag == 'L' ? SnapKind.Line : mag == 'M' ? SnapKind.Mark : SnapKind.None;
                        Assert.AreEqual(kind, d.Magnet, what + " magnet");
                        // an exact P input is not moved by the magnet (R-021), so the anchor is the drop point
                        if (mag == 'P') Close(d.Step.Drop, d.Anchors[0], Lit, what + " anchor");
                    }
                    Assert.AreSame(model.ReferenceState, BookPages.Get(b.Id, cover + n, AllShelf).Diagram.After, id);
                }
            Assert.AreEqual(Diagrams.Count, checkedModels, "every T3 model has a CONTENT §2 row here");
        }

        [Test]
        public void LineMagnetAnchors_AreTheTwoLandmarksNamedByTheBookText()
        {
            // house 4/5 (B1 14, 15), tulip 5 and cicada 7 (B6, via their cover pages) — same anchors as v2.
            AnchorsAre("B1", 14, V(-1, -0.5), V(0, 0));
            AnchorsAre("B1", 15, V(0, 0), V(1, -0.5));
            AnchorsAre("B6", Cover("tulip") + 5, V(-1, 0), V(-0.3, -0.3));
            AnchorsAre("B6", Cover("cicada") + 7, V(-1, 0), V(-0.38, -0.38));
        }

        private static void AnchorsAre(string book, int page, Vec2 p, Vec2 q)
        {
            var d = BookPages.Get(book, page, AllShelf).Diagram;
            Assert.AreEqual(SnapKind.Line, d.Magnet, book + " page " + page);
            Assert.AreEqual(2, d.Anchors.Count);
            bool ok = (Near(d.Anchors[0], p, Lit) && Near(d.Anchors[1], q, Lit)) || (Near(d.Anchors[0], q, Lit) && Near(d.Anchors[1], p, Lit));
            Assert.IsTrue(ok, book + " page " + page + ": " + d.Anchors[0] + ", " + d.Anchors[1]);
        }

        // ------------------------------------------------------------------------------------------------ every page, arguments

        [Test]
        public void EveryPage_OfEveryBook_FollowsTheLayoutAndReadability()
        {
            foreach (var owned in new[] { None, NewRun, new[] { "B1", "B3" }, AllShelf })
                foreach (var b in BookCatalog.Books)
                {
                    bool readable = b.Id == "BOSS" || owned.Contains(b.Id);
                    for (int p = 0; p < b.PageCount; p++)
                    {
                        string what = b.Id + " page " + p + " owned [" + string.Join(",", owned) + "]";
                        var page = BookPages.Get(b.Id, p, owned);
                        Assert.AreEqual(b.Id, page.BookId, what);
                        Assert.AreEqual(p, page.Index, what);
                        Assert.AreEqual(b.KindOf(p), page.Kind, what);
                        Assert.AreEqual(b.ModelAt(p), page.ModelId, what);
                        Assert.AreEqual(b.StepAt(p), page.StepNumber, what);
                        Assert.AreEqual(p != 0 && !readable, page.Sealed, what);
                        Assert.AreEqual(p == 0, page.Book != null, what);
                        if (p == 0)
                        {
                            Assert.AreEqual(readable, page.Book.Owned, what);
                            Assert.AreEqual(b.Sellable && !readable, page.Book.Buyable, what);
                            Assert.AreEqual(b.Models.Count, page.Contents.Count, what);
                        }
                        else Assert.AreEqual(0, page.Contents.Count, what);
                        Assert.AreEqual(page.Kind == BookPageKind.Step && readable, page.Diagram != null, what);
                        Assert.AreEqual(page.Kind == BookPageKind.Cover && readable, page.Cover != null, what);
                        Assert.AreEqual(page.Kind == BookPageKind.Complete && readable, page.CompleteShape != null, what);
                        Assert.AreEqual(page.Kind == BookPageKind.Note ? "S10" : null, page.NoteBeatId, what);
                        Assert.IsNotNull(page.StepLabel, what);
                    }
                }
        }

        [Test]
        public void OwnedList_IgnoresNullUnknownAndDuplicatesAndIsOrdinal()
        {
            var owned = new[] { null, "B7", "", "b6", "B6", "B6", "BOSS" };
            Assert.IsFalse(BookPages.Get("B6", Cover("tulip") + 1, owned).Sealed);
            Assert.IsTrue(BookPages.Get("B1", 3, owned).Sealed, "B1 not in the list");
            Assert.IsTrue(BookPages.Get("B3", Cover("dog") + 1, owned).Sealed, "B3 not in the list");
            Assert.IsTrue(BookPages.Get("B3", 0, new[] { "b3" }).Book.Buyable, "Ordinal");
        }

        [Test]
        public void Get_IsDeterministic()
        {
            int p = Cover("cicada") + 7;
            var a = BookPages.Get("B6", p, AllShelf);
            var b = BookPages.Get("B6", p, AllShelf);
            Assert.AreEqual(a.Diagram.LineA, b.Diagram.LineA);
            Assert.AreEqual(a.Diagram.LineB, b.Diagram.LineB);
            Assert.AreEqual(a.Diagram.Magnet, b.Diagram.Magnet);
            CollectionAssert.AreEqual(a.Diagram.Anchors, b.Diagram.Anchors);
            Assert.AreSame(a.Diagram.Before, b.Diagram.Before);
        }

        [Test]
        public void Lists_AreReadOnly()
        {
            var page = BookPages.Get("B1", 0, NewRun);
            Assert.Throws<NotSupportedException>(() => ((IList<ContentsEntry>)page.Contents).Add(null));
            Assert.Throws<NotSupportedException>(() => ((IList<ContentsEntry>)page.Book.Entries).Add(null));
            var anchors = BookPages.Get("B1", 5, NewRun).Diagram.Anchors;
            Assert.Throws<NotSupportedException>(() => ((IList<Vec2>)anchors).Add(default));
        }

        [Test]
        public void Get_PageOutOfRangeThrows_ForEveryBook()
        {
            foreach (var b in BookCatalog.Books)
                foreach (int p in new[] { -1, b.PageCount, int.MinValue, int.MaxValue })
                    Assert.Throws<ArgumentOutOfRangeException>(() => BookPages.Get(b.Id, p, AllShelf), b.Id + " " + p);
            Assert.Throws<ArgumentOutOfRangeException>(() => BookPages.Get("B1", 27, AllShelf));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("B7")]
        [TestCase("b1")]
        [TestCase("plane")]
        public void Get_UnknownBookThrows(string bookId)
        {
            Assert.Throws<ArgumentException>(() => BookPages.Get(bookId, 0, AllShelf));
        }

        [Test]
        public void Get_NullOwnedThrows()
        {
            Assert.Throws<ArgumentNullException>(() => BookPages.Get("B1", 0, null));
            Assert.Throws<ArgumentNullException>(() => BookPages.Get("B1", 6, null));
            Assert.Throws<ArgumentNullException>(() => BookPages.Get("BOSS", 0, null));
        }
    }
}
