using System;
using System.Collections;
using System.Collections.Generic;

namespace SpiritDepths.Core.State
{
    /// <summary>List used by <see cref="RuleSet"/>: any change after <see cref="Freeze"/> → <see cref="InvalidOperationException"/>.</summary>
    internal sealed class FreezableList<T> : IList<T>
    {
        private readonly List<T> _items = new List<T>();
        private readonly string _name;

        internal FreezableList(string name)
        {
            _name = name;
        }

        internal bool Frozen { get; private set; }

        /// <summary>Stable sort by <paramref name="orderOf"/>, then lock.</summary>
        internal void Freeze(Func<T, int> orderOf)
        {
            if (orderOf != null)
            {
                // Stable: List.Sort is not, so sort with the original index as the secondary key.
                var keyed = new List<KeyValuePair<int, T>>(_items.Count);
                for (int i = 0; i < _items.Count; i++) keyed.Add(new KeyValuePair<int, T>(i, _items[i]));
                keyed.Sort((a, b) =>
                {
                    int c = orderOf(a.Value).CompareTo(orderOf(b.Value));
                    return c != 0 ? c : a.Key.CompareTo(b.Key);
                });
                for (int i = 0; i < keyed.Count; i++) _items[i] = keyed[i].Value;
            }
            Frozen = true;
        }

        private void Check()
        {
            if (Frozen) throw new InvalidOperationException("RuleSet is frozen: " + _name + " cannot change");
        }

        public T this[int index]
        {
            get => _items[index];
            set
            {
                Check();
                if (value == null) throw new ArgumentNullException(nameof(value));
                _items[index] = value;
            }
        }

        public int Count => _items.Count;

        public bool IsReadOnly => Frozen;

        public void Add(T item)
        {
            Check();
            if (item == null) throw new ArgumentNullException(nameof(item));
            _items.Add(item);
        }

        public void Clear()
        {
            Check();
            _items.Clear();
        }

        public bool Contains(T item) => _items.Contains(item);

        public void CopyTo(T[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

        public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();

        public int IndexOf(T item) => _items.IndexOf(item);

        public void Insert(int index, T item)
        {
            Check();
            if (item == null) throw new ArgumentNullException(nameof(item));
            _items.Insert(index, item);
        }

        public bool Remove(T item)
        {
            Check();
            return _items.Remove(item);
        }

        public void RemoveAt(int index)
        {
            Check();
            _items.RemoveAt(index);
        }
    }
}
