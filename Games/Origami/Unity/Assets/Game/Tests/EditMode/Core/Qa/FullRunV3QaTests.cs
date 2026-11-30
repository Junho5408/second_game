using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Recognition;
using Origami.Core.Run;
using static Origami.Tests.Qa.WsDriver;

namespace Origami.Tests.Qa
{
    /// <summary>
    /// QA ORIGAMI-055 (brief §10 T14, ARCHITECTURE §15.9 replacement of WorkshopEconomyRunQaTests): scripted 12-night full runs
    /// played command by command through <see cref="OrigamiGame"/> — median hand → GOOD / TRUE / BAD-2 + retry, weak hand → BAD-1 at
    /// Q3, rushed hand → BAD-1 at Q2, RestoreChapter = the exact chapter-morning state (reflection compare).
    ///
    /// <para><b>Hand scripts</b> are derived by QA from <c>balance_check.py econ</c> (CONTENT §9.2 profiles σ / efficiency /
    /// practice loss and its book-purchase policy and nightly plan) with one deterministic rule: every morning the CONTENT purchase
    /// policy is applied to the <i>actual</i> integer money; the day's plan is the econ plan (`_night`, best expected sale first);
    /// round(practice loss × books bought) sheets are wasted first; then each planned sheet is folded ★3 and sold if the night's sales
    /// stay ≤ the econ expected income for that night, otherwise it is wasted (taken and discarded). So every scripted night earns at
    /// most the CONTENT expected value (a conservative realisation of the profile). The expected numbers in the tables were computed
    /// by QA with exact integer R-015 / R-016 / R-022 arithmetic (Reports/qa/ORIGAMI-055-fullrun.md), not read from Core.</para>
    ///
    /// <para>Table cell syntax: <c>model</c> = fold the catalogue sequence, must be ★3 and is displayed; <c>model-</c> = the hand
    /// spoils that planned sheet (Waste); <c>-</c> = an unplanned sheet wasted.</para>
    /// </summary>
    public class FullRunV3QaTests
    {
        private sealed class DayPlan
        {
            public readonly int Day;
            public readonly string[] Buys;
            public readonly int Practice;
            public readonly string[] Sheets;
            public readonly int Sales;       // settlement total of the night
            public readonly int AfterSales;  // money after the sales (before a quota)
            public readonly int AfterQuota;  // money after paying the quota; -1 = no quota night, or the quota failed

            public DayPlan(int day, string buys, int practice, string sheets, int sales, int afterSales, int afterQuota)
            {
                Day = day;
                Buys = buys.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                Practice = practice;
                Sheets = sheets.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                Sales = sales;
                AfterSales = afterSales;
                AfterQuota = afterQuota;
            }
        }

        private static DayPlan N(int d, string buys, int practice, string sheets, int sales, int afterSales, int afterQuota) =>
            new DayPlan(d, buys, practice, sheets, sales, afterSales, afterQuota);

        // econ 'median' (σ 2mm, eff 0.8, practice 1.0): CONTENT policy on actual money. EV per night in the comment.
        private static readonly DayPlan[] Median =
        {
            N(1, "", 0, "house envelope plane hat- house- envelope", 48, 58, -1),           // EV 50.5
            N(2, "B2", 1, "cup pencil crown rocket- cup-", 73, 89, -1),                      // EV 76.9
            N(3, "B3", 1, "cat fox dog cup- house-", 76, 93, 63),                            // EV 82.3
            N(4, "", 0, "cat fox dog rabbit- cat- dog-", 114, 165, -1),                      // EV 135.2
            N(5, "B4", 1, "boat whale fish sailboat- cup-", 111, 164, -1),                   // EV 118.5
            N(6, "", 0, "boat whale fish sailboat- boat- whale-", 166, 318, 218),            // EV 191.4
            N(7, "B5", 1, "bird penguin cat boat- tie-", 134, 140, -1),                      // EV 160.4
            N(8, "", 0, "bird penguin tie icecream- bird penguin-", 251, 379, -1),           // EV 259.1
            N(9, "B6", 1, "star cicada boat bird- blintz-", 207, 374, 114),                  // EV 209.8
            N(10, "", 0, "star cicada blintz tulip- star- cicada-", 283, 385, -1),           // EV 327.5
            N(11, "", 0, "bird penguin star cicada- tie icecream-", 272, 645, -1),           // EV 285.5
            N(12, "", 0, "star cicada blintz tulip- star- cicada-", 283, 916, 306),          // EV 327.5
        };

