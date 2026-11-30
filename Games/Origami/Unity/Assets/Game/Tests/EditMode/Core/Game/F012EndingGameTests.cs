using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Game;
using static Origami.Tests.Game.GameScenarios;

namespace Origami.Tests.Game
{
    // F-012 AC-03~AC-08 at game level before the boss (R-018, R-020, R-023): RestoreChapter to chapters 1 and 2, rejections,
    // repeated retries, the result records. AC-01/AC-02 are the pure Endings/EndingRulesTests (T4) and, at game level (TRUE / GOOD /
    // epilogue / BAD-2), F016BossTests (T6), which also has NoRetry after a won boss night (AC-06, also below). The full
    // "restore = replay" scenarios of D-320 are R023RestoreTests.
    public class F012EndingGameTests
    {
        private static OrigamiGame Ac03Run()
        {
            var g = new OrigamiGame();
            Times(3, () => Night(g));
            Assert.AreEqual(RunEndReason.QuotaFailed, g.Snapshot.EndReason);
            return g;
        }

        [Test]
        public void F012_AC03_RestoreChapter1_IsTheNewRunState()
        {
            var g = Ac03Run();
            Assert.AreEqual(1, g.Snapshot.RetryChapter, "다시 할 장 1");
            Assert.IsTrue(g.Snapshot.CanRestore);
            var r = Ok(g, g.RestoreChapter());
            CollectionAssert.IsEmpty(r.Beats, "발동 알림 없음");
            Assert.IsNull(r.Settlement);
            var s = g.Snapshot;
            F001RunTests.AssertStartState(s);
            Assert.AreEqual(1, s.RetryCount);
            Assert.IsFalse(s.IsEnded);
            Assert.IsNull(s.EndingId);
            AssertSameState(new OrigamiGame().Snapshot, s, "AC-03 = AC-01 except the retry count", "RetryCount");
        }

        [Test]
        public void F012_AC04_RestoreChapter2_EqualsReplay()
        {
            var g = F001V3QuotaTests.Ac08Run();
            Times(3, () => Night(g));
            var ended = g.Snapshot;
            Assert.AreEqual(RunEndReason.QuotaFailed, ended.EndReason, "6일 밤 12 < 100");
            Assert.AreEqual(6, ended.Day);
            Assert.AreEqual(2, ended.RetryChapter, "다시 할 장 2");
            Ok(g, g.RestoreChapter());
            var s = g.Snapshot;
            Assert.AreEqual(4, s.Day);
            Assert.AreEqual(12, s.Money);
            Assert.AreEqual(6, s.SheetsLeft);
            Assert.AreEqual(1, s.QuotasPaidCount);
            Assert.AreEqual(30, s.QuotasPaidTotal);
            Assert.AreEqual(6, s.Sales.Get(ModelIds.Plane));
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3" }, s.StoryLog);
            Assert.AreEqual(WorkshopMode.Walking, s.Mode);
            Assert.AreEqual(1, s.RetryCount);
            AssertSameState(F001V3QuotaTests.Ac08Run().Snapshot, s, "AC-04 restore = replay", "RetryCount");
        }

        [Test]
        public void F012_AC05_BankruptOnDay4_RestoresChapter1()
        {
            var g = new OrigamiGame();
            Sit(g);
            Ref(g, ModelIds.House);
            Times(4, () => Waste(g));
            Times(3, () => Night(g));
            Assert.AreEqual(RunEndReason.Bankrupt, g.Snapshot.EndReason);
            Assert.AreEqual(4, g.Snapshot.Day);
            Assert.AreEqual(1, g.Snapshot.RetryChapter);
            Ok(g, g.RestoreChapter());
            F001RunTests.AssertStartState(g.Snapshot);
            Assert.AreEqual(1, g.Snapshot.RetryCount);
            AssertSameState(new OrigamiGame().Snapshot, g.Snapshot, "AC-05", "RetryCount");
        }

        [Test]
        public void F012_AC06_RestoreRejections_BeforeTheBoss()
        {
            var g = new OrigamiGame();
            Rejected(g, x => x.RestoreChapter(), RejectReason.WrongMode, "진행 중");
            Sit(g);
            Rejected(g, x => x.RestoreChapter(), RejectReason.WrongMode, "seated");
            Stand(g);
            Times(3, () => Night(g));
            Ok(g, g.RestoreChapter());
            Rejected(g, x => x.RestoreChapter(), RejectReason.WrongMode, "성공 직후 다시");
        }

        [Test]
        public void F012_AC06_NoRetry_AfterTheF016AC02Win()
        {
            // F-012 AC-06 second clause [T6]: 보스 승리(F-016 AC-02) 뒤 RestoreChapter → NoRetry (no RunEnded check, R-023).
            var g = Eve(150, new[] { BookIds.B1 }, (ModelIds.Plane, 10), (ModelIds.House, 3));
            Ok(g, g.StartBoss());
            foreach (var m in new[] { ModelIds.Plane, ModelIds.House, ModelIds.Envelope, ModelIds.Hat, ModelIds.Dragon }) Ref(g, m);
            Assert.AreEqual(RunEndReason.BossWon, g.Snapshot.EndReason);
            Rejected(g, x => x.RestoreChapter(), RejectReason.NoRetry);
            Rejected(g, x => x.StartBoss(), RejectReason.RunEnded);
            Ok(g, g.NewRun());
            Rejected(g, x => x.RestoreChapter(), RejectReason.WrongMode, "a new run is not ended");
        }

