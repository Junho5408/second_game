using System;

namespace Origami.Core.Endings
{
    /// <summary>Output of <see cref="EndingRules.Evaluate"/> (C-335): ending ID and whether the epilogue line is added. Immutable, value equality.</summary>
    public sealed class EndingResult : IEquatable<EndingResult>
    {
        internal EndingResult(string endingId, bool epilogue)
        {
            EndingId = endingId;
            Epilogue = epilogue;
        }

        /// <summary>One of <see cref="EndingIds"/>.</summary>
        public string EndingId { get; }

        /// <summary><see cref="EndingCatalog.EpilogueText"/> is shown after the ending text.</summary>
        public bool Epilogue { get; }

        public bool Equals(EndingResult other) =>
            other != null && string.Equals(EndingId, other.EndingId, StringComparison.Ordinal) && Epilogue == other.Epilogue;

        public override bool Equals(object obj) => Equals(obj as EndingResult);

        public override int GetHashCode()
        {
            unchecked
            {
                return (EndingId == null ? 0 : StringComparer.Ordinal.GetHashCode(EndingId)) * 397 ^ (Epilogue ? 1 : 0);
            }
        }
    }
}
