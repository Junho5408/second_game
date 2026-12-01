using System;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>One stored message log line (R-030).</summary>
    public sealed class LogLine
    {
        internal LogLine(GameTime time, string text, LogCategory category)
        {
            Time = time;
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Category = category;
        }

        public GameTime Time { get; }

        public string Text { get; }

        public LogCategory Category { get; }
    }
}
