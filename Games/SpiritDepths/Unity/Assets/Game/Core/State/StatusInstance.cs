using System;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// One status on a creature (R-009). Turns statuses use <see cref="Duration"/> (ticks at t0+1 … t0+d, ends with the t0+d tick);
    /// Actions statuses (dazed, asleep) use <see cref="ActionsLeft"/> and keep Duration 0.
    /// </summary>
    public sealed class StatusInstance
    {
        internal StatusInstance(string statusId, GameTime appliedAt, int duration, int actionsLeft)
        {
            StatusId = statusId ?? throw new ArgumentNullException(nameof(statusId));
            if (duration < 0) throw new ArgumentOutOfRangeException(nameof(duration));
            if (actionsLeft < 0) throw new ArgumentOutOfRangeException(nameof(actionsLeft));
            AppliedAt = appliedAt;
            Duration = duration;
            ActionsLeft = actionsLeft;
        }

        public string StatusId { get; internal set; }

        /// <summary>t0.</summary>
        public GameTime AppliedAt { get; internal set; }

        /// <summary>Turns (Timing = Turns).</summary>
        public int Duration { get; internal set; }

        /// <summary>Remaining actions (Timing = Actions).</summary>
        public int ActionsLeft { get; internal set; }

        /// <summary>t0 + Duration turns.</summary>
        public GameTime EndsAt => AppliedAt + GameTime.FromTurns(Duration);

        /// <summary>
        /// First tick time t0 + k (k ≥ 1, whole turns added to t0 as is) strictly after <paramref name="after"/>.
        /// The result may lie past <see cref="EndsAt"/> — then there is no tick left (callers check ≤ EndsAt).
        /// </summary>
        public GameTime NextTickAt(GameTime after)
        {
            int delta = after.Quarters - AppliedAt.Quarters; // quarters from t0
            int k = delta < 0 ? 1 : delta / GameTime.QuartersPerTurn + 1;
            if (k < 1) k = 1;
            return AppliedAt + GameTime.FromTurns(k);
        }
    }
}
