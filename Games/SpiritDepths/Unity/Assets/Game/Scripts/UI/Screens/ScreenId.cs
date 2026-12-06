namespace SpiritDepths.Runtime.UI
{
    /// <summary>Which full screen <see cref="ScreenFlow"/> shows. <see cref="None"/> until the first <c>ShowTitle</c> (Boot) — and
    /// for good when the content failed to load (the error screen is shown instead).</summary>
    public enum ScreenId
    {
        None,
        Title,
        Starter,
        Game,
        Result,
    }
}
