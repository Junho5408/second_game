using System;
using System.Collections.Generic;

namespace SpiritDepths.Core.State
{
    /// <summary>Learn queue and pending choices (R-013, R-022, AD-16, DS-20 "pending").</summary>
    public sealed class PendingState
    {
        private readonly List<LearnRequest> _learnQueue = new List<LearnRequest>();

        internal PendingState()
        {
            LearnQueue = _learnQueue.AsReadOnly();
        }

        /// <summary>[0] is processed next.</summary>
        public IReadOnlyList<LearnRequest> LearnQueue { get; }

        /// <summary>True while the player must choose which move to forget for <see cref="LearnQueue"/>[0].</summary>
        public bool LearnWaiting { get; internal set; }

        /// <summary>[0] while a learn choice is pending, otherwise null.</summary>
        public LearnRequest CurrentLearn => LearnWaiting && _learnQueue.Count > 0 ? _learnQueue[0] : null;

        /// <summary>Pending item target choice; null = none.</summary>
        public ItemChoice Item { get; internal set; }

        /// <summary>A choice (learn or item) is pending.</summary>
        public bool Any => CurrentLearn != null || Item != null;

        internal void EnqueueLearn(LearnRequest r) => _learnQueue.Add(r ?? throw new ArgumentNullException(nameof(r)));

        /// <summary>Removes and returns [0]; empty → <see cref="InvalidOperationException"/>.</summary>
        internal LearnRequest DequeueLearn()
        {
            if (_learnQueue.Count == 0) throw new InvalidOperationException("learn queue is empty");
            LearnRequest r = _learnQueue[0];
            _learnQueue.RemoveAt(0);
            return r;
        }

        internal void ClearLearnQueue()
        {
            _learnQueue.Clear();
            LearnWaiting = false;
        }
    }
}
