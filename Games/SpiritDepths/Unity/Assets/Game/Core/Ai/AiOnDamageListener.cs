using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Ai
{
    /// <summary>
    /// DamageListeners, Order <see cref="RuleOrder.AiOnDamage"/> (IC-11, ARCHITECTURE §4.3 step 2). For a wild still above 0 HP:
    /// <list type="bullet">
    /// <item>boss: not hunting → 쫓음 at once (<see cref="Perception.BecomeHunting"/> with the damage source).</item>
    /// <item>trait flee (CONTENT §2 도망 임계): the first time HP ≤ max HP × threshold% (HP × 100 ≤ max × pct, exact) → 도망
    /// until now + traitFleeTurns (once per creature).</item>
    /// <item>otherwise 자는 중·돌아다님·살핌 → 쫓음 at once (마지막 본 칸 ①②③); 쫓음·도망 unchanged.</item>
    /// </list>
    /// The next action time is never touched (R-017 "차례 밖 전환").
    /// </summary>
    internal sealed class AiOnDamageListener : IDamageListener
    {
        public int Order => RuleOrder.AiOnDamage;

        public void OnDamaged(World w, Creature target, int amount, Creature source, HpCause cause)
        {
            if (target == null || target.Side != Side.Wild || target.Hp <= 0) return;
            if (target.IsBoss)
            {
                if (target.Ai != WildAiState.Hunting) Perception.BecomeHunting(w, target, source);
                return;
            }
            int? pct = target.Species.FleeThresholdPct;
            if (pct.HasValue && !target.TraitFleeUsed && (long)target.Hp * RuleCosts.PercentBase <= (long)target.MaxHp * pct.Value)
            {
                target.TraitFleeUsed = true;
                target.FleeUntil = w.Now + GameTime.FromTurns(w.Content.Balance.Get("traitFleeTurns"));
                target.AiGoal = null;
                Perception.SetState(w, target, WildAiState.Fleeing);
                return;
            }
            WildAiState s = target.Ai;
            if (s == WildAiState.Sleeping || s == WildAiState.Wandering || s == WildAiState.Investigating)
                Perception.BecomeHunting(w, target, source);
        }
    }
}
