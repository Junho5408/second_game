namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// <c>AppServices.Notices</c> (IC-21d, 059, review 057 R-6): one Runtime line in the log's place, shown as its newest entry after
    /// the step's Core log lines — a rejection's reason line (or the icebound-ally line) and the stairs hint. Not Core state, never
    /// saved. The caller plays any sound (a reject line keeps its <c>sfx_reject</c> from the playback, the stairs hint has none).
    /// <see cref="Version"/> grows on every change (UI refresh, tests).
    /// </summary>
    public sealed class NoticeBoard
    {
        /// <summary>The line shown now; none → null.</summary>
        public string Current { get; private set; }

        /// <summary>The line is a rejection's reason line.</summary>
        public bool IsReject { get; private set; }

        /// <summary>Changes on every <see cref="Show"/> and on every <see cref="Clear"/> that removed a line.</summary>
        public int Version { get; private set; }

        /// <summary>Shows <paramref name="text"/> (null / empty → <see cref="Clear"/>).</summary>
        public void Show(string text, bool reject)
        {
            if (string.IsNullOrEmpty(text))
            {
                Clear();
                return;
            }
            Current = text;
            IsReject = reject;
            Version++;
        }

        /// <summary>Removes the line (the next command goes to Core, floor arrival, screen change).</summary>
        public void Clear()
        {
            if (Current == null) return;
            Current = null;
            IsReject = false;
            Version++;
        }
    }
}
