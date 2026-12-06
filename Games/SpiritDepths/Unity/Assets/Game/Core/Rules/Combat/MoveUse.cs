using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Rules.Stats;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Combat
{
    /// <summary>
    /// Using a move (R-006, R-007, R-008; IC-10a). <see cref="Execute"/>:
    /// <list type="number">
    /// <item>AD-27: the hero's melee/bolt/beam (not the basic attack) aimed at a cell holding a wild at the start sets
    /// <see cref="World.LastHeroTargetId"/> (hit or miss). Nothing else writes it.</item>
    /// <item>MoveUsed(user, move, target cell, <see cref="MoveShapes.Area"/>).</item>
    /// <item>Per target in <see cref="Targets"/> order: ① hit d100 (skipped when always-hit) → ② V when hit and power &gt; 0,
    /// damage through <see cref="ICombatRules.ApplyDamage"/> (cause Attack, source = user, detail = move Id, deferred faint)
    /// → ③ effects: an effect with a chance rolls d100 only when hit and the target is still alive; effects without a chance
    /// (selfStatus, healPct, drain, summon) do not roll. Self/ally/summon moves emit no AttackResolved.</item>
    /// <item>Cooldown ready at Now + cooldown (even after a miss), then the deferred faints in target order, then the action
    /// time (1.0 × multipliers, ActionKind.Attack).</item>
    /// </list>
    /// </summary>
    public static class MoveUse
    {
        /// <summary>The hero's UseMove(slot, target): slot outside the move slots or empty → NoMove, then
        /// <see cref="ValidateMove"/>. Never changes state.</summary>
        public static RejectReason Validate(World w, Creature user, int slot, Pos? target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (slot < 1 || slot > user.MoveSlots.Count) return RejectReason.NoMove;
            string moveId = user.MoveSlots[slot - 1];
            if (moveId == null) return RejectReason.NoMove;
            return ValidateMove(w, user, moveId, target);
        }

        /// <summary>
        /// AI/boss form (by move Id). Cooling down (Now &lt; ready time) → OnCooldown; an effect type that is not registered →
        /// NotSupported; an effect whose <see cref="IMoveEffect.CanUse"/> is false → NoTarget; melee without a hostile on an
        /// adjacent target cell, bolt/beam with the target cell outside 1..R or nothing hostile to hit, ally without a valid
        /// party member → NoTarget. Burst, self and summon need no target (a burst with nobody around is allowed).
        /// </summary>
        public static RejectReason ValidateMove(World w, Creature user, string moveId, Pos? target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (user == null) throw new ArgumentNullException(nameof(user));
            MoveDef move = w.Content.Move(moveId); // unknown → KeyNotFoundException
            if (w.Now < user.CooldownReadyAt(move.Id)) return RejectReason.OnCooldown;
            for (int i = 0; i < move.Effects.Count; i++)
            {
                MoveEffectDef fx = move.Effects[i];
                if (!w.Rules.MoveEffects.TryGetValue(fx.Type, out IMoveEffect effect)) return RejectReason.NotSupported;
                if (!effect.CanUse(w, user, move, fx)) return RejectReason.NoTarget;
            }
            switch (move.Shape)
            {
                case MoveShape.Melee:
                case MoveShape.Bolt:
                case MoveShape.Beam:
                case MoveShape.Ally:
                    return MoveShapes.RawTargets(w, user, move, target).Count > 0 ? RejectReason.None : RejectReason.NoTarget;
                default:
                    return RejectReason.None;
            }
        }

        /// <summary>Targets in roll order (R-008): distance from the user ascending, then creation order (Id) for wilds and
        /// party order for party members.</summary>
        public static IReadOnlyList<Creature> Targets(World w, Creature user, MoveDef move, Pos? target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (move == null) throw new ArgumentNullException(nameof(move));
            List<Creature> list = MoveShapes.RawTargets(w, user, move, target);
            if (list.Count > 1) Sort(w, user, list);
            return list.AsReadOnly();
        }

        /// <summary>Uses <paramref name="moveId"/> (call after a successful validation): class summary steps 1–4.</summary>
        public static void Execute(World w, Creature user, string moveId, Pos? target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (user == null) throw new ArgumentNullException(nameof(user));
            MoveDef move = w.Content.Move(moveId);
            RecordHeroAim(w, user, move, target);
            IReadOnlyList<Creature> targets = Targets(w, user, move, target);
            Perform(w, user, move, target, targets, RuleCosts.UseMove);
        }

        // =====================================================================================
        // internal (CombatRules.Bump)
        // =====================================================================================

        /// <summary>Steps 2–4 for a fixed target list (Bump uses it with the basic attack and does not record the aim).</summary>
        internal static void Perform(World w, Creature user, MoveDef move, Pos? target, IReadOnlyList<Creature> targets, int baseCost)
        {
            w.Emit(new MoveUsedEvent(w.Now, user.Id, move.Id, target, MoveShapes.Area(w, user, move, target)));
            bool attack = move.Shape != MoveShape.Self && move.Shape != MoveShape.Ally && move.Shape != MoveShape.Summon;
            if (move.Shape == MoveShape.Summon) ApplyEffects(w, user, user, move, 0, true);
            for (int i = 0; i < targets.Count; i++)
            {
                Creature t = targets[i];
                if (w.Get(t.Id) != t) continue;
                if (attack) ResolveAttack(w, user, t, move);
                else ApplyEffects(w, user, t, move, 0, true);
            }
            if (move.Cooldown > 0) user.SetCooldown(move.Id, w.Now + GameTime.FromTurns(move.Cooldown));
            ResolvePendingFaints(w, user);
            ActionClock.Spend(w, user, baseCost, ActionKind.Attack);
        }

        // =====================================================================================
        // private
        // =====================================================================================

        /// <summary>AD-27 (class summary step 1).</summary>
        private static void RecordHeroAim(World w, Creature user, MoveDef move, Pos? target)
        {
            if (user.Side != Side.Hero || move.IsBump || !target.HasValue) return;
            if (move.Shape != MoveShape.Melee && move.Shape != MoveShape.Bolt && move.Shape != MoveShape.Beam) return;
            Creature aimed = w.CreatureAt(target.Value);
            if (aimed != null && aimed.Side == Side.Wild) w.LastHeroTargetId = aimed.Id;
        }

        /// <summary>① hit → ② damage → ③ effects for one hostile target (R-008 굴림 소비 규칙).</summary>
        private static void ResolveAttack(World w, Creature user, Creature t, MoveDef move)
        {
            bool alwaysHit = HitRules.IsAlwaysHit(w, move, t);
            bool hit = alwaysHit;
            if (!alwaysHit)
            {
                int chance = HitRules.HitChance(w.Content.Balance, move.Accuracy.Value,
                    StatCalculator.Get(w, user, StatKind.Agi), StatCalculator.Get(w, t, StatKind.Agi));
                hit = w.Progress.D100() <= chance;
            }
            int normal = w.Content.Elements.Normal;
            if (!hit)
            {
                w.Emit(new AttackResolvedEvent(w.Now, user.Id, t.Id, move.Id, false, false, 0, Effectiveness(w, move, t, normal), t.Hp));
                return;
            }
            int dealt = 0;
            if (move.Power > 0)
            {
                int v = w.Progress.Variance();
                int e = Effectiveness(w, move, t, normal);
                int damage = HitRules.Damage(move.Power, StatCalculator.Get(w, user, StatKind.Atk), StatCalculator.Get(w, t, StatKind.Def),
                    v, e, HitRules.Stab(w, user, move));
                int before = t.Hp;
                // The resolution line comes first (the damage numbers and the "상성" phrase); HpAfter is the value after this hit.
                w.Emit(new AttackResolvedEvent(w.Now, user.Id, t.Id, move.Id, true, alwaysHit, damage, e, Math.Max(0, before - damage)));
                w.Rules.Combat.ApplyDamage(w, t, damage, HpCause.Attack, user, move.Id, true);
                dealt = before - t.Hp;
            }
            else
            {
                // R-007: power 0 deals no damage — effectiveness is not applied (reported as normal), V is not rolled.
                w.Emit(new AttackResolvedEvent(w.Now, user.Id, t.Id, move.Id, true, alwaysHit, 0, normal, t.Hp));
            }
            ApplyEffects(w, user, t, move, dealt, false);
        }

        /// <summary>③: registered effects in move order. A chance effect needs a hit target that is still alive and rolls
        /// d100 ≤ chance (also at 100, R-008); a chance-less effect applies without a roll.</summary>
        private static void ApplyEffects(World w, Creature user, Creature t, MoveDef move, int dealt, bool selfOrAlly)
        {
            for (int i = 0; i < move.Effects.Count; i++)
            {
                if (w.Run.Ended) return;
                MoveEffectDef fx = move.Effects[i];
                if (!w.Rules.MoveEffects.TryGetValue(fx.Type, out IMoveEffect effect)) continue;
                bool success = true;
                if (fx.ChancePct.HasValue && !selfOrAlly)
                {
                    if (t.Hp <= 0 || w.Get(t.Id) != t) continue; // fainted (deferred) or gone: no effect roll (R-008 ③)
                    success = w.Progress.D100() <= fx.ChancePct.Value;
                }
                effect.Apply(w, user, t, move, fx, dealt, success);
            }
        }

        private static int Effectiveness(World w, MoveDef move, Creature t, int normal) =>
            move.Power > 0 ? w.Content.Elements.Multiplier(move.ElementId, t.ElementId) : normal;

        /// <summary>Deferred faints of this action; the user is the killer (IKillReward / IBossRules). A foreign combat slot
        /// (test fake) gets the contract call without a killer.</summary>
        private static void ResolvePendingFaints(World w, Creature user)
        {
            if (w.Rules.Combat is CombatRules rules) rules.ResolvePendingFaints(w, user);
            else w.Rules.Combat.ResolvePendingFaints(w);
        }

        /// <summary>R-008 target order: distance ascending → wilds by Id, party members by party order (stable).</summary>
        private static void Sort(World w, Creature user, List<Creature> list)
        {
            IReadOnlyList<Creature> party = w.PartyOrder;
            var keyed = new List<KeyValuePair<long, Creature>>(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                Creature c = list[i];
                long rank = c.Id;
                if (MoveShapes.IsParty(c))
                {
                    rank = int.MinValue;
                    for (int p = 0; p < party.Count; p++)
                    {
                        if (party[p] == c) rank = (long)int.MinValue + p;
                    }
                }
                long key = ((long)Pos.Chebyshev(user.Pos, c.Pos) << 33) + (rank - int.MinValue);
                keyed.Add(new KeyValuePair<long, Creature>(key, c));
            }
            // Insertion sort: stable and allocation-free beyond the key list (targets are few).
            for (int i = 1; i < keyed.Count; i++)
            {
                KeyValuePair<long, Creature> x = keyed[i];
                int j = i - 1;
                while (j >= 0 && keyed[j].Key > x.Key)
                {
                    keyed[j + 1] = keyed[j];
                    j--;
                }
                keyed[j + 1] = x;
            }
            for (int i = 0; i < keyed.Count; i++) list[i] = keyed[i].Value;
        }
    }
}
