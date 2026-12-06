using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Boss
{
    /// <summary>
    /// "moundmother" (R-026, CONTENT §10.1). Phase 2: guarded 10 and the forced next move burrow_call (bosses.json phase2).
    /// Turn (before R-018): a forced move is consumed first — usable → used, otherwise cancelled (no cooldown, R-018 instead,
    /// F-018 AC-10); without a forced move in phase 2 the summon move (bosses.json phase2.forcedMove = burrow_call) has priority
    /// whenever it is known and usable (ready, summons &lt; cap, a free neighbour — CONTENT §10.1). Defeat: summons vanish,
    /// reward, stairs, killExp 40 (<see cref="BossSteps.Defeat"/>). Stateless.
    /// </summary>
    internal sealed class MoundmotherScript : IBossScript
    {
        public string SpeciesId => "moundmother";

        public void OnPhase2(World w, Creature boss) => BossSteps.ApplyPhase2Data(w, boss, BossSteps.DefOf(w.Content, boss.SpeciesId));

        public bool TryAction(World w, Creature boss)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (boss == null) throw new ArgumentNullException(nameof(boss));
            string forced = boss.ForcedMoveId;
            if (forced != null)
            {
                boss.ForcedMoveId = null; // used or cancelled — either way consumed (R-026)
                if (!BossSteps.CanUse(w, boss, forced)) return false;
                MoveUse.Execute(w, boss, forced, null);
                return true;
            }
            BossDef def = BossSteps.DefOf(w.Content, boss.SpeciesId);
            string priority = def?.Phase2ForcedMoveId;
            if (boss.BossPhase < 2 || priority == null || !BossSteps.Knows(boss, priority) || !BossSteps.CanUse(w, boss, priority)) return false;
            MoveUse.Execute(w, boss, priority, null);
            return true;
        }

        public void OnDefeated(World w, Creature boss) => BossSteps.Defeat(w, boss, BossSteps.DefOf(w.Content, boss.SpeciesId));
    }
}
