using System.Linq;
using NUnit.Framework;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Game;
using Origami.Core.Recognition;
using static Origami.Tests.Qa.WsDriver;

namespace Origami.Tests.Qa
{
    /// <summary>
    /// QA ORIGAMI-010: black-box checks of the owned [Core] acceptance criteria not already covered by the scripted runs,
    /// matrix, tutorial and fuzz fixtures. Expected values are typed from FEATURE_SPECS / CONTENT. v3 migration (ORIGAMI-046): 6 sheets,
    /// book purchases, popular books with saturation, quotas, BAD-1 and RestoreChapter.
    /// </summary>
    [TestFixture]
    public class WorkshopAcSpecQaTests
    {
        private static void AssertFreshRun(GameSnapshot s)
        {
            Assert.That(s.Day, Is.EqualTo(1));
            Assert.That(s.Money, Is.EqualTo(20));
            Assert.That(s.SheetsLeft, Is.EqualTo(6));
            CollectionAssert.AreEqual(new[] { "B1" }, s.OwnedBookIds);
            CollectionAssert.AreEqual(new[] { "plane", "house", "envelope", "hat" }, s.OwnedModelIds);
            Assert.That(s.CurrentBookId, Is.EqualTo("B1"));
            Assert.That(s.FreeSheetAvailable, Is.True);
            Assert.That(s.TutorialFinished, Is.False);
            Assert.That(s.HasSat, Is.False);
            Assert.That(s.Mode, Is.EqualTo(WorkshopMode.Walking));
            Assert.That(s.Sheet, Is.Null);
            Assert.That(s.BookOpen, Is.False);
            Assert.That(s.BookPage, Is.EqualTo(0));
            Assert.That(s.Display.Count, Is.EqualTo(0));
            Assert.That(s.Completions, Is.EqualTo(CompletionCounts.Empty));
            Assert.That(s.Sales, Is.EqualTo(SalesCounts.Empty));
            Assert.That(s.FailureCount + s.TotalSales + s.TotalPaperCost + s.TotalBookCost + s.TotalOilCost + s.QuotasPaidTotal, Is.EqualTo(0));
            Assert.That(s.RetryCount, Is.EqualTo(0));
            Assert.That(s.StoryLog, Is.EqualTo(new[] { "S1", "S2" }));
            Assert.That(s.IsEnded, Is.False);
            Assert.That(s.EndReason, Is.EqualTo(RunEndReason.None));
            Assert.That(s.EndingId, Is.Null);
            Assert.That(s.PopularBookId, Is.EqualTo("B1"));
        }

        [Test]
        public void F001_AC01_AC07_NewRunState_AndNewRunMidDay2()
        {
            var g = new OrigamiGame();
            AssertFreshRun(g.Snapshot);
            Night(g);
            Sit(g);
            Ok(g, x => x.OpenBook("B3"));
            Ok(g, x => x.TakeSheet());
            Ok(g, x => x.Fold(V(-1, 1), V(-1, -1), false, 0));
            Ok(g, x => x.NewRun());
            AssertFreshRun(g.Snapshot);
            Ok(g, x => x.NewRun());   // NewRun from a fresh run is accepted too
            AssertFreshRun(g.Snapshot);
        }

        [Test]
        public void F001_AC02_AC04_OneNight_AndSheetOnTableBlocksBed()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ok(g, x => x.TakeSheet());
            Stand(g);
            Rej(g, x => x.Interact(Bed), RejectReason.SheetOnTable);
            Assert.That(g.Snapshot.Mode, Is.EqualTo(WorkshopMode.Walking));
            Sit(g);
            Ok(g, x => x.Discard());
            Night(g);
            Assert.That(g.Snapshot.Day, Is.EqualTo(2));
            Assert.That(g.Snapshot.Money, Is.EqualTo(20));
            Assert.That(g.Snapshot.SheetsLeft, Is.EqualTo(6));
            Assert.That(g.Snapshot.FreeSheetAvailable, Is.False, "the free first sheet was used on day 1");
        }

