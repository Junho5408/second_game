namespace Origami.Core.Story
{
    /// <summary>How Runtime shows a beat (C-340, R-024).</summary>
    public enum StoryBeatKind
    {
        /// <summary>Story overlay card (S1, S3, S5, S7, S8, S9, S10, S11).</summary>
        Overlay = 1,
        /// <summary>Room prop, no overlay (S2 calendar marks, S6 paper scale).</summary>
        Prop = 2,
        /// <summary>Book margin note, no overlay (S4 on the B3 cover).</summary>
        Margin = 3,
    }
}
