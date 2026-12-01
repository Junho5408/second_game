namespace SpiritDepths.Core.Content
{
    /// <summary>species.json learnset entry.</summary>
    public sealed class LearnEntry
    {
        public LearnEntry(int level, string moveId)
        {
            Level = level;
            MoveId = moveId;
        }

        public int Level { get; }

        public string MoveId { get; }
    }
}
