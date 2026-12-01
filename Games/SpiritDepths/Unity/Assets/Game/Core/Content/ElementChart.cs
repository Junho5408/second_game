using System;
using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>
    /// Element multipliers (R-007): ring[i] is strong (×Strong) against ring[(i+1) % n], weak (×Weak) against
    /// ring[(i−1) % n], Normal otherwise. A plain attack is always Normal.
    /// </summary>
    public sealed class ElementChart
    {
        private readonly Dictionary<string, int> _index = new Dictionary<string, int>(StringComparer.Ordinal);

        public ElementChart(IEnumerable<string> ring, int strong, int normal, int weak)
        {
            Ring = ContentLists.Of(ring);
            for (int i = 0; i < Ring.Count; i++)
            {
                if (Ring[i] != null && !_index.ContainsKey(Ring[i])) _index.Add(Ring[i], i);
            }
            Strong = strong;
            Normal = normal;
            Weak = weak;
        }

        /// <summary>water, fire, ice, earth, electric (elements.json ring order).</summary>
        public IReadOnlyList<string> Ring { get; }

        public int Strong { get; }
        public int Normal { get; }
        public int Weak { get; }

        /// <summary>
        /// 150 / 100 / 67 (the data values). Plain attack (or plain defender) → Normal.
        /// An element that is neither in the ring nor plain → <see cref="ArgumentException"/>.
        /// </summary>
        public int Multiplier(string attackElement, string defendElement)
        {
            // Validate both arguments first (ring or plain), then apply the plain rule (review L-03).
            bool attackPlain = attackElement == ElementDef.PlainId;
            bool defendPlain = defendElement == ElementDef.PlainId;
            int a = -1, d = -1;
            if (!attackPlain && (attackElement == null || !_index.TryGetValue(attackElement, out a)))
                throw new ArgumentException("unknown attack element: " + attackElement, nameof(attackElement));
            if (!defendPlain && (defendElement == null || !_index.TryGetValue(defendElement, out d)))
                throw new ArgumentException("unknown defend element: " + defendElement, nameof(defendElement));
            if (attackPlain || defendPlain) return Normal;
            int n = Ring.Count;
            if (d == (a + 1) % n) return Strong;
            if (a == (d + 1) % n) return Weak;
            return Normal;
        }
    }
}
