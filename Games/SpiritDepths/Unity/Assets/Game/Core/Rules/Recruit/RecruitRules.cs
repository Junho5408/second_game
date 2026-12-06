using System;
using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Rules.Recruit
{
    /// <summary>
    /// Recruiting and releasing (IC-10e, R-015). Named RecruitRules, not Recruit: the namespace is Rules.Recruit (AD-20).
    /// Stateless. The ribbon item effect (Rules/Inventory) consumes the ribbon and spends the time; this class judges and
    /// applies the attempt. Recruiting goes through <see cref="World.SetSide"/> (party lists, vision; a focus on the creature
    /// is released by the AI focus phase because it is no longer a wild).
    /// </summary>
    public static class RecruitRules
    {
        /// <summary>Glossary "동료(최대 2)", R-015 PartyFull.</summary>
        internal const int MaxAllies = 2;

        private const int PercentBase = 100;
        private const int TenthsPerUnit = 10;

        /// <summary>
        /// R-015 chance (%) = clamp(recruitBase + floor((100 − hp%) × recruitHpFactorTenths / 10) + status bonus −
        /// recruitLevelPenalty × max(0, target Lv − hero Lv), recruitMin, recruitMax); hp% = floor(HP × 100 / max HP) with the
        /// wild correction; status bonus = recruitStatusBonus when asleep, dazed or icebound (any) or the AI is 자는 중.
        /// The info panel shows the same value (F-020 AC-03).
        /// </summary>
        public static int Chance(World w, Creature wild)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (wild == null) throw new ArgumentNullException(nameof(wild));
            BalanceDef b = w.Content.Balance;
            long hpPct = HpPercent(wild);
            int bonus = HasSleepLikeState(wild) ? b.Get("recruitStatusBonus") : 0;
            Creature hero = w.Hero;
            int above = hero != null ? Math.Max(0, wild.Level - hero.Level) : 0;
            // long (review 041 W-5): an edited HP far above max HP makes hp% huge; every legal value gives the int result.
            long raw = b.Get("recruitBase") + (PercentBase - hpPct) * b.Get("recruitHpFactorTenths") / TenthsPerUnit + bonus
                       - (long)b.Get("recruitLevelPenalty") * above;
            return (int)Math.Max(b.Get("recruitMin"), Math.Min(b.Get("recruitMax"), raw));
        }

        /// <summary>False for bosses, summons and species with recruitable = false (null → false).</summary>
        public static bool IsRecruitable(Creature wild) =>
            wild != null && !wild.IsBoss && !wild.IsSummon && wild.Species.Recruitable;

        /// <summary>
        /// Ribbon target check (R-015, R-029), in this order: not a wild adjacent (distance 1) to the hero → NoTarget (a
        /// <see cref="TargetKind.Cell"/> target means the creature on that cell); boss / summon / not recruitable →
        /// NotRecruitable; two allies already → PartyFull. Changes nothing.
        /// </summary>
        public static RejectReason Validate(World w, TargetRef target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            Creature hero = w.Hero;
            Creature c = Resolve(w, target);
            if (hero == null || c == null || c.Side != Side.Wild || Pos.Chebyshev(hero.Pos, c.Pos) != 1) return RejectReason.NoTarget;
            if (!IsRecruitable(c)) return RejectReason.NotRecruitable;
            if (w.Allies.Count >= MaxAllies) return RejectReason.PartyFull;
            return RejectReason.None;
        }

        /// <summary>The creature a ribbon target points at (creature Id, or the creature on a cell); none → null.</summary>
        internal static Creature Resolve(World w, TargetRef target)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            switch (target.Kind)
            {
                case TargetKind.Creature: return w.Get(target.CreatureId);
                case TargetKind.Cell: return w.Floor != null ? w.CreatureAt(target.Cell) : null;
                default: return null;
            }
        }

        /// <summary>
        /// One progress d100 ≤ <see cref="Chance"/> → success, otherwise failure (R-015). Call after <see cref="Validate"/>.
        /// <para>Success, in order: new Lv = min(target Lv, hero Lv), species kept; the creature joins the party at the end of
        /// the recruit order (World.SetSide → the current party mode applies), stats are recomputed without the wild
        /// correction at the new level, experience 0, wild AI fields reset → RecruitAttempted(success, new Lv); HP =
        /// max(1, floor(new max HP × hp% / 100)) with hp% taken before the change → HpChanged(Recruit); every status removed
        /// (StatusRemoved Recruit — removing dazed starts its immunity, R-009); moves, cooldowns and the next action time are
        /// kept; party vision and memory updated (VisionChanged).</para>
        /// <para>Failure: RecruitAttempted(failed, its level), asleep removed (StatusRemoved Recruit), AI 쫓음
        /// (<see cref="Perception.BecomeHunting"/> — AiStateChanged when it changed).</para>
        /// </summary>
        public static void Attempt(World w, Creature wild)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (wild == null) throw new ArgumentNullException(nameof(wild));
            int chance = Chance(w, wild);
            if (w.Progress.Chance(chance)) Succeed(w, wild, chance);
            else Fail(w, wild, chance);
        }

        /// <summary>
        /// Release(ally) (R-015, time 0): the ally leaves the floor for good (AllyReleased, CreatureRemoved Released); its knot
        /// goes into the bag, or onto the hero's cell when the bag has no room for it (ItemPlaced BagOverflow).
        /// </summary>
        public static void Release(World w, Creature ally)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (ally == null) throw new ArgumentNullException(nameof(ally));
            if (ally.Side != Side.Ally) throw new ArgumentException("#" + ally.Id + " is not an ally", nameof(ally));
            string knot = ally.KnotId;
            ally.KnotId = null;
            w.RemoveCreature(ally, RemovalReason.Released);
            w.Emit(new AllyReleasedEvent(w.Now, ally.Id));
            w.Emit(new CreatureRemovedEvent(w.Now, ally.Id, RemovalReason.Released));
            w.Emit(new VisionChangedEvent(w.Now));
            if (knot == null) return;
            int stackMax = w.Content.Item(knot).StackMax;
            if (w.Bag.CanAccept(knot, 1, stackMax) >= 1)
            {
                w.Bag.Add(knot, 1, stackMax);
                return;
            }
            Creature hero = w.Hero;
            if (hero == null || w.Floor == null) return;
            w.Floor.PutItem(hero.Pos, knot, 1);
            w.UpdateMemory();
            w.Emit(new ItemPlacedEvent(w.Now, hero.Pos, knot, 1, PlaceReason.BagOverflow));
        }

        /// <summary>Release check: <paramref name="allyId"/> is not an ally on the floor → NoTarget. Changes nothing.</summary>
        internal static RejectReason ValidateRelease(World w, int allyId)
        {
            Creature c = w.Get(allyId);
            return c != null && c.Side == Side.Ally ? RejectReason.None : RejectReason.NoTarget;
        }

        // =====================================================================================
        // private
        // =====================================================================================

        /// <summary>floor(HP × 100 / max HP) in long (review 041 W-5: HP up to World.HpLimit cannot overflow); max HP ≤ 0 → 100.</summary>
        private static long HpPercent(Creature c)
        {
            int max = c.MaxHp;
            return max > 0 ? (long)c.Hp * PercentBase / max : PercentBase;
        }

        /// <summary>R-015 status bonus: asleep, dazed or icebound, or the AI state 자는 중.</summary>
        private static bool HasSleepLikeState(Creature c) =>
            c.Ai == WildAiState.Sleeping || c.HasStatus(StatusIds.Asleep) || c.HasStatus(StatusIds.Dazed) || c.HasStatus(StatusIds.Icebound);

        private static void Succeed(World w, Creature c, int chance)
        {
            long hpPct = HpPercent(c); // R-015 step 3: hp% right before recruiting (wild values)
            int oldHp = c.Hp;
            Creature hero = w.Hero;
            int level = hero != null ? Math.Min(c.Level, hero.Level) : c.Level;
            w.SetSide(c, Side.Ally);
            c.Level = level;
            c.Exp = 0;
            ResetWildAi(c);
            w.Emit(new RecruitAttemptedEvent(w.Now, c.Id, chance, true, level));
            int max = c.MaxHp;
            // At most World.HpLimit (SPIRITDEPTHS-041: an edited HP far above max HP keeps its ratio up to the engine limit).
            c.Hp = (int)Math.Max(1, Math.Min(World.HpLimit, max * hpPct / PercentBase));
            w.Emit(new HpChangedEvent(w.Now, c.Id, c.Hp - oldHp, c.Hp, max, HpCause.Recruit));
            w.Rules.Status.RemoveAll(w, c, RemoveReason.Recruit);
            w.UpdateMemory();
            w.Emit(new VisionChangedEvent(w.Now));
        }

        private static void Fail(World w, Creature c, int chance)
        {
            w.Emit(new RecruitAttemptedEvent(w.Now, c.Id, chance, false, c.Level));
            if (c.HasStatus(StatusIds.Asleep)) w.Rules.Status.Remove(w, c, StatusIds.Asleep, RemoveReason.Recruit);
            Perception.BecomeHunting(w, c, w.Hero);
        }

        /// <summary>The wild-only AI fields (state, goal, last seen, investigate waits, flee end, trait-flee flag) go back to
        /// their defaults (a recruited ally equals one created as an ally; the
        /// state field is not used for allies). No event: AiStateChanged is a wild-AI event.</summary>
        private static void ResetWildAi(Creature c)
        {
            c.Ai = WildAiState.Wandering;
            c.AiGoal = null;
            c.LastSeen = null;
            c.InvestigateWaits = 0;
            c.FleeUntil = null;
            c.TraitFleeUsed = false; // review W-5 / BUG-SPIRITDEPTHS-010-1
        }
    }
}
