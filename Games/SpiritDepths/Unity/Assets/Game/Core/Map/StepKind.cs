namespace SpiritDepths.Core.Map
{
    /// <summary>Result kind of <see cref="StepPlanner.Next"/>.</summary>
    public enum StepKind
    {
        /// <summary>Take one step in <see cref="StepDecision.Dir"/> to <see cref="StepDecision.To"/>.</summary>
        Step,

        /// <summary>"G에 도착" (공통 약속): do the rule's arrival action instead of approaching.</summary>
        Arrived,

        /// <summary>No candidate (no path): the caller waits 1.0 (공통 약속 4단계).</summary>
        NoCandidate,
    }
}
