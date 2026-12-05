using System;
using System.Collections.Generic;
using System.Globalization;
using SpiritDepths.Core.Json;

namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// Strict shape helpers for the media files (DS-0 rules: "version": 1 first, unknown keys are errors, ids
    /// ^[a-z][a-z0-9_]*$). Every failure is a <see cref="MediaException"/> naming the file and the current item id.
    /// </summary>
    internal sealed class MediaReader
    {
        private readonly string _file;

        internal MediaReader(string file)
        {
            _file = file;
        }

        /// <summary>The id of the sprite/sound/track being read (for error messages); null outside one.</summary>
        internal string ItemId { get; set; }

        internal MediaException Error(string path, string detail, int row = -1) =>
            new MediaException(_file, ItemId, row, path, detail);

        internal JsonValue ParseRoot(string text, IReadOnlyList<string> keys)
        {
            if (text == null) throw Error("", "file missing (null)");
            JsonValue root;
            try
            {
                root = JsonReader.Parse(text);
            }
            catch (JsonException e)
            {
                throw Error("", "invalid JSON: " + e.Message);
            }
            Obj(root, "", keys);
            IReadOnlyList<KeyValuePair<string, JsonValue>> m = root.Members;
            if (m.Count == 0 || m[0].Key != "version") throw Error("", "\"version\" must be the first key");
            JsonValue v = m[0].Value;
            if (v.Kind != JsonKind.Number || v.NumberText != "1") throw Error("version", "version must be 1");
            return root;
        }

        /// <summary>Checks that <paramref name="v"/> is an object whose keys are all in <paramref name="allowed"/>.</summary>
        internal void Obj(JsonValue v, string path, IReadOnlyList<string> allowed)
        {
            if (v == null || v.Kind != JsonKind.Object) throw Error(path, "object expected");
            foreach (KeyValuePair<string, JsonValue> kv in v.Members)
            {
                if (!Contains(allowed, kv.Key)) throw Error(Join(path, kv.Key), "unknown key");
            }
        }

        internal JsonValue Required(JsonValue obj, string path, string key)
        {
            JsonValue v = obj[key];
            if (v == null) throw Error(Join(path, key), "required key missing");
            return v;
        }

        internal IReadOnlyList<JsonValue> Arr(JsonValue obj, string path, string key)
        {
            JsonValue v = Required(obj, path, key);
            if (v.Kind != JsonKind.Array) throw Error(Join(path, key), "array expected");
            return v.Items;
        }

        internal string Id(JsonValue obj, string path)
        {
            JsonValue v = Required(obj, path, "id");
            if (v.Kind != JsonKind.String) throw Error(Join(path, "id"), "string expected");
            string id = v.AsString;
            if (!IsId(id)) throw Error(Join(path, "id"), "id must match ^[a-z][a-z0-9_]*$: \"" + id + "\"");
            return id;
        }

        internal string Str(JsonValue obj, string path, string key)
        {
            JsonValue v = Required(obj, path, key);
            if (v.Kind != JsonKind.String) throw Error(Join(path, key), "string expected");
            return v.AsString;
        }

        internal int Int(JsonValue obj, string path, string key, int min, int max)
        {
            JsonValue v = Required(obj, path, key);
            int n;
            try
            {
                if (v.Kind != JsonKind.Number) throw Error(Join(path, key), "integer expected");
                n = v.AsInt;
            }
            catch (JsonException)
            {
                throw Error(Join(path, key), "integer expected");
            }
            if (n < min || n > max) throw Error(Join(path, key), "must be " + min + ".." + max + ": " + n);
            return n;
        }

        internal double Number(JsonValue v, string path, double min, double max)
        {
            if (v == null || v.Kind != JsonKind.Number) throw Error(path, "number expected");
            double d;
            try
            {
                d = v.AsDouble;
            }
            catch (JsonException e)
            {
                throw Error(path, e.Message);
            }
            if (d < min || d > max)
                throw Error(path, "must be " + min.ToString(CultureInfo.InvariantCulture) + ".." + max.ToString(CultureInfo.InvariantCulture) + ": " + v.NumberText);
            return d;
        }

        internal double Number(JsonValue obj, string path, string key, double min, double max) =>
            Number(Required(obj, path, key), Join(path, key), min, max);

        private static bool Contains(IReadOnlyList<string> list, string key)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], key, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        internal static string Join(string path, string key) => string.IsNullOrEmpty(path) ? key : path + "." + key;

        internal static string Index(string path, string key, int i) =>
            Join(path, key) + "[" + i.ToString(CultureInfo.InvariantCulture) + "]";

        internal static bool IsId(string s)
        {
            if (string.IsNullOrEmpty(s) || s[0] < 'a' || s[0] > 'z') return false;
            for (int i = 1; i < s.Length; i++)
            {
                char c = s[i];
                if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')) return false;
            }
            return true;
        }
    }
}
