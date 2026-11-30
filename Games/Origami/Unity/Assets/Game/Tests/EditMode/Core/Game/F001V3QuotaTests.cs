using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Endings;
using Origami.Core.Game;
using Origami.Core.Run;
using static Origami.Tests.Game.GameScenarios;

namespace Origami.Tests.Game
{
    // F-001 v3 quota nights (R-016, R-017, R-022, R-023): AC-08 paid, AC-09 paid exactly then bankrupt, AC-10 one short,
    // AC-11 night 12 → day 13, AC-12 a non-quota night. Settlement objects: F-011 AC-07.
    public class F001V3QuotaTests
    {
        /// <summary>F-001 AC-08: Sit, Ref(plane)×6, Night×3 → day 4 morning, money 12, quota 1 paid.</summary>
        internal static OrigamiGame Ac08Run()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Ref(g, ModelIds.Plane));
            Assert.AreEqual(10, g.Snapshot.Money);
            Night(g);
            Assert.AreEqual(42, g.Snapshot.Money);
            Assert.AreEqual(2, g.Snapshot.Day);
            Night(g);
            Assert.AreEqual(3, g.Snapshot.Day);
            Night(g);
            Assert.AreEqual(4, g.Snapshot.Day);
            return g;
        }

        [Test]
        public void F001_AC08_QuotaPaidNight3()
        {
            var g = new OrigamiGame();
            Sit(g);
            Times(6, () => Ref(g, ModelIds.Plane));
            Night(g);
            Night(g);
            var r = Night(g);
            var s = g.Snapshot;
            var q = r.Settlement.Quota;
            Assert.AreEqual(QuotaStatus.Paid, q.Status);
            Assert.AreEqual(3, q.Quota.Night);
            Assert.AreEqual(30, q.Quota.Amount);
            Assert.AreEqual(1, q.Quota.Number);
            Assert.AreEqual(42, q.MoneyBefore);
            Assert.AreEqual(0, q.Shortfall);
            Assert.AreEqual(12, r.Settlement.MoneyAfter);
            Assert.AreEqual(4, r.Settlement.NextDay);
            Assert.AreEqual(BookIds.B3, r.Settlement.NextPopularBookId);
            Assert.AreEqual(4, s.Day);
            Assert.AreEqual(12, s.Money);
            Assert.AreEqual(1, s.QuotasPaidCount);
            Assert.AreEqual(30, s.QuotasPaidTotal);
            CollectionAssert.AreEqual(new[] { "S3" }, r.Beats);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3" }, s.StoryLog);
            Assert.IsFalse(s.IsEnded);
            Assert.AreEqual(2, s.Chapter);
            Assert.AreEqual(2, s.RetryChapter, "last snapshot = this day-4 morning (R-023)");
            Assert.AreEqual(6, s.SheetsLeft);
            Assert.AreEqual(RunCalendar.QuotaOn(6), s.NextQuota);
        }

        /// <summary>F-001 AC-09/AC-10 prefix: Sit, Ref(house) (free, ★3 popular 18), Waste×<paramref name="wastes"/>.</summary>
        private static OrigamiGame HouseAndWaste(int wastes)
        {
            var g = new OrigamiGame();
            Sit(g);
            Ref(g, ModelIds.House);
            Times(wastes, () => Waste(g));
            return g;
        }

        [Test]
        public void F001_AC09_PaidExactly_ThenBankruptOnDay4Morning()
        {
            var g = HouseAndWaste(4);
            Assert.AreEqual(12, g.Snapshot.Money);
            Night(g);
            Assert.AreEqual(30, g.Snapshot.Money);
            Night(g);
            var r = Night(g);
            var s = g.Snapshot;
            Assert.AreEqual(QuotaStatus.Paid, r.Settlement.Quota.Status);
            Assert.AreEqual(0, r.Settlement.MoneyAfter);
            CollectionAssert.AreEqual(new[] { "S3" }, r.Beats, "the receipt fires before the bankruptcy check (R-016)");
            Assert.AreEqual(RunEndReason.Bankrupt, r.Settlement.EndReason);
            Assert.AreEqual(4, r.Settlement.NextDay);
            Assert.IsTrue(s.IsEnded);
            Assert.AreEqual(RunEndReason.Bankrupt, s.EndReason);
            Assert.AreEqual(4, s.Day);
            Assert.AreEqual(0, s.Money);
            Assert.AreEqual(1, s.QuotasPaidCount);
            Assert.AreEqual(30, s.QuotasPaidTotal);
            Assert.AreEqual(EndingIds.Debt, s.EndingId);
            Assert.AreEqual(1, s.RetryChapter, "no snapshot on a bankrupt morning (R-017, R-023)");
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3" }, s.StoryLog);
        }

        [Test]
        public void F001_AC10_OneShort_QuotaFailed_MoneyNotTaken()
        {
            var g = HouseAndWaste(5);
            Assert.AreEqual(10, g.Snapshot.Money);
            Night(g);
            Assert.AreEqual(28, g.Snapshot.Money);
            Night(g);
            var r = Night(g);
            var s = g.Snapshot;
            Assert.IsTrue(s.IsEnded);
            Assert.AreEqual(RunEndReason.QuotaFailed, s.EndReason);
            Assert.AreEqual(3, s.Day);
            Assert.AreEqual(28, s.Money);
            Assert.AreEqual(0, s.QuotasPaidCount);
            Assert.AreEqual(QuotaStatus.Failed, r.Settlement.Quota.Status);
            Assert.AreEqual(28, r.Settlement.Quota.MoneyBefore);
            Assert.AreEqual(2, r.Settlement.Quota.Shortfall);
            Assert.AreEqual(28, r.Settlement.MoneyAfter);
        }

        [Test]
        public void F001_AC11_Night12_ToDay13Morning_NoBankruptcyCheck()
        {
            var g = Day(12, 610);
            var r = Night(g);
            var s = g.Snapshot;
            Assert.AreEqual(QuotaStatus.Paid, r.Settlement.Quota.Status);
            Assert.AreEqual(12, r.Settlement.Quota.Quota.Night);
            Assert.AreEqual(610, r.Settlement.Quota.Quota.Amount);
            Assert.AreEqual(RunEndReason.None, r.Settlement.EndReason);
            Assert.AreEqual(13, r.Settlement.NextDay);
            Assert.IsNull(r.Settlement.NextPopularBookId, "no popular book on day 13");
            Assert.AreEqual(13, s.Day);
            Assert.AreEqual(0, s.Money);
            Assert.IsFalse(s.IsEnded, "no bankruptcy check after night 12");
            Assert.AreEqual(0, s.SheetsLeft);
            Assert.AreEqual(WorkshopMode.Walking, s.Mode);
            CollectionAssert.AreEqual(new[] { "S8" }, r.Beats);
            Assert.AreEqual(4, s.QuotasPaidCount);
            Assert.AreEqual(1000, s.QuotasPaidTotal);
            Assert.AreEqual(RunCalendar.FinalChapter, s.Chapter);
            Assert.AreEqual(RunCalendar.FinalChapter, s.RetryChapter, "last snapshot = this day-13 morning (boss eve)");
            Assert.IsNull(s.PopularBookId);
            Assert.IsNull(s.NextQuota);

            var h = Day(12, 609);
            var f = Night(h);
            Assert.IsTrue(h.Snapshot.IsEnded);
            Assert.AreEqual(RunEndReason.QuotaFailed, h.Snapshot.EndReason);
            Assert.AreEqual(12, h.Snapshot.Day);
            Assert.AreEqual(609, h.Snapshot.Money);
            Assert.AreEqual(1, f.Settlement.Quota.Shortfall);
            Assert.AreEqual(4, h.Snapshot.RetryChapter, "Day(12) start state = chapter-4 snapshot");
        }

        [Test]
        public void F001_AC12_NonQuotaNight()
        {
            var g = Day(4, 5);
            var r = Night(g);
            Assert.AreEqual(5, g.Snapshot.Day);
            Assert.AreEqual(5, g.Snapshot.Money, "no quota check on night 4");
            Assert.AreEqual(QuotaStatus.None, r.Settlement.Quota.Status);
            Assert.IsFalse(g.Snapshot.IsEnded);

            var h = Day(5, 1);
            var b = Night(h);
            Assert.IsTrue(h.Snapshot.IsEnded);
            Assert.AreEqual(RunEndReason.Bankrupt, h.Snapshot.EndReason);
            Assert.AreEqual(6, h.Snapshot.Day);
            Assert.AreEqual(RunEndReason.Bankrupt, b.Settlement.EndReason);
            Assert.AreEqual(6, b.Settlement.NextDay);
        }

        [Test]
        public void R023_SnapshotMornings_4_7_10_13()
        {
            // Every quota paid by start money: chapter snapshots on days 4, 7, 10 and 13 (and only those).
            var g = Day(1, 1000);
            int[] expected = { 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5 };
            for (int day = 1; day <= 12; day++)
            {
                Assert.AreEqual(day, g.Snapshot.Day);
                Assert.AreEqual(expected[day - 1], g.Snapshot.RetryChapter, "day " + day);
                Night(g);
            }
            Assert.AreEqual(13, g.Snapshot.Day);
            Assert.AreEqual(5, g.Snapshot.RetryChapter);
            Assert.AreEqual(0, g.Snapshot.Money);
            Assert.AreEqual(RuleConstants.DebtTotal, g.Snapshot.QuotasPaidTotal);
            CollectionAssert.AreEqual(new[] { "S1", "S2", "S3", "S5", "S6", "S7", "S8" }, g.Snapshot.StoryLog);
        }
    }
}
