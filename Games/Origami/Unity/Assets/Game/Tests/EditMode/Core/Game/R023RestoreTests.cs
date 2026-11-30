using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Game;
using Origami.Core.Recognition;
using static Origami.Tests.Game.GameScenarios;

namespace Origami.Tests.Game
{
    // R-023 / A3-4 / D-320 (fixed by ORIGAMI-043): RestoreChapter state = the same commands replayed on a new game up to the
    // snapshot morning, compared on every public GameSnapshot property except RetryCount (reflection, GameScenarios.AssertSameState).
    // The run touches every snapshot field that exists before T6: two books bought, pages turned in two books, tutorial finished,
    // completions (★1·★3), sales, failures, paper cost, a paid quota and S4. (TotalOilCost / LampOil stay 0 / false until T6.)
    public class R023RestoreTests
    {
        /// <summary>Days 1-3 of the D-320 run; ends on the day-4 morning (quota 1 paid, chapter-2 snapshot).</summary>
        internal static OrigamiGame ToDay4()
        {
            var g = new OrigamiGame();
            // day 1 (popular B1): tutorial sheet, B1 page turned, pieces and a failure
            Sit(g);
            Ok(g, g.OpenBook(null));
            Ok(g, g.TurnPage(10));
            Ref(g, ModelIds.House);        // free tutorial sheet → tutorial finished
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.Plane);
            Ref(g, ModelIds.Envelope);
            Ref(g, ModelIds.Hat);
            Waste(g);
            Night(g);
            Assert.AreEqual(73, g.Snapshot.Money);
            // day 2 (popular B2): buy B2 on the shelf, then sell B1 models
            Shelf(g);
            Ok(g, g.BuyBook(BookIds.B2));
            Ok(g, g.CloseBook());
            Sit(g);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.Plane);
            Ref(g, ModelIds.Plane);
            Ref(g, ModelIds.Envelope);
            Ref(g, ModelIds.Hat);
            Night(g);
            Assert.AreEqual(78, g.Snapshot.Money);
            // day 3 (popular B1): open B3 (S4), buy it, turn its page; dog, B1 models and a ★1 house
            Shelf(g);
            CollectionAssert.AreEqual(new[] { "S4" }, Ok(g, g.OpenBook(BookIds.B3)).Beats);
            Ok(g, g.BuyBook(BookIds.B3));
            Ok(g, g.TurnPage(8));
            Ok(g, g.CloseBook());
            Sit(g);
            Ref(g, ModelIds.Dog);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.Plane);
            Ref(g, ModelIds.Envelope);
            Ref(g, ModelIds.Hat);
            Assert.AreEqual(Grade.Star1, Var(g, 0.15).Recognition.Grade);
            var r = Night(g);
            CollectionAssert.AreEqual(new[] { "S3" }, r.Beats);
            var s = g.Snapshot;
            Assert.AreEqual(4, s.Day);
            Assert.AreEqual(60, s.Money);
            Assert.AreEqual(2, s.RetryChapter);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S4", "S3" }, s.StoryLog);
            CollectionAssert.AreEqual(new[] { BookIds.B1, BookIds.B2, BookIds.B3 }, s.OwnedBookIds);
            Assert.AreEqual(BookIds.B3, s.CurrentBookId);
            Assert.AreEqual(10, s.PageOf(BookIds.B1));
            Assert.AreEqual(8, s.PageOf(BookIds.B3));
            Assert.IsTrue(s.TutorialFinished);
            Assert.IsTrue(s.HasSat);
            Assert.AreEqual(1, s.FailureCount);
            Assert.AreEqual(1, s.Completions.Get(ModelIds.House, Grade.Star1));
            Assert.AreEqual(1, s.Sales.Get(ModelIds.Dog));
            Assert.AreEqual(90, s.TotalBookCost);
            Assert.AreEqual(1, s.QuotasPaidCount);
            Assert.Greater(s.TotalPaperCost, 0);
            return g;
        }

        /// <summary>Days 4-6 with sales, quota 2 paid; ends on the day-7 morning (chapter-3 snapshot replaces chapter 2).</summary>
        internal static OrigamiGame ToDay7()
        {
            var g = ToDay4();
            Sit(g);                        // day 4 (popular B3)
            Ref(g, ModelIds.Dog);
            Ref(g, ModelIds.House);
            Ref(g, ModelIds.Plane);
            Ref(g, ModelIds.Envelope);
            Ref(g, ModelIds.Hat);
            Ref(g, ModelIds.Dog);
            Night(g);
            Assert.AreEqual(147, g.Snapshot.Money);
            Night(g);                      // day 5
            var r = Night(g);              // night 6: 147 ≥ 100
            CollectionAssert.AreEqual(new[] { "S5" }, r.Beats);
            Assert.AreEqual(7, g.Snapshot.Day);
            Assert.AreEqual(47, g.Snapshot.Money);
            Assert.AreEqual(3, g.Snapshot.RetryChapter);
            return g;
        }

        [Test]
        public void R023_RestoreEqualsReplay_Night6QuotaFailed_BackToDay4Morning()
        {
            var g = ToDay4();
            Times(3, () => Night(g));      // nights 4, 5, 6 without sales
            var ended = g.Snapshot;
            Assert.AreEqual(RunEndReason.QuotaFailed, ended.EndReason, "6일 밤 60 < 100");
            Assert.AreEqual(6, ended.Day);
            Assert.AreEqual(2, ended.RetryChapter);
            Assert.IsTrue(ended.CanRestore);

            var r = Ok(g, g.RestoreChapter());
            Assert.AreEqual(0, r.Beats.Count);
            var restored = g.Snapshot;
            Assert.AreEqual(1, restored.RetryCount);
            var replay = ToDay4().Snapshot;
            Assert.AreEqual(0, replay.RetryCount);
            AssertSameState(replay, restored, "restore = replay to day 4", "RetryCount");
            Assert.AreEqual(4, restored.Day);
        }

        [Test]
        public void R023_RestoreEqualsReplay_Night9QuotaFailed_BackToDay7NotDay4()
        {
            var g = ToDay7();
            Times(3, () => Night(g));      // nights 7, 8 (S6 on day 8), 9 fail
            var ended = g.Snapshot;
            Assert.AreEqual(RunEndReason.QuotaFailed, ended.EndReason, "9일 밤 47 < 260");
            Assert.AreEqual(9, ended.Day);
            Assert.AreEqual(3, ended.RetryChapter, "the day-7 snapshot replaced the day-4 one");
            CollectionAssert.Contains(ended.StoryLog, "S6");

            Ok(g, g.RestoreChapter());
            var restored = g.Snapshot;
            AssertSameState(ToDay7().Snapshot, restored, "restore = replay to day 7", "RetryCount");
            Assert.AreEqual(7, restored.Day);
            CollectionAssert.DoesNotContain(restored.StoryLog, "S6", "S6 (day 8) is after the snapshot");
            Assert.AreEqual(1, restored.RetryCount);
        }

        [Test]
        public void R023_RestoredRun_PlaysOnLikeTheReplay_AndFiresAgain()
        {
            // After RestoreChapter the run continues deterministically: the same commands give the same state as on the replay,
            // and a beat after the snapshot fires again (R-024 "되돌린 뒤 같은 조건이 다시 일어나면 다시 발동").
            var g = ToDay7();
            Times(3, () => Night(g));
            Ok(g, g.RestoreChapter());
            var replay = ToDay7();
            foreach (var x in new[] { g, replay })
            {
                Sit(x);
                Ref(x, ModelIds.Dog);
                Ref(x, ModelIds.Plane);
                var n = Night(x);
                Assert.AreEqual(7, n.Settlement.SettledDay);
                CollectionAssert.AreEqual(new[] { "S6" }, n.Beats, "S6 again on the day-8 morning");
            }
            AssertSameState(replay.Snapshot, g.Snapshot, "continued", "RetryCount");
            Assert.AreEqual(1, g.Snapshot.RetryCount);
        }

        [Test]
        public void R023_RestoreResetsTheScene_TheSnapshotIsACopy()
        {
            // Scene state at the end (book open, sheet, display) is not restored; the snapshot is not shared with the live run.
            var g = Day(3, 10);
            Sit(g);
            Ok(g, g.OpenBook(null));
            Ok(g, g.TurnPage(6));
            Ref(g, ModelIds.House);        // free; on the display
            Night(g);                      // night 3: 10 + 18 < 30 → QuotaFailed
            Assert.AreEqual(RunEndReason.QuotaFailed, g.Snapshot.EndReason);
            Ok(g, g.RestoreChapter());
            var s = g.Snapshot;
            Assert.AreEqual(WorkshopMode.Walking, s.Mode);
            Assert.IsFalse(s.BookOpen);
            Assert.IsNull(s.Sheet);
            Assert.AreEqual(0, s.Display.Count);
            Assert.AreEqual(0, s.PageOf(BookIds.B1), "pages turned after the snapshot are undone");
            Assert.IsTrue(s.FreeSheetAvailable);
            Assert.AreEqual(3, s.Day);
            Assert.AreEqual(10, s.Money);
            // Change the live run again, fail again, restore again: the snapshot did not follow the live changes.
            Sit(g);
            Ok(g, g.OpenBook(null));
            Ok(g, g.TurnPage(12));
            Waste(g);
            Night(g);
            Ok(g, g.RestoreChapter());
            AssertSameState(Day(3, 10).Snapshot, g.Snapshot, "Day(3, 10) start state is the snapshot", "RetryCount");
            Assert.AreEqual(2, g.Snapshot.RetryCount);
        }

        [Test]
        public void R023_SnapshotComparison_CoversEverySnapshotProperty()
        {
            // The helper must look at every public property (a forgotten field would hide a RestoreChapter bug, A3-4).
            var names = SnapshotPropertyNames();
            foreach (var expected in new[]
                     {
                         "Day", "Money", "SheetsLeft", "Mode", "BookOpen", "CurrentBookId", "BookPage", "OwnedBookIds", "OwnedModelIds",
                         "FreeSheetAvailable", "TutorialFinished", "HasSat", "Sheet", "Display", "Completions", "Sales", "FailureCount",
                         "TotalSales", "TotalPaperCost", "TotalBookCost", "TotalOilCost", "QuotasPaidCount", "QuotasPaidTotal",
                         "RetryCount", "Chapter", "PopularBookId", "NextQuota", "StoryLog", "LampOil", "RetryChapter", "CanRestore",
                         "EndReason", "EndingId", "Epilogue", "IsEnded",
                     })
                CollectionAssert.Contains(names, expected);
            // and it detects a difference
            var a = Day(4, 12).Snapshot;
            var b = Day(4, 14).Snapshot;
            CollectionAssert.Contains(SnapshotDifferences(a, b), ".Money: 12 vs 14");
            var c = new OrigamiGame(new RunSetup(4, 12, new[] { BookIds.B1 },
                new[] { new System.Collections.Generic.KeyValuePair<string, int>(ModelIds.Plane, 1) })).Snapshot;
            CollectionAssert.Contains(SnapshotDifferences(a, c), ".Sales (value equality)");
            var d = Day(4, 12);
            Shelf(d);
            Ok(d, d.TurnPage(4));
            Ok(d, d.CloseBook());
            CollectionAssert.Contains(SnapshotDifferences(a, d.Snapshot), ".PageOf(B1): 0 vs 4");
            CollectionAssert.IsEmpty(SnapshotDifferences(a, Day(4, 12).Snapshot));
            CollectionAssert.IsNotEmpty(SnapshotDifferences(a, new OrigamiGame().Snapshot, "RetryCount"));
        }
    }
}
