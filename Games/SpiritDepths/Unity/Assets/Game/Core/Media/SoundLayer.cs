namespace SpiritDepths.Core.Media
{
    /// <summary>One layer of a sound recipe (DS-32, DS-34). Times are seconds; frequencies Hz (0 for noise). Immutable.</summary>
    public sealed class SoundLayer
    {
        internal SoundLayer(Waveform wave, double freqStart, double freqEnd, double duty, double start, double length,
            double attack, double release, double gain, double decay = 0, double lowpass = 0)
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
            Decay = decay;
            Lowpass = lowpass;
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

        /// <summary>DS-34 "decay": exponential decay time constant τ seconds (0.01..3.0); 0 = off. From t = attack on (t = seconds
        /// from the layer start) the amplitude is multiplied by e^(−(t − attack)/τ) (IC-20c).</summary>
        public double Decay { get; }

        /// <summary>DS-34 "lowpass": one-pole low-pass cutoff in Hz (50..8000) on this layer's output; 0 = off.</summary>
        public double Lowpass { get; }
    }
}
