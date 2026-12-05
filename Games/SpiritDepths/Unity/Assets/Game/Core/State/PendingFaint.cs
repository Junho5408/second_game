using SpiritDepths.Core.Events;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// AD-35 (IC-07, ARCHITECTURE §4.3 step 3): one deferred faint of an attack action. P05 <c>ApplyDamage(deferFaint: true)</c>
    /// creates it when HP reaches 0 and adds it with <see cref="World.AddPendingFaint"/>; <c>ResolvePendingFaints</c> takes the
    /// list with <see cref="World.TakePendingFaints"/>. Immutable, lives within one action, never saved.
    /// </summary>
    internal sealed class PendingFaint
    {
        internal PendingFaint(int targetId, HpCause cause, string sourceSpeciesId, string detailId)
        {
            TargetId = targetId;
            Cause = cause;
            SourceSpeciesId = sourceSpeciesId;
            DetailId = detailId;
        }

        /// <summary>The creature whose HP reached 0.</summary>
        internal int TargetId { get; }

        /// <summary>Cause of the damage that brought HP to 0.</summary>
        internal HpCause Cause { get; }

        /// <summary>source?.SpeciesId at that moment.</summary>
        internal string SourceSpeciesId { get; }

        /// <summary>Move Id (same meaning as <see cref="DeathRecord.DetailId"/>).</summary>
        internal string DetailId { get; }
    }
}
