using System;
using System.Collections.Generic;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Game;
using static Origami.Tests.Game.GameScenarios;

namespace Origami.Tests.Game
{
    // C-360 / D-360 / A3-8: RunSetup and new OrigamiGame(setup) — FEATURE "공통 표기" Day(d, M, 책) / Eve(M, 책, 판매 수).
    public class RunSetupTests
    {
        private static KeyValuePair<string, int> Sold(string id, int n) => new KeyValuePair<string, int>(id, n);

        [Test]
        public void D360_Day12_610_B1()
        {
            var s = Day(12, 610).Snapshot;
            Assert.AreEqual(12, s.Day);
            Assert.AreEqual(610, s.Money);
            Assert.AreEqual(6, s.SheetsLeft);
            Assert.AreEqual(3, s.QuotasPaidCount);
            Assert.AreEqual(390, s.QuotasPaidTotal);
            Assert.AreEqual(980, s.TotalSales, "610 − 20 + 0 + 390");
            Assert.AreEqual(0, s.TotalPaperCost);
            Assert.AreEqual(0, s.TotalBookCost);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5", "S6", "S7" }, s.StoryLog);
            Assert.AreEqual(WorkshopMode.Walking, s.Mode);
            Assert.AreEqual(4, s.RetryChapter);
            Assert.AreEqual(0, s.RetryCount);
        }

        [Test]
        public void D360_Day2_0_B1_PaperCostKeepsTheInvariant()
        {
            var s = Day(2, 0).Snapshot;
            Assert.AreEqual(0, s.TotalSales);
            Assert.AreEqual(20, s.TotalPaperCost);
            Assert.AreEqual(0, s.QuotasPaidCount);
            CollectionAssert.AreEqual(new[] { "S1", "S2" }, s.StoryLog);
            Assert.AreEqual(1, s.RetryChapter);
        }

        [Test]
        public void D360_Eve150_B1_PlaneAndHouseSold()
        {
            var g = Eve(150, new[] { BookIds.B1 }, (ModelIds.Plane, 10), (ModelIds.House, 3));
            var s = g.Snapshot;
            Assert.AreEqual(13, s.Day);
            Assert.AreEqual(0, s.SheetsLeft);
            Assert.AreEqual(4, s.QuotasPaidCount);
            Assert.AreEqual(1000, s.QuotasPaidTotal);
            Assert.AreEqual(10, s.Sales.Get(ModelIds.Plane));
            Assert.AreEqual(3, s.Sales.Get(ModelIds.House));
            Assert.AreEqual(13, s.Sales.Sum);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5", "S6", "S7", "S8" }, s.StoryLog);
            Assert.AreEqual(5, s.RetryChapter, "boss eve snapshot");
            Assert.IsNull(s.PopularBookId);
            Assert.IsNull(s.NextQuota);
            Assert.IsFalse(s.LampOil);
        }

        [Test]
        public void D360_OtherFieldsAreNewRunValues()
        {
            var s = Day(8, 77, BookIds.B3, BookIds.B1).Snapshot;
            CollectionAssert.AreEqual(new[] { BookIds.B1, BookIds.B3 }, s.OwnedBookIds, "book Order");
            Assert.AreEqual(60, s.TotalBookCost);
            Assert.AreEqual(77 - 20 + 60 + 130, s.TotalSales);
            Assert.IsTrue(s.FreeSheetAvailable);
            Assert.IsFalse(s.TutorialFinished);
            Assert.IsFalse(s.HasSat);
            Assert.AreEqual(BookIds.B1, s.CurrentBookId);
            foreach (var b in BookCatalog.Books) Assert.AreEqual(0, s.PageOf(b.Id));
            Assert.AreEqual(0, s.FailureCount);
            Assert.IsTrue(s.Completions.Equals(CompletionCounts.Empty));
            Assert.AreEqual(0, s.TotalOilCost);
            Assert.AreEqual(0, s.Display.Count);
            Assert.IsNull(s.Sheet);
            Assert.IsFalse(s.IsEnded);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5", "S6" }, s.StoryLog, "table order, S4 never");
            Assert.AreEqual(3, s.RetryChapter);
        }

