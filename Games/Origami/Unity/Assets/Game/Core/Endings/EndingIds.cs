namespace Origami.Core.Endings
{
    /// <summary>v3 ending IDs (C-335, R-018 v3, CONTENT §8).</summary>
    public static class EndingIds
    {
        /// <summary>BAD-1 「빚」: QuotaFailed or Bankrupt.</summary>
        public const string Debt = "BAD-1";

        /// <summary>BAD-2 「접힌 밤」: BossLost.</summary>
        public const string FoldedNight = "BAD-2";

        /// <summary>TRUE 「날아오른 용」: BossWon, dragon ★3, all 6 books.</summary>
        public const string RisingDragon = "TRUE";

        /// <summary>GOOD 「새벽」: BossWon.</summary>
        public const string Dawn = "GOOD";
    }
}
