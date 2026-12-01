using System;
using System.Collections.Generic;
using System.Text;

namespace SpiritDepths.Core.Content
{
    /// <summary>Thrown by <see cref="ContentLoader.Load"/> when the content has at least one error.</summary>
    public sealed class ContentException : Exception
    {
        public ContentException(IReadOnlyList<ContentError> errors)
            : base(BuildMessage(errors))
        {
            Errors = ContentLists.Of(errors);
        }

        public IReadOnlyList<ContentError> Errors { get; }

        private static string BuildMessage(IReadOnlyList<ContentError> errors)
        {
            int n = errors == null ? 0 : errors.Count;
            var sb = new StringBuilder();
            sb.Append("content has ").Append(n).Append(n == 1 ? " error" : " errors");
            for (int i = 0; i < n && i < 20; i++) sb.Append('\n').Append(errors[i]);
            if (n > 20) sb.Append("\n…");
            return sb.ToString();
        }
    }
}