        [Test]
        public void C360_TheStartStateIsTheLastSnapshot()
        {
            var g = Day(5, 3);
            var start = g.Snapshot;
            Night(g);                      // day 6
            Night(g);                      // night 6: 3 < 100
            Assert.AreEqual(RunEndReason.QuotaFailed, g.Snapshot.EndReason);
            Assert.AreEqual(2, g.Snapshot.RetryChapter);
            Ok(g, g.RestoreChapter());
            AssertSameState(start, g.Snapshot, "restore → the setup state", "RetryCount");
            Assert.AreEqual(1, g.Snapshot.RetryCount);
        }

        [Test]
        public void C360_TheSetupIsNotACommand_AndTwoSetupsAreEqual()
        {
            var a = Day(6, 45, BookIds.B1, BookIds.B2);
            var b = Day(6, 45, BookIds.B2, BookIds.B1);
            AssertSameState(a.Snapshot, b.Snapshot, "same setup");
            Assert.AreEqual(0, a.Snapshot.RetryCount);
        }

        [Test]
        public void C360_RunSetupValues()
        {
            var setup = new RunSetup(3, 7, new[] { BookIds.B6, BookIds.B1 }, new[] { Sold(ModelIds.Tulip, 2) });
            Assert.AreEqual(3, setup.Day);
            Assert.AreEqual(7, setup.Money);
            CollectionAssert.AreEqual(new[] { BookIds.B1, BookIds.B6 }, setup.OwnedBookIds);
            Assert.AreEqual(2, setup.Sales.Get(ModelIds.Tulip));
            Assert.Throws<NotSupportedException>(() => ((IList<string>)setup.OwnedBookIds).Add("B2"));
            Assert.IsTrue(new RunSetup(1, 0, new[] { BookIds.B1 }).Sales.Equals(SalesCounts.Empty));
        }

        [Test]
        public void C360_InvalidArguments()
        {
            var b1 = new[] { BookIds.B1 };
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunSetup(0, 0, b1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunSetup(14, 0, b1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunSetup(1, -1, b1));
            Assert.Throws<ArgumentNullException>(() => new RunSetup(1, 0, null));
            Assert.Throws<ArgumentException>(() => new RunSetup(1, 0, new string[0]), "B1 missing");
            Assert.Throws<ArgumentException>(() => new RunSetup(1, 0, new[] { BookIds.B2 }), "B1 missing");
            Assert.Throws<ArgumentException>(() => new RunSetup(1, 0, new[] { BookIds.B1, BookIds.Boss }), "BOSS is not a shelf book");
            Assert.Throws<ArgumentException>(() => new RunSetup(1, 0, new[] { BookIds.B1, "B7" }));
            Assert.Throws<ArgumentException>(() => new RunSetup(1, 0, new[] { BookIds.B1, null }));
            Assert.Throws<ArgumentException>(() => new RunSetup(1, 0, new[] { BookIds.B1, BookIds.B1 }), "duplicate");
            Assert.Throws<ArgumentException>(() => new RunSetup(1, 0, b1, new[] { Sold(ModelIds.Dog, 1) }), "dog's book B3 not owned");
            Assert.Throws<ArgumentException>(() => new RunSetup(1, 0, b1, new[] { Sold("unicorn", 1) }));
            Assert.Throws<ArgumentException>(() => new RunSetup(1, 0, b1, new[] { Sold(null, 1) }));
            Assert.Throws<ArgumentException>(() => new RunSetup(1, 0, b1, new[] { Sold(ModelIds.Plane, -1) }));
            Assert.Throws<ArgumentException>(() => new RunSetup(1, 0, b1, new[] { Sold(ModelIds.Plane, 1), Sold(ModelIds.Plane, 2) }));
            Assert.Throws<ArgumentNullException>(() => new OrigamiGame(null));
            Assert.DoesNotThrow(() => new RunSetup(13, 0, BookIds.Shelf, new[] { Sold(ModelIds.Cicada, 0) }));
        }
    }
}
