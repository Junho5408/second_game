namespace SpiritDepths.Core.Session
{
    /// <summary>Host observer called after every step (guides P11). It may append GuideTriggered / LogLine events through
    /// <c>StepResult.Append</c> (internal — Core observers only).</summary>
    public interface IStepObserver
    {
        void OnStep(GameHost host, GameSession s, StepResult r);
    }
}
