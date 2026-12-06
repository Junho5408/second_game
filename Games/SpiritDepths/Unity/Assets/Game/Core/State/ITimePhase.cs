using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>R-002 ① time events, ordered by <see cref="Order"/> (<see cref="RuleOrder"/>). Stateless.</summary>
    public interface ITimePhase
    {
        int Order { get; }

        /// <summary>Next non-integer event time after <paramref name="after"/> (status ticks); none → null.</summary>
        GameTime? NextTime(World w, GameTime after);

        /// <summary>Process the events at <paramref name="t"/>. Returns at once if the run ended (w.Run.Ended — 패배·승리(AD-35)).</summary>
        void Run(World w, GameTime t);
    }
}
