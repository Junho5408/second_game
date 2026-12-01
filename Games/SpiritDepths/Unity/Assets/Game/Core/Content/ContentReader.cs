using System;
using System.Collections.Generic;
using SpiritDepths.Core.Json;

namespace SpiritDepths.Core.Content
{
    /// <summary>
    /// Shape checks for one content file (DS-0): object kinds, required and unknown keys, value kinds.
    /// Every problem becomes a <see cref="ContentError"/>; reading continues with a default value so that the
    /// loader can still build a (partial) <see cref="ContentDb"/> and report as many errors as possible.
    /// </summary>
    internal sealed class ContentReader
    {
        private readonly List<ContentError> _errors;

        internal ContentReader(string fileName, List<ContentError> errors)
        {
            File = fileName + ".json";
            _errors = errors;
        }

        internal string File { get; }

        internal void Error(string path, string message)
        {
            _errors.Add(new ContentError(File, path, message));
        }

        internal static string Join(string parent, string key) => string.IsNullOrEmpty(parent) ? key : parent + "." + key;

        /// <summary>
        /// True when <paramref name="v"/> is an object. Reports missing <paramref name="required"/> keys and keys that are in
        /// neither list (unknown keys are errors, DS-0).
        /// </summary>
        internal bool Obj(JsonValue v, string path, string[] required, string[] optional = null)
        {
            if (v == null) return false;
            if (v.Kind != JsonKind.Object)
            {
                Error(path, "expected an object");
                return false;
            }
            foreach (KeyValuePair<string, JsonValue> m in v.Members)
            {
                if (Array.IndexOf(required, m.Key) < 0 && (optional == null || Array.IndexOf(optional, m.Key) < 0))
                    Error(Join(path, m.Key), "unknown key \"" + m.Key + "\"");
            }
            for (int i = 0; i < required.Length; i++)
            {
                if (!v.Has(required[i])) Error(Join(path, required[i]), "missing key \"" + required[i] + "\"");
            }
            return true;
        }

        internal static JsonValue Member(JsonValue obj, string key) =>
            obj != null && obj.Kind == JsonKind.Object ? obj[key] : null;

        internal int Int(JsonValue obj, string path, string key)
        {
            JsonValue v = Member(obj, key);
            return v == null ? 0 : IntValue(v, Join(path, key));
        }

        internal int IntValue(JsonValue v, string path)
        {
            if (v.Kind != JsonKind.Number)
            {
                Error(path, "expected an integer");
                return 0;
            }
            try
            {
                return v.AsInt;
            }
            catch (JsonException e)
            {
                Error(path, StripPath(e));
                return 0;
            }
        }

        /// <summary>Integer or null.</summary>
        internal int? NullableInt(JsonValue obj, string path, string key)
        {
            JsonValue v = Member(obj, key);
            if (v == null || v.Kind == JsonKind.Null) return null;
            return IntValue(v, Join(path, key));
        }

        /// <summary>Growth rate in tenths (one decimal at most, AD-15).</summary>
        internal int Tenths(JsonValue obj, string path, string key)
        {
            JsonValue v = Member(obj, key);
            if (v == null) return 0;
            string p = Join(path, key);
            if (v.Kind != JsonKind.Number)
            {
                Error(p, "expected a number");
                return 0;
            }
            try
            {
                return v.AsTenths;
            }
            catch (JsonException e)
            {
                Error(p, StripPath(e));
                return 0;
            }
        }

        internal bool Bool(JsonValue obj, string path, string key)
        {
            JsonValue v = Member(obj, key);
            if (v == null) return false;
            if (v.Kind != JsonKind.Bool)
            {
                Error(Join(path, key), "expected true or false");
                return false;
            }
            return v.AsBool;
        }

        /// <summary>String (null is an error).</summary>
        internal string Str(JsonValue obj, string path, string key)
        {
            JsonValue v = Member(obj, key);
            return v == null ? null : StrValue(v, Join(path, key));
        }

        internal string StrValue(JsonValue v, string path)
        {
            if (v.Kind != JsonKind.String)
            {
                Error(path, "expected a string");
                return null;
            }
            return v.AsString;
        }

        /// <summary>String or null.</summary>
        internal string NullableStr(JsonValue obj, string path, string key)
        {
            JsonValue v = Member(obj, key);
            if (v == null || v.Kind == JsonKind.Null) return null;
            return StrValue(v, Join(path, key));
        }

        /// <summary>Array items (empty when missing or not an array — the latter is reported).</summary>
        internal IReadOnlyList<JsonValue> Arr(JsonValue obj, string path, string key)
        {
            JsonValue v = Member(obj, key);
            if (v == null) return Empty;
            if (v.Kind != JsonKind.Array)
            {
                Error(Join(path, key), "expected an array");
                return Empty;
            }
            return v.Items;
        }

        internal T EnumValue<T>(JsonValue obj, string path, string key, IReadOnlyList<string> names, IReadOnlyList<T> values)
        {
            JsonValue v = Member(obj, key);
            if (v == null) return values[0];
            string p = Join(path, key);
            string s = StrValue(v, p);
            if (s == null) return values[0];
            int i = ContentLists.IndexOf(names, s);
            if (i < 0)
            {
                Error(p, "unknown value \"" + s + "\" (expected " + string.Join(" | ", names) + ")");
                return values[0];
            }
            return values[i];
        }

        /// <summary>Object of integers (params, values).</summary>
        internal IReadOnlyDictionary<string, int> IntMap(JsonValue obj, string path, string key)
        {
            var list = new List<KeyValuePair<string, int>>();
            JsonValue v = Member(obj, key);
            string p = Join(path, key);
            if (v != null && v.Kind != JsonKind.Object)
            {
                Error(p, "expected an object");
            }
            else if (v != null)
            {
                foreach (KeyValuePair<string, JsonValue> m in v.Members)
                {
                    list.Add(new KeyValuePair<string, int>(m.Key, IntValue(m.Value, Join(p, m.Key))));
                }
            }
            return ContentLists.Of(list);
        }

        internal List<int> IntList(JsonValue obj, string path, string key)
        {
            var list = new List<int>();
            IReadOnlyList<JsonValue> items = Arr(obj, path, key);
            for (int i = 0; i < items.Count; i++) list.Add(IntValue(items[i], items[i].Path));
            return list;
        }

        internal List<string> StrList(JsonValue obj, string path, string key)
        {
            var list = new List<string>();
            IReadOnlyList<JsonValue> items = Arr(obj, path, key);
            for (int i = 0; i < items.Count; i++) list.Add(StrValue(items[i], items[i].Path));
            return list;
        }

        private static readonly IReadOnlyList<JsonValue> Empty = Array.AsReadOnly(new JsonValue[0]);

        private static string StripPath(JsonException e)
        {
            // JsonException messages are "<path>: <message>"; the path is already part of the ContentError.
            string m = e.Message;
            string prefix = (string.IsNullOrEmpty(e.JsonPath) ? "(root)" : e.JsonPath) + ": ";
            return m.StartsWith(prefix, StringComparison.Ordinal) ? m.Substring(prefix.Length) : m;
        }
    }
}
