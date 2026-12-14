using System.Collections.Generic;

namespace SpiritDepths.Core.Media
{
    /// <summary>A looping background track (DS-32 music.json, DS-34 additions). Immutable.</summary>
    public sealed class MusicTrack
    {
        internal MusicTrack(string id, double bpm, int beatsPerBar, int bars, double volume, IReadOnlyList<MusicVoice> voices, EchoSpec echo = null)
        {
            Id = id;
            Bpm = bpm;
            BeatsPerBar = beatsPerBar;
            Bars = bars;
            Volume = volume;
            Voices = voices;
            Echo = echo;
        }

        public string Id { get; }

        public double Bpm { get; }

        public int BeatsPerBar { get; }

        public int Bars { get; }

        public double Volume { get; }

        public IReadOnlyList<MusicVoice> Voices { get; }

        /// <summary>DS-34 track "echo" (wraps around the loop seam); null = none.</summary>
        public EchoSpec Echo { get; }

        /// <summary>bars × beatsPerBar.</summary>
        public int TotalBeats => Bars * BeatsPerBar;

        /// <summary>One loop in seconds (≤ <see cref="AudioLibrary.MaxLoopSeconds"/>).</summary>
        public double LoopSeconds => TotalBeats * 60.0 / Bpm;
    }
}