        // econ 'careful' (σ 1mm, eff 0.9, practice 0.5 → round 0).
        private static readonly DayPlan[] Careful =
        {
            N(1, "", 0, "house plane envelope hat house- plane", 60, 70, -1),
            N(2, "B2", 0, "cup crown pencil rocket cup- -", 93, 121, -1),
            N(3, "B3", 0, "dog cat fox rabbit house- -", 98, 147, 117),
            N(4, "B4", 0, "boat dog cat fox whale- -", 156, 161, -1),
            N(5, "", 0, "boat whale fish sailboat cup dog-", 168, 317, -1),
            N(6, "B5", 0, "boat whale bird fish penguin- -", 217, 322, 222),
            N(7, "B6", 0, "cicada star tulip bird blintz- -", 249, 259, -1),
            N(8, "", 0, "bird cicada penguin star tie icecream-", 350, 597, -1),
            N(9, "", 0, "cicada star boat whale tulip bird-", 315, 900, 640),
            N(10, "", 0, "cicada star tulip blintz cicada- star-", 364, 992, -1),
            N(11, "", 0, "bird cicada penguin star tie icecream-", 350, 1330, -1),
            N(12, "", 0, "cicada star tulip blintz cicada- star-", 364, 1682, 1072),
        };

        // econ 'weak' (σ 3mm, eff 0.75, practice 1.3 → 1): CONTENT policy buys B2 (day 2) and B3 (day 5) only → Q3 fails, 254 < 260.
        private static readonly DayPlan[] Weak =
        {
            N(1, "", 0, "house envelope house hat- plane- envelope-", 39, 49, -1),           // EV 41.3
            N(2, "B2", 1, "cup pencil crown- cup- -", 49, 56, -1),                           // EV 58.5
            N(3, "", 0, "cup house pencil envelope- crown- cup-", 51, 95, 65),               // EV 53.9
            N(4, "", 0, "cup pencil crown- house cup- rocket-", 45, 98, -1),                 // EV 48.5
            N(5, "B3", 1, "cat cup fox- pencil- -", 52, 78, -1),                             // EV 72.0
            N(6, "", 0, "cat fox dog cup- cat- rabbit-", 76, 142, 42),                       // EV 77.7
            N(7, "", 0, "cat fox dog- cat rabbit- fox-", 96, 126, -1),                       // EV 111.4
            N(8, "", 0, "cat fox dog cup- cat- rabbit-", 76, 190, -1),                       // EV 77.7
            N(9, "", 0, "cat fox dog cup- cat- rabbit-", 76, 254, -1),                       // EV 77.7 → Q3 260 failed
        };

        // econ 'rushed' (σ 3mm, eff 0.7, practice 1.5 → 2) with the brief §5 rushed behaviour: never buys a book (stays on B1).
        private static readonly DayPlan[] RushedNoBooks =
        {
            N(1, "", 0, "house envelope house- hat- plane- envelope", 35, 45, -1),           // EV 38.5
            N(2, "", 0, "house envelope house- hat- plane- envelope", 23, 56, -1),           // EV 25.4
            N(3, "", 0, "house envelope house- hat- plane- envelope", 35, 79, 49),           // EV 38.5
            N(4, "", 0, "house envelope house- hat- plane- envelope", 23, 60, -1),           // EV 25.4
            N(5, "", 0, "house envelope house- hat- plane- envelope", 23, 71, -1),           // EV 25.4
            N(6, "", 0, "house envelope house- hat- plane- envelope", 23, 82, -1),           // EV 25.4 → Q2 100 failed
        };

