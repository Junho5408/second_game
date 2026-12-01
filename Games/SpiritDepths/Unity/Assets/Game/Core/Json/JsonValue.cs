using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpiritDepths.Core.Json
{
    /// <summary>
    /// Immutable JSON value. Object members keep the source order. Values produced by <see cref="JsonReader"/> carry
    /// their <see cref="Path"/> ("species[3].growth.hp") for error messages; values built with the Make* factories have Path "".
    /// Factory names carry "Make" because members called Array/String/Object would hide System types (CS0119, AD-20).
    /// </summary>
    public sealed class JsonValue
    {
        private static readonly IReadOnlyList<JsonValue> NoItems = Array.AsReadOnly(new JsonValue[0]);
        private static readonly IReadOnlyList<KeyValuePair<string, JsonValue>> NoMembers =
            Array.AsReadOnly(new KeyValuePair<string, JsonValue>[0]);

        private readonly bool _bool;
        private readonly string _text; // string value or number text
        private readonly IReadOnlyList<JsonValue> _items;
        private readonly IReadOnlyList<KeyValuePair<string, JsonValue>> _members;
        private readonly Dictionary<string, JsonValue> _index;

        private JsonValue(JsonKind kind, bool b, string text, IReadOnlyList<JsonValue> items,
            IReadOnlyList<KeyValuePair<string, JsonValue>> members, Dictionary<string, JsonValue> index, string path)
        {
            Kind = kind;
            _bool = b;
            _text = text;
            _items = items ?? NoItems;
            _members = members ?? NoMembers;
            _index = index;
            Path = path ?? "";
        }

        public JsonKind Kind { get; }

        /// <summary>Path of this value in the parsed document ("" for the root and for factory-made values).</summary>
        public string Path { get; }

        public bool AsBool
        {
            get
            {
                Expect(JsonKind.Bool);
                return _bool;
            }
        }

        public string AsString
        {
            get
            {
                Expect(JsonKind.String);
                return _text;
            }
        }

        /// <summary>The number exactly as written ("4.5", "-3").</summary>
        public string NumberText
        {
            get
            {
                Expect(JsonKind.Number);
                return _text;
            }
        }

        /// <summary>Integer value. Fraction, exponent or out of range → <see cref="JsonException"/>.</summary>
        public long AsLong
        {
            get
            {
                string t = NumberText;
                if (t.IndexOf('.') >= 0 || t.IndexOf('e') >= 0 || t.IndexOf('E') >= 0)
                    throw new JsonException("not an integer: " + t, Path);
                if (!long.TryParse(t, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long v))
                    throw new JsonException("integer out of range: " + t, Path);
                return v;
            }
        }

        /// <summary>Integer value within int range, else <see cref="JsonException"/>.</summary>
        public int AsInt
        {
            get
            {
                long v = AsLong;
                if (v < int.MinValue || v > int.MaxValue)
                    throw new JsonException("integer out of int range: " + NumberText, Path);
                return (int)v;
            }
        }

        /// <summary>Tenths (growth rates only, AD-15): "4.5" → 45, "4" → 40, "-0.5" → −5. Two or more decimals or an exponent → <see cref="JsonException"/>.</summary>
        public int AsTenths
        {
            get
            {
                string t = NumberText;
                if (t.IndexOf('e') >= 0 || t.IndexOf('E') >= 0)
                    throw new JsonException("exponent not allowed for a tenths value: " + t, Path);
                int dot = t.IndexOf('.');
                string whole = dot < 0 ? t : t.Substring(0, dot);
                string frac = dot < 0 ? "" : t.Substring(dot + 1);
                if (frac.Length > 1)
                    throw new JsonException("more than one decimal digit: " + t, Path);
                bool negative = whole.StartsWith("-", StringComparison.Ordinal);
                if (!long.TryParse(negative ? whole.Substring(1) : whole, NumberStyles.None, CultureInfo.InvariantCulture, out long w))
                    throw new JsonException("number out of range: " + t, Path);
                // Reject before multiplying: w * 10 could overflow long and wrap (review L-02).
                if (w > int.MaxValue / 10 + 1)
                    throw new JsonException("number out of range: " + t, Path);
                long tenths = w * 10 + (frac.Length == 1 ? frac[0] - '0' : 0);
                if (negative) tenths = -tenths;
                if (tenths < int.MinValue || tenths > int.MaxValue)
                    throw new JsonException("number out of range: " + t, Path);
                return (int)tenths;
            }
        }

        /// <summary>
        /// double.Parse(NumberText, NumberStyles.Float, InvariantCulture). NaN, Infinity and out-of-range → <see cref="JsonException"/>.
        /// For Media (DS-30~32) and test display only — never for rule values (AD-15).
        /// </summary>
        public double AsDouble
        {
            get
            {
                string t = NumberText;
                double d;
                try
                {
                    d = double.Parse(t, NumberStyles.Float, CultureInfo.InvariantCulture);
                }
                catch (OverflowException)
                {
                    throw new JsonException("number out of double range: " + t, Path);
                }
                catch (FormatException)
                {
                    throw new JsonException("not a number: " + t, Path);
                }
                if (double.IsNaN(d) || double.IsInfinity(d))
                    throw new JsonException("number out of double range: " + t, Path);
                return d;
            }
        }

        public IReadOnlyList<JsonValue> Items
        {
            get
            {
                Expect(JsonKind.Array);
                return _items;
            }
        }

        /// <summary>Object members in source order.</summary>
        public IReadOnlyList<KeyValuePair<string, JsonValue>> Members
        {
            get
            {
                Expect(JsonKind.Object);
                return _members;
            }
        }

        /// <summary>Member value; null when the key is absent. Not an object → <see cref="JsonException"/>.</summary>
        public JsonValue this[string key]
        {
            get
            {
                Expect(JsonKind.Object);
                if (key == null) throw new ArgumentNullException(nameof(key));
                return _index.TryGetValue(key, out JsonValue v) ? v : null;
            }
        }

        /// <summary>True when the object has the key. Not an object → <see cref="JsonException"/>.</summary>
        public bool Has(string key)
        {
            Expect(JsonKind.Object);
            if (key == null) throw new ArgumentNullException(nameof(key));
            return _index.ContainsKey(key);
        }

        public static JsonValue MakeNull() => new JsonValue(JsonKind.Null, false, null, null, null, null, "");

        public static JsonValue MakeBool(bool b) => new JsonValue(JsonKind.Bool, b, null, null, null, null, "");

        public static JsonValue MakeNumber(long v) =>
            new JsonValue(JsonKind.Number, false, v.ToString(CultureInfo.InvariantCulture), null, null, null, "");

        /// <summary>null → ArgumentNullException (use MakeNull for JSON null).</summary>
        public static JsonValue MakeString(string s)
        {
            if (s == null) throw new ArgumentNullException(nameof(s));
            return new JsonValue(JsonKind.String, false, s, null, null, null, "");
        }

        public static JsonValue MakeArray(IEnumerable<JsonValue> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            var list = new List<JsonValue>();
            foreach (JsonValue v in items)
            {
                if (v == null) throw new ArgumentException("null array item (use MakeNull)", nameof(items));
                list.Add(v);
            }
            return new JsonValue(JsonKind.Array, false, null, Array.AsReadOnly(list.ToArray()), null, null, "");
        }

        /// <summary>Members keep the given order. Duplicate key → <see cref="ArgumentException"/>.</summary>
        public static JsonValue MakeObject(IEnumerable<KeyValuePair<string, JsonValue>> members)
        {
            if (members == null) throw new ArgumentNullException(nameof(members));
            var list = new List<KeyValuePair<string, JsonValue>>();
            var index = new Dictionary<string, JsonValue>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, JsonValue> m in members)
            {
                if (m.Key == null) throw new ArgumentException("null member key", nameof(members));
                if (m.Value == null) throw new ArgumentException("null member value (use MakeNull): " + m.Key, nameof(members));
                if (index.ContainsKey(m.Key)) throw new ArgumentException("duplicate key: " + m.Key, nameof(members));
                index.Add(m.Key, m.Value);
                list.Add(m);
            }
            return new JsonValue(JsonKind.Object, false, null, null, Array.AsReadOnly(list.ToArray()), index, "");
        }

        // ---- reader-only constructors (carry the path) ----

        internal static JsonValue ParsedNull(string path) => new JsonValue(JsonKind.Null, false, null, null, null, null, path);

        internal static JsonValue ParsedBool(bool b, string path) => new JsonValue(JsonKind.Bool, b, null, null, null, null, path);

        internal static JsonValue ParsedString(string s, string path) => new JsonValue(JsonKind.String, false, s, null, null, null, path);

        internal static JsonValue ParsedArray(List<JsonValue> items, string path) =>
            new JsonValue(JsonKind.Array, false, null, Array.AsReadOnly(items.ToArray()), null, null, path);

        internal static JsonValue ParsedObject(List<KeyValuePair<string, JsonValue>> members, Dictionary<string, JsonValue> index, string path) =>
            new JsonValue(JsonKind.Object, false, null, null, Array.AsReadOnly(members.ToArray()), index, path);

        /// <summary>
        /// Number from its JSON text (kept verbatim). The text must match the RFC 8259 number grammar,
        /// otherwise <see cref="ArgumentException"/>. Internal: used by the reader and by tests (AD-21).
        /// </summary>
        internal static JsonValue FromNumberText(string text, string path = "")
        {
            if (!IsNumberText(text)) throw new ArgumentException("not a JSON number: " + text, nameof(text));
            return new JsonValue(JsonKind.Number, false, text, null, null, null, path);
        }

        /// <summary>RFC 8259 number grammar: -?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?</summary>
        internal static bool IsNumberText(string t)
        {
            if (string.IsNullOrEmpty(t)) return false;
            int i = 0;
            if (t[i] == '-') i++;
            if (i >= t.Length) return false;
            if (t[i] == '0') i++;
            else if (t[i] >= '1' && t[i] <= '9')
            {
                while (i < t.Length && t[i] >= '0' && t[i] <= '9') i++;
            }
            else return false;
            if (i < t.Length && t[i] == '.')
            {
                i++;
                int start = i;
                while (i < t.Length && t[i] >= '0' && t[i] <= '9') i++;
                if (i == start) return false;
            }
            if (i < t.Length && (t[i] == 'e' || t[i] == 'E'))
            {
                i++;
                if (i < t.Length && (t[i] == '+' || t[i] == '-')) i++;
                int start = i;
                while (i < t.Length && t[i] >= '0' && t[i] <= '9') i++;
                if (i == start) return false;
            }
            return i == t.Length;
        }

        private void Expect(JsonKind k)
        {
            if (Kind != k)
                throw new JsonException("expected " + KindName(k) + " but found " + KindName(Kind), Path);
        }

        private static string KindName(JsonKind k)
        {
            switch (k)
            {
                case JsonKind.Null: return "null";
                case JsonKind.Bool: return "a boolean";
                case JsonKind.Number: return "a number";
                case JsonKind.String: return "a string";
                case JsonKind.Array: return "an array";
                default: return "an object";
            }
        }
    }
}
