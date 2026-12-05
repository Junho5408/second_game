using System;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Moves
{
    // The four P05 move effects (IC-10c), registered in RuleSet.MoveEffects by MoveEffectDef.Type. Internal and stateless;
    // one file because they are tiny (CODING_CONVENTION §1.1 applies to public types). Shapes, targets and chance rolls are
    // Combat's (MoveUse) — an effect only applies its result.

    /// <summary>MoveEffectDef.Type values owned by P05.</summary>
    internal static class MoveEffectTypes
    {
        internal const string Status = "status";
        internal const string SelfStatus = "selfStatus";
        internal const string HealPct = "healPct";
        internal const string Drain = "drain";
    }

    /// <summary>Common defaults: always usable.</summary>
    internal abstract class MoveEffectBase : IMoveEffect
    {
        public abstract void Apply(World w, Creature user, Creature target, MoveDef move, MoveEffectDef effect, int damageDealt, bool rolledSuccess);

        public virtual bool CanUse(World w, Creature user, MoveDef move, MoveEffectDef effect) => true;

        protected static void Check(World w, Creature user, Creature target, MoveEffectDef effect)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (effect == null) throw new ArgumentNullException(nameof(effect));
        }
    }

    /// <summary>"status": on a successful roll, the status for effect.Turns on the (living) target through the status slot
    /// (immunity → "면역", R-008 ③).</summary>
    internal sealed class StatusMoveEffect : MoveEffectBase
    {
        public override void Apply(World w, Creature user, Creature target, MoveDef move, MoveEffectDef effect, int damageDealt, bool rolledSuccess)
        {
            Check(w, user, target, effect);
            if (!rolledSuccess || target.Hp <= 0 || w.Get(target.Id) != target) return;
            w.Rules.Status.Apply(w, target, effect.StatusId, effect.Turns, user);
        }
    }

    /// <summary>"selfStatus": the status for effect.Turns on the user (no roll — hearth_glow, snow_quilt, clay_shell,
    /// quick_current).</summary>
    internal sealed class SelfStatusMoveEffect : MoveEffectBase
    {
        public override void Apply(World w, Creature user, Creature target, MoveDef move, MoveEffectDef effect, int damageDealt, bool rolledSuccess)
        {
            Check(w, user, target, effect);
            if (user.Hp <= 0 || w.Get(user.Id) != user) return;
            w.Rules.Status.Apply(w, user, effect.StatusId, effect.Turns, user);
        }
    }

    /// <summary>"healPct": the target heals max(1, floor(max HP × pct / 100)), HpCause.Heal (spring_mend).</summary>
    internal sealed class HealPctMoveEffect : MoveEffectBase
    {
        public override void Apply(World w, Creature user, Creature target, MoveDef move, MoveEffectDef effect, int damageDealt, bool rolledSuccess)
        {
            Check(w, user, target, effect);
            w.Rules.Combat.Heal(w, target, Math.Max(1, IntMath.Pct(target.MaxHp, effect.Pct)), HpCause.Heal);
        }
    }

    /// <summary>"drain": the user heals floor(HP the target actually lost × pct / 100), HpCause.Drain (warmth_steal). No
    /// minimum: 0 heals nothing. Applies even when the target fainted.</summary>
    internal sealed class DrainMoveEffect : MoveEffectBase
    {
        public override void Apply(World w, Creature user, Creature target, MoveDef move, MoveEffectDef effect, int damageDealt, bool rolledSuccess)
        {
            Check(w, user, target, effect);
            int amount = IntMath.Pct(Math.Max(0, damageDealt), effect.Pct);
            if (amount > 0) w.Rules.Combat.Heal(w, user, amount, HpCause.Drain);
        }
    }
}