        // econ 'rushed' with the CONTENT purchase policy itself (B2 day 2, B3 day 5): fails Q3 (219 < 260), not Q2.
        private static readonly DayPlan[] RushedContentPolicy =
        {
            N(1, "", 0, "house envelope house- hat- plane- envelope", 35, 45, -1),
            N(2, "B2", 2, "cup pencil crown- cup-", 49, 52, -1),
            N(3, "", 0, "cup house pencil- envelope crown- cup-", 47, 87, 57),
            N(4, "", 0, "cup pencil crown- house cup- rocket-", 45, 90, -1),
            N(5, "B3", 2, "cat cup fox- pencil-", 52, 70, -1),
            N(6, "", 0, "cat fox dog- cup cat- rabbit-", 67, 125, 25),
            N(7, "", 0, "cat fox dog- cat rabbit- fox-", 96, 109, -1),
            N(8, "", 0, "cat fox dog- cup cat- rabbit-", 67, 164, -1),
            N(9, "", 0, "cat fox dog- cup cat- rabbit-", 67, 219, -1),
        };

        private static readonly Dictionary<int, int> Quota = new Dictionary<int, int> { { 3, 30 }, { 6, 100 }, { 9, 260 }, { 12, 610 } };

        // ---------------------------------------------------------------------------------------------------- helpers

        /// <summary>Folds the catalogue sequence of <paramref name="id"/> on a new sheet and finishes it (seated or boss mode).</summary>
        private static RecognitionResult FoldCat(OrigamiGame g, string id)
        {
            Ok(g, x => x.TakeSheet(), "take " + id);
            foreach (var s in ModelCatalog.Find(id).Steps)
            {
                var st = s;
                switch (st.Kind)
                {
                    case FoldStepKind.Fold: Ok(g, x => x.Fold(st.Grab, st.Drop, st.Mountain, st.Layers), id); break;
                    case FoldStepKind.Crease: Ok(g, x => x.Crease(st.Grab, st.Drop, st.Layers), id); break;
                    default: Ok(g, x => x.Flip(), id); break;
                }
            }
            return Ok(g, x => x.Finish(), "finish " + id).Recognition;
        }

        private static void Sell3(OrigamiGame g, string id, string ctx)
        {
            var rec = FoldCat(g, id);
            Assert.That((rec.ModelId, rec.Grade), Is.EqualTo((id, Grade.Star3)), ctx + " " + id);
        }

        /// <summary>One scripted day: sit, buy, practice waste, the sheets, then the night. Asserts the QA-computed money.</summary>
        private static SettlementResult PlayDay(OrigamiGame g, DayPlan d, string who)
        {
            string ctx = who + " day " + d.Day;
            Assert.That((g.Snapshot.Day, g.Snapshot.IsEnded), Is.EqualTo((d.Day, false)), ctx + " start");
            Sit(g);
            foreach (var b in d.Buys) Buy(g, b);
            Times(d.Practice, () => Waste(g));
            foreach (var cell in d.Sheets)
            {
                if (cell.EndsWith("-", StringComparison.Ordinal)) Waste(g);
                else Sell3(g, cell, ctx);
            }
            Assert.That(g.Snapshot.SheetsLeft, Is.EqualTo(0), ctx + " all 6 sheets used");
            Assert.That(g.Snapshot.Display.Count, Is.EqualTo(d.Sheets.Count(c => !c.EndsWith("-", StringComparison.Ordinal))), ctx + " display");
            var st = Night(g);
            Assert.That(st.Total, Is.EqualTo(d.Sales), ctx + " settlement total");
            if (Quota.TryGetValue(d.Day, out int q))
            {
                Assert.That(st.Quota.Quota.Amount, Is.EqualTo(q), ctx + " quota amount");
                if (d.AfterQuota >= 0)
                {
                    Assert.That(st.Quota.Status, Is.EqualTo(QuotaStatus.Paid), ctx + " quota paid");
                    Assert.That(g.Snapshot.Money, Is.EqualTo(d.AfterQuota), ctx + " money after quota");
                    Assert.That(d.AfterSales - q, Is.EqualTo(d.AfterQuota), ctx + " table self-check");
                }
                else
                {
                    Assert.That(st.Quota.Status, Is.EqualTo(QuotaStatus.Failed), ctx + " quota failed");
                    Assert.That(st.Quota.Shortfall, Is.EqualTo(q - d.AfterSales), ctx + " shortfall");
                    Assert.That(g.Snapshot.Money, Is.EqualTo(d.AfterSales), ctx + " money kept");
                }
            }
            else
            {
                Assert.That(st.Quota.Status, Is.EqualTo(QuotaStatus.None), ctx + " no quota");
                Assert.That(g.Snapshot.Money, Is.EqualTo(d.AfterSales), ctx + " money after sales");
            }
            return st;
        }

