using System;
using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Json;

namespace SpiritDepths.Core.Save
{
    /// <summary>
    /// Shape checks for the save/profile decoders (IC-14b, review 021 W-02): every accessor checks the key, the JSON kind and
    /// the range itself and throws <see cref="FormatException"/> with the JSON path — never NullReferenceException or
    /// OverflowException. "Required" = the key must be present; "OrNull" accessors accept a JSON null (DS-20 nullable
    /// values) but still require the key.
    /// </summary>
    internal static class SaveJson
    {
        internal static FormatException Bad(JsonValue at, string key, string what) =>
            new FormatException(PathOf(at, key) + ": " + what);

        internal static string PathOf(JsonValue at, string key)
        {
            string p = at == null ? "" : at.Path;
            if (key == null) return p.Length == 0 ? "(root)" : p;
            return p.Length == 0 ? key : p + "." + key;
        }

        /// <summary>The member <paramref name="key"/> of the object <paramref name="obj"/> (JSON null allowed).</summary>
        internal static JsonValue Member(JsonValue obj, string key)
        {
            if (obj == null || obj.Kind != JsonKind.Object) throw Bad(obj, null, "expected an object");
            JsonValue v = obj[key];
            if (v == null) throw Bad(obj, key, "missing key");
            return v;
        }

        internal static bool IsNull(JsonValue v) => v.Kind == JsonKind.Null;

        internal static JsonValue Obj(JsonValue obj, string key) => ExpectObject(Member(obj, key), obj, key);

        /// <summary>null when the value is JSON null.</summary>
        internal static JsonValue ObjOrNull(JsonValue obj, string key)
        {
            JsonValue v = Member(obj, key);
            return IsNull(v) ? null : ExpectObject(v, obj, key);
        }

        internal static JsonValue ExpectObject(JsonValue v, JsonValue parent, string key)
        {
            if (v == null || v.Kind != JsonKind.Object) throw Bad(parent, key, "expected an object");
            return v;
        }

        internal static IReadOnlyList<JsonValue> Arr(JsonValue obj, string key) => AsArray(Member(obj, key), obj, key);

        internal static IReadOnlyList<JsonValue> AsArray(JsonValue v, JsonValue parent, string key)
        {
            if (v == null || v.Kind != JsonKind.Array) throw Bad(parent, key, "expected an array");
            return v.Items;
        }

        /// <summary>An array of exactly <paramref name="count"/> items.</summary>
        internal static IReadOnlyList<JsonValue> Tuple(JsonValue v, JsonValue parent, string key, int count)
        {
            IReadOnlyList<JsonValue> items = AsArray(v, parent, key);
            if (items.Count != count) throw Bad(parent, key, "expected " + count + " items, found " + items.Count);
            return items;
        }

        internal static int Int(JsonValue obj, string key) => AsInt(Member(obj, key), obj, key);

        internal static int? IntOrNull(JsonValue obj, string key)
        {
            JsonValue v = Member(obj, key);
            return IsNull(v) ? (int?)null : AsInt(v, obj, key);
        }

        internal static int AsInt(JsonValue v, JsonValue parent, string key)
        {
            long n = AsLong(v, parent, key);
            if (n < int.MinValue || n > int.MaxValue) throw Bad(parent, key, "integer out of range");
            return (int)n;
        }

        internal static int? AsIntOrNull(JsonValue v, JsonValue parent, string key) =>
            v != null && IsNull(v) ? (int?)null : AsInt(v, parent, key);

        internal static long AsLong(JsonValue v, JsonValue parent, string key)
        {
            if (v == null || v.Kind != JsonKind.Number) throw Bad(parent, key, "expected an integer");
            string t = v.NumberText;
            if (t.IndexOf('.') >= 0 || t.IndexOf('e') >= 0 || t.IndexOf('E') >= 0) throw Bad(parent, key, "not an integer: " + t);
            if (!long.TryParse(t, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long n))
                throw Bad(parent, key, "integer out of range: " + t);
            return n;
        }

        /// <summary>An integer ≥ <paramref name="min"/>.</summary>
        internal static int IntAtLeast(JsonValue obj, string key, int min)
        {
            int n = Int(obj, key);
            if (n < min) throw Bad(obj, key, "must be >= " + min + " (was " + n + ")");
            return n;
        }

        /// <summary>An integer in <paramref name="min"/>..<paramref name="max"/> (both inclusive).</summary>
        internal static int IntIn(JsonValue obj, string key, int min, int max) => InRange(Int(obj, key), min, max, obj, key);

        /// <summary><paramref name="n"/> itself when it lies in <paramref name="min"/>..<paramref name="max"/>; otherwise
        /// <see cref="FormatException"/> at <paramref name="at"/>.<paramref name="key"/>.</summary>
        internal static int InRange(int n, int min, int max, JsonValue at, string key)
        {
            if (n < min || n > max) throw Bad(at, key, "must be " + min + ".." + max + " (was " + n + ")");
            return n;
        }

        internal static bool Bool(JsonValue obj, string key)
        {
            JsonValue v = Member(obj, key);
            if (v.Kind != JsonKind.Bool) throw Bad(obj, key, "expected true/false");
            return v.AsBool;
        }

        internal static string Str(JsonValue obj, string key) => AsStr(Member(obj, key), obj, key);

        internal static string StrOrNull(JsonValue obj, string key)
        {
            JsonValue v = Member(obj, key);
            return IsNull(v) ? null : AsStr(v, obj, key);
        }

        internal static string AsStr(JsonValue v, JsonValue parent, string key)
        {
            if (v == null || v.Kind != JsonKind.String) throw Bad(parent, key, "expected a string");
            return v.AsString;
        }

        internal static string AsStrOrNull(JsonValue v, JsonValue parent, string key) =>
            v != null && IsNull(v) ? null : AsStr(v, parent, key);

        /// <summary>The enum value whose lower-case name is the string (DS-20 enum spelling); anything else → FormatException.</summary>
        internal static T EnumOf<T>(JsonValue obj, string key) where T : struct => ParseEnum<T>(Str(obj, key), obj, key);

        internal static T ParseEnum<T>(string s, JsonValue parent, string key) where T : struct
        {
            foreach (T value in (T[])System.Enum.GetValues(typeof(T)))
            {
                if (string.Equals(value.ToString().ToLowerInvariant(), s, StringComparison.Ordinal)) return value;
            }
            throw Bad(parent, key, "unknown " + typeof(T).Name + " '" + s + "'");
        }

        /// <summary>Exactly 16 lower-case hex digits (DS-20 progress).</summary>
        internal static ulong Hex16(JsonValue obj, string key)
        {
            string s = Str(obj, key);
            if (s.Length != 16) throw Bad(obj, key, "expected 16 hex digits");
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) throw Bad(obj, key, "not a lower-case hex digit: '" + c + "'");
            }
            return ulong.Parse(s, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
        }
    }
}
