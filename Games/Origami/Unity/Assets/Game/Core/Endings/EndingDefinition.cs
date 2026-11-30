namespace Origami.Core.Endings
{
    /// <summary>v3 ending display data (C-335, D-335). Conditions live in <see cref="EndingRules"/>. Immutable.</summary>
    public sealed class EndingDefinition
    {
        internal EndingDefinition(string id, int priority, string displayName, string text, RetryKind retry)
        {
            Id = id;
            Priority = priority;
            DisplayName = displayName;
            Text = text;
            Retry = retry;
        }

        public string Id { get; }

        /// <summary>1 = checked first (R-018).</summary>
        public int Priority { get; }

        public string DisplayName { get; }

        /// <summary>R-018 / CONTENT §8 text without the 「」 brackets.</summary>
        public string Text { get; }

        public RetryKind Retry { get; }
    }
}
