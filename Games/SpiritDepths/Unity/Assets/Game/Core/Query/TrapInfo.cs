using System;

namespace SpiritDepths.Core.Query
{
    /// <summary>A revealed trap of an inspected cell (F-020 "드러난 함정: 종류·효과"). Hidden traps are never reported.</summary>
    public sealed class TrapInfo
    {
        internal TrapInfo(string trapId, string name, string description)
        {
            TrapId = trapId ?? throw new ArgumentNullException(nameof(trapId));
            Name = name;
            Description = description;
        }

        public string TrapId { get; }

        /// <summary>Content name ("가시 함정").</summary>
        public string Name { get; }

        /// <summary>Content description (traps.json).</summary>
        public string Description { get; }
    }
}
