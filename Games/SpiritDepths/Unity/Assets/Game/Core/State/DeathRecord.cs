using SpiritDepths.Core.Events;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// AD-35 (IC-07): the raw data of an R-027 death cause — the values of the damage that brought the hero's HP to 0.
    /// Written by <see cref="World.EndInDefeat"/> into <see cref="RunInfo.PendingDeath"/>; the Session turns it into the
    /// sentence (<c>Texts.DeathCause</c> → <see cref="RunInfo.DeathCause"/>) at the end of that step. Immutable, never saved.
    /// Values are not checked: null = unknown (the sentence shows "알 수 없음").
    /// </summary>
    internal sealed class DeathRecord
    {
        internal DeathRecord(HpCause cause, string sourceSpeciesId, string detailId)
        {
            Cause = cause;
            SourceSpeciesId = sourceSpeciesId;
            DetailId = detailId;
        }

        /// <summary>Cause of the damage that brought HP to 0 (Attack, Burn, Trap, Light …).</summary>
        internal HpCause Cause { get; }

        /// <summary>Species Id of the damaging creature at that moment (Attack/Drain); none → null.</summary>
        internal string SourceSpeciesId { get; }

        /// <summary>Attack: move Id (basic attack "bump"); Trap: trap Id; otherwise null.</summary>
        internal string DetailId { get; }
    }
}
