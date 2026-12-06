using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Boss
{
    /// <summary>
    /// DamageListener, Order <see cref="RuleOrder.BossPhase"/> (300, ARCHITECTURE §4.3, R-026): the first time a phase-1 boss
    /// is at HP &gt; 0 and HP × 100 ≤ max HP × bosses.json phase2HpPct, it enters phase 2 — BossPhase = 2, element and moves of
    /// species.json phase 2, BossPhaseChanged(boss, 2, element), then the script's <see cref="IBossScript.OnPhase2"/>.
    /// Once only (BossPhase is no longer 1); a hit that brings HP to 0 changes nothing (the boss faints in phase 1).
    /// Stateless.
    /// </summary>
    public sealed class BossPhaseListener : IDamageListener
    {
        private const int Phase1 = 1;
        private const int Phase2 = 2;

        private readonly BossRules _bosses;

        public BossPhaseListener(BossRules bosses)
        {
            _bosses = bosses ?? throw new ArgumentNullException(nameof(bosses));
        }

        public int Order => RuleOrder.BossPhase;

        public void OnDamaged(World w, Creature target, int amount, Creature source, HpCause cause)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (target == null || !target.IsBoss || target.Hp <= 0 || target.BossPhase != Phase1) return;
            BossDef def = BossSteps.DefOf(w.Content, target.SpeciesId);
            IReadOnlyList<BossPhaseDef> phases = target.Species.BossPhases;
            if (def == null || phases.Count < Phase2) return;
            if ((long)target.Hp * RuleCosts.PercentBase > (long)target.MaxHp * def.Phase2HpPct) return;
            BossPhaseDef p = phases[Phase2 - 1];
            target.BossPhase = Phase2;
            target.ElementId = p.ElementId ?? target.Species.ElementId;
            target.SetMoveSlots(p.Moves);
            w.Emit(new BossPhaseChangedEvent(w.Now, target.Id, Phase2, target.ElementId));
            _bosses.ScriptOf(target)?.OnPhase2(w, target);
        }
    }
}
