using System;
using System.Collections.Generic;

namespace SpiritDepths.Core.Events
{
    /// <summary>Copies list fields of events into read-only arrays (null → empty list).</summary>
    internal static class EventLists
    {
        internal static IReadOnlyList<T> Copy<T>(IReadOnlyList<T> source)
        {
            if (source == null || source.Count == 0) return Array.AsReadOnly(new T[0]);
            var a = new T[source.Count];
            for (int i = 0; i < a.Length; i++) a[i] = source[i];
            return Array.AsReadOnly(a);
        }
    }
}
