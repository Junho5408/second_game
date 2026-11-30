namespace Origami.Core.Story
{
    /// <summary>One row of the R-024 story table (C-340, D-340). Immutable.</summary>
    public sealed class StoryBeat
    {
        internal StoryBeat(string id, int order, StoryTriggerKind trigger, int triggerNumber, string triggerBookId, StoryBeatKind kind,
            string text, bool rereadable)
        {
            Id = id;
            Order = order;
            Trigger = trigger;
            TriggerNumber = triggerNumber;
            TriggerBookId = triggerBookId;
            Kind = kind;
            Text = text;
            Rereadable = rereadable;
        }

        public string Id { get; }

        /// <summary>1..11 (table order = firing order within one command).</summary>
        public int Order { get; }

        public StoryTriggerKind Trigger { get; }

        /// <summary>DayMorning: the day (S1·S2 = 1, S6 = 8); QuotaPaid: 1..4 (S3·S5·S7·S8); otherwise 0.</summary>
        public int TriggerNumber { get; }

        /// <summary>S4 = "B3" (literal — Story does not reference Catalog; T5 cross-checks it with <c>BookIds</c>), otherwise null.</summary>
        public string TriggerBookId { get; }

        public StoryBeatKind Kind { get; }

        /// <summary>R-024 text without 「」 ("" for S2 and S6).</summary>
        public string Text { get; }

        /// <summary>Can be read again from the door letter list: S1, S3, S5, S7, S8.</summary>
        public bool Rereadable { get; }
    }
}
