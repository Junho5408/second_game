using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Game;
using Origami.Core.Run;
using static Origami.Tests.Game.GameScenarios;

namespace Origami.Tests.Game
{
    // F-001 v3 run progression (R-002, R-005, R-016, R-017, R-019, R-020, R-022, R-023): start, a day, the first quota failure,
    // bankruptcy, NewRun, determinism and invariants. Quota nights that are paid (AC-08~AC-12) are in F001V3QuotaTests.
    // Invariants (AC-15) are checked after every helper command (GameScenarios.CheckInvariants).
    public class F001RunTests
    {
        internal static void AssertStartState(GameSnapshot s)
        {
            Assert.AreEqual(1, s.Day);
            Assert.AreEqual(20, s.Money);
            Assert.AreEqual(6, s.SheetsLeft);
            CollectionAssert.AreEqual(new[] { BookIds.B1 }, s.OwnedBookIds);
            CollectionAssert.AreEqual(BookCatalog.Find(BookIds.B1).Models.Select(m => m.Id), s.OwnedModelIds);
            Assert.AreEqual(BookIds.B1, s.CurrentBookId);
            Assert.AreEqual(0, s.BookPage);
            foreach (var b in BookCatalog.Books) Assert.AreEqual(0, s.PageOf(b.Id), b.Id);
            Assert.IsTrue(s.FreeSheetAvailable);
            Assert.IsFalse(s.TutorialFinished);
            Assert.IsFalse(s.HasSat);
            Assert.AreEqual(WorkshopMode.Walking, s.Mode);
            Assert.IsNull(s.Sheet);
            Assert.IsFalse(s.BookOpen);
            Assert.IsFalse(s.BookVisible);
            Assert.AreEqual(0, s.Display.Count);
            Assert.IsTrue(s.Completions.Equals(CompletionCounts.Empty));
            Assert.IsTrue(s.Sales.Equals(SalesCounts.Empty));
            Assert.AreEqual(0, s.FailureCount);
            Assert.AreEqual(0, s.TotalSales);
            Assert.AreEqual(0, s.TotalPaperCost);
            Assert.AreEqual(0, s.TotalBookCost);
            Assert.AreEqual(0, s.TotalOilCost);
            Assert.AreEqual(0, s.QuotasPaidCount);
            Assert.AreEqual(0, s.QuotasPaidTotal);
            Assert.IsFalse(s.LampOil);
            Assert.AreEqual(1, s.Chapter);
            Assert.AreEqual(BookIds.B1, s.PopularBookId);
            Assert.AreEqual(RunCalendar.Quotas[0], s.NextQuota);
            CollectionAssert.AreEqual(new[] { "S1", "S2" }, s.StoryLog);
            Assert.AreEqual(1, s.RetryChapter, "chapter-1 snapshot");
            Assert.AreEqual(RunEndReason.None, s.EndReason);
            Assert.IsNull(s.EndingId);
            Assert.IsFalse(s.Epilogue);
            Assert.IsFalse(s.IsEnded);
            Assert.IsFalse(s.CanRestore);
        }

        [Test]
        public void F001_AC01_NewRunState()
        {
            var g = new OrigamiGame();
            AssertStartState(g.Snapshot);
            Assert.AreEqual(0, g.Snapshot.RetryCount);
            CheckInvariants(g);
            var before = g.Snapshot;
            var r = Ok(g, g.NewRun());
            Assert.AreNotSame(before, g.Snapshot);
            AssertStartState(g.Snapshot);
            Assert.AreEqual(0, g.Snapshot.RetryCount);
            CollectionAssert.AreEqual(new[] { "S1", "S2" }, r.Beats, "발동 알림 [S1, S2]");
            AssertSameState(before, g.Snapshot, "constructor = NewRun");
        }

        [Test]
        public void F001_AC02_OneNight()
        {
            var g = new OrigamiGame();
            var r = Night(g);
            var s = g.Snapshot;
            Assert.AreEqual(2, s.Day);
            Assert.AreEqual(20, s.Money);
            Assert.AreEqual(6, s.SheetsLeft);
            Assert.AreEqual(WorkshopMode.Walking, s.Mode);
            Assert.IsTrue(s.FreeSheetAvailable);
            Assert.IsFalse(s.IsEnded);
            Assert.AreEqual(BookIds.B2, s.PopularBookId);
            Assert.AreEqual(1, r.Settlement.SettledDay);
            Assert.AreEqual(QuotaStatus.None, r.Settlement.Quota.Status, "정산 결과의 할당량 = 없음");
            Assert.IsNull(r.Settlement.Quota.Quota);
            Assert.AreEqual(RunEndReason.None, r.Settlement.EndReason);
            Assert.AreEqual(2, r.Settlement.NextDay);
            Assert.AreEqual(BookIds.B2, r.Settlement.NextPopularBookId);
            Assert.AreEqual(0, r.Beats.Count);
            Assert.AreEqual(1, s.RetryChapter, "no snapshot on day 2");
        }

