using System.Collections.Generic;

namespace SpiritDepths.Core.Media
{
    /// <summary>One voice of a music track (DS-32, DS-34 additions). Immutable.</summary>
    public sealed class MusicVoice
    {
        internal MusicVoice(Waveform wave, double duty, double gain, IReadOnlyList<MusicNote> notes, double vibratoDepth = 0,
            double vibratoRate = 0, double decay = 0, double lowpass = 0)
        {
            Wave = wave;
            Duty = duty;
            Gain = gain;
            Notes = notes;
            VibratoDepth = vibratoDepth;
            VibratoRate = vibratoRate;
            Decay = decay;
            Lowpass = lowpass;
        }

        public Waveform Wave { get; }

        /// <summary>Square only (default 0.5).</summary>
        public double Duty { get; }

        public double Gain { get; }

        /// <summary>The note sequence; its quarters add up to bars × beatsPerBar × 4.</summary>
        public IReadOnlyList<MusicNote> Notes { get; }

        /// <summary>DS-34 "vibrato"[0]: depth in semitones (0..1); 0 = off.</summary>
        public double VibratoDepth { get; }

        /// <summary>DS-34 "vibrato"[1]: rate in Hz (0.5..10).</summary>
        public double VibratoRate { get; }

        /// <summary>DS-34 "decay": per-note exponential decay τ seconds (0..3); 0 = notes hold (as before).</summary>
        public double Decay { get; }

        /// <summary>DS-34 "lowpass": one-pole cutoff Hz (50..8000) on the voice; 0 = off.</summary>
        public double Lowpass { get; }
    }
}
