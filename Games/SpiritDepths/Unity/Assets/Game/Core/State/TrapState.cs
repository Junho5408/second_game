using System;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>A trap on the floor (DS-20 FLOOR "traps").</summary>
    public sealed class TrapState
    {
        internal TrapState(Pos cell, string trapId, bool hidden)
        {
            Cell = cell;
            TrapId = trapId ?? throw new ArgumentNullException(nameof(trapId));
            Hidden = hidden;
        }

        public Pos Cell { get; }

        public string TrapId { get; internal set; }

        public bool Hidden { get; internal set; }
    }
}
