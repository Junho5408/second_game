using System;
using System.Collections.Generic;

namespace SpiritDepths.Core.Json
{
    /// <summary>Builds a canonical JSON object in insertion order (saves, profile). Duplicate key → <see cref="ArgumentException"/>.</summary>
    public sealed class JsonObjectBuilder
    {
        private readonly List<KeyValuePair<string, JsonValue>> _members = new List<KeyValuePair<string, JsonValue>>();
        private readonly HashSet<string> _keys = new HashSet<string>(StringComparer.Ordinal);

        public JsonObjectBuilder Add(string key, long v) => AddValue(key, JsonValue.MakeNumber(v));

        public JsonObjectBuilder Add(string key, bool v) => AddValue(key, JsonValue.MakeBool(v));

        /// <summary>null → JSON null.</summary>
        public JsonObjectBuilder Add(string key, string v) => AddValue(key, v == null ? JsonValue.MakeNull() : JsonValue.MakeString(v));

        /// <summary>null → JSON null.</summary>
        public JsonObjectBuilder Add(string key, JsonValue v) => AddValue(key, v ?? JsonValue.MakeNull());

        public JsonValue Build() => JsonValue.MakeObject(_members);

        private JsonObjectBuilder AddValue(string key, JsonValue v)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (!_keys.Add(key)) throw new ArgumentException("duplicate key: " + key, nameof(key));
            _members.Add(new KeyValuePair<string, JsonValue>(key, v));
            return this;
        }
    }
}
