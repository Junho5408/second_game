using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Recognition;
using Origami.Core.Run;
using static Origami.Tests.Qa.WsDriver;

namespace Origami.Tests.Qa
{
    /// <summary>
    /// QA ORIGAMI-055 completeness critic. Gap found after the fullrun / fuzz / gates tracks: no test played a run from
    /// <c>NewRun</c> that passes Q1–Q3 and then fails Q4 (the failure point CONTENT §9.3 predicts for the weak / rushed hands), and
    /// chapter-4 <c>RestoreChapter</c> was only checked from a <c>RunSetup</c> start (WorkshopV3ReplayQaTests), never against the
    /// day-10 morning reached by a real run. This file closes that gap and checks the full "fail → retry the chapter → recover →
    /// boss → GOOD" loop the v3 request implies.
    ///
    /// <para>Nights 1–9 are the median rows of FullRunV3QaTests (QA integer arithmetic, see Reports/qa/ORIGAMI-055-fullrun.md);
    /// money after night 9 = 114 (Q3 paid). Nights 10–12 of the failing attempt waste all six sheets: 114 − 3 × 12 = 78 &lt; 610.
    /// The recovering attempt replays the median rows 10–12: 385 / 645 / 916 → 306 after Q4.</para>
    /// </summary>
    public class QaCriticV3Tests
    {
        private static readonly (int Day, string Buys, int Practice, string Sheets, int AfterNight)[] MedianRows =
        {
            (1, "", 0, "house envelope plane hat- house- envelope", 58),
            (2, "B2", 1, "cup pencil crown rocket- cup-", 89),
            (3, "B3", 1, "cat fox dog cup- house-", 63),
            (4, "", 0, "cat fox dog rabbit- cat- dog-", 165),
            (5, "B4", 1, "boat whale fish sailboat- cup-", 164),
            (6, "", 0, "boat whale fish sailboat- boat- whale-", 218),
            (7, "B5", 1, "bird penguin cat boat- tie-", 140),
            (8, "", 0, "bird penguin tie icecream- bird penguin-", 379),
            (9, "B6", 1, "star cicada boat bird- blintz-", 114),
            (10, "", 0, "star cicada blintz tulip- star- cicada-", 385),
            (11, "", 0, "bird penguin star cicada- tie icecream-", 645),
            (12, "", 0, "star cicada blintz tulip- star- cicada-", 306),
        };

        private static void FoldCat3(OrigamiGame g, string id, string ctx)
        {
            Ok(g, x => x.TakeSheet(), ctx + " take " + id);
            foreach (var s in ModelCatalog.Find(id).Steps)
            {
                var st = s;
                switch (st.Kind)
                {
                    case FoldStepKind.Fold: Ok(g, x => x.Fold(st.Grab, st.Drop, st.Mountain, st.Layers), ctx + " " + id); break;
                    case FoldStepKind.Crease: Ok(g, x => x.Crease(st.Grab, st.Drop, st.Layers), ctx + " " + id); break;
                    default: Ok(g, x => x.Flip(), ctx + " " + id); break;
                }
            }
            var rec = Ok(g, x => x.Finish(), ctx + " finish " + id).Recognition;
            Assert.That((rec.ModelId, rec.Grade), Is.EqualTo((id, Grade.Star3)), ctx + " " + id);
        }

        private static SettlementResult MedianDay(OrigamiGame g, int day)
        {
            var row = MedianRows[day - 1];
            string ctx = "median day " + day;
            Assert.That((g.Snapshot.Day, g.Snapshot.IsEnded), Is.EqualTo((day, false)), ctx);
            Sit(g);
            foreach (var b in row.Buys.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) Buy(g, b);
            Times(row.Practice, () => Waste(g));
            foreach (var cell in row.Sheets.Split(' '))
            {
                if (cell.EndsWith("-", StringComparison.Ordinal)) Waste(g);
                else FoldCat3(g, cell, ctx);
            }
            var st = Night(g);
            Assert.That(g.Snapshot.Money, Is.EqualTo(row.AfterNight), ctx + " money after the night");
            return st;
        }

        private static SettlementResult WasteDay(OrigamiGame g, int day)
        {
            Assert.That(g.Snapshot.Day, Is.EqualTo(day), "waste day");
            Sit(g);
            Times(6, () => Waste(g));
            return Night(g);
        }

        private static void Same(GameSnapshot expected, GameSnapshot actual, string what) =>
            Origami.Tests.Game.GameScenarios.AssertSameState(expected, actual, what, "RetryCount");

