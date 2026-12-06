using System.Collections.Generic;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Query
{
    /// <summary>
    /// The aim cursor's data (F-022, IC-15). <see cref="Ordered"/> is the Tab order and [0] the default target (the UI wraps
    /// from the end to the start). With no candidate, <see cref="Fallback"/> is where the cursor goes (shown red; confirming
    /// it is rejected NoTarget by the rules). A burst move has no target: <see cref="AreaOnly"/> (preview the area, confirm).
    /// </summary>
    public sealed class TargetList
    {
        internal TargetList(IReadOnlyList<TargetCandidate> ordered, Pos? fallback, bool areaOnly)
        {
            Ordered = ordered;
            Fallback = fallback;
            AreaOnly = areaOnly;
        }

        /// <summary>Tab order; [0] = default target. Never null.</summary>
        public IReadOnlyList<TargetCandidate> Ordered { get; }

        /// <summary>Cursor cell when <see cref="Ordered"/> is empty (see <see cref="Targeting"/>); null when there are candidates
        /// or when the world has no hero.</summary>
        public Pos? Fallback { get; }

        /// <summary>Burst move: no target to pick.</summary>
        public bool AreaOnly { get; }
    }
}
