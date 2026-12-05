namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>How a board cell is drawn (R-004 vision and memory).</summary>
    public enum CellShade
    {
        /// <summary>Never seen: black.</summary>
        Unknown,

        /// <summary>Remembered but not in the party's view: darkened.</summary>
        Remembered,

        /// <summary>In the party's view: full colour.</summary>
        Visible,
    }
}
