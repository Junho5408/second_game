using System;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Survival
{
    /// <summary>
    /// R-002 ① (c) light gauge (Order <see cref="RuleOrder.Light"/>, R-011). At every whole time t: light − 1 (not below 0,
    /// LightChanged when it moved — <see cref="SurvivalRules"/>); then, when the light is 0 and t is a multiple of
    /// balance.lightOutHpInterval, the hero loses 1 HP through <c>w.Rules.Combat.ApplyDamage(w, hero, 1, HpCause.Light, null,
    /// null, false)</c> — also at the whole time at which the light has just reached 0. Fainting, revival, defeat and the death
    /// cause belong to Combat and the Session (AD-35): this phase never ends the run itself. Fractional times and an ended run
    /// → return at once without allocating (AD-42). Stateless.
    /// </summary>
    internal sealed class LightPhase : ITimePhase
    {
        public int Order => RuleOrder.Light;

        /// <summary>Whole turns only, which the turn engine visits anyway → always null.</summary>
        public GameTime? NextTime(World w, GameTime after) => null;

        public void Run(World w, GameTime t)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (w.Run.Ended || !t.IsWhole) return;
            Creature hero = w.Hero;
            if (hero == null || hero.Hp <= 0) return;
            SurvivalRules.Decay(w);
            if (w.Light > 0) return;
            int interval = w.Content.Balance.Get("lightOutHpInterval");
            if (interval <= 0 || t.FloorTurns % interval != 0) return;
            w.Rules.Combat.ApplyDamage(w, hero, 1, HpCause.Light, null, null, false);
        }
    }
}
