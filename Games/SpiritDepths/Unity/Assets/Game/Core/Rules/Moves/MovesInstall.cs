using SpiritDepths.Core.Rules.Moves;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    public static partial class RuleSetFactory
    {
        /// <summary>P05 move effects (IC-08, IC-10c): status, selfStatus, healPct, drain ("summon" is P10).</summary>
        static partial void InstallMoves(RuleSet r)
        {
            r.MarkInstalled("moves");
            r.MoveEffects[MoveEffectTypes.Status] = new StatusMoveEffect();
            r.MoveEffects[MoveEffectTypes.SelfStatus] = new SelfStatusMoveEffect();
            r.MoveEffects[MoveEffectTypes.HealPct] = new HealPctMoveEffect();
            r.MoveEffects[MoveEffectTypes.Drain] = new DrainMoveEffect();
        }
    }
}
