namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// DS-34 "echo" of a sound or a track (IC-20c): <see cref="Taps"/> repeats, tap k after k × <see cref="Delay"/> seconds at
    /// <see cref="Feedback"/>^k of the dry signal. Immutable.
    /// </summary>
    public sealed class EchoSpec
    {
        public const double MinDelay = 0.04, MaxDelay = 0.20, MaxFeedback = 0.6;
        public const int MinTaps = 1, MaxTaps = 3;

        internal EchoSpec(double delay, int taps, double feedback)
        {
            Delay = delay;
            Taps = taps;
            Feedback = feedback;
        }

        /// <summary>Seconds between taps (0.04..0.20).</summary>
        public double Delay { get; }

        /// <summary>1..3.</summary>
        public int Taps { get; }

        /// <summary>0..0.6.</summary>
        public double Feedback { get; }

        /// <summary>Delay × Taps: the tail the echo adds after the dry sound.</summary>
        public double Tail => Delay * Taps;
    }
}
