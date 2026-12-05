namespace SpiritDepths.Core.Media
{
    /// <summary>One token of a voice's "notes" (DS-32): a MIDI note or a rest, with its length in quarter beats.</summary>
    public readonly struct MusicNote
    {
        public MusicNote(int midi, int quarters)
        {
            Midi = midi;
            Quarters = quarters;
        }

        /// <summary>MIDI number (C4 = 60, A4 = 69); −1 for a rest.</summary>
        public int Midi { get; }

        /// <summary>Length in 1/4 beats ("/1.5" → 6).</summary>
        public int Quarters { get; }

        public bool IsRest => Midi < 0;
    }
}
