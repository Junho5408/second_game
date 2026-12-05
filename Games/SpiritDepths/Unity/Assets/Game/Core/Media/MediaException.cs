using System;

namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// A pixel-art (DS-30) or sound (DS-32) file is invalid. The message has the DS-0 form "&lt;file&gt; &lt;path&gt;: &lt;detail&gt;".
    /// </summary>
    public sealed class MediaException : Exception
    {
        public MediaException(string file, string itemId, int row, string path, string detail)
            : base(Format(file, itemId, row, path, detail))
        {
            File = file;
            SpriteId = itemId;
            Row = row;
            Detail = detail;
        }

        /// <summary>File name ("tiles.json") or "file[i]" for unnamed input.</summary>
        public string File { get; }

        /// <summary>The sprite / sound / track id being read; null when the error is outside one (root, palette).</summary>
        public string SpriteId { get; }

        /// <summary>Pixel row (0 = top) inside a frame; −1 when not about a row.</summary>
        public int Row { get; }

        public string Detail { get; }

        private static string Format(string file, string itemId, int row, string path, string detail)
        {
            string where = string.IsNullOrEmpty(path) ? "" : " " + path;
            if (itemId != null) where += " (" + itemId + ")";
            if (row >= 0) where += " row " + row.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return (file ?? "?") + where + ": " + detail;
        }
    }
}
