using System.Collections.Generic;

namespace SpiritDepths.Core.Media
{
    /// <summary>A looping background track (DS-32 music.json). Immutable.</summary>
    public sealed class MusicTrack
    {
        internal MusicTrack(string id, double bpm, int beatsPerBar, int bars, double volume, IReadOnlyList<MusicVoice> voices)
        {
            Id = id;
            Bpm = bpm;
            BeatsPerBar = beatsPerBar;
            Bars = bars;
            Volume = volume;
            Voices = voices;
        }

        public string Id { get; }

        public double Bpm { get; }

        public int BeatsPerBar { get; }

        public int Bars { get; }

        public double Volume { get; }

        public IReadOnlyList<MusicVoice> Voices { get; }

        /// <summary>bars × beatsPerBar.</summary>
        public int TotalBeats => Bars * BeatsPerBar;

        /// <summary>One loop in seconds (≤ 32).</summary>
        public double LoopSeconds => TotalBeats * 60.0 / Bpm;
    }
}
