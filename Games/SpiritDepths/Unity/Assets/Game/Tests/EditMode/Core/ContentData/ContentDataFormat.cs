using System.Collections.Generic;
using SpiritDepths.Core.Content;

namespace SpiritDepths.Tests.ContentData
{
    /// <summary>
    /// Renders loaded definitions as short strings so a whole CONTENT table row can be compared with one literal
    /// (e.g. learnset "1 spark_flick, 3 cinder_nip", deck "frostcap 3, diverbug 1"). Formatting only — no rule math.
    /// </summary>
    internal static class ContentDataFormat
    {
        internal static string Learnset(IReadOnlyList<LearnEntry> list)
        {
            var parts = new List<string>();
            foreach (LearnEntry e in list) parts.Add(e.Level + " " + e.MoveId);
            return string.Join(", ", parts);
        }

        internal static string Deck(IReadOnlyList<WeightedId> deck)
        {
            var parts = new List<string>();
            foreach (WeightedId w in deck) parts.Add(w.Id + " " + w.Weight);
            return string.Join(", ", parts);
        }

        internal static int DeckSum(IReadOnlyList<WeightedId> deck)
        {
            int sum = 0;
            foreach (WeightedId w in deck) sum += w.Weight;
            return sum;
        }

        internal static string Counts(IReadOnlyList<ItemCount> items)
        {
            var parts = new List<string>();
            foreach (ItemCount c in items) parts.Add(c.ItemId + " " + c.Count);
            return string.Join(", ", parts);
        }

        internal static string Ints(IReadOnlyList<int> values)
        {
            var parts = new List<string>();
            foreach (int v in values) parts.Add(v.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return string.Join(" ", parts);
        }

        /// <summary>
        /// Effects as "status burn 3 30" / "selfStatus empowered 5" / "healPct 30" / "drain 50" / "summon clodpup 5 2 4",
        /// joined with "; ". "-" when the move has no effect.
        /// </summary>
        internal static string Effects(IReadOnlyList<MoveEffectDef> effects)
        {
            if (effects.Count == 0) return "-";
            var parts = new List<string>();
            foreach (MoveEffectDef e in effects)
            {
                switch (e.Type)
                {
                    case "status": parts.Add("status " + e.StatusId + " " + e.Turns + " " + e.ChancePct); break;
                    case "selfStatus": parts.Add("selfStatus " + e.StatusId + " " + e.Turns); break;
                    case "healPct": parts.Add("healPct " + e.Pct); break;
                    case "drain": parts.Add("drain " + e.Pct); break;
                    case "summon": parts.Add("summon " + e.SpeciesId + " " + e.Level + " " + e.Max + " " + e.Cap); break;
                    default: parts.Add("?" + e.Type); break;
                }
            }
            return string.Join("; ", parts);
        }

        /// <summary>Params as "key=value" sorted by key (ordinal, dictionary order is not guaranteed), joined with ", "; "" when empty.</summary>
        internal static string Params(IReadOnlyDictionary<string, int> values)
        {
            var parts = new List<string>();
            foreach (KeyValuePair<string, int> kv in values) parts.Add(kv.Key + "=" + kv.Value);
            parts.Sort(System.StringComparer.Ordinal);
            return string.Join(", ", parts);
        }
    }
}
