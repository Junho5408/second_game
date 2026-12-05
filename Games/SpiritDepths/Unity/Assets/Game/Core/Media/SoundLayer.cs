namespace SpiritDepths.Core.Media
{
    /// <summary>One layer of a sound recipe (DS-32). Times are seconds; frequencies Hz (0 for noise). Immutable.</summary>
    public sealed class SoundLayer
    {
        internal SoundLayer(Waveform wave, double freqStart, double freqEnd, double duty, double start, double length,
            double attack, double release, double gain)
        {
            Wave = wave;
            FreqStart = freqStart;
            FreqEnd = freqEnd;
            Duty = duty;
            Start = start;
            Length = length;
            Attack = attack;
            Release = release;
            Gain = gain;
        }

        public Waveform Wave { get; }

        /// <summary>Linear glide from <see cref="FreqStart"/> to <see cref="FreqEnd"/> over the layer; 0 for noise.</summary>
        public double FreqStart { get; }

        public double FreqEnd { get; }

        /// <summary>Square only (default 0.5).</summary>
        public double Duty { get; }

        public double Start { get; }

        public double Length { get; }

        public double Attack { get; }

        public double Release { get; }

        public double Gain { get; }
    }
}
