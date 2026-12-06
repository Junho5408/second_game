using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Boss
{
    /// <summary>
    /// "bellcrab" (R-026, CONTENT §10.2). Phase 2: element fire and the new move set (common phase change), every status
    /// removed (bosses.json phase2.clearStatuses), ATK × 1.2 (<see cref="BossPhaseStatSource"/>), the new moves start without
    /// cooldowns. No scripted turn (R-018 only). Defeat → victory (bosses.json victory, <see cref="World.EndInVictory"/> only —
    /// the Session emits RunEnded, AD-35). Stateless.
    /// </summary>
    internal sealed class BellcrabScript : IBossScript
    {
        public string SpeciesId => "bellcrab";

        public void OnPhase2(World w, Creature boss)
        {
            BossSteps.ApplyPhase2Data(w, boss, BossSteps.DefOf(w.Content, boss.SpeciesId));
            boss.ClearCooldowns(); // "재사용 대기 없이 시작"
        }

        public bool TryAction(World w, Creature boss) => false;

        public void OnDefeated(World w, Creature boss) => BossSteps.Defeat(w, boss, BossSteps.DefOf(w.Content, boss.SpeciesId));
    }
}
