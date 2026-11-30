using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Origami.Core.Story
{
    /// <summary>
    /// The R-024 story table S1..S11 and the firing lookup (C-340, D-340). No state: the story log lives in the game (<c>OrigamiGame</c>,
    /// C-350) and is passed in as <c>alreadyFired</c>.
    /// </summary>
    public static class StoryCatalog
    {
        /// <summary>S10 overlay title (9 characters, part of the 536-character text total — ORIGAMI-045 review W-1).</summary>
        public const string LastPageTitle = "마지막 쪽 — 용";

        private static readonly StoryBeat[] BeatArray =
        {
            new StoryBeat(StoryBeatIds.S1, 1, StoryTriggerKind.DayMorning, 1, null, StoryBeatKind.Overlay,
                "이 공방의 빚은 천 냥. 사흘째 밤마다 정한 만큼 판매대에 두어라. 접은 것은 밤에 사 가마. 못 갚으면 등불이 꺼지고, 너도 접힌다. —밤손님",
                true),
            new StoryBeat(StoryBeatIds.S2, 2, StoryTriggerKind.DayMorning, 1, null, StoryBeatKind.Prop, "", false),
            new StoryBeat(StoryBeatIds.S3, 3, StoryTriggerKind.QuotaPaid, 1, null, StoryBeatKind.Overlay,
                "잘 접는구나. 그 사람 손을 닮았어.", true),
            new StoryBeat(StoryBeatIds.S4, 4, StoryTriggerKind.BookFirstOpen, 0, "B3", StoryBeatKind.Margin,
                "손님은 같은 것을 두 번 보면 값을 덜 친다. 마지막 밤엔 등불을 지켜라. —스승", false),
            new StoryBeat(StoryBeatIds.S5, 5, StoryTriggerKind.QuotaPaid, 2, null, StoryBeatKind.Overlay,
                "귀와 꼬리는 모였다. 다음엔 지느러미와 날개를.", true),
            new StoryBeat(StoryBeatIds.S6, 6, StoryTriggerKind.DayMorning, 8, null, StoryBeatKind.Prop, "", false),
            new StoryBeat(StoryBeatIds.S7, 7, StoryTriggerKind.QuotaPaid, 3, null, StoryBeatKind.Overlay,
                "거의 다 모였다. 이제 머리만 남았다.", true),
            new StoryBeat(StoryBeatIds.S8, 8, StoryTriggerKind.QuotaPaid, 4, null, StoryBeatKind.Overlay,
                "빚은 다 갚았다. 오늘 밤 창을 열어 두어라. 마지막 한 장을 받으러 가마.", true),
            new StoryBeat(StoryBeatIds.S9, 9, StoryTriggerKind.BossIntro, 0, null, StoryBeatKind.Overlay,
                "이 몸은 네가 판 종이로 이었다. 용을 접다 종이가 된 것은… 네 스승이다. 마지막 주름이 모자라다. 네가 접든지, 네가 되든지.", false),
            new StoryBeat(StoryBeatIds.S10, 10, StoryTriggerKind.BossPhase2, 0, null, StoryBeatKind.Overlay,
                "끝내 접지 못했다. 네 손으로 마쳐 다오.", false),
            new StoryBeat(StoryBeatIds.S11, 11, StoryTriggerKind.BossWin, 0, null, StoryBeatKind.Overlay,
                "…손이, 기억났다.", false),
        };

        private static readonly IReadOnlyList<StoryBeat> BeatList = new ReadOnlyCollection<StoryBeat>(BeatArray);

        /// <summary>S1..S11 in table order (read-only).</summary>
        public static IReadOnlyList<StoryBeat> Beats => BeatList;

        /// <summary>The beat, or null for null/unknown IDs (Ordinal).</summary>
        public static StoryBeat Find(string id)
        {
            if (id == null) return null;
            foreach (var b in BeatArray)
                if (string.Equals(b.Id, id, StringComparison.Ordinal)) return b;
            return null;
        }

        /// <summary>
        /// IDs of the beats that fire now, in table order: Trigger == <paramref name="trigger"/> and
        /// (DayMorning / QuotaPaid: TriggerNumber == <paramref name="number"/>; BookFirstOpen: TriggerBookId == <paramref name="bookId"/>
        /// (Ordinal); boss triggers: the other arguments are ignored), and not in <paramref name="alreadyFired"/> (Ordinal; null entries
        /// are ignored). Returns a read-only list (empty if nothing fires). Pure.
        /// </summary>
        /// <exception cref="ArgumentNullException">alreadyFired is null.</exception>
        public static IReadOnlyList<string> Fire(StoryTriggerKind trigger, int number, string bookId, IEnumerable<string> alreadyFired)
        {
            if (alreadyFired == null) throw new ArgumentNullException(nameof(alreadyFired));
            var fired = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in alreadyFired)
                if (id != null) fired.Add(id);

            var result = new List<string>();
            foreach (var b in BeatArray)
            {
                if (b.Trigger != trigger || fired.Contains(b.Id)) continue;
                bool match;
                switch (trigger)
                {
                    case StoryTriggerKind.DayMorning:
                    case StoryTriggerKind.QuotaPaid:
                        match = b.TriggerNumber == number;
                        break;
                    case StoryTriggerKind.BookFirstOpen:
                        match = string.Equals(b.TriggerBookId, bookId, StringComparison.Ordinal);
                        break;
                    default:
                        match = true;
                        break;
                }
                if (match) result.Add(b.Id);
            }
            return new ReadOnlyCollection<string>(result);
        }
    }
}
