namespace Origami.Core.Screens
{
    /// <summary>Screen layer drawn over the workshop (C-171, C-371). While it is not None, game commands are rejected (A2-11).</summary>
    public enum Overlay
    {
        None = 0,
        PauseMenu = 1,
        ConfirmNewRun = 2,
        Settlement = 3,
        Result = 4,
        /// <summary>[T5] Story card (letter, receipt, …): <see cref="ScreenFlow.CurrentBeatId"/>.</summary>
        Story = 5,
        /// <summary>[T5] The door's letter list (F-015): <see cref="ScreenFlow.LetterIds"/>.</summary>
        Letters = 6,
    }
}
