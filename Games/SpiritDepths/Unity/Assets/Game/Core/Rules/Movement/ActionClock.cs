using System;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Movement
{
    /// <summary>
    /// Spends action time (R-002, IC-09b). Cost = base × speed % × status % where speed % is
    /// <see cref="RuleCosts.FastMovePercent"/> for a fast species' Move and 100 otherwise, and status % comes from
    /// <see cref="IStatusRules.CostPercent"/> (hasted 50 × slowed 200 / 100). Integer arithmetic only (AD-15).
    /// </summary>
    public static class ActionClock
    {
        /// <summary>
        /// NextTime += baseQuarters × speed% × status%. The result must be a whole number of quarters; otherwise
        /// <see cref="InvalidOperationException"/> (a content or rule bug — AD-02 guarantees multiples of 0.25).
        /// </summary>
        public static void Spend(World w, Creature c, int baseQuarters, ActionKind kind)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            if (baseQuarters < 0) throw new ArgumentOutOfRangeException(nameof(baseQuarters), "cost must be >= 0");
            int speed = c.Species.Fast && kind == ActionKind.Move ? RuleCosts.FastMovePercent : RuleCosts.PercentBase;
            int status = w.Rules.Status.CostPercent(w, c, kind);
            if (status < 0) throw new InvalidOperationException("status cost percent must be >= 0 (was " + status + ")");
            long numerator = (long)baseQuarters * speed * status;
            const long denominator = (long)RuleCosts.PercentBase * RuleCosts.PercentBase;
            if (numerator % denominator != 0)
                throw new InvalidOperationException("action cost " + baseQuarters + "q × " + speed + "% × " + status + "% is not a multiple of 0.25");
            c.NextTime = c.NextTime + new GameTime(checked((int)(numerator / denominator)));
        }

        /// <summary>One wait (1.0 × multipliers, <see cref="ActionKind.Wait"/>).</summary>
        public static void Wait(World w, Creature c) => Spend(w, c, RuleCosts.Wait, ActionKind.Wait);
    }
}
