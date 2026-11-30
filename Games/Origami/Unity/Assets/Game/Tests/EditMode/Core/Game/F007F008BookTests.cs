using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Game;
using Origami.Core.Recognition;
using static Origami.Tests.Game.GameScenarios;

namespace Origami.Tests.Game
{
    // F-007 AC-03~AC-07 (books, current book and pages, locked books, S4 — R-010, R-024) and F-008 AC-01~AC-03, AC-05 before the
    // boss (buying books, R-013, R-014). F-008 AC-04 (pencil · cup) is T7; the boss part of AC-05 is F016BossTests. Page numbers come from
    // BookDefinition (A3-15) except the B1 literals of CONTENT §3.1.
    public class F007F008BookTests
    {
        [Test]
        public void F007_AC03_LockedBook_CurrentBookPage0_TurnPageStaysOnTheCover()
        {
            var g = new OrigamiGame();
            Shelf(g);
            Ok(g, g.OpenBook(BookIds.B2));
            var s = g.Snapshot;
            Assert.AreEqual(BookIds.B2, s.CurrentBookId);
            Assert.AreEqual(0, s.BookPage);
            Assert.IsFalse(s.OwnedBookIds.Contains(BookIds.B2));
            Ok(g, g.TurnPage(10));
            Assert.AreEqual(0, g.Snapshot.BookPage, "a locked book shows only its cover spread");
            Ok(g, g.TurnPage(-4));
            Assert.AreEqual(0, g.Snapshot.BookPage);
            Assert.AreEqual(0, g.Snapshot.PageOf(BookIds.B1), "other books keep their page");
        }

        [Test]
        public void F007_AC03_AfterBuying_TheBookTurnsPages()
        {
            // F-011 AC-01 morning (day 2, money 42), then the B2 purchase of AC-03.
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Ref(g, ModelIds.Plane));
            Night(g);
            Assert.AreEqual(42, g.Snapshot.Money);
            Shelf(g);
            Ok(g, g.OpenBook(BookIds.B2));
            Ok(g, g.BuyBook(BookIds.B2));
            Assert.AreEqual(12, g.Snapshot.Money);
            Ok(g, g.TurnPage(2));
            // B2's models arrive with T7: the page follows the B2 layout (2 once its models are in, CONTENT §3.1).
            Assert.AreEqual(BookCatalog.Find(BookIds.B2).ClampToSpread(2), g.Snapshot.BookPage);

            // Same rule with a book that already has its model pages: B3 (rabbit cover at 2, CONTENT §3.1).
            var h = Day(2, 80);
            Shelf(h);
            Ok(h, h.OpenBook(BookIds.B3));
            Ok(h, h.TurnPage(2));
            Assert.AreEqual(0, h.Snapshot.BookPage, "locked");
            Ok(h, h.BuyBook(BookIds.B3));
            Ok(h, h.TurnPage(2));
            Assert.AreEqual(2, h.Snapshot.BookPage);
            Assert.AreEqual(BookCatalog.Find(BookIds.B3).CoverPage(ModelIds.Rabbit), h.Snapshot.BookPage);
        }

        [Test]
        public void F007_AC04_TurnPageClampsAndEveryBookKeepsItsPage()
        {
            var g = new OrigamiGame();
            Shelf(g);
            Assert.AreEqual(BookIds.B1, g.Snapshot.CurrentBookId);
            Assert.AreEqual(0, g.Snapshot.BookPage);
            int last = BookCatalog.Find(BookIds.B1).PageCount - 1;
            Assert.AreEqual(26, last, "B1 = 27 pages (CONTENT §3.1)");
            var expected = new[] { (-1, 0), (17, 16), (99, 26), (26, 26), (int.MinValue, 0), (int.MaxValue, 26), (2, 2), (1, 0) };
            foreach (var (p, e) in expected)
            {
                Ok(g, g.TurnPage(p));
                Assert.AreEqual(e, g.Snapshot.BookPage, "TurnPage(" + p + ")");
                Assert.AreEqual(0, g.Snapshot.BookPage % 2);
            }
            Ok(g, g.TurnPage(16));
            Ok(g, g.OpenBook(BookIds.B2));
            Assert.AreEqual(0, g.Snapshot.BookPage, "B2 page 0");
            Ok(g, g.OpenBook(BookIds.B1));
            Assert.AreEqual(16, g.Snapshot.BookPage, "B1 remembers 16");
            Ok(g, g.CloseBook());
            Shelf(g);
            Assert.AreEqual(BookIds.B1, g.Snapshot.CurrentBookId);
            Assert.AreEqual(16, g.Snapshot.BookPage);
            Ok(g, g.CloseBook());
            Sit(g);
            Ok(g, g.OpenBook(null));
            Assert.AreEqual(16, g.Snapshot.BookPage, "the desk book is the same book");
            Ok(g, g.NewRun());
            Shelf(g);
            Assert.AreEqual(BookIds.B1, g.Snapshot.CurrentBookId);
            Assert.AreEqual(0, g.Snapshot.BookPage);
        }

