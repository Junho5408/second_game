using System;
using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Json;

namespace SpiritDepths.Tests.Support
{
    /// <summary>
    /// Edits a JSON text at a path ("species[0].base.hp", "floors[4]") for fixture mutations. Unchanged subtrees are
    /// kept verbatim (number texts such as 4.0 survive). Raw values may use ' for " (e.g. "'fast'").
    /// </summary>
    internal static class JsonEdit
    {
        /// <summary>Replaces the value at the path, adds a missing object key, or appends when the index equals the array length.</summary>
        internal static string Set(string json, string path, string rawValue)
        {
            JsonValue value = JsonReader.Parse(rawValue.Replace('\'', '"'));
            return JsonWriter.Write(Edit(JsonReader.Parse(json), Segments(path), 0, value, false));
        }

        /// <summary>Removes the object key or array element at the path (it must exist).</summary>
        internal static string Remove(string json, string path)
        {
            return JsonWriter.Write(Edit(JsonReader.Parse(json), Segments(path), 0, null, true));
        }

        private static JsonValue Edit(JsonValue node, List<object> segs, int i, JsonValue value, bool remove)
        {
            object seg = segs[i];
            bool last = i == segs.Count - 1;
            if (seg is string key)
            {
                if (node.Kind != JsonKind.Object) throw new ArgumentException("not an object at segment " + key);
                var members = new List<KeyValuePair<string, JsonValue>>();
                bool found = false;
                foreach (KeyValuePair<string, JsonValue> m in node.Members)
                {
                    if (m.Key != key)
                    {
                        members.Add(m);
                        continue;
                    }
                    found = true;
                    if (last && remove) continue;
                    members.Add(new KeyValuePair<string, JsonValue>(key, last ? value : Edit(m.Value, segs, i + 1, value, remove)));
                }
                if (!found)
                {
                    if (!last || remove) throw new ArgumentException("missing key " + key);
                    members.Add(new KeyValuePair<string, JsonValue>(key, value));
                }
                return JsonValue.MakeObject(members);
            }
            int index = (int)seg;
            if (node.Kind != JsonKind.Array) throw new ArgumentException("not an array at index " + index);
            var items = new List<JsonValue>(node.Items);
            if (index == items.Count && last && !remove)
            {
                items.Add(value);
            }
            else
            {
                if (index < 0 || index >= items.Count) throw new ArgumentException("index out of range " + index);
                if (last && remove) items.RemoveAt(index);
                else items[index] = last ? value : Edit(items[index], segs, i + 1, value, remove);
            }
            return JsonValue.MakeArray(items);
        }

        private static List<object> Segments(string path)
        {
            var segs = new List<object>();
            int p = 0;
            while (p < path.Length)
            {
                if (path[p] == '.')
                {
                    p++;
                    continue;
                }
                if (path[p] == '[')
                {
                    int end = path.IndexOf(']', p);
                    segs.Add(int.Parse(path.Substring(p + 1, end - p - 1), CultureInfo.InvariantCulture));
                    p = end + 1;
                    continue;
                }
                int stop = p;
                while (stop < path.Length && path[stop] != '.' && path[stop] != '[') stop++;
                segs.Add(path.Substring(p, stop - p));
                p = stop;
            }
            return segs;
        }
    }
}