        /// <summary>Plays <paramref name="plan"/> on <paramref name="g"/> from its current day through day <paramref name="last"/>,
        /// recording the snapshot of every morning reached (key = day).</summary>
        private static void Play(OrigamiGame g, DayPlan[] plan, string who, int last, Dictionary<int, GameSnapshot> mornings = null)
        {
            foreach (var d in plan.Where(p => p.Day >= g.Snapshot.Day && p.Day <= last))
            {
                PlayDay(g, d, who);
                if (mornings != null && !g.Snapshot.IsEnded) mornings[g.Snapshot.Day] = g.Snapshot;
            }
        }

        private static void Same(GameSnapshot expected, GameSnapshot actual, string what) =>
            Origami.Tests.Game.GameScenarios.AssertSameState(expected, actual, what, "RetryCount");

        private static int Failures(DayPlan[] plan, int last) =>
            plan.Where(p => p.Day <= last).Sum(p => p.Practice + p.Sheets.Count(c => c.EndsWith("-", StringComparison.Ordinal)));

        private static int SalesTotal(DayPlan[] plan, int last) => plan.Where(p => p.Day <= last).Sum(p => p.Sales);

        private static int BookCost(DayPlan[] plan, int last) =>
            plan.Where(p => p.Day <= last).SelectMany(p => p.Buys).Sum(b => BookCatalog.Find(b).Price);

        /// <summary>Records every night: money identity, failures, paper and book totals recomputed from the table.</summary>
        private static void AssertRecords(OrigamiGame g, DayPlan[] plan, int last, int quotasPaid, int quotaTotal, string who)
        {
            var s = g.Snapshot;
            Assert.That(s.TotalSales, Is.EqualTo(SalesTotal(plan, last)), who + " total sales");
            Assert.That(s.TotalPaperCost, Is.EqualTo(6 * 2 * last - 2), who + " paper (first sheet free)");
            Assert.That(s.TotalBookCost, Is.EqualTo(BookCost(plan, last)), who + " book cost");
            Assert.That(s.FailureCount, Is.EqualTo(Failures(plan, last)), who + " failures");
            Assert.That((s.QuotasPaidCount, s.QuotasPaidTotal), Is.EqualTo((quotasPaid, quotaTotal)), who + " quotas");
        }

