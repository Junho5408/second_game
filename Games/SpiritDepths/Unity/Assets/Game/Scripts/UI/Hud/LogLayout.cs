using System;
using System.Collections.Generic;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>One shown HUD log line (P-60): its text, the entry it belongs to (0 = oldest shown) and whether that entry is the newest.</summary>
    public readonly struct LogRow
    {
        public LogRow(string text, int entry, bool newest)
        {
            Text = text;
            Entry = entry;
            Newest = newest;
        }

        public string Text { get; }

        /// <summary>Index into the entries given to <see cref="LogLayout.Visible"/>.</summary>
        public int Entry { get; }

        /// <summary>The line belongs to the newest entry (alpha 1.0; the others 0.85).</summary>
        public bool Newest { get; }

        public override string ToString() => Entry + (Newest ? "*" : "") + ": " + Text;
    }

    /// <summary>
    /// P-60 HUD log wrapping (the only rule — CONTENT §16 "길이" points here; SPIRITDEPTHS-067). Pure functions; the width is measured by
    /// the caller's function (screen pixels of the 7 up text) against the log width (220 up × U).
    /// <list type="bullet">
    /// <item><see cref="Wrap"/>: an entry that does not fit is broken at spaces; a space-free chunk wider than the line is cut between
    /// characters.</item>
    /// <item><see cref="Visible"/>: the newest entries that fit whole into n lines, newest at the bottom; an entry never shows in part — the
    /// first one that does not fit and every older one are hidden. Exception: a newest entry longer than n lines shows its last n.</item>
    /// </list>
    /// </summary>
    public static class LogLayout
    {
        /// <summary>The lines of one entry at <paramref name="maxWidth"/> (≥ 1 line; null / empty → one empty line).</summary>
        public static List<string> Wrap(string text, Func<string, int> width, int maxWidth)
        {
            var lines = new List<string>();
            if (string.IsNullOrEmpty(text) || width == null || maxWidth <= 0 || width(text) <= maxWidth)
            {
                lines.Add(text ?? string.Empty);
                return lines;
            }
            string[] words = text.Split(' ');
            string cur = null;
            foreach (string word in words)
            {
                string candidate = cur == null ? word : cur + " " + word;
                if (width(candidate) <= maxWidth)
                {
                    cur = candidate;
                    continue;
                }
                if (cur != null) lines.Add(cur);
                cur = null;
                // the word alone: cut between characters while it is too wide
                string rest = word;
                while (rest.Length > 0 && width(rest) > maxWidth)
                {
                    int n = 1;
                    while (n < rest.Length && width(rest.Substring(0, n + 1)) <= maxWidth) n++;
                    lines.Add(rest.Substring(0, n));
                    rest = rest.Substring(n);
                }
                cur = rest.Length > 0 ? rest : null;
            }
            if (cur != null) lines.Add(cur);
            if (lines.Count == 0) lines.Add(string.Empty);
            return lines;
        }

        /// <summary>
        /// The shown rows (top to bottom) of <paramref name="entries"/> (oldest first) in <paramref name="n"/> lines — see the class
        /// remarks. No entries or n ≤ 0 → none.
        /// </summary>
        public static List<LogRow> Visible(IReadOnlyList<string> entries, int n, Func<string, int> width, int maxWidth)
        {
            var rows = new List<LogRow>();
            if (entries == null || entries.Count == 0 || n <= 0) return rows;
            int newest = entries.Count - 1;
            var blocks = new List<List<string>>();
            int used = 0, first = entries.Count;
            for (int i = newest; i >= 0; i--)
            {
                List<string> lines = Wrap(entries[i], width, maxWidth);
                if (i == newest && lines.Count > n) lines = lines.GetRange(lines.Count - n, n);
                if (used + lines.Count > n) break;
                used += lines.Count;
                blocks.Insert(0, lines);
                first = i;
            }
            for (int b = 0; b < blocks.Count; b++)
            {
                int entry = first + b;
                foreach (string line in blocks[b]) rows.Add(new LogRow(line, entry, entry == newest));
            }
            return rows;
        }
    }
}
