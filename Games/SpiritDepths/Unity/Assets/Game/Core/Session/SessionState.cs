namespace SpiritDepths.Core.Session
{
    /// <summary>What the session waits for (ARCHITECTURE §4.1, IC-09c).</summary>
    public enum SessionState
    {
        /// <summary>The hero's next command.</summary>
        AwaitingCommand,

        /// <summary>A move-learn choice (R-013): only LearnChoice is accepted.</summary>
        AwaitingLearnChoice,

        /// <summary>An item target choice (R-022): only ChooseItemTarget is accepted.</summary>
        AwaitingItemChoice,

        /// <summary>Travel/Rest in progress: call <see cref="GameSession.Continue"/> for the next step.</summary>
        AutoActive,

        /// <summary>Victory or defeat (R-027): every command is rejected with RunEnded.</summary>
        RunEnded,
    }
}
