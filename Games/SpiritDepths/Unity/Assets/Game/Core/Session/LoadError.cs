namespace SpiritDepths.Core.Session
{
    /// <summary>Why a save could not be loaded (AD-30: owned by Session, produced by Save/SaveCodec).</summary>
    public enum LoadError
    {
        None,

        /// <summary>saveVersion ≠ 1 (F-019 AC-04): no world is built.</summary>
        Version,

        /// <summary>Unreadable header, bad shape, unknown ids.</summary>
        Corrupt,
    }
}
