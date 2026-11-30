using System.Collections.Generic;
using System.Collections.ObjectModel;
using Origami.Core.Folding;
using Origami.Core.Recognition;
using Origami.Core.Tutorial;

namespace Origami.Core.Game
{
    /// <summary>Outcome of one <see cref="OrigamiGame"/> command (C-151, C-351). Immutable.</summary>
    public sealed class CommandResult
    {
        private static readonly IReadOnlyList<string> NoBeats = new ReadOnlyCollection<string>(new string[0]);

        private CommandResult(bool accepted, RejectReason reason, FoldError foldError, FoldPlan plan,
            RecognitionResult recognition, StepScore guideScore, SettlementResult settlement, IReadOnlyList<string> beats)
        {
            Accepted = accepted;
            Reason = reason;
            FoldError = foldError;
            Plan = plan;
            Recognition = recognition;
            GuideScore = guideScore;
            Settlement = settlement;
            Beats = beats ?? NoBeats;
        }

        internal static CommandResult Accept(FoldPlan plan = null, RecognitionResult recognition = null,
            StepScore guideScore = null, SettlementResult settlement = null, IList<string> beats = null) =>
            new CommandResult(true, RejectReason.None, FoldError.None, plan, recognition, guideScore, settlement,
                beats == null || beats.Count == 0 ? NoBeats : new ReadOnlyCollection<string>(new List<string>(beats)));

        internal static CommandResult Reject(RejectReason reason, FoldError foldError = FoldError.None) =>
            new CommandResult(false, reason, foldError, null, null, null, null, NoBeats);

        public bool Accepted { get; }

        /// <summary><see cref="RejectReason.None"/> when accepted.</summary>
        public RejectReason Reason { get; }

        /// <summary>Engine reason for <see cref="RejectReason.InvalidFold"/> (layers &lt; 0 → InvalidLayers); otherwise None.</summary>
        public FoldError FoldError { get; }

        /// <summary>Plan of an accepted Fold/Crease; otherwise null.</summary>
        public FoldPlan Plan { get; }

        /// <summary>Recognition of an accepted Finish; otherwise null.</summary>
        public RecognitionResult Recognition { get; }

        /// <summary>Tutorial step score recorded by an accepted Fold/Crease while the guide was visible; otherwise null.</summary>
        public StepScore GuideScore { get; }

        /// <summary>Settlement of an accepted Sleep(true); otherwise null.</summary>
        public SettlementResult Settlement { get; }

        /// <summary>
        /// [T5] Story beat IDs fired by this command, in firing order (R-024); empty — never null — when none fired and for every
        /// rejection.
        /// </summary>
        public IReadOnlyList<string> Beats { get; }
    }
}
