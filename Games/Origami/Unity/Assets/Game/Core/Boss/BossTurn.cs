namespace Origami.Core.Boss
{
    /// <summary>Result of <see cref="BossRules.Finish"/> / <see cref="BossRules.Discard"/> (C-355). Immutable.</summary>
    public sealed class BossTurn
    {
        internal BossTurn(BossState state, BossTurnKind kind, bool enteredDragonPhase)
        {
            State = state;
            Kind = kind;
            EnteredDragonPhase = enteredDragonPhase;
        }

        /// <summary>The boss state after the turn (loss already checked).</summary>
        public BossState State { get; }

        public BossTurnKind Kind { get; }

        /// <summary>This hit brought HP to 0 (story beat S10, R-024) — also when the same turn then loses on sheets (F-016 AC-07).</summary>
        public bool EnteredDragonPhase { get; }
    }
}
