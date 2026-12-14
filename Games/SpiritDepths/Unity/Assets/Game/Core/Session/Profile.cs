using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SpiritDepths.Core.Session
{
    /// <summary>
    /// Records and settings (R-028, DS-21, IC-14a). Read-only outside Core; changed by the record keeper (P10) and the host
    /// through the internal API. Serialization order (W-07: winsByStarter in starter order, all three starters) is the codec's
    /// job — <see cref="WinsByStarter"/> holds only starters that were set.
    /// </summary>
    public sealed class Profile
    {
        /// <summary>DS-21: at most 10 recent runs, newest first.</summary>
        public const int RecentCapacity = 10;

        private readonly Dictionary<string, int> _winsByStarter = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<RunRecord> _recent = new List<RunRecord>();
        private readonly List<string> _guidesSeen = new List<string>();
        private readonly List<string> _regionStoriesSeen = new List<string>();

        /// <summary>A new profile: no runs, guides on, <c>Settings.Default</c>.</summary>
        public Profile()
        {
            WinsByStarter = new ReadOnlyDictionary<string, int>(_winsByStarter);
            Recent = _recent.AsReadOnly();
            GuidesSeen = _guidesSeen.AsReadOnly();
            RegionStoriesSeen = _regionStoriesSeen.AsReadOnly();
            GuidesEnabled = true;
            Settings = Settings.Default;
        }

        public int TotalRuns { get; internal set; }

        public int Wins { get; internal set; }

        /// <summary>Starter id → wins (only starters that were set; missing = 0).</summary>
        public IReadOnlyDictionary<string, int> WinsByStarter { get; }

        public int BestFloor { get; internal set; }

        /// <summary>Newest first, at most <see cref="RecentCapacity"/>.</summary>
        public IReadOnlyList<RunRecord> Recent { get; }

        /// <summary>Guide ids in ordinal order (G01, G02, …).</summary>
        public IReadOnlyList<string> GuidesSeen { get; }

        public bool GuidesEnabled { get; internal set; }

        /// <summary>Region ids whose story card was shown (F-029 4), in the order first seen (IC-19d, DS-21 <c>regionStoriesSeen</c>).</summary>
        public IReadOnlyList<string> RegionStoriesSeen { get; }

        public Settings Settings { get; internal set; }

        /// <summary>Wins of one starter; none → 0.</summary>
        public int WinsOf(string starterId) =>
            starterId != null && _winsByStarter.TryGetValue(starterId, out int n) ? n : 0;

        // ---- internal mutation API ----

        internal void SetWins(string starterId, int wins)
        {
            if (starterId == null) throw new ArgumentNullException(nameof(starterId));
            if (wins < 0) throw new ArgumentOutOfRangeException(nameof(wins));
            _winsByStarter[starterId] = wins;
        }

        /// <summary>Inserts as newest; the oldest beyond <see cref="RecentCapacity"/> is dropped.</summary>
        internal void AddRecent(RunRecord record)
        {
            _recent.Insert(0, record ?? throw new ArgumentNullException(nameof(record)));
            if (_recent.Count > RecentCapacity) _recent.RemoveRange(RecentCapacity, _recent.Count - RecentCapacity);
        }

        /// <summary>Adds a guide id once, keeping ordinal order. True when it was new.</summary>
        internal bool MarkGuideSeen(string guideId)
        {
            if (guideId == null) throw new ArgumentNullException(nameof(guideId));
            int i = 0;
            while (i < _guidesSeen.Count && string.CompareOrdinal(_guidesSeen[i], guideId) < 0) i++;
            if (i < _guidesSeen.Count && string.Equals(_guidesSeen[i], guideId, StringComparison.Ordinal)) return false;
            _guidesSeen.Insert(i, guideId);
            return true;
        }

        internal void ClearGuidesSeen() => _guidesSeen.Clear();

        /// <summary>Appends a region id once (first-seen order). True when it was new; null → ArgumentNullException.</summary>
        internal bool MarkRegionStorySeen(string regionId)
        {
            if (regionId == null) throw new ArgumentNullException(nameof(regionId));
            for (int i = 0; i < _regionStoriesSeen.Count; i++)
            {
                if (string.Equals(_regionStoriesSeen[i], regionId, StringComparison.Ordinal)) return false;
            }
            _regionStoriesSeen.Add(regionId);
            return true;
        }

        internal void ClearRegionStoriesSeen() => _regionStoriesSeen.Clear();
    }
}
