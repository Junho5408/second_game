namespace SpiritDepths.Core.Gen
{
    /// <summary>FloorDiagnostics.DeckDraws keys written by the generator (IC-07, C-02).</summary>
    internal static class DeckKeys
    {
        internal const string Room = "roomDeck";
        internal const string Special = "specialDeck";
        internal const string Trap = "trapDeck";
        internal const string Category = "genCategory";

        /// <summary>"genKind:&lt;category id&gt;" (item_decks.json category id, e.g. "genKind:dew").</summary>
        internal static string Kind(string categoryId) => "genKind:" + categoryId;
    }
}
