using System;

namespace SpiritDepths.Core.Query
{
    /// <summary>One status of an inspected creature (F-020 "상태(이름·남은 턴/행동)").</summary>
    public sealed class StatusInfo
    {
        internal StatusInfo(string statusId, string name, int remaining, bool countsActions)
        {
            StatusId = statusId ?? throw new ArgumentNullException(nameof(statusId));
            Name = name;
            Remaining = remaining;
            CountsActions = countsActions;
        }

        public string StatusId { get; }

        /// <summary>Content name ("그을음").</summary>
        public string Name { get; }

        /// <summary>Turns left (rounded up to whole turns, at least 0), or actions left when <see cref="CountsActions"/>.</summary>
        public int Remaining { get; }

        /// <summary>The status counts actions (StatusTiming.Actions), not turns.</summary>
        public bool CountsActions { get; }
    }
}