        [Test]
        public void F001_AC03_QuotaFailedOnNight3()
        {
            var g = new OrigamiGame();
            Night(g);
            Night(g);
            var last = Night(g);
            var s = g.Snapshot;
            Assert.IsTrue(s.IsEnded);
            Assert.AreEqual(RunEndReason.QuotaFailed, s.EndReason);
            Assert.AreEqual(WorkshopMode.Ended, s.Mode);
            Assert.AreEqual(3, s.Day);
            Assert.AreEqual(20, s.Money);
            Assert.AreEqual(0, s.QuotasPaidCount);
            Assert.AreEqual(0, s.QuotasPaidTotal);
            Assert.AreEqual(EndingIds.Debt, s.EndingId);
            Assert.IsFalse(s.Epilogue);
            Assert.IsTrue(s.CanRestore);
            Assert.AreEqual(1, s.RetryChapter);
            Assert.AreEqual(3, last.Settlement.SettledDay);
            Assert.AreEqual(RunEndReason.QuotaFailed, last.Settlement.EndReason);
            Assert.AreEqual(QuotaStatus.Failed, last.Settlement.Quota.Status);
            Assert.AreEqual(RunCalendar.QuotaOn(3), last.Settlement.Quota.Quota);
            Assert.AreEqual(10, last.Settlement.Quota.Shortfall);
            Assert.AreEqual(3, last.Settlement.NextDay);
            Assert.IsNull(last.Settlement.NextPopularBookId);
            Assert.AreEqual(0, last.Beats.Count);
            Rejected(g, x => x.Interact(InteractTargets.Table), RejectReason.RunEnded);
            Rejected(g, x => x.TakeSheet(), RejectReason.RunEnded);
            Rejected(g, x => x.Interact(InteractTargets.Bed), RejectReason.RunEnded);
            Rejected(g, x => x.BuyBook(BookIds.B2), RejectReason.RunEnded);
        }

        [Test]
        public void F001_AC04_CannotSleepWithSheetOnTable()
        {
            var g = new OrigamiGame();
            Sit(g);
            Take(g);
            Stand(g);
            Rejected(g, x => x.Interact(InteractTargets.Bed), RejectReason.SheetOnTable);
            Assert.AreEqual(WorkshopMode.Walking, g.Snapshot.Mode);
            Assert.AreEqual(1, g.Snapshot.Day);
        }