        /// <summary>Nights 1–9 median from NewRun; returns the game on the day-10 morning (chapter 4 snapshot).</summary>
        private static OrigamiGame MedianToDay10()
        {
            var g = new OrigamiGame();
            for (int d = 1; d <= 9; d++) MedianDay(g, d);
            var s = g.Snapshot;
            Assert.That((s.Day, s.Money, s.QuotasPaidCount, s.QuotasPaidTotal, s.RetryChapter, s.CanRestore),
                Is.EqualTo((10, 114, 3, 390, 4, false)), "day-10 morning after Q1–Q3 paid");
            CollectionAssert.AreEqual(new[] { "B1", "B2", "B3", "B4", "B5", "B6" }, s.OwnedBookIds);
            return g;
        }

        [Test]
        public void Critic_NaturalRun_PassesQ1ToQ3_FailsQ4_Bad1_RestoreEqualsTheDay10MorningOfThatRun()
        {
            var g = MedianToDay10();
            var day10 = g.Snapshot;

            WasteDay(g, 10);
            Assert.That(g.Snapshot.Money, Is.EqualTo(102));
            WasteDay(g, 11);
            Assert.That(g.Snapshot.Money, Is.EqualTo(90));
            var st = WasteDay(g, 12);

            Assert.That((st.Quota.Status, st.Quota.Quota.Night, st.Quota.Quota.Amount, st.Quota.Shortfall),
                Is.EqualTo((QuotaStatus.Failed, 12, 610, 532)), "Q4 failed, short by 610 − 78");
            var e = g.Snapshot;
            Assert.That((e.EndReason, e.EndingId, e.Day, e.Money, e.RetryChapter, e.CanRestore, e.Epilogue),
                Is.EqualTo((RunEndReason.QuotaFailed, EndingIds.Debt, 12, 78, 4, true, false)), "BAD-1 at Q4 → chapter 4");
            Assert.That((e.QuotasPaidCount, e.QuotasPaidTotal, e.FailureCount - day10.FailureCount), Is.EqualTo((3, 390, 18)));
            Rej(g, x => x.Interact(Table), RejectReason.RunEnded, "ended run");

            Ok(g, x => x.RestoreChapter(), "restore chapter 4");
            Same(day10, g.Snapshot, "BAD-1 at Q4 → the day-10 morning of the same run");
            Assert.That(g.Snapshot.RetryCount, Is.EqualTo(1));

            // Same choices again → the same end state (R-001 determinism after a restore).
            for (int d = 10; d <= 12; d++) WasteDay(g, d);
            Same(e, g.Snapshot, "replayed chapter 4 = first attempt");
            Assert.That(g.Snapshot.RetryCount, Is.EqualTo(1));
        }

        [Test]
        public void Critic_Q4Retry_ThenBetterChapter_ReachesTheBossEve_AndWins()
        {
            var g = MedianToDay10();
            for (int d = 10; d <= 12; d++) WasteDay(g, d);
            Assert.That(g.Snapshot.EndingId, Is.EqualTo(EndingIds.Debt));
            Ok(g, x => x.RestoreChapter(), "restore chapter 4");

            for (int d = 10; d <= 12; d++) MedianDay(g, d);
            var eve = g.Snapshot;
            Assert.That((eve.Day, eve.Money, eve.IsEnded, eve.QuotasPaidCount, eve.QuotasPaidTotal, eve.RetryChapter, eve.RetryCount),
                Is.EqualTo((13, 306, false, 4, 1000, 5, 1)), "retry → Q4 paid → boss eve");

            Ok(g, x => x.StartBoss(), "start boss");
            var demands = g.Snapshot.Boss.Demands.ToArray();
            CollectionAssert.AreEqual(new[] { "bird", "star", "cat", "boat" }, demands, "R-025 demand list from this run's sales");
            int guard = 0;
            while (g.Snapshot.Boss.Phase == Origami.Core.Boss.BossPhase.Demands && guard++ < 8)
                FoldCat3(g, g.Snapshot.Boss.CurrentDemandId, "boss");
            Assert.That(g.Snapshot.Boss.Hp, Is.EqualTo(0), "four ★3 hits");
            FoldCat3(g, "dragon", "boss");
            var s = g.Snapshot;
            Assert.That((s.EndReason, s.EndingId, s.Epilogue, s.Money), Is.EqualTo((RunEndReason.BossWon, "TRUE", true, 306)),
                "dragon ★3 + 6 books → TRUE, 306 ≥ 300 → epilogue line");
            Rej(g, x => x.RestoreChapter(), RejectReason.NoRetry, "no retry after a win");
        }
    }
}