        /// <summary>QA transcription of CONTENT §2 `dragon` (same as BossNightV3QaTests); the tail drop picks the grade.</summary>
        private static RecognitionResult Dragon(OrigamiGame g, Vec2 tailDrop)
        {
            double t = Math.Sqrt(2) - 1;
            Ok(g, x => x.TakeSheet(), "dragon take");
            Ok(g, x => x.Crease(V(1, -1), V(-1, 1), 0), "dragon 1");
            Ok(g, x => x.Fold(V(-1, 1), V(t, t), false, 0), "dragon 2");
            Ok(g, x => x.Fold(V(1, -1), V(t, t), false, 0), "dragon 3");
            Ok(g, x => x.Fold(V(1, 2 * t - 1), V(1 - 2 * t, 1 - 2 * t), false, 0), "dragon 4");
            Ok(g, x => x.Fold(V(2 * t - 1, 1), V(1 - 2 * t, 1 - 2 * t), false, 0), "dragon 5");
            Ok(g, x => x.Fold(V(t, -t), V(-t, t), true, 0), "dragon 6");
            Ok(g, x => x.Fold(V(-1, -1), V(-0.1, -0.1), true, 0), "dragon 7");
            Ok(g, x => x.Fold(V(1, 1), tailDrop, false, 0), "dragon 8");
            return Ok(g, x => x.Finish(), "dragon finish").Recognition;
        }

        /// <summary>Median 12 nights → the boss eve; asserts the eve state.</summary>
        private static OrigamiGame MedianToEve(Dictionary<int, GameSnapshot> mornings = null)
        {
            var g = new OrigamiGame();
            Play(g, Median, "median", 12, mornings);
            var s = g.Snapshot;
            Assert.That((s.Day, s.Money, s.IsEnded, s.Mode, s.SheetsLeft), Is.EqualTo((13, 306, false, WorkshopMode.Walking, 0)), "median eve");
            CollectionAssert.AreEqual(new[] { "B1", "B2", "B3", "B4", "B5", "B6" }, s.OwnedBookIds, "median owns 6 books");
            AssertRecords(g, Median, 12, 4, 1000, "median");
            Assert.That(s.TotalBookCost, Is.EqualTo(590));
            Assert.That((s.RetryChapter, s.Chapter), Is.EqualTo((5, RunCalendar.ChapterOf(13))), "boss-eve snapshot is the last one");
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5", "S6", "S7", "S8" }, s.StoryLog, "median story log at the eve");
            return g;
        }

        /// <summary>Boss phase 1 by the median hand: its 4 most sold models (R-025) folded ★3 in demand order → HP 0, S10.</summary>
        private static void FourHits(OrigamiGame g)
        {
            var boss = g.Snapshot.Boss;
            CollectionAssert.AreEqual(new[] { "bird", "star", "cat", "boat" }, boss.Demands,
                "R-025: most sold (bird 4, star 4, cat 3, boat 3; ties by catalogue order)");
            for (int i = 0; i < 4; i++)
            {
                string want = g.Snapshot.Boss.CurrentDemandId;
                Assert.That(want, Is.EqualTo(boss.Demands[i]), "demand " + i);
                var rec = FoldCat(g, want);
                Assert.That((rec.ModelId, rec.Grade), Is.EqualTo((want, Grade.Star3)), "hit " + want);
                Assert.That(g.Snapshot.Boss.Hp, Is.EqualTo(12 - 3 * (i + 1)), "HP after hit " + (i + 1));
            }
            Assert.That((g.Snapshot.Boss.Phase, g.Snapshot.Boss.Hits), Is.EqualTo((BossPhase.Dragon, 4)));
            Assert.That(g.Snapshot.StoryLog.Last(), Is.EqualTo("S10"));
        }

        // ---------------------------------------------------------------------------------------------------- median

