using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Economy;

namespace Origami.Core.Run
{
    /// <summary>
    /// Chapters, quota nights and snapshot mornings of the v3 run (C-331, D-315, R-005, R-022, R-023). Pure lookups, no state.
    /// Days 1..12 are work days (chapters 1..4 of 3 days), day 13 is the boss night ("마지막 밤", chapter <see cref="FinalChapter"/>).
    /// </summary>
    public static class RunCalendar
    {
        /// <summary>Chapter number of day 13 ("마지막 밤").</summary>
        public const int FinalChapter = 5;

        private static readonly QuotaInfo[] QuotaArray =
        {
            new QuotaInfo(1, 3, 30),
            new QuotaInfo(2, 6, 100),
            new QuotaInfo(3, 9, 260),
            new QuotaInfo(4, 12, 610),
        };

        private static readonly IReadOnlyList<QuotaInfo> QuotaList = new ReadOnlyCollection<QuotaInfo>(QuotaArray);

        /// <summary>(1, 3, 30), (2, 6, 100), (3, 9, 260), (4, 12, 610) — read-only, night order.</summary>
        public static IReadOnlyList<QuotaInfo> Quotas => QuotaList;

        /// <summary>1..12 → ceil(day / 3), 13 → <see cref="FinalChapter"/>.</summary>
        /// <exception cref="ArgumentOutOfRangeException">day ∉ 1..13.</exception>
        public static int ChapterOf(int day)
        {
            CheckDay(day);
            if (day == RuleConstants.BossDay) return FinalChapter;
            return (day + RuleConstants.ChapterDays - 1) / RuleConstants.ChapterDays;
        }

        /// <summary>First day of a chapter: 1..5 → 1, 4, 7, 10, 13.</summary>
        /// <exception cref="ArgumentOutOfRangeException">chapter ∉ 1..5.</exception>
        public static int ChapterStartDay(int chapter)
        {
            if (chapter < 1 || chapter > FinalChapter) throw new ArgumentOutOfRangeException(nameof(chapter), chapter, "chapter 1..5");
            if (chapter == FinalChapter) return RuleConstants.BossDay;
            return (chapter - 1) * RuleConstants.ChapterDays + 1;
        }

        /// <summary>True on the mornings a chapter snapshot is taken (R-023): 1, 4, 7, 10, 13.</summary>
        /// <exception cref="ArgumentOutOfRangeException">day ∉ 1..13.</exception>
        public static bool IsSnapshotMorning(int day) => ChapterStartDay(ChapterOf(day)) == day;

        /// <summary>The quota checked on <paramref name="night"/>, or null on a non-quota night (including 13).</summary>
        /// <exception cref="ArgumentOutOfRangeException">night ∉ 1..13.</exception>
        public static QuotaInfo QuotaOn(int night)
        {
            CheckDay(night);
            foreach (var q in QuotaArray)
                if (q.Night == night) return q;
            return null;
        }

        /// <summary>R-022 NextQuota: the first quota with Night ≥ day (days 1..12), null on day 13.</summary>
        /// <exception cref="ArgumentOutOfRangeException">day ∉ 1..13.</exception>
        public static QuotaInfo NextQuota(int day)
        {
            CheckDay(day);
            foreach (var q in QuotaArray)
                if (q.Night >= day) return q;
            return null;
        }

        /// <summary>Quotas with Night &lt; day in night order, read-only copy (records of a test start state, D-360).</summary>
        /// <exception cref="ArgumentOutOfRangeException">day ∉ 1..13.</exception>
        public static IReadOnlyList<QuotaInfo> PaidBefore(int day)
        {
            CheckDay(day);
            var list = new List<QuotaInfo>();
            foreach (var q in QuotaArray)
                if (q.Night < day) list.Add(q);
            return new ReadOnlyCollection<QuotaInfo>(list);
        }

        private static void CheckDay(int day)
        {
            if (day < 1 || day > RuleConstants.BossDay) throw new ArgumentOutOfRangeException(nameof(day), day, "day 1..13");
        }
    }
}
