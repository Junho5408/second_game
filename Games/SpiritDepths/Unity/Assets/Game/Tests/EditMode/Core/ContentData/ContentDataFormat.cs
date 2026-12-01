using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Content;

namespace SpiritDepths.Tests.ContentData
{
    /// <summary>
    /// Renders loaded definitions as short strings so a whole CONTENT table row can be compared with one literal
    /// (e.g. learnset "1 spark_flick, 3 cinder_nip", deck "frostcap 3, diverbug 1"). Formatting only — no rule math.
    /// All integers go through <see cref="I"/> (InvariantCulture, CODING_CONVENTION §1.7) so the output does not
    /// depend on the machine culture (e.g. sv-SE renders a negative sign as U+2212).
    /// </summary>
    internal static class ContentDataFormat
    {
        private static string I(int v) => v.ToString(CultureInfo.InvariantCulture);

        /// <summary>Nullable int: "" when null (same as the former string concatenation).</summary>
        private static string I(int? v) => v.HasValue ? I(v.Value) : "";

        internal static string Learnset(IReadOnlyList<LearnEntry> list)
        {
            var parts = new List<string>();
            foreach (LearnEntry e in list) parts.Add(I(e.Level) + " " + e.MoveId);
            return string.Join(", ", parts);
        }

        internal static string Deck(IReadOnlyList<WeightedId> deck)
        {
            var parts = new List<string>();
            foreach (WeightedId w in deck) parts.Add(w.Id + " " + I(w.Weight));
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
            foreach (ItemCount c in items) parts.Add(c.ItemId + " " + I(c.Count));
            return string.Join(", ", parts);
        }

        internal static string Ints(IReadOnlyList<int> values)
        {
            var parts = new List<string>();
            foreach (int v in values) parts.Add(I(v));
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
                    case "status": parts.Add("status " + e.StatusId + " " + I(e.Turns) + " " + I(e.ChancePct)); break;
                    case "selfStatus": parts.Add("selfStatus " + e.StatusId + " " + I(e.Turns)); break;
                    case "healPct": parts.Add("healPct " + I(e.Pct)); break;
                    case "drain": parts.Add("drain " + I(e.Pct)); break;
                    case "summon": parts.Add("summon " + e.SpeciesId + " " + I(e.Level) + " " + I(e.Max) + " " + I(e.Cap)); break;
                    default: parts.Add("?" + e.Type); break;
                }
            }
            return string.Join("; ", parts);
        }

        /// <summary>Params as "key=value" sorted by key (ordinal, dictionary order is not guaranteed), joined with ", "; "" when empty.</summary>
        internal static string Params(IReadOnlyDictionary<string, int> values)
        {
            var parts = new List<string>();
            foreach (KeyValuePair<string, int> kv in values) parts.Add(kv.Key + "=" + I(kv.Value));
            parts.Sort(System.StringComparer.Ordinal);
            return string.Join(", ", parts);
        }
    }
}