        [Test]
        public void T14_Median_12Nights_BossLostBad2_RetryEqualsEve_ThenGood()
        {
            var mornings = new Dictionary<int, GameSnapshot>();
            var g = MedianToEve(mornings);
            var eve = g.Snapshot;
            Assert.That(mornings[13], Is.SameAs(eve));

            // Boss night 1: the hand reads the window wrong three times (plane ★3 is a piece but never a demand) → BAD-2.
            Ok(g, x => x.StartBoss(), "StartBoss");
            Assert.That((g.Snapshot.Boss.SheetsLeft, g.Snapshot.Boss.Lamps, g.Snapshot.Boss.Hp), Is.EqualTo((9, 3, 12)));
            for (int i = 0; i < 3; i++)
            {
                var rec = FoldCat(g, "plane");
                Assert.That((rec.ModelId, rec.Grade), Is.EqualTo(("plane", Grade.Star3)));
            }
            var lost = g.Snapshot;
            Assert.That((lost.EndReason, lost.EndingId, lost.Day, lost.Money), Is.EqualTo((RunEndReason.BossLost, EndingIds.FoldedNight, 13, 306)));
            Assert.That((lost.Boss.Lamps, lost.Boss.LampsLost, lost.Boss.SheetsUsed, lost.Boss.Hits), Is.EqualTo((0, 3, 3, 0)));
            Assert.That((lost.CanRestore, lost.RetryChapter), Is.EqualTo((true, 5)));

            // 「마지막 밤 다시 하기」 → exactly the boss-eve state (R-023), retry count 1.
            Ok(g, x => x.RestoreChapter(), "restore boss eve");
            Same(eve, g.Snapshot, "BAD-2 → boss eve");
            Assert.That(g.Snapshot.RetryCount, Is.EqualTo(1));

            // Boss night 2: four hits, dragon ★2 (tail to (0,0), CONTENT T-row) → GOOD with the epilogue line (306 ≥ 300).
            Ok(g, x => x.StartBoss(), "StartBoss again");
            FourHits(g);
            var rec2 = Dragon(g, V(0, 0));
            Assert.That((rec2.ModelId, rec2.Grade), Is.EqualTo(("dragon", Grade.Star2)));
            var s = g.Snapshot;
            Assert.That((s.EndReason, s.EndingId, s.Epilogue, s.Money, s.Day), Is.EqualTo((RunEndReason.BossWon, EndingIds.Dawn, true, 306, 13)));
            Assert.That((s.Boss.SheetsUsed, s.Boss.LampsLost, s.Boss.Hits, s.Boss.DragonGrade), Is.EqualTo((5, 0, 4, Grade.Star2)));
            Assert.That(s.RetryCount, Is.EqualTo(1));
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5", "S6", "S7", "S8", "S9", "S10", "S11" }, s.StoryLog);
            Rej(g, x => x.RestoreChapter(), RejectReason.NoRetry, "no retry after GOOD");
        }

        [Test]
        public void T14_Median_LampOil_DragonStar3_SixBooks_IsTrue()
        {
            var g = MedianToEve();
            Ok(g, x => x.Interact(Counter), "counter");
            Ok(g, x => x.BuyLampOil(), "oil");
            Ok(g, x => x.CloseCounter(), "close counter");
            Assert.That((g.Snapshot.Money, g.Snapshot.TotalOilCost, g.Snapshot.LampOil), Is.EqualTo((206, 100, true)));
            Ok(g, x => x.StartBoss(), "StartBoss");
            Assert.That(g.Snapshot.Boss.SheetsLeft, Is.EqualTo(11), "R-026 oil: 9 + 2");
            FourHits(g);
            var rec = Dragon(g, V(0.1, 0.1));
            Assert.That((rec.ModelId, rec.Grade, rec.Percent), Is.EqualTo(("dragon", Grade.Star3, 100)));
            var s = g.Snapshot;
            Assert.That((s.EndReason, s.EndingId, s.Epilogue, s.Money), Is.EqualTo((RunEndReason.BossWon, EndingIds.RisingDragon, false, 206)),
                "TRUE: dragon ★3 + 6 books; 206 < 300 → no epilogue line");
            Assert.That((s.Boss.SheetsUsed, s.Boss.SheetsLeft, s.Boss.DragonGrade), Is.EqualTo((5, 6, Grade.Star3)));
        }

        // ---------------------------------------------------------------------------------------------------- careful

        [Test]
        public void T14_Careful_12Nights_LeavesAtLeast600()
        {
            var g = new OrigamiGame();
            Play(g, Careful, "careful", 12);
            var s = g.Snapshot;
            Assert.That((s.Day, s.Money, s.IsEnded), Is.EqualTo((13, 1072, false)), "CONTENT §9.3 gate: careful ≥ 600 after Q4");
            AssertRecords(g, Careful, 12, 4, 1000, "careful");
        }

