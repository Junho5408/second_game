using SpiritDepths.Core.Content;

namespace SpiritDepths.Core.State
{
    /// <summary>Move effect registered by <see cref="MoveEffectDef"/> Type in <see cref="RuleSet.MoveEffects"/>. Stateless.</summary>
    public interface IMoveEffect
    {
        /// <summary>Per hit target (or the self/ally target). Chance rolls were already made by Combat (<paramref name="rolledSuccess"/>).</summary>
        void Apply(World w, Creature user, Creature target, MoveDef move, MoveEffectDef effect, int damageDealt, bool rolledSuccess);

        /// <summary>Whether the move can be used (summon room etc.). Usually true.</summary>
        bool CanUse(World w, Creature user, MoveDef move, MoveEffectDef effect);
    }
}
