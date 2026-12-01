using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SpiritDepths.Core.Content
{
    /// <summary>Read-only copies for definition classes (null → empty).</summary>
    internal static class ContentLists
    {
        internal static IReadOnlyList<T> Of<T>(IEnumerable<T> items)
        {
            if (items == null) return Array.AsReadOnly(new T[0]);
            return Array.AsReadOnly(new List<T>(items).ToArray());
        }

        /// <summary>Index of the first equal element, −1 when absent.</summary>
        internal static int IndexOf<T>(IReadOnlyList<T> list, T value)
        {
            EqualityComparer<T> eq = EqualityComparer<T>.Default;
            for (int i = 0; i < list.Count; i++)
            {
                if (eq.Equals(list[i], value)) return i;
            }
            return -1;
        }

        internal static IReadOnlyDictionary<string, int> Of(IEnumerable<KeyValuePair<string, int>> items)
        {
            var d = new Dictionary<string, int>(StringComparer.Ordinal);
            if (items != null)
            {
                foreach (KeyValuePair<string, int> kv in items) d[kv.Key] = kv.Value;
            }
            return new ReadOnlyDictionary<string, int>(d);
        }
    }
}
