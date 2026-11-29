namespace Origami.Runtime.Audio
{
    /// <summary>One one-shot sound request of <see cref="SoundBoard"/> (C-197): the test evidence that a sound was asked for.</summary>
    public readonly struct SoundRequest
    {
        public SoundRequest(string id, int variant, int frame, double time, bool played)
        {
            Id = id;
            Variant = variant;
            Frame = frame;
            Time = time;
            Played = played;
        }

        /// <summary>Sound id (<see cref="SoundIds"/>).</summary>
        public string Id { get; }

        /// <summary>Variant 1..<see cref="SoundIds.Variants"/>, taken in turn (1, 2, …, n, 1, …); 0 for an unknown id.</summary>
        public int Variant { get; }

        /// <summary>Number of the <see cref="SoundBoard.Observe"/> call (ProcessFrame) the request belongs to; 0 before the first.</summary>
        public int Frame { get; }

        /// <summary>Sum of the dt given to <see cref="SoundBoard.Tick"/> (seconds) when the request was made.</summary>
        public double Time { get; }

        /// <summary>A clip was loaded and <c>PlayOneShot</c> was called (false = file missing; the request is still logged).</summary>
        public bool Played { get; }

        public override string ToString() => $"{Id}_{Variant}@{Frame}";
    }
}
