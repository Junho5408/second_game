using System.Collections.Generic;

namespace SpiritDepths.Core.Media
{
    /// <summary>One voice of a music track (DS-32). Immutable.</summary>
    public sealed class MusicVoice
    {
        internal MusicVoice(Waveform wave, double duty, double gain, IReadOnlyList<MusicNote> notes)
        {
            Wave = wave;
            Duty = duty;
            Gain = gain;
            Notes = notes;
        }

        public Waveform Wave { get; }

        /// <summary>Square only (default 0.5).</summary>
        public double Duty { get; }

        public double Gain { get; }

        /// <summary>The note sequence; its quarters add up to bars × beatsPerBar × 4.</summary>
        public IReadOnlyList<MusicNote> Notes { get; }
    }
}