        [Test]
        public void F012_AC07_RepeatedRetries_NewRunClearsTheCount()
        {
            var g = Ac03Run();
            Ok(g, g.RestoreChapter());
            Times(3, () => Night(g));
            Assert.AreEqual(RunEndReason.QuotaFailed, g.Snapshot.EndReason);
            Assert.AreEqual(1, g.Snapshot.RetryCount, "the count survives the failure");
            Ok(g, g.RestoreChapter());
            Assert.AreEqual(2, g.Snapshot.RetryCount);
            Assert.AreEqual(1, g.Snapshot.Day);
            Ok(g, g.NewRun());
            Assert.AreEqual(0, g.Snapshot.RetryCount);
        }

        [Test]
        public void F012_AC08_ResultRecords_OfTheBankruptRun()
        {
            var g = F001RunTests.BankruptRun();
            Night(g);
            var s = g.Snapshot;
            Assert.AreEqual(RunEndReason.Bankrupt, s.EndReason);
            Assert.AreEqual(EndingIds.Debt, s.EndingId);
            Assert.AreEqual(0, s.Money);
            Assert.AreEqual(11, s.FailureCount);
            Assert.AreEqual(0, s.TotalSales);
            Assert.AreEqual(20, s.TotalPaperCost);
            Assert.AreEqual(0, s.TotalBookCost);
            Assert.AreEqual(0, s.TotalOilCost);
            Assert.AreEqual(0, s.QuotasPaidCount);
            Assert.AreEqual(0, s.QuotasPaidTotal);
            Assert.AreEqual(0, s.RetryCount);
            Assert.IsTrue(s.Completions.Equals(CompletionCounts.Empty));
            Assert.IsTrue(s.Sales.Equals(SalesCounts.Empty));
            CollectionAssert.AreEqual(new[] { BookIds.B1 }, s.OwnedBookIds);
            Assert.IsFalse(s.Epilogue);
            Assert.IsNull(s.Boss, "용 등급 없음: no boss record (D-325)");
        }

        [Test]
        public void R018_EndingIsTheEndingRulesResult()
        {
            var g = Day(9, 300, BookIds.B1, BookIds.B3);
            Times(4, () => Night(g));     // night 9 pays 260, nights 10 and 11, night 12 fails
            var s = g.Snapshot;
            Assert.AreEqual(RunEndReason.QuotaFailed, s.EndReason);
            var e = EndingRules.Evaluate(s.EndReason, s.Money, s.OwnedBookIds.Count, Origami.Core.Recognition.Grade.None, 0);
            Assert.AreEqual(e.EndingId, s.EndingId);
            Assert.AreEqual(e.Epilogue, s.Epilogue);
            Assert.AreEqual(EndingIds.Debt, s.EndingId);
            Assert.AreEqual(4, s.RetryChapter);
        }

        [Test]
        public void R019_EveryCommandButNewRunAndRestoreIsRejectedAfterTheEnd()
        {
            var g = Ac03Run();
            Rejected(g, x => x.Interact(InteractTargets.Table), RejectReason.RunEnded);
            Rejected(g, x => x.Interact(null), RejectReason.RunEnded);
            Rejected(g, x => x.Interact(InteractTargets.Door), RejectReason.RunEnded);
            Rejected(g, x => x.StandUp(), RejectReason.RunEnded);
            Rejected(g, x => x.OpenBook(null), RejectReason.RunEnded);
            Rejected(g, x => x.OpenBook("B7"), RejectReason.RunEnded);
            Rejected(g, x => x.CloseBook(), RejectReason.RunEnded);
            Rejected(g, x => x.TurnPage(2), RejectReason.RunEnded);
            Rejected(g, x => x.BuyBook(BookIds.B2), RejectReason.RunEnded);
            Rejected(g, x => x.BuyBook(null), RejectReason.RunEnded);
            Rejected(g, x => x.CloseCounter(), RejectReason.RunEnded);
            Rejected(g, x => x.Sleep(true), RejectReason.RunEnded);
            Rejected(g, x => x.Sleep(false), RejectReason.RunEnded);
            Rejected(g, x => x.TakeSheet(), RejectReason.RunEnded);
            Rejected(g, x => x.Fold(V(-1, 1), V(-1, -1), false, 0), RejectReason.RunEnded);
            Rejected(g, x => x.Fold(V(-1, 1), V(-1, -1), false, -1), RejectReason.RunEnded);
            Rejected(g, x => x.Crease(V(-1, 1), V(1, 1), 0), RejectReason.RunEnded);
            Rejected(g, x => x.Flip(), RejectReason.RunEnded);
            Rejected(g, x => x.Undo(), RejectReason.RunEnded);
            Rejected(g, x => x.Unfold(), RejectReason.RunEnded);
            Rejected(g, x => x.Finish(), RejectReason.RunEnded);
            Rejected(g, x => x.Discard(), RejectReason.RunEnded);
            Rejected(g, x => x.SkipGuide(), RejectReason.RunEnded);
            Ok(g, g.RestoreChapter());
            Times(3, () => Night(g));
            Ok(g, g.NewRun());
        }
    }
}
