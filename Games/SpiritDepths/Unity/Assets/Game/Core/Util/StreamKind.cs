namespace SpiritDepths.Core.Util
{
    /// <summary>The four R-001 roll streams (ARCHITECTURE §6.1). The numeric value is part of the seed formula.</summary>
    public enum StreamKind
    {
        Gen = 1,
        Progress = 2,
        Setup = 3,
        Cosmetic = 4,
    }
}
