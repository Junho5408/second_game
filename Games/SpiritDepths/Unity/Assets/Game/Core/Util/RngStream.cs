using System;
using System.Collections.Generic;

namespace SpiritDepths.Core.Util
{
    /// <summary>
    /// One roll stream (R-001). Test forcing (`Roll(...)`, AD-17) replaces only D100/Variance of the Progress stream:
    /// forced values are consumed in order and do not advance the PRNG. Uniform choices (Below/Pick) always use the PRNG.
    /// The forced queue is not saved (DS-20 "저장하지 않는 것").
    /// </summary>
    public sealed class RngStream
    {
        private readonly List<int> _forced = new List<int>();
        private int _forcedNext;

        public RngStream(StreamKind kind, Pcg32 core)
        {
            Kind = kind;
            Core = core ?? throw new ArgumentNullException(nameof(core));
        }

        public StreamKind Kind { get; }

        /// <summary>The generator (state access for saving).</summary>
        public Pcg32 Core { get; }

        /// <summary>Forced value first (must be 1..100, otherwise <see cref="InvalidOperationException"/>), else 1 + Core.NextBelow(100).</summary>
        public int D100()
        {
            if (TakeForced(out int v))
            {
                if (v < 1 || v > 100)
                    throw new InvalidOperationException("forced d100 value " + v + " is outside 1..100");
                return v;
            }
            return 1 + Core.NextBelow(100);
        }

        /// <summary>Damage variance V. Forced value first (must be 90..110), else 90 + Core.NextBelow(21).</summary>
        public int Variance()
        {
            if (TakeForced(out int v))
            {
                if (v < 90 || v > 110)
                    throw new InvalidOperationException("forced variance value " + v + " is outside 90..110");
                return v;
            }
            return 90 + Core.NextBelow(21);
        }

        /// <summary>D100() &lt;= pct. Always consumes a roll, even for pct 100.</summary>
        public bool Chance(int pct) => D100() <= pct;

        /// <summary>Uniform [0, n). Never uses forced values.</summary>
        public int Below(int n) => Core.NextBelow(n);

        /// <summary>list[Below(list.Count)]. Empty list → <see cref="ArgumentException"/>.</summary>
        public T Pick<T>(IReadOnlyList<T> list)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            if (list.Count == 0) throw new ArgumentException("Pick from an empty list", nameof(list));
            return list[Below(list.Count)];
        }

        /// <summary>Appends forced d100/V values (tests). Only the Progress stream accepts them (<see cref="InvalidOperationException"/> otherwise).</summary>
        public void Force(params int[] values)
        {
            if (Kind != StreamKind.Progress)
                throw new InvalidOperationException("forced rolls are only allowed on the Progress stream (was " + Kind + ")");
            if (values == null) throw new ArgumentNullException(nameof(values));
            if (_forcedNext > 0 && _forcedNext == _forced.Count)
            {
                _forced.Clear();
                _forcedNext = 0;
            }
            _forced.AddRange(values);
        }

        public int ForcedRemaining => _forced.Count - _forcedNext;

        public void ClearForced()
        {
            _forced.Clear();
            _forcedNext = 0;
        }

        private bool TakeForced(out int v)
        {
            if (_forcedNext < _forced.Count)
            {
                v = _forced[_forcedNext++];
                return true;
            }
            v = 0;
            return false;
        }
    }
}
