using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Growth
{
    /// <summary>
    /// Experience, level-ups, the learn queue and evolution (IC-10d, R-012/R-013/R-014, AD-16). Named GrowthRules, not Growth:
    /// the namespace is Rules.Growth (AD-20). Stateless; all state is in the World.
    /// <para><see cref="GiveExp"/> (one member): Exp += amount, ExpGained(amount, Exp right after the gain) → while Exp ≥ need(L)
    /// and L &lt; maxLevel: an ally at or above the hero's <b>current</b> level stops with Exp = need(L) − 1 (the overflow is
    /// lost); otherwise Exp −= need(L), L + 1, LeveledUp(L, max HP delta), HpChanged(LevelUp) when the max HP grew, the
    /// species' learnset entries of level L are queued (definition order), then — once per call — a first-stage species at
    /// L ≥ evolveLevel evolves (Evolved, HpChanged(Evolve)) and the new species' entries of the same level L are queued.
    /// At maxLevel Exp stays 0. The queued moves are learned later by <see cref="ProcessLearnQueue"/> (AD-16: evolution events
    /// come before learn events).</para>
    /// </summary>
    public static class GrowthRules
    {
        private const int PercentBase = 100;

        /// <summary>
        /// R-012 kill experience: floor((killExpBase + wild Lv) × decay / 100), decay = the first progression.json row whose
        /// maxDiff ≥ (receiver Lv − wild Lv) (the last row has no maxDiff). Not for bosses (fixed reward, P10).
        /// </summary>
        public static int KillExp(int receiverLevel, int wildLevel, ProgressionDef p)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            int diff = receiverLevel - wildLevel;
            int pct = 0;
            for (int i = 0; i < p.Decay.Count; i++)
            {
                (int? maxDiff, int rowPct) = p.Decay[i];
                if (maxDiff.HasValue && diff > maxDiff.Value) continue;
                pct = rowPct;
                break;
            }
            return (p.KillExpBase + wildLevel) * pct / PercentBase;
        }

        /// <summary>
        /// R-012 for <paramref name="member"/> only (class summary). amount 0 → nothing. A wild (wilds never level, R-014) →
        /// <see cref="ArgumentException"/>; amount &lt; 0 → <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        public static void GiveExp(World w, Creature member, int amount)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (member == null) throw new ArgumentNullException(nameof(member));
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "experience must be >= 0");
            if (member.Side == Side.Wild) throw new ArgumentException("#" + member.Id + " is a wild — wilds do not gain experience", nameof(member));
            if (amount == 0) return;
            ProgressionDef p = w.Content.Progression;
            member.Exp = member.Level >= p.MaxLevel ? 0 : member.Exp + amount;
            w.Emit(new ExpGainedEvent(w.Now, member.Id, amount, member.Exp));
            bool evolved = false;
            while (member.Level < p.MaxLevel)
            {
                int need = w.Content.NeedExp(member.Level);
                if (member.Exp < need) break;
                if (member.Side == Side.Ally && AtAllyCap(w, member))
                {
                    member.Exp = need - 1; // R-012 ally cap: no level-up, the overflow is lost
                    break;
                }
                member.Exp -= need;
                LevelUp(w, member);
                QueueLearnset(w, member, member.Species, member.Level);
                if (!evolved && CanEvolve(w, member))
                {
                    Evolve(w, member);
                    evolved = true; // R-014: once, even over several levels
                    QueueLearnset(w, member, member.Species, member.Level); // same level in the new species' list
                }
            }
            if (member.Level >= p.MaxLevel) member.Exp = 0; // R-012: Lv 20 keeps 0
        }

        /// <summary>
        /// R-012 kill reward (KillRewards Order 100): every living party member in party order (hero → allies in recruit
        /// order) gets <see cref="KillExp"/> for its own level at that moment, one after another with its level-ups finished
        /// before the next (so an ally's cap sees the hero's new level).
        /// </summary>
        public static void AwardKill(World w, Creature wild)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (wild == null) throw new ArgumentNullException(nameof(wild));
            var members = new List<Creature>(w.PartyOrder);
            ProgressionDef p = w.Content.Progression;
            for (int i = 0; i < members.Count; i++)
            {
                if (w.Run.Ended) return;
                Creature m = members[i];
                if (m.Hp <= 0 || w.Get(m.Id) != m) continue;
                GiveExp(w, m, KillExp(m.Level, wild.Level, p));
            }
        }

        /// <summary>
        /// R-013 / AD-16: from the front of the queue — the member is gone (fainted, released) → dropped silently; it already
        /// knows the move → LearnSkipped(already known); an empty slot (first, slot order) → learned there (MoveLearned, slot
        /// 1..3, replaced null); all three slots full → <see cref="PendingState.LearnWaiting"/> = true,
        /// LearnChoiceRequired, stop. Already waiting → nothing (no second event).
        /// </summary>
        public static void ProcessLearnQueue(World w)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            PendingState pending = w.Pending;
            if (pending.LearnQueue.Count == 0)
            {
                pending.LearnWaiting = false;
                return;
            }
            if (pending.LearnWaiting) return;
            while (pending.LearnQueue.Count > 0)
            {
                LearnRequest r = pending.LearnQueue[0];
                Creature m = w.Get(r.MemberId);
                if (m == null || m.Side == Side.Wild || m.Hp <= 0)
                {
                    pending.DequeueLearn();
                    continue;
                }
                if (Knows(m, r.MoveId))
                {
                    pending.DequeueLearn();
                    w.Emit(new LearnSkippedEvent(w.Now, m.Id, r.MoveId, true));
                    continue;
                }
                int empty = FirstEmptySlot(m);
                if (empty >= 0)
                {
                    pending.DequeueLearn();
                    m.SetMoveSlot(empty, r.MoveId);
                    ClearCooldown(w, m, r.MoveId);
                    w.Emit(new MoveLearnedEvent(w.Now, m.Id, r.MoveId, empty + 1, null));
                    continue;
                }
                pending.LearnWaiting = true;
                w.Emit(new LearnChoiceRequiredEvent(w.Now, m.Id, r.MoveId));
                return;
            }
        }

        /// <summary>
        /// LearnChoice check (R-013, R-029): no pending learn choice → NoChoicePending; <paramref name="memberId"/> is not the
        /// member whose choice is due, or <paramref name="slotOrSkip"/> is not 1..3 / <see cref="Command.LearnSkip"/> →
        /// InvalidChoice (the choice stays). Changes nothing.
        /// </summary>
        public static RejectReason ValidateLearnChoice(World w, int memberId, int slotOrSkip)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            LearnRequest current = w.Pending.CurrentLearn;
            if (current == null) return RejectReason.NoChoicePending;
            if (memberId != current.MemberId) return RejectReason.InvalidChoice;
            Creature m = w.Get(memberId);
            if (m == null) return RejectReason.InvalidChoice;
            if (slotOrSkip != Command.LearnSkip && (slotOrSkip < 1 || slotOrSkip > m.MoveSlots.Count)) return RejectReason.InvalidChoice;
            return RejectReason.None;
        }

        /// <summary>
        /// Answers the pending choice (call after <see cref="ValidateLearnChoice"/>; time 0): the request leaves the queue and
        /// the wait ends. Skip → LearnSkipped(not already known); slot k → the move of slot k is forgotten and the new move
        /// takes its place without a cooldown (MoveLearned(k, replaced)). The rest of the queue is processed by the session
        /// afterwards (Rules.Growth.ProcessLearnQueue, ARCHITECTURE §4.1 step 4).
        /// </summary>
        public static void ResolveLearnChoice(World w, int memberId, int slotOrSkip)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (ValidateLearnChoice(w, memberId, slotOrSkip) != RejectReason.None)
                throw new InvalidOperationException("LearnChoice(#" + memberId + "," + slotOrSkip + ") is not valid now");
            LearnRequest r = w.Pending.DequeueLearn();
            w.Pending.LearnWaiting = false;
            Creature m = w.Get(memberId);
            if (slotOrSkip == Command.LearnSkip)
            {
                w.Emit(new LearnSkippedEvent(w.Now, m.Id, r.MoveId, false));
                return;
            }
            string replaced = m.MoveSlots[slotOrSkip - 1];
            m.SetMoveSlot(slotOrSkip - 1, r.MoveId);
            ClearCooldown(w, m, r.MoveId);
            w.Emit(new MoveLearnedEvent(w.Now, m.Id, r.MoveId, slotOrSkip, replaced));
        }

        /// <summary>
        /// Sets the level directly (helper for recruiting and the insight dew, no events, experience and moves untouched).
        /// <paramref name="keepHpRatio"/>: HP = max(1, floor(new max HP × hp% / 100)) with hp% = floor(HP × 100 / old max HP)
        /// (R-015 step 3); otherwise HP += max HP change, kept within 1..max HP. A level outside 1..maxLevel →
        /// <see cref="ArgumentOutOfRangeException"/>. Computed in long, so an HP up to <see cref="World.HpLimit"/> (above max
        /// HP) cannot overflow <c>HP × 100</c> (SPIRITDEPTHS-041); the results are the int formulas' for every legal HP.
        /// </summary>
        public static void SetLevel(World w, Creature c, int level, bool keepHpRatio)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (c == null) throw new ArgumentNullException(nameof(c));
            int max = w.Content.Progression.MaxLevel;
            if (level < 1 || level > max) throw new ArgumentOutOfRangeException(nameof(level), "level must be 1.." + max);
            int oldMax = c.MaxHp;
            long pct = oldMax > 0 ? (long)c.Hp * PercentBase / oldMax : PercentBase;
            c.Level = level;
            int newMax = c.MaxHp;
            long hp = keepHpRatio ? newMax * pct / PercentBase : (long)c.Hp + (newMax - oldMax);
            c.Hp = (int)Math.Max(1, Math.Min(newMax, hp));
        }

        // =====================================================================================
        // private
        // =====================================================================================

        /// <summary>R-012: an ally at or above the hero's current level (this event's hero level-ups already applied).</summary>
        private static bool AtAllyCap(World w, Creature ally)
        {
            Creature hero = w.Hero;
            return hero != null && ally.Level >= hero.Level;
        }

        /// <summary>L + 1; max HP growth is added to the current HP (R-005, R-012), up to <see cref="World.HpLimit"/>
        /// (SPIRITDEPTHS-041: only an edited save gets there; HpChanged carries the HP actually gained).</summary>
        private static void LevelUp(World w, Creature m)
        {
            int oldMax = m.MaxHp;
            m.Level += 1;
            int delta = m.MaxHp - oldMax;
            int gained = GainHp(m, delta);
            w.Emit(new LeveledUpEvent(w.Now, m.Id, m.Level, delta));
            if (delta > 0) w.Emit(new HpChangedEvent(w.Now, m.Id, gained, m.Hp, m.MaxHp, HpCause.LevelUp));
        }

        /// <summary>HP += <paramref name="delta"/> when it is positive, saturated at <see cref="World.HpLimit"/>; returns the HP
        /// actually gained (= delta for every legal HP).</summary>
        private static int GainHp(Creature m, int delta)
        {
            if (delta <= 0) return 0;
            int old = m.Hp;
            m.Hp = World.SaturatingAdd(old, delta, World.HpLimit);
            return m.Hp - old;
        }

        /// <summary>R-014: a first-stage species with an evolution, not a boss, at Lv ≥ evolveLevel.</summary>
        private static bool CanEvolve(World w, Creature m)
        {
            SpeciesDef s = m.Species;
            return !m.IsBoss && s.Stage == SpeciesStage.First && s.EvolvesToId != null && m.Level >= w.Content.Progression.EvolveLevel;
        }

        /// <summary>R-014: new species, same level; stats recomputed (permanent bonuses and knot kept), HP += max HP growth
        /// (up to <see cref="World.HpLimit"/>, SPIRITDEPTHS-041); moves, cooldowns and statuses kept.</summary>
        private static void Evolve(World w, Creature m)
        {
            string from = m.SpeciesId;
            int oldMax = m.MaxHp;
            m.SpeciesId = m.Species.EvolvesToId;
            int delta = m.MaxHp - oldMax;
            int gained = GainHp(m, delta);
            w.Emit(new EvolvedEvent(w.Now, m.Id, from, m.SpeciesId));
            if (delta > 0) w.Emit(new HpChangedEvent(w.Now, m.Id, gained, m.Hp, m.MaxHp, HpCause.Evolve));
        }

        /// <summary>R-013: the learnset entries of exactly <paramref name="level"/>, definition order.</summary>
        private static void QueueLearnset(World w, Creature m, SpeciesDef species, int level)
        {
            IReadOnlyList<LearnEntry> set = species.Learnset;
            for (int i = 0; i < set.Count; i++)
            {
                if (set[i].Level == level) w.Pending.EnqueueLearn(new LearnRequest(m.Id, set[i].MoveId));
            }
        }

        private static bool Knows(Creature m, string moveId)
        {
            for (int i = 0; i < m.MoveSlots.Count; i++)
            {
                if (string.Equals(m.MoveSlots[i], moveId, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        private static int FirstEmptySlot(Creature m)
        {
            for (int i = 0; i < m.MoveSlots.Count; i++)
            {
                if (m.MoveSlots[i] == null) return i;
            }
            return -1;
        }

        /// <summary>R-013 "새 기술 재사용 대기 없음": a cooldown left from an earlier time the move was known no longer applies.</summary>
        private static void ClearCooldown(World w, Creature m, string moveId)
        {
            if (m.CooldownReadyAt(moveId) > w.Now) m.SetCooldown(moveId, w.Now);
        }
    }
}
