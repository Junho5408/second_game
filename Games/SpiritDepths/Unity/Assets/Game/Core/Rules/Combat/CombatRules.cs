using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Combat
{
    /// <summary>
    /// The combat slot (IC-10a, ARCHITECTURE §4.3). Stateless — the deferred-faint list lives in the World (AD-35).
    /// <para><see cref="ApplyDamage"/>: 1. HP −= min(amount, HP), HpChanged(cause) → 2. <see cref="RuleSet.DamageListeners"/>
    /// in Order (asleep removal 100 → AI 200 → boss phase 300) → 3. at HP 0: deferred (an attack action) →
    /// <c>w.AddPendingFaint(target, cause, source?.SpeciesId, detailId)</c>, otherwise the faint is handled at once.</para>
    /// <para>Faint (R-010, R-027): the hero → <see cref="IReviver.TryRevive"/>; if that fails <c>w.EndInDefeat(cause,
    /// sourceSpeciesId, detailId)</c> — the values of the damage that brought HP to 0 — and, if that ended the run,
    /// CreatureFainted (the hero stays in the World; no RunEnded, no Run.Result/DeathCause writes — the Session announces
    /// the end, AD-35). An ally → CreatureFainted, removed from the floor and the party (CreatureRemoved Fainted), its knot
    /// falls on its cell (ItemPlaced KnotFall). A wild → CreatureFainted, removed (a focus on it is cleared — FocusChanged),
    /// then a boss → <see cref="IBossRules.OnDefeated"/>, a summon → nothing, any other → <see cref="RuleSet.KillRewards"/>
    /// in Order (experience 100 → drop 200). Once the run has ended nothing more is processed.</para>
    /// </summary>
    public sealed class CombatRules : ICombatRules
    {
        /// <summary>The hero's (or anyone's) basic attack on <paramref name="target"/> (R-003, R-008 bump): the full move
        /// pipeline with the basic attack, time 1.0 (ActionKind.Attack). Does not touch World.LastHeroTargetId (AD-27).</summary>
        public void Bump(World w, Creature attacker, Creature target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (attacker == null) throw new ArgumentNullException(nameof(attacker));
            if (target == null) throw new ArgumentNullException(nameof(target));
            MoveDef bump = w.Content.Move(MoveDef.BumpId);
            MoveUse.Perform(w, attacker, bump, target.Pos, new[] { target }, RuleCosts.Attack);
        }

        /// <summary>The single damage entry (class summary). amount ≤ 0 or a target already at 0 HP → nothing.</summary>
        public void ApplyDamage(World w, Creature target, int amount, HpCause cause, Creature source, string detailId, bool deferFaint)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (amount <= 0 || target.Hp <= 0) return;
            int lost = Math.Min(amount, target.Hp);
            target.Hp -= lost;
            w.Emit(new HpChangedEvent(w.Now, target.Id, -lost, target.Hp, target.MaxHp, cause));
            IList<IDamageListener> listeners = w.Rules.DamageListeners;
            for (int i = 0; i < listeners.Count; i++)
            {
                if (w.Run.Ended) break;
                listeners[i].OnDamaged(w, target, lost, source, cause);
            }
            if (target.Hp > 0) return;
            string sourceSpeciesId = source?.SpeciesId;
            if (deferFaint) w.AddPendingFaint(new PendingFaint(target.Id, cause, sourceSpeciesId, detailId));
            else ResolveFaint(w, target, cause, sourceSpeciesId, detailId, source);
        }

        /// <summary>HP += amount up to the maximum; HpChanged only when HP changed. A creature at 0 HP is not healed.</summary>
        public void Heal(World w, Creature target, int amount, HpCause cause)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (amount <= 0 || target.Hp <= 0) return;
            int max = target.MaxHp;
            int hp = Math.Min(max, target.Hp + amount);
            int delta = hp - target.Hp;
            if (delta <= 0) return;
            target.Hp = hp;
            w.Emit(new HpChangedEvent(w.Now, target.Id, delta, hp, max, cause));
        }

        /// <summary>End of an action: the deferred faints in insertion (= target) order, no killer known.</summary>
        public void ResolvePendingFaints(World w) => ResolvePendingFaints(w, null);

        /// <summary>
        /// Takes the list (<c>w.TakePendingFaints()</c> — it is empty afterwards) and handles each entry whose creature is
        /// still there at 0 HP; once the run has ended the remaining entries are dropped. <paramref name="killer"/> (the
        /// acting creature, may be null) is passed to kill rewards and boss scripts.
        /// </summary>
        internal void ResolvePendingFaints(World w, Creature killer)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            List<PendingFaint> list = w.TakePendingFaints();
            for (int i = 0; i < list.Count; i++)
            {
                if (w.Run.Ended) return;
                PendingFaint f = list[i];
                Creature c = w.Get(f.TargetId);
                if (c == null || c.Hp > 0) continue;
                ResolveFaint(w, c, f.Cause, f.SourceSpeciesId, f.DetailId, killer);
            }
        }

        // =====================================================================================
        // private
        // =====================================================================================

        private static void ResolveFaint(World w, Creature c, HpCause cause, string sourceSpeciesId, string detailId, Creature killer)
        {
            if (w.Run.Ended || w.Get(c.Id) != c) return;
            switch (c.Side)
            {
                case Side.Hero:
                    if (w.Rules.Reviver.TryRevive(w, c)) return;
                    // AD-35: the structured record only; false (already ended) → nothing.
                    if (w.EndInDefeat(cause, sourceSpeciesId, detailId))
                        w.Emit(new CreatureFaintedEvent(w.Now, c.Id, c.SpeciesId, c.Side, c.Pos, cause));
                    return;
                case Side.Ally:
                    AllyFaints(w, c, cause);
                    return;
                default:
                    WildFaints(w, c, cause, killer);
                    return;
            }
        }

        /// <summary>R-010 / F-008 AC-07: leaves the party for good; the knot falls on its cell.</summary>
        private static void AllyFaints(World w, Creature c, HpCause cause)
        {
            Pos cell = c.Pos;
            string knot = c.KnotId;
            w.RemoveCreature(c, RemovalReason.Fainted);
            w.Emit(new CreatureFaintedEvent(w.Now, c.Id, c.SpeciesId, Side.Ally, cell, cause));
            w.Emit(new CreatureRemovedEvent(w.Now, c.Id, RemovalReason.Fainted));
            if (knot == null || w.Floor == null) return;
            c.KnotId = null;
            w.Floor.PutItem(cell, knot, 1);
            w.Emit(new ItemPlacedEvent(w.Now, cell, knot, 1, PlaceReason.KnotFall));
        }

        /// <summary>R-010: removed; boss → boss script, summon → nothing, other wilds → kill rewards (R-012 → R-024).</summary>
        private static void WildFaints(World w, Creature c, HpCause cause, Creature killer)
        {
            Pos cell = c.Pos;
            w.RemoveCreature(c, RemovalReason.Fainted);
            w.Emit(new CreatureFaintedEvent(w.Now, c.Id, c.SpeciesId, c.Side, cell, cause));
            w.Emit(new CreatureRemovedEvent(w.Now, c.Id, RemovalReason.Fainted));
            if (w.Party.FocusId == c.Id)
            {
                // R-016: a focus target that fainted is released (World.RemoveCreature leaves focus to the rules).
                w.Party.FocusId = null;
                w.Party.FocusUnseenTurns = 0;
                w.Emit(new FocusChangedEvent(w.Now, null));
            }
            if (c.IsBoss)
            {
                w.Rules.Boss.OnDefeated(w, c, killer);
                return;
            }
            if (c.IsSummon) return;
            IList<IKillReward> rewards = w.Rules.KillRewards;
            for (int i = 0; i < rewards.Count; i++)
            {
                if (w.Run.Ended) return;
                rewards[i].OnWildFainted(w, c, killer);
            }
        }
    }
}
