namespace SpiritDepths.Runtime.Fx
{
    /// <summary>
    /// One eased value over time (IC-21b): <see cref="Value"/> goes from <c>from</c> to <c>to</c> in <c>seconds</c> after
    /// <c>delay</c> seconds, along an <see cref="EaseKind"/> curve. Time comes only from <see cref="Tick"/> (presentation seconds).
    /// seconds ≤ 0 → done at once (after the delay).
    /// </summary>
    public sealed class Tween
    {
        private readonly float _from, _to, _seconds, _delay;
        private readonly EaseKind _ease;

        public Tween(float from, float to, float seconds, EaseKind ease, float delay = 0f)
        {
            _from = from;
            _to = to;
            _seconds = seconds > 0f ? seconds : 0f;
            _ease = ease;
            _delay = delay > 0f ? delay : 0f;
            Value = from;
            if (_seconds <= 0f && _delay <= 0f) Finish();
        }

        public float Value { get; private set; }

        public bool Done { get; private set; }

        /// <summary>Seconds ticked so far (delay included, capped at delay + seconds).</summary>
        public float Elapsed { get; private set; }

        public void Tick(float dt)
        {
            if (Done || dt <= 0f) return;
            Elapsed += dt;
            float end = _delay + _seconds;
            if (Elapsed + 1e-6f >= end)
            {
                Finish();
                return;
            }
            float t = Elapsed <= _delay ? 0f : (Elapsed - _delay) / _seconds;
            Value = _from + (_to - _from) * Ease.Apply(_ease, t);
        }

        /// <summary>Jumps to the end value.</summary>
        public void Finish()
        {
            Elapsed = _delay + _seconds;
            Value = _to;
            Done = true;
        }
    }
}