        /// <summary>F-001 AC-05 (and F-012 AC-08): the shortest bankruptcy, day 3 morning.</summary>
        internal static OrigamiGame BankruptRun()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Waste(g));
            Assert.AreEqual(10, g.Snapshot.Money);
            Assert.AreEqual(0, g.Snapshot.SheetsLeft);
            Rejected(g, x => x.TakeSheet(), RejectReason.NoSheetsLeft);
            Night(g);
            Assert.AreEqual(2, g.Snapshot.Day);
            Assert.AreEqual(10, g.Snapshot.Money);
            Sit(g);
            Times(5, () => Waste(g));
            Assert.AreEqual(0, g.Snapshot.Money);
            Rejected(g, x => x.TakeSheet(), RejectReason.NotEnoughMoney);
            Assert.AreEqual(1, g.Snapshot.SheetsLeft);
            return g;
        }

        [Test]
        public void F001_AC05_Bankruptcy()
        {
            var g = BankruptRun();
            var r = Night(g);
            var s = g.Snapshot;
            Assert.IsTrue(s.IsEnded);
            Assert.AreEqual(RunEndReason.Bankrupt, s.EndReason);
            Assert.AreEqual(3, s.Day);
            Assert.AreEqual(0, s.Money);
            Assert.AreEqual(11, s.FailureCount);
            Assert.AreEqual(EndingIds.Debt, s.EndingId);
            Assert.AreEqual(2, r.Settlement.SettledDay);
            Assert.AreEqual(RunEndReason.Bankrupt, r.Settlement.EndReason);
            Assert.AreEqual(QuotaStatus.None, r.Settlement.Quota.Status, "night 2 is not a quota night");
            Assert.AreEqual(3, r.Settlement.NextDay);
            Assert.IsNull(r.Settlement.NextPopularBookId);
            Assert.AreEqual(0, r.Settlement.MoneyAfter);
            Assert.AreEqual(0, r.Beats.Count);
        }

        /// <summary>F-001 AC-06: day 2 with money 2 after Waste×4 (seated).</summary>
        internal static OrigamiGame ToDay2MoneyTwoSeated()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Waste(g));
            Night(g);
            Sit(g);
            Times(4, () => Waste(g));
            Assert.AreEqual(2, g.Snapshot.Day);
            Assert.AreEqual(2, g.Snapshot.Money);
            Assert.AreEqual(2, g.Snapshot.SheetsLeft);
            return g;
        }

        [Test]
        public void F001_AC06_MorningMoneyTwoIsNotBankrupt()
        {
            var g = ToDay2MoneyTwoSeated();
            Night(g);
            Assert.AreEqual(3, g.Snapshot.Day);
            Assert.IsFalse(g.Snapshot.IsEnded, "money = 2 is not bankrupt");
            Assert.AreEqual(2, g.Snapshot.Money);
            Night(g);
            Assert.IsTrue(g.Snapshot.IsEnded);
            Assert.AreEqual(RunEndReason.QuotaFailed, g.Snapshot.EndReason);
            Assert.AreEqual(3, g.Snapshot.Day);
        }

        [Test]
        public void F001_AC07_ZeroMoneyDuringTheDayIsNotBankrupt()
        {
            var g = ToDay2MoneyTwoSeated();
            var r = Ref(g, ModelIds.House);
            Assert.AreEqual(ModelIds.House, r.Recognition.ModelId);
            Assert.AreEqual(0, g.Snapshot.Money);
            Assert.IsFalse(g.Snapshot.IsEnded);
            var n = Night(g);
            Assert.AreEqual(12, n.Settlement.Total, "day 2 house ★3 normal (popular B2)");
            Assert.AreEqual(3, g.Snapshot.Day);
            Assert.AreEqual(12, g.Snapshot.Money);
            Assert.IsFalse(g.Snapshot.IsEnded);
        }

        [Test]
        public void F001_AC13_NewRunMidRunDiscardsEverything()
        {
            var g = new OrigamiGame();
            Night(g);
            Sit(g);
            Take(g);
            Fold(g, V(-1, 1), V(-1, -1));
            Ok(g, g.NewRun());
            AssertStartState(g.Snapshot);
            AssertSameState(new OrigamiGame().Snapshot, g.Snapshot, "AC-13 = AC-01 (every field, retry count included)");
        }

        [Test]
        public void F001_AC13_NewRunAfterEndAndAfterRestore()
        {
            var g = new OrigamiGame();
            Shelf(g);
            Ok(g, g.TurnPage(20));
            Ok(g, g.OpenBook(BookIds.B3));
            Ok(g, g.CloseBook());
            Sit(g);
            Ref(g, ModelIds.House);
            Ok(g, g.NewRun());
            AssertStartState(g.Snapshot);
            Times(3, () => Night(g));
            Assert.IsTrue(g.Snapshot.IsEnded);
            Ok(g, g.RestoreChapter());
            Assert.AreEqual(1, g.Snapshot.RetryCount);
            Times(3, () => Night(g));
            Ok(g, g.NewRun());
            AssertStartState(g.Snapshot);
            Assert.AreEqual(0, g.Snapshot.RetryCount, "NewRun clears the retry count");
            AssertSameState(new OrigamiGame().Snapshot, g.Snapshot, "fresh run");
        }

        /// <summary>F-001 AC-08 (three nights, quota paid) followed by the F-011 AC-02 mixed day on day 4 — determinism input.</summary>
        internal static OrigamiGame DeterminismRun(bool lastNight = true)
        {
            var g = F001V3QuotaTests.Ac08Run();
            Sit(g);
            Ref(g, ModelIds.Plane);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.Plane);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.Plane);
            if (lastNight) Night(g);
            return g;
        }

        [Test]
        public void F001_AC14_Determinism()
        {
            var a = DeterminismRun();
            var b = DeterminismRun();
            AssertSameState(a.Snapshot, b.Snapshot, "AC-14 end of day 4");
            Assert.AreEqual(5, a.Snapshot.Day);
            Assert.AreEqual(3, a.Snapshot.Sales.Get(ModelIds.House));
            Assert.AreEqual(9, a.Snapshot.Sales.Get(ModelIds.Plane));

            // Mid-day display comparison (piece by piece, bitwise scores, price tags).
            var x = DeterminismRun(false);
            var y = DeterminismRun(false);
            Assert.AreEqual(6, x.Snapshot.Display.Count);
            AssertSameState(x.Snapshot, y.Snapshot, "AC-14 day 4 display (scores bitwise, shapes, price tags)");
            for (int i = 0; i < 6; i++) Assert.AreEqual(x.Snapshot.Display[i].Score, y.Snapshot.Display[i].Score);
        }

        [Test]
        public void F001_AC15_InvariantsAlongARichRun()
        {
            // Every helper checks the invariants; this run mixes buying, folding, failures, quotas, settlement and the end.
            var g = Day(2, 80);
            Shelf(g);
            Ok(g, g.BuyBook(BookIds.B3));
            Ok(g, g.OpenBook(BookIds.B3));
            Ok(g, g.TurnPage(4));
            Ok(g, g.CloseBook());
            Sit(g);
            Waste(g);                      // the free tutorial sheet
            Var(g, 0.06);
            Ref(g, ModelIds.Dog);
            Ref(g, ModelIds.Dog);
            Night(g);
            Sit(g);
            Ref(g, ModelIds.Plane);
            Night(g);                      // night 3: quota paid
            Assert.AreEqual(1, g.Snapshot.QuotasPaidCount);
            Times(3, () => Night(g));      // night 6 fails
            var s = g.Snapshot;
            Assert.IsTrue(s.IsEnded);
            Assert.AreEqual(RunEndReason.QuotaFailed, s.EndReason);
            Assert.AreEqual(EndingRules.Evaluate(RunEndReason.QuotaFailed, s.Money, s.OwnedBookIds.Count, Origami.Core.Recognition.Grade.None, 0).EndingId,
                s.EndingId);
        }
    }
}
