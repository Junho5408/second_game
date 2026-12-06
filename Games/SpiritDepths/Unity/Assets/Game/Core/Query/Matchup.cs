namespace SpiritDepths.Core.Query
{
    /// <summary>F-020 상성 힌트 of one hero move against a creature: 유리 / 보통 / 불리 (R-007 element chart; a plain move or a
    /// plain creature is always Normal).</summary>
    public enum Matchup
    {
        Strong,
        Normal,
        Weak,
    }
}