        [Test]
        public void F001_AC06_MoneyZeroDuringTheDayIsNotBankruptcy()
        {
            // F-001 AC-07 (v3 numbering): day 2 money 2 → house → money 0 during the day, not bankrupt.
            var g = new OrigamiGame();
            Sit(g); Times(6, () => Waste(g)); Night(g);
            Sit(g); Times(4, () => Waste(g));
            Ref3(g, "house");
            Assert.That(g.Snapshot.Money, Is.EqualTo(0));
            Assert.That(g.Snapshot.IsEnded, Is.False);
            var st = Night(g);
            Assert.That(st.Total, Is.EqualTo(12), "day 2 house ★3 normal (popular B2)");
            Assert.That(g.Snapshot.Day, Is.EqualTo(3));
            Assert.That(g.Snapshot.Money, Is.EqualTo(12));
            Assert.That(g.Snapshot.IsEnded, Is.False);
        }

        [Test]
        public void F003_AC01_AC04_ModeRoundTrips()
        {
            var g = new OrigamiGame();
            Sit(g);
            Assert.That(g.Snapshot.Mode, Is.EqualTo(WorkshopMode.Seated));
            Assert.That(g.Snapshot.HasSat, Is.True);
            Ok(g, x => x.OpenBook(null));
            Ok(g, x => x.OpenBook(null));
            Assert.That(g.Snapshot.BookOpen, Is.True);
            Assert.That(g.Snapshot.BookVisible, Is.True);
            Stand(g);
            Sit(g);
            Assert.That(g.Snapshot.BookOpen, Is.False);
            Stand(g);
            Ok(g, x => x.Interact(Bookshelf));
            Assert.That(g.Snapshot.BookVisible, Is.True);
            Ok(g, x => x.CloseBook());
            Ok(g, x => x.Interact(Counter));
            Assert.That(g.Snapshot.Mode, Is.EqualTo(WorkshopMode.Counter));
            Ok(g, x => x.CloseCounter());
            Ok(g, x => x.Interact(Bed));
            Ok(g, x => x.Sleep(false));
            Assert.That(g.Snapshot.Mode, Is.EqualTo(WorkshopMode.Walking));
            Assert.That(g.Snapshot.Day, Is.EqualTo(1));
            Assert.That(g.Snapshot.HasSat, Is.True, "HasSat persists for the run");
        }

