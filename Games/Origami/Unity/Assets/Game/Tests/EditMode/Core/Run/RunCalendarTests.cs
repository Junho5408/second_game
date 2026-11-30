using System;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Economy;
using Origami.Core.Run;

namespace Origami.Tests.Run
{
    // C-331 RunCalendar / QuotaInfo — R-005, R-022, R-023, D-315, F-013 AC-02 (next quota part).
    public class RunCalendarTests
    {
        [Test]
        public void R005_ChapterOf()
        {
            int[] expected = { 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5 };
            for (int day = 1; day <= 13; day++)
                Assert.AreEqual(expected[day - 1], RunCalendar.ChapterOf(day), "day " + day);
            Assert.AreEqual(5, RunCalendar.FinalChapter);
            Assert.AreEqual(RunCalendar.FinalChapter, RunCalendar.ChapterOf(RuleConstants.BossDay));
        }

        [Test]
        public void R005_ChapterOf_OutOfRange()
        {
            foreach (int day in new[] { 0, -1, 14, int.MinValue, int.MaxValue })
                Assert.Throws<ArgumentOutOfRangeException>(() => RunCalendar.ChapterOf(day), "day " + day);
        }

        [Test]
        public void R023_ChapterStartDay()
        {
            Assert.AreEqual(1, RunCalendar.ChapterStartDay(1));
            Assert.AreEqual(4, RunCalendar.ChapterStartDay(2));
            Assert.AreEqual(7, RunCalendar.ChapterStartDay(3));
            Assert.AreEqual(10, RunCalendar.ChapterStartDay(4));
            Assert.AreEqual(13, RunCalendar.ChapterStartDay(5));
            for (int c = 1; c <= 5; c++)
                Assert.AreEqual(c, RunCalendar.ChapterOf(RunCalendar.ChapterStartDay(c)), "round trip " + c);
            foreach (int c in new[] { 0, -1, 6, int.MaxValue })
                Assert.Throws<ArgumentOutOfRangeException>(() => RunCalendar.ChapterStartDay(c), "chapter " + c);
        }

        [Test]
        public void R023_IsSnapshotMorning()
        {
            for (int day = 1; day <= 13; day++)
                Assert.AreEqual(day == 1 || day == 4 || day == 7 || day == 10 || day == 13, RunCalendar.IsSnapshotMorning(day),
                    "day " + day);
            foreach (int day in new[] { 0, 14, -5 })
                Assert.Throws<ArgumentOutOfRangeException>(() => RunCalendar.IsSnapshotMorning(day), "day " + day);
        }

        [Test]
        public void R022_Quotas_D315()
        {
            var q = RunCalendar.Quotas;
            Assert.AreEqual(4, q.Count);
            int[] nights = { 3, 6, 9, 12 }, amounts = { 30, 100, 260, 610 };
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(i + 1, q[i].Number);
                Assert.AreEqual(nights[i], q[i].Night);
                Assert.AreEqual(amounts[i], q[i].Amount);
            }
            Assert.AreEqual(RuleConstants.DebtTotal, q.Sum(x => x.Amount), "D-315 total = DebtTotal");
            Assert.AreEqual(RuleConstants.ChapterCount, q.Count);
            Assert.AreEqual(RuleConstants.WorkDays, q[q.Count - 1].Night);
        }

        [Test]
        public void R022_Quotas_IsReadOnly()
        {
            var list = (System.Collections.Generic.IList<QuotaInfo>)RunCalendar.Quotas;
            Assert.IsTrue(list.IsReadOnly);
            Assert.Throws<NotSupportedException>(() => list[0] = list[1]);
            Assert.AreSame(RunCalendar.Quotas[0], RunCalendar.Quotas[0]);
        }

