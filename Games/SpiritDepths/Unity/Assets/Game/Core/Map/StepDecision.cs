using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Map
{
    /// <summary>One "한 칸 다가가기" decision. For Arrived/NoCandidate, <see cref="To"/> is the mover's own cell and
    /// <see cref="Dir"/> is meaningless (N).</summary>
    public readonly struct StepDecision
    {
        internal StepDecision(StepKind kind, Dir dir, Pos to)
        {
            Kind = kind;
            Dir = dir;
            To = to;
        }

        public StepKind Kind { get; }

        public Dir Dir { get; }

        public Pos To { get; }

        public override string ToString() => Kind == StepKind.Step ? "Step " + Dir + " → " + To : Kind.ToString();
    }
}
