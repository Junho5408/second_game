using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>balance.json values (DS-14). Rule code reads constants with <see cref="Get"/>, never as literals.</summary>
    public sealed class BalanceDef
    {
        public BalanceDef(IEnumerable<KeyValuePair<string, int>> values)
        {
            All = ContentLists.Of(values);
        }

        public IReadOnlyDictionary<string, int> All { get; }

        /// <summary>Value of a DS-14 key. Unknown key → <see cref="KeyNotFoundException"/>.</summary>
        public int Get(string key)
        {
            if (key != null && All.TryGetValue(key, out int v)) return v;
            throw new KeyNotFoundException("balance key not found: " + key);
        }
    }
}
