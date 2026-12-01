using System;
using System.Collections;
using System.Collections.Generic;

namespace SpiritDepths.Core.State
{
    /// <summary>Registry used by <see cref="RuleSet"/>: any change after <see cref="Freeze"/> → <see cref="InvalidOperationException"/>.
    /// Enumeration order is unspecified — rules must not depend on it (CODING_CONVENTION §1.5).</summary>
    internal sealed class FreezableDictionary<TKey, TValue> : IDictionary<TKey, TValue>
    {
        private readonly Dictionary<TKey, TValue> _map;
        private readonly string _name;

        internal FreezableDictionary(string name, IEqualityComparer<TKey> comparer)
        {
            _name = name;
            _map = new Dictionary<TKey, TValue>(comparer);
        }

        internal bool Frozen { get; private set; }

        internal void Freeze() => Frozen = true;

        private void Check()
        {
            if (Frozen) throw new InvalidOperationException("RuleSet is frozen: " + _name + " cannot change");
        }

        public TValue this[TKey key]
        {
            get => _map[key];
            set
            {
                Check();
                if (value == null) throw new ArgumentNullException(nameof(value));
                _map[key] = value;
            }
        }

        public ICollection<TKey> Keys => _map.Keys;

        public ICollection<TValue> Values => _map.Values;

        public int Count => _map.Count;

        public bool IsReadOnly => Frozen;

        public void Add(TKey key, TValue value)
        {
            Check();
            if (value == null) throw new ArgumentNullException(nameof(value));
            _map.Add(key, value);
        }

        public void Add(KeyValuePair<TKey, TValue> item) => Add(item.Key, item.Value);

        public void Clear()
        {
            Check();
            _map.Clear();
        }

        public bool Contains(KeyValuePair<TKey, TValue> item) => ((ICollection<KeyValuePair<TKey, TValue>>)_map).Contains(item);

        public bool ContainsKey(TKey key) => _map.ContainsKey(key);

        public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) =>
            ((ICollection<KeyValuePair<TKey, TValue>>)_map).CopyTo(array, arrayIndex);

        public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator() => _map.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => _map.GetEnumerator();

        public bool Remove(TKey key)
        {
            Check();
            return _map.Remove(key);
        }

        public bool Remove(KeyValuePair<TKey, TValue> item)
        {
            Check();
            return ((ICollection<KeyValuePair<TKey, TValue>>)_map).Remove(item);
        }

        public bool TryGetValue(TKey key, out TValue value) => _map.TryGetValue(key, out value);
    }
}
