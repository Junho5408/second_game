using System;
using System.Text;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>
    /// An immutable set of <see cref="GameKey"/>s (IC-21d): up to 128 keys in two 64-bit words, bit i = (GameKey)i.
    /// <c>default</c> is the empty set. <see cref="GameKey.None"/> is never a member.
    /// </summary>
    public readonly struct KeySet : IEquatable<KeySet>
    {
        public const int Capacity = 128;

        private readonly ulong _lo, _hi;

        private KeySet(ulong lo, ulong hi)
        {
            _lo = lo;
            _hi = hi;
        }

        public static KeySet Empty => default;

        public bool IsEmpty => _lo == 0UL && _hi == 0UL;

        /// <summary>Number of keys in the set.</summary>
        public int Count => Bits(_lo) + Bits(_hi);

        public bool Has(GameKey k)
        {
            int i = (int)k;
            if (k == GameKey.None || i < 0 || i >= Capacity) return false;
            return i < 64 ? (_lo & (1UL << i)) != 0 : (_hi & (1UL << (i - 64))) != 0;
        }

        /// <summary>The set plus <paramref name="k"/>. <see cref="GameKey.None"/> or a value outside 1..127 → ArgumentException.</summary>
        public KeySet With(GameKey k)
        {
            int i = (int)k;
            if (k == GameKey.None || i < 0 || i >= Capacity) throw new ArgumentException("not a key: " + k, nameof(k));
            return i < 64 ? new KeySet(_lo | (1UL << i), _hi) : new KeySet(_lo, _hi | (1UL << (i - 64)));
        }

        public KeySet Without(GameKey k)
        {
            int i = (int)k;
            if (k == GameKey.None || i < 0 || i >= Capacity) return this;
            return i < 64 ? new KeySet(_lo & ~(1UL << i), _hi) : new KeySet(_lo, _hi & ~(1UL << (i - 64)));
        }

        public KeySet Union(KeySet o) => new KeySet(_lo | o._lo, _hi | o._hi);

        public KeySet Except(KeySet o) => new KeySet(_lo & ~o._lo, _hi & ~o._hi);

        public static KeySet Of(params GameKey[] keys)
        {
            KeySet s = default;
            if (keys == null) return s;
            for (int i = 0; i < keys.Length; i++) s = s.With(keys[i]);
            return s;
        }

        public bool Equals(KeySet other) => _lo == other._lo && _hi == other._hi;

        public override bool Equals(object obj) => obj is KeySet o && Equals(o);

        public override int GetHashCode() => (_lo.GetHashCode() * 397) ^ _hi.GetHashCode();

        public static bool operator ==(KeySet a, KeySet b) => a.Equals(b);

        public static bool operator !=(KeySet a, KeySet b) => !a.Equals(b);

        public override string ToString()
        {
            var sb = new StringBuilder("{");
            for (int i = 1; i < Capacity; i++)
            {
                if (!Has((GameKey)i)) continue;
                if (sb.Length > 1) sb.Append(' ');
                sb.Append((GameKey)i);
            }
            return sb.Append('}').ToString();
        }

        private static int Bits(ulong v)
        {
            int n = 0;
            while (v != 0UL)
            {
                v &= v - 1UL;
                n++;
            }
            return n;
        }
    }
}