        // ---------------------------------------------------------------------------------------------------- weak

        [Test]
        public void T14_Weak_FailsQ3_Bad1_RetryRestoresDay7_AndReplaysIdentically()
        {
            var mornings = new Dictionary<int, GameSnapshot>();
            var g = new OrigamiGame();
            Play(g, Weak, "weak", 9, mornings);
            var s = g.Snapshot;
            Assert.That((s.EndReason, s.EndingId, s.Day, s.Money, s.Chapter), Is.EqualTo((RunEndReason.QuotaFailed, EndingIds.Debt, 9, 254, 3)));
            CollectionAssert.AreEqual(new[] { "B1", "B2", "B3" }, s.OwnedBookIds);
            AssertRecords(g, Weak, 9, 2, 130, "weak");
            Assert.That((s.RetryChapter, s.CanRestore), Is.EqualTo((3, true)), "BAD-1 → chapter 3 (day 7)");
            Assert.That(mornings[7].Money, Is.EqualTo(42));

            Ok(g, x => x.RestoreChapter(), "restore");
            Same(mornings[7], g.Snapshot, "BAD-1 at Q3 → day-7 morning");
            Assert.That(g.Snapshot.RetryCount, Is.EqualTo(1));

            // R-001: the same chapter replayed after the retry gives the same numbers and the same ending.
            Play(g, Weak, "weak retry", 9);
            var again = g.Snapshot;
            Assert.That((again.EndReason, again.EndingId, again.Day, again.Money, again.RetryCount),
                Is.EqualTo((RunEndReason.QuotaFailed, EndingIds.Debt, 9, 254, 1)));
            Same(s, again, "replayed chapter = first attempt");
            Ok(g, x => x.RestoreChapter(), "restore 2");
            Same(mornings[7], g.Snapshot, "second retry → day-7 morning again");
            Assert.That(g.Snapshot.RetryCount, Is.EqualTo(2));
        }

        // ---------------------------------------------------------------------------------------------------- rushed

        [Test]
        public void T14_Rushed_NoBooks_FailsQ2_Bad1_RetryEqualsFreshReplayOfChapter1()
        {
            var mornings = new Dictionary<int, GameSnapshot>();
            var g = new OrigamiGame();
            Play(g, RushedNoBooks, "rushed", 6, mornings);
            var s = g.Snapshot;
            Assert.That((s.EndReason, s.EndingId, s.Day, s.Money, s.Chapter), Is.EqualTo((RunEndReason.QuotaFailed, EndingIds.Debt, 6, 82, 2)));
            AssertRecords(g, RushedNoBooks, 6, 1, 30, "rushed");
            Assert.That(s.RetryChapter, Is.EqualTo(2));

            Ok(g, x => x.RestoreChapter(), "restore");
            Same(mornings[4], g.Snapshot, "BAD-1 at Q2 → day-4 morning");

            // R-023: restored state = the command list up to that morning applied to a new run (only the retry count differs).
            var fresh = new OrigamiGame();
            Play(fresh, RushedNoBooks, "rushed replay", 3);
            Same(fresh.Snapshot, g.Snapshot, "restore = fresh replay of nights 1-3");
            Assert.That((fresh.Snapshot.RetryCount, g.Snapshot.RetryCount), Is.EqualTo((0, 1)));
        }

        [Test]
        public void T14_Rushed_ContentPurchasePolicy_FailsQ3NotQ2()
        {
            var g = new OrigamiGame();
            Play(g, RushedContentPolicy, "rushed/content", 9);
            var s = g.Snapshot;
            Assert.That((s.EndReason, s.EndingId, s.Day, s.Money), Is.EqualTo((RunEndReason.QuotaFailed, EndingIds.Debt, 9, 219)));
            AssertRecords(g, RushedContentPolicy, 9, 2, 130, "rushed/content");
        }
    }
}