        [Test]
        public void F007_AC05_FoldWithOpenBook_SwitchBooks_TurnPageNeedsVisibleBook()
        {
            var g = new OrigamiGame();
            Sit(g);
            Rejected(g, x => x.TurnPage(4), RejectReason.WrongMode);
            Assert.IsFalse(g.Snapshot.BookVisible);
            Take(g);
            Ok(g, g.OpenBook(null));
            Assert.IsTrue(g.Snapshot.BookVisible);
            Fold(g, V(-1, 1), V(-1, -1));
            Assert.AreEqual(1, g.Snapshot.Sheet.FoldCount);
            Ok(g, g.OpenBook(BookIds.B3));
            Assert.IsTrue(g.Snapshot.BookOpen, "book stays open");
            Assert.AreEqual(BookIds.B3, g.Snapshot.CurrentBookId);
            Assert.AreEqual(1, g.Snapshot.Sheet.FoldCount, "the sheet is untouched");
            Ok(g, g.CloseBook());
            Rejected(g, x => x.TurnPage(2), RejectReason.WrongMode);
            Stand(g);
            Assert.AreEqual(BookIds.B3, g.Snapshot.CurrentBookId, "the desk book stays B3");
        }

        [Test]
        public void F007_AC06_OpenBookRejectionOrder()
        {
            var g = new OrigamiGame();
            Rejected(g, x => x.OpenBook(BookIds.B1), RejectReason.WrongMode);
            Rejected(g, x => x.OpenBook("B7"), RejectReason.WrongMode, "WrongMode before UnknownBook");
            Shelf(g);
            Rejected(g, x => x.OpenBook("B7"), RejectReason.UnknownBook);
            Rejected(g, x => x.OpenBook(""), RejectReason.UnknownBook);
            Rejected(g, x => x.OpenBook("b1"), RejectReason.UnknownBook, "Ordinal");
            Rejected(g, x => x.OpenBook(BookIds.Boss), RejectReason.NotAvailable, "BOSS before the boss night");
            var seated = new OrigamiGame();
            Sit(seated);
            Rejected(seated, x => x.OpenBook(BookIds.Boss), RejectReason.NotAvailable);
            Rejected(seated, x => x.OpenBook("B0"), RejectReason.UnknownBook);
            Assert.IsFalse(seated.Snapshot.BookOpen);
        }

        [Test]
        public void F007_AC07_S4_FiresOnceOnTheFirstB3Opening()
        {
            var g = new OrigamiGame();
            Shelf(g);
            var r = Ok(g, g.OpenBook(BookIds.B3));
            CollectionAssert.AreEqual(new[] { "S4" }, r.Beats, "B3 not owned — the margin note is always there");
            Assert.AreEqual(0, Ok(g, g.OpenBook(BookIds.B1)).Beats.Count);
            Assert.AreEqual(0, Ok(g, g.OpenBook(BookIds.B3)).Beats.Count);
            Assert.AreEqual(0, Ok(g, g.CloseBook()).Beats.Count);
            Assert.AreEqual(0, Shelf(g).Beats.Count, "current book B3 again: already fired");
            Assert.AreEqual(1, g.Snapshot.StoryLog.Count(x => x == "S4"));
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S4" }, g.Snapshot.StoryLog);

            var seated = new OrigamiGame();
            Sit(seated);
            Assert.AreEqual(0, Ok(seated, seated.OpenBook(null)).Beats.Count, "B1");
            CollectionAssert.AreEqual(new[] { "S4" }, Ok(seated, seated.OpenBook(BookIds.B3)).Beats, "seated: also S4");
        }

        [Test]
        public void F008_AC01_NotEnoughMoneyOnANewRun()
        {
            var g = new OrigamiGame();
            Shelf(g);
            Rejected(g, x => x.BuyBook(BookIds.B2), RejectReason.NotEnoughMoney);
            Assert.AreEqual(20, g.Snapshot.Money);
        }

