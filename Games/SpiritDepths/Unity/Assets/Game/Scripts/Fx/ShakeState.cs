using System.Collections.Generic;
using UnityEngine;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>
    /// P-11 screen shake (IC-21b, 060) — pure model, the camera adds <see cref="Offset"/> (ap). Every active shake (M ap, T s, age t)
    /// gives m = floor(M × scale × (1 − t / T) + 0.5); the largest m wins. Every 1/30 s (and on the frame a shake starts) the offset
    /// is drawn again: x, y each a whole number in [−m, m] (<see cref="FxRandom"/>). A shake added this frame is not aged by this
    /// frame's <see cref="Tick"/> (the playback raised it after the frame's time had passed).
    /// </summary>
    public sealed class ShakeState
    {
        public const float RedrawSeconds = 1f / 30f;

        private readonly List<Entry> _active = new List<Entry>();
        private float _sinceDraw;
        private bool _redraw;

        /// <summary>The camera offset in whole ap now.</summary>
        public Vector2Int Offset { get; private set; }

        /// <summary>The largest m of the last <see cref="Tick"/> (tests).</summary>
        public int Magnitude { get; private set; }

        /// <summary>Shakes started (tests).</summary>
        public int Started { get; private set; }

        public bool Active => _active.Count > 0;

        /// <summary>Starts a shake (several overlap: the largest m counts). M or T ≤ 0 → ignored.</summary>
        public void Add(float magnitudeAp, float seconds)
        {
            if (!(magnitudeAp > 0f) || !(seconds > 0f)) return;
            _active.Add(new Entry { M = magnitudeAp, T = seconds, Fresh = true });
            _redraw = true;
            Started++;
        }

        /// <summary>Frame step 6. <paramref name="scale"/> = <see cref="FxSettings.ShakeScale"/> (0 → no offset at all).</summary>
        public void Tick(float dt, FxRandom random, float scale)
        {
            if (dt < 0f || float.IsNaN(dt)) dt = 0f;
            int m = 0;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Entry e = _active[i];
                if (e.Fresh) e.Fresh = false;
                else e.Age += dt;
                if (e.Age >= e.T - 1e-5f)
                {
                    _active.RemoveAt(i);
                    continue;
                }
                m = Mathf.Max(m, Mathf.FloorToInt(e.M * scale * (1f - e.Age / e.T) + 0.5f));
            }
            Magnitude = m;
            if (m <= 0)
            {
                Offset = Vector2Int.zero;
                _sinceDraw = 0f;
                _redraw = false;
                return;
            }
            _sinceDraw += dt;
            if (_redraw || _sinceDraw >= RedrawSeconds - 1e-5f || Mathf.Abs(Offset.x) > m || Mathf.Abs(Offset.y) > m)
            {
                _redraw = false;
                _sinceDraw = 0f;
                Offset = random != null ? new Vector2Int(random.Below(2 * m + 1) - m, random.Below(2 * m + 1) - m) : Vector2Int.zero;
            }
        }

        /// <summary>Floor / screen change.</summary>
        public void Clear()
        {
            _active.Clear();
            Offset = Vector2Int.zero;
            Magnitude = 0;
        }

        private sealed class Entry
        {
            public float M, T, Age;
            public bool Fresh;
        }
    }
}
