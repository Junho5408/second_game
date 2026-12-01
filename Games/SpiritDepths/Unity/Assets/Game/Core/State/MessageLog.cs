using System;
using System.Collections.Generic;

namespace SpiritDepths.Core.State
{
    /// <summary>The last <see cref="Capacity"/> log lines, oldest → newest (F-024 AC-05).</summary>
    public sealed class MessageLog
    {
        public const int Capacity = 100;

        private readonly List<LogLine> _lines = new List<LogLine>();

        internal MessageLog()
        {
            Lines = _lines.AsReadOnly();
        }

        /// <summary>Oldest → newest.</summary>
        public IReadOnlyList<LogLine> Lines { get; }

        /// <summary>Appends; beyond <see cref="Capacity"/> the oldest line is dropped.</summary>
        internal void Add(LogLine line)
        {
            if (line == null) throw new ArgumentNullException(nameof(line));
            _lines.Add(line);
            if (_lines.Count > Capacity) _lines.RemoveRange(0, _lines.Count - Capacity);
        }

        internal void Clear() => _lines.Clear();
    }
}
