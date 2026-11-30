namespace Origami.Core.Endings
{
    /// <summary>Retry button an ending offers on the result screen (C-335, R-018, R-023).</summary>
    public enum RetryKind
    {
        /// <summary>GOOD / TRUE: only 「처음부터」.</summary>
        None = 0,
        /// <summary>BAD-1: 「이 장 다시 하기」 (last chapter snapshot).</summary>
        Chapter = 1,
        /// <summary>BAD-2: 「마지막 밤 다시 하기」 (boss eve snapshot).</summary>
        LastNight = 2,
    }
}