        [Test]
        public void F004_AC01_AC02_FirstSheetFreeThenPaid()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ok(g, x => x.TakeSheet());
            var sh = g.Snapshot.Sheet;
            Assert.That(sh.State.Facets.Count, Is.EqualTo(1));
            Assert.That(sh.FoldCount, Is.EqualTo(0));
            Assert.That(sh.State.TotalArea(), Is.EqualTo(4.0).Within(1e-6));
            Assert.That(sh.State.Facets[0].FrontUp, Is.False, "white side up (FrontUp = coloured side)");
            Assert.That(g.Snapshot.Money, Is.EqualTo(20));
            Assert.That(g.Snapshot.SheetsLeft, Is.EqualTo(5));
            Ok(g, x => x.Discard());
            Ok(g, x => x.TakeSheet());
            Assert.That(g.Snapshot.Money, Is.EqualTo(18));
            Assert.That(g.Snapshot.SheetsLeft, Is.EqualTo(4));
            Assert.That(g.Snapshot.TotalPaperCost, Is.EqualTo(2));
            Assert.That(g.Snapshot.Sheet.IsTutorial, Is.False);
        }

        [Test]
        public void F005_CommandLevel_UndoFlipUnfoldStandSit_AndCreases()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ok(g, x => x.TakeSheet());
            var r = Ok(g, x => x.Fold(V(-1, 1), V(-1, -1), false, 0));
            Assert.That(r.Plan, Is.Not.Null);
            Assert.That(g.Snapshot.Sheet.FoldCount, Is.EqualTo(1));
            Assert.That(g.Snapshot.Sheet.State.TotalArea(), Is.EqualTo(4.0).Within(1e-6));
            var afterFold = g.Snapshot.Sheet.State;
            Ok(g, x => x.Flip());
            Assert.That(g.Snapshot.Sheet.FoldCount, Is.EqualTo(1));
            Ok(g, x => x.Undo());
            V2SpecBook.AssertSameState(afterFold, g.Snapshot.Sheet.State, 1e-6, "undo flip");
            // AC-11: crease across two layers leaves two crease segments; facets and folds unchanged.
            Ok(g, x => x.Crease(V(-1, 0), V(1, 0), 0));
            Assert.That(g.Snapshot.Sheet.State.Creases.Count, Is.EqualTo(2));
            Assert.That(g.Snapshot.Sheet.State.Creases.Sum(c => c.Length), Is.EqualTo(2.0).Within(1e-6));
            Assert.That(g.Snapshot.Sheet.State.Facets.Count, Is.EqualTo(2));
            Assert.That(g.Snapshot.Sheet.FoldCount, Is.EqualTo(1));
            Assert.That(g.Snapshot.Sheet.CreaseCount, Is.EqualTo(1));
            // AC-07: standing up keeps the sheet.
            var keep = g.Snapshot.Sheet.State;
            Stand(g);
            Sit(g);
            V2SpecBook.AssertSameState(keep, g.Snapshot.Sheet.State, 1e-9, "stand/sit");
            Assert.That(g.Snapshot.Sheet.CanUndo, Is.True);
            // AC-05: Unfold resets to the flat square and clears history.
            Ok(g, x => x.Fold(V(1, 0), V(0.6, -0.8), false, 0));
            Ok(g, x => x.Unfold());
            Assert.That(g.Snapshot.Sheet.FoldCount, Is.EqualTo(0));
            Assert.That(g.Snapshot.Sheet.State.Facets.Count, Is.EqualTo(1));
            Assert.That(g.Snapshot.Sheet.State.Creases.Count, Is.EqualTo(0));
            Assert.That(g.Snapshot.Sheet.CanUndo, Is.False);
            Rej(g, x => x.Undo(), RejectReason.NothingToUndo);
            // AC-10
            Ok(g, x => x.Crease(V(-1, 1), V(1, 1), 0));
            Assert.That(g.Snapshot.Sheet.State.Creases.Count, Is.EqualTo(1));
            Assert.That(g.Snapshot.Sheet.State.Creases[0].Length, Is.EqualTo(2.0).Within(1e-6));
            Rej(g, x => x.Finish(), RejectReason.NoFolds);
            Ok(g, x => x.Undo());
            Assert.That(g.Snapshot.Sheet.State.Creases.Count, Is.EqualTo(0));
        }

        [Test]
        public void F005_AC09_NonTutorialSheetNeverShowsGuide()
        {
            var g = new OrigamiGame();
            Sit(g);
            Waste(g);
            Ok(g, x => x.TakeSheet());
            foreach (var row in V2SpecBook.Book("plane"))
            {
                var r = Apply(g, row, "plane");
                Assert.That(r.GuideScore, Is.Null);
                Assert.That(g.Snapshot.Sheet.GuideVisible, Is.False);
                Assert.That(g.Snapshot.Sheet.GuideScores.Count, Is.EqualTo(0));
            }
        }

        [Test]
        public void F007_AC05_FoldWithBookOpen()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ok(g, x => x.TakeSheet());
            Ok(g, x => x.OpenBook(null));
            Ok(g, x => x.TurnPage(6));
            Ok(g, x => x.Fold(V(-1, 1), V(-1, -1), false, 0));
            Assert.That(g.Snapshot.BookOpen, Is.True);
            Assert.That(g.Snapshot.BookPage, Is.EqualTo(6));
            Ok(g, x => x.CloseBook());
            Rej(g, x => x.TurnPage(8), RejectReason.WrongMode);
        }

        [Test]
        public void F008_AC04_DogWithoutItsBookIsCrumpled_ThenBoughtIsStar3()
        {
            // v3: the dog is in B3 (60). Day 2 with 80 (Day setup), tutorial sheet wasted first.
            var g = Day(2, 80);
            Sit(g);
            Waste(g);
            var crumpled = Ref(g, "dog");
            Assert.That(crumpled.IsPiece, Is.False, "B3 not owned → crumpled (R-013)");
            Assert.That(g.Snapshot.Display.Count, Is.EqualTo(0));
            Ok(g, x => x.TakeSheet());
            Buy(g, "B3");
            Assert.That(g.Snapshot.Money, Is.EqualTo(16));
            foreach (var row in V2SpecBook.Book("dog")) Apply(g, row, "dog");
            var fin = Ok(g, x => x.Finish());
            Assert.That(fin.Recognition.ModelId, Is.EqualTo("dog"));
            Assert.That(fin.Recognition.Grade, Is.EqualTo(Grade.Star3));
            Assert.That(g.Snapshot.Money, Is.EqualTo(16));
            Assert.That(g.Snapshot.FailureCount, Is.EqualTo(2));
        }

        [Test]
        public void F010_AC01_AC05_FinishDisplayFailures()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ref3(g, "house");
            var d = g.Snapshot.Display.Single();
            Assert.That((d.ModelId, d.Grade, d.Percent), Is.EqualTo(("house", Grade.Star3, 100)));
            Assert.That(d.Shape, Is.Not.Null);
            Assert.That(g.Snapshot.Completions.Get("house", Grade.Star3), Is.EqualTo(1));
            Assert.That(g.Snapshot.Sheet, Is.Null);
            Assert.That(g.Snapshot.Money, Is.EqualTo(20));
            Ok(g, x => x.TakeSheet());
            Ok(g, x => x.Fold(V(-1, 1), V(-1, -1), false, 0));
            var half = Ok(g, x => x.Finish()).Recognition;
            Assert.That(half.IsPiece, Is.False);
            Assert.That(half.BestModelId, Is.EqualTo("house"));
            Assert.That(g.Snapshot.FailureCount, Is.EqualTo(1));
            Assert.That(g.Snapshot.Display.Count, Is.EqualTo(1));
            Assert.That(g.Snapshot.Completions.Total("house"), Is.EqualTo(1));
            Times(4, () => Ref3(g, "house"));
            Assert.That(g.Snapshot.Display.Count, Is.EqualTo(5));
            Assert.That(g.Snapshot.SheetsLeft, Is.EqualTo(0));
            Assert.That(g.Snapshot.Display.Select(p => p.CopyIndex).ToArray(), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
        }

        [Test]
        public void F011_AC03_AC05_AC06_SettlementObject()
        {
            var g = new OrigamiGame();
            Sit(g);
            Assert.That(Var(g, 0.06).Grade, Is.EqualTo(Grade.Star2));
            Ref3(g, "house");
            Assert.That(Var(g, 0.15).Grade, Is.EqualTo(Grade.Star1));
            Assert.That(g.Snapshot.Money, Is.EqualTo(16));
            var st = Night(g);
            Assert.That(st.Lines.Select(l => (l.ModelId, l.Grade, l.CopyIndex, l.Price)).ToArray(),
                Is.EqualTo(new[] { ("house", Grade.Star2, 1, 12), ("house", Grade.Star3, 2, 10), ("house", Grade.Star1, 3, 2) }));
            Assert.That(st.Total, Is.EqualTo(24));
            Assert.That(st.MoneyAfter, Is.EqualTo(40));
            var empty = Night(g);
            Assert.That(empty.Lines.Count, Is.EqualTo(0));
            Assert.That(empty.Total, Is.EqualTo(0));
            Assert.That(empty.MoneyAfter, Is.EqualTo(40));
        }

        [Test]
        public void F011_AC05_PopularBookTable_AndTagPricesFromBasePrices()
        {
            // R-015 v3: popular book per day (CONTENT §5) and the price tag of a first copy = the formula on the CONTENT §1 base price.
            string[] popular = { "B1", "B2", "B1", "B3", "B2", "B4", "B3", "B5", "B4", "B6", "B5", "B6" };
            var g = Day(1, 1000, "B1", "B3", "B6");
            for (int d = 1; d <= 12; d++)
            {
                Assert.That(g.Snapshot.PopularBookId, Is.EqualTo(popular[d - 1]), "day " + d);
                Sit(g);
                foreach (var (id, book, basePrice) in new[] { ("house", "B1", 8), ("dog", "B3", 18), ("tulip", "B6", 36) })
                {
                    Ref3(g, id);
                    var tag = g.Snapshot.Display.Last();
                    bool pop = book == popular[d - 1];
                    Assert.That(tag.Popular, Is.EqualTo(pop), id + " day " + d);
                    Assert.That(tag.Price, Is.EqualTo(basePrice * 150 * (pop ? 150 : 100) / 10000), id + " day " + d);
                }
                Night(g);
            }
            Assert.That(g.Snapshot.Day, Is.EqualTo(13));
            Assert.That(g.Snapshot.PopularBookId, Is.Null);
        }

        [Test]
        public void F012_EndingTable_AC01_AC02()
        {
            // R-018 v3 (CONTENT §8): (reason, money, books, dragon) → ending + epilogue; lamps never matter.
            Assert.That(EndingRules.Evaluate(RunEndReason.QuotaFailed, 500, 6, Grade.None, 0).EndingId, Is.EqualTo("BAD-1"));
            Assert.That(EndingRules.Evaluate(RunEndReason.Bankrupt, 0, 1, Grade.None, 0).EndingId, Is.EqualTo("BAD-1"));
            Assert.That(EndingRules.Evaluate(RunEndReason.BossLost, 900, 6, Grade.None, 0).EndingId, Is.EqualTo("BAD-2"));
            Assert.That(EndingRules.Evaluate(RunEndReason.BossWon, 196, 6, Grade.Star3, 0).EndingId, Is.EqualTo("TRUE"));
            Assert.That(EndingRules.Evaluate(RunEndReason.BossWon, 196, 5, Grade.Star3, 0).EndingId, Is.EqualTo("GOOD"));
            Assert.That(EndingRules.Evaluate(RunEndReason.BossWon, 196, 6, Grade.Star2, 0).EndingId, Is.EqualTo("GOOD"));
            Assert.That(EndingRules.Evaluate(RunEndReason.BossWon, 300, 5, Grade.Star2, 2).Epilogue, Is.True);
            Assert.That(EndingRules.Evaluate(RunEndReason.BossWon, 299, 5, Grade.Star2, 0).Epilogue, Is.False);
            Assert.That(EndingRules.Evaluate(RunEndReason.BossWon, 300, 6, Grade.Star3, 3).Epilogue, Is.True);
            Assert.That(EndingRules.Evaluate(RunEndReason.BossLost, 900, 6, Grade.None, 3).Epilogue, Is.False);
            Assert.That(EndingRules.Evaluate(RunEndReason.QuotaFailed, 500, 6, Grade.None, 0).Epilogue, Is.False);
        }

        [Test]
        public void F012_AC03_AC08_IdleRunResult_ThenRestoreAndNewRun()
        {
            var g = new OrigamiGame();
            Times(3, () => Night(g));
            Assert.That(g.Snapshot.EndingId, Is.EqualTo("BAD-1"));
            Assert.That(g.Snapshot.EndReason, Is.EqualTo(RunEndReason.QuotaFailed));
            Assert.That(g.Snapshot.Money, Is.EqualTo(20));
            Assert.That(g.Snapshot.FailureCount, Is.EqualTo(0));
            Assert.That(g.Snapshot.RetryChapter, Is.EqualTo(1));
            Ok(g, x => x.RestoreChapter());
            Assert.That(g.Snapshot.RetryCount, Is.EqualTo(1));
            Assert.That((g.Snapshot.Day, g.Snapshot.Money, g.Snapshot.IsEnded), Is.EqualTo((1, 20, false)));
            Ok(g, x => x.NewRun());
            AssertFreshRun(g.Snapshot);
        }
    }
}
