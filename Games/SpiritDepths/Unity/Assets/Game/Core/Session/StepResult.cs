using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// The outcome of one Start / Submit / Continue (IC-09c). <see cref="Events"/> are in time order; a rejected command
    /// gives exactly [CommandRejected, LogLine].
    /// </summary>
    public sealed class StepResult
    {
        private readonly List<GameEvent> _events;

        internal StepResult(bool accepted, RejectReason reject, IEnumerable<GameEvent> events, SessionState state, AutoStopReason? autoStop)
        {
            Accepted = accepted;
            Reject = reject;
            _events = new List<GameEvent>(events ?? throw new ArgumentNullException(nameof(events)));
            Events = _events.AsReadOnly();
            State = state;
            AutoStop = autoStop;
        }

        public bool Accepted { get; }

        /// <summary>None when accepted.</summary>
        public RejectReason Reject { get; }

        /// <summary>Time order. Host observers may append GuideTriggered / LogLine.</summary>
        public IReadOnlyList<GameEvent> Events { get; }

        public SessionState State { get; }

        /// <summary>Why Travel/Rest stopped in this step; null = it did not stop here (or there was no automation).</summary>
        public AutoStopReason? AutoStop { get; }

        /// <summary>Host observers only (guides, log).</summary>
        internal void Append(GameEvent e) => _events.Add(e ?? throw new ArgumentNullException(nameof(e)));

        /// <summary>Several steps as one result (test hooks, RunAuto): events concatenated, Accepted = all accepted,
        /// Reject = the first rejection, State/AutoStop = the last step's.</summary>
        internal static StepResult Combine(IReadOnlyList<StepResult> parts)
        {
            if (parts == null) throw new ArgumentNullException(nameof(parts));
            if (parts.Count == 0) throw new ArgumentException("nothing to combine", nameof(parts));
            if (parts.Count == 1) return parts[0];
            var events = new List<GameEvent>();
            bool accepted = true;
            RejectReason reject = RejectReason.None;
            for (int i = 0; i < parts.Count; i++)
            {
                events.AddRange(parts[i].Events);
                if (!parts[i].Accepted && accepted)
                {
                    accepted = false;
                    reject = parts[i].Reject;
                }
            }
            StepResult last = parts[parts.Count - 1];
            return new StepResult(accepted, reject, events, last.State, last.AutoStop);
        }
    }
}