        /// <summary>F-008 AC-02 morning: day 2, money 42 (F-011 AC-01), walking.</summary>
        private static OrigamiGame Day2Money42()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Ref(g, ModelIds.Plane));
            Night(g);
            Assert.AreEqual(2, g.Snapshot.Day);
            Assert.AreEqual(42, g.Snapshot.Money);
            return g;
        }

        [Test]
        public void F008_AC02_BuyB2_AlreadyOwnedAndUnknownBook()
        {
            var g = Day2Money42();
            Shelf(g);
            Ok(g, g.BuyBook(BookIds.B2));
            var s = g.Snapshot;
            Assert.AreEqual(12, s.Money);
            CollectionAssert.AreEqual(new[] { BookIds.B1, BookIds.B2 }, s.OwnedBookIds);
            Assert.AreEqual(30, s.TotalBookCost);
            Assert.AreEqual(BookIds.B1, s.CurrentBookId, "buying does not change the current book");
            Rejected(g, x => x.BuyBook(BookIds.B2), RejectReason.AlreadyOwned);
            Rejected(g, x => x.BuyBook(BookIds.B1), RejectReason.AlreadyOwned);
            Rejected(g, x => x.BuyBook("B7"), RejectReason.UnknownBook);
            Rejected(g, x => x.BuyBook(""), RejectReason.UnknownBook);
            Rejected(g, x => x.BuyBook(null), RejectReason.UnknownBook);
            Rejected(g, x => x.BuyBook(BookIds.Boss), RejectReason.UnknownBook);
            Rejected(g, x => x.BuyBook("b3"), RejectReason.UnknownBook, "Ordinal");
        }

        [Test]
        public void F008_AC03_RejectionOrder()
        {
            var g = Day2Money42();
            Rejected(g, x => x.BuyBook(BookIds.B2), RejectReason.WrongMode);
            Rejected(g, x => x.BuyBook("B7"), RejectReason.WrongMode, "WrongMode before UnknownBook");
            Sit(g);
            Rejected(g, x => x.BuyBook(BookIds.B2), RejectReason.WrongMode, "seated, book closed");
            Ok(g, g.OpenBook(null));
            Assert.AreEqual(BookIds.B1, g.Snapshot.CurrentBookId);
            Ok(g, g.BuyBook(BookIds.B2));
            Assert.AreEqual(12, g.Snapshot.Money);
            CollectionAssert.AreEqual(new[] { BookIds.B1, BookIds.B2 }, g.Snapshot.OwnedBookIds);

            var h = Day(2, 0);
            Shelf(h);
            Rejected(h, x => x.BuyBook(BookIds.B1), RejectReason.AlreadyOwned, "AlreadyOwned before NotEnoughMoney");
            Rejected(h, x => x.BuyBook(BookIds.B2), RejectReason.NotEnoughMoney);
            Assert.AreEqual(0, h.Snapshot.Money);
        }

        [Test]
        public void F008_AC03_MoneyEqualToThePriceIsEnough()
        {
            var g = Day(5, 60);
            Shelf(g);
            Ok(g, g.BuyBook(BookIds.B3));
            Assert.AreEqual(0, g.Snapshot.Money);
            Rejected(g, x => x.BuyBook(BookIds.B2), RejectReason.NotEnoughMoney);
        }

        [Test]
        public void F008_AC05_Day13BeforeTheBoss_BuyTheSixthBook()
        {
            var g = Eve(250, new[] { BookIds.B1, BookIds.B2, BookIds.B3, BookIds.B4, BookIds.B5 });
            Shelf(g);
            Ok(g, g.BuyBook(BookIds.B6));
            Assert.AreEqual(50, g.Snapshot.Money);
            Assert.AreEqual(6, g.Snapshot.OwnedBookIds.Count);
            CollectionAssert.AreEqual(BookIds.Shelf, g.Snapshot.OwnedBookIds);
            Ok(g, g.CloseBook());
            Assert.AreEqual(WorkshopMode.Walking, g.Snapshot.Mode);
            // StartBoss and the boss-mode rejection of BuyBook: F016BossTests.F008_AC05_BuyTheSixthBookOnTheEve_ThenNoBuyingDuringTheBoss.
        }

        [Test]
        public void R013_BuyingABookMakesItsModelsCandidates()
        {
            // was F008_AC05 v2 (buying the dog page): the dog sequence is crumpled before B3 is owned and dog ★3 after.
            var g = Day(2, 80);
            Sit(g);
            Waste(g);                      // free tutorial sheet
            Take(g);
            FoldSteps(g, ModelIds.Dog);
            var crumpled = Finish(g);
            Assert.IsFalse(crumpled.Recognition.IsPiece, "dog's book not owned (R-013)");
            Assert.AreEqual(2, g.Snapshot.FailureCount, "wasted tutorial sheet + crumpled dog");
            Take(g);
            Ok(g, g.OpenBook(BookIds.B3));
            Ok(g, g.BuyBook(BookIds.B3));  // while a sheet is on the table
            Assert.AreEqual(76 - 60, g.Snapshot.Money);
            FoldSteps(g, ModelIds.Dog);
            var dog = Finish(g);
            Assert.AreEqual(ModelIds.Dog, dog.Recognition.ModelId);
            Assert.AreEqual(Grade.Star3, dog.Recognition.Grade);
            Assert.AreEqual(2, g.Snapshot.FailureCount);
            CollectionAssert.AreEqual(BookCatalog.ModelIdsOf(new[] { BookIds.B1, BookIds.B3 }), g.Snapshot.OwnedModelIds);
        }

        [Test]
        public void R014_BuyAnotherBookWhileViewingB1()
        {
            var g = Day(3, 100);
            Shelf(g);
            Ok(g, g.TurnPage(10));
            Ok(g, g.BuyBook(BookIds.B3));
            Assert.AreEqual(BookIds.B1, g.Snapshot.CurrentBookId);
            Assert.AreEqual(10, g.Snapshot.BookPage);
            Assert.AreEqual(0, g.Snapshot.PageOf(BookIds.B3));
            Assert.AreEqual(40, g.Snapshot.Money);
            Assert.AreEqual(60, g.Snapshot.TotalBookCost);
        }
    }
}