        [Test]
        public void R022_QuotaOn()
        {
            for (int night = 1; night <= 13; night++)
            {
                var q = RunCalendar.QuotaOn(night);
                if (night % 3 == 0 && night <= 12)
                {
                    Assert.IsNotNull(q, "night " + night);
                    Assert.AreEqual(night, q.Night);
                    Assert.AreEqual(night / 3, q.Number);
                }
                else
                {
                    Assert.IsNull(q, "night " + night);
                }
            }
            Assert.AreEqual(30, RunCalendar.QuotaOn(3).Amount);
            Assert.AreEqual(610, RunCalendar.QuotaOn(12).Amount);
            foreach (int night in new[] { 0, 14, -1 })
                Assert.Throws<ArgumentOutOfRangeException>(() => RunCalendar.QuotaOn(night), "night " + night);
        }

        [Test]
        public void R022_NextQuota()
        {
            // 1~3 → (3, 30), 4~6 → (6, 100), 7~9 → (9, 260), 10~12 → (12, 610), 13 → none.
            int[] nights = { 3, 6, 9, 12 }, amounts = { 30, 100, 260, 610 };
            for (int day = 1; day <= 12; day++)
            {
                var q = RunCalendar.NextQuota(day);
                int i = (day - 1) / 3;
                Assert.AreEqual(i + 1, q.Number, "day " + day);
                Assert.AreEqual(nights[i], q.Night, "day " + day);
                Assert.AreEqual(amounts[i], q.Amount, "day " + day);
            }
            Assert.IsNull(RunCalendar.NextQuota(13));
            foreach (int day in new[] { 0, 14 })
                Assert.Throws<ArgumentOutOfRangeException>(() => RunCalendar.NextQuota(day), "day " + day);
        }

        [Test]
        public void F013_AC02_NextQuotaValues()
        {
            // F-011 AC-01 → day 2: (3, 30). F-001 AC-08 → day 4: (6, 100). F-001 AC-11 → day 13: none.
            var d2 = RunCalendar.NextQuota(2);
            Assert.AreEqual(3, d2.Night);
            Assert.AreEqual(30, d2.Amount);
            var d4 = RunCalendar.NextQuota(4);
            Assert.AreEqual(6, d4.Night);
            Assert.AreEqual(100, d4.Amount);
            Assert.IsNull(RunCalendar.NextQuota(13));
        }

        [Test]
        public void D360_PaidBefore()
        {
            Assert.AreEqual(0, RunCalendar.PaidBefore(1).Count);
            Assert.AreEqual(0, RunCalendar.PaidBefore(3).Count);
            Assert.AreEqual(new[] { 1 }, RunCalendar.PaidBefore(4).Select(q => q.Number).ToArray());
            Assert.AreEqual(new[] { 1 }, RunCalendar.PaidBefore(6).Select(q => q.Number).ToArray());
            Assert.AreEqual(new[] { 1, 2, 3 }, RunCalendar.PaidBefore(12).Select(q => q.Number).ToArray());
            Assert.AreEqual(new[] { 1, 2, 3, 4 }, RunCalendar.PaidBefore(13).Select(q => q.Number).ToArray());
            Assert.AreEqual(RuleConstants.DebtTotal, RunCalendar.PaidBefore(13).Sum(q => q.Amount));
            Assert.IsTrue(((System.Collections.Generic.IList<QuotaInfo>)RunCalendar.PaidBefore(13)).IsReadOnly);
            foreach (int day in new[] { 0, 14 })
                Assert.Throws<ArgumentOutOfRangeException>(() => RunCalendar.PaidBefore(day), "day " + day);
        }

        [Test]
        public void C331_QuotaInfo_ValueEquality()
        {
            var a = RunCalendar.QuotaOn(6);
            var b = RunCalendar.NextQuota(4);
            Assert.IsTrue(a.Equals(b));
            Assert.IsTrue(a.Equals((object)b));
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.IsFalse(a.Equals(RunCalendar.QuotaOn(3)));
            Assert.IsFalse(a.Equals((QuotaInfo)null));
            Assert.IsFalse(a.Equals((object)"Q2"));
        }
    }
}
