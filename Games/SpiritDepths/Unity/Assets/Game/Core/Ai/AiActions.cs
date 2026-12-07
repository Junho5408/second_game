using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Ai
{
    /// <summary>Outcome of <see cref="AiActions.StepToward"/>.</summary>
    internal enum StepOutcome
    {
        /// <summary>One step taken (move time spent).</summary>
        Stepped,

        /// <summary>Already at the goal (공통 약속 "도착") — nothing spent.</summary>
        Arrived,

        /// <summary>No candidate (or the step was refused because a creature the party policy could not see stands there) —
        /// nothing spent.</summary>
        NoCandidate,

        /// <summary>Icebound (R-009 "이동 없이 행동"), not arrived — nothing spent. Not "후보 없음": AD-08 does not apply, so
        /// 살핌 does not count it and 돌아다님 keeps its goal (review 008 B-1). No BFS is run.</summary>
        Frozen,
    }

    /// <summary>Building blocks shared by the brains (stateless). Every brain turn ends with exactly one time-spending call.</summary>
    internal static class AiActions
    {
        private const string HealEffect = "healPct";
        private const string SelfStatusEffect = "selfStatus";

        /// <summary>One wait: 1.0 × multipliers (R-016/R-017 "기다리기").</summary>
        internal static void Wait(World w, Creature c) => ActionClock.Wait(w, c);

        /// <summary>
        /// "한 칸 다가가기" toward <paramref name="goal"/> with the mover's policy (wild: every creature blocks, AD-09; party
        /// member: party-visible creatures and revealed traps). On a step: MovementRules.Step + the move cost (fast species 50%).
        /// </summary>
        internal static StepOutcome StepToward(World w, Creature c, Pos goal)
        {
            bool wild = c.Side == Side.Wild;
            if (c.HasStatus(StatusIds.Icebound))
            {
                Func<Pos, bool> policy = wild ? MovePolicy.ForWild(w, c) : MovePolicy.ForPartyMember(w, c);
                return IsArrived(w, c, goal, policy) ? StepOutcome.Arrived : StepOutcome.Frozen;
            }
            StepDecision d = wild ? ApproachWild(w, c, goal) : MovementRules.Approach(w, c, goal, MovePolicy.ForPartyMember(w, c));
            if (d.Kind == StepKind.Arrived) return StepOutcome.Arrived;
            if (d.Kind != StepKind.Step) return StepOutcome.NoCandidate;
            if (!MovementRules.Step(w, c, d.Dir)) return StepOutcome.NoCandidate; // a creature the party policy could not see
            ActionClock.Spend(w, c, RuleCosts.Move, ActionKind.Move);
            return StepOutcome.Stepped;
        }

        /// <summary>
        /// <c>MovementRules.Approach(w, c, goal, MovePolicy.ForWild(w, c))</c> with the same <see cref="StepDecision"/>, cheaper
        /// (SPIRITDEPTHS-033, AD-44 ①): the BFS reads a blocked-cell snapshot of the path buffer instead of calling the policy
        /// closure for every cell, and no closure is allocated. Why it is the same:
        /// <list type="bullet">
        /// <item>Same StepPlanner.Next call (Arrived checks, bounds, BFS, candidate order) — only the blocked function differs.</item>
        /// <item>ForWild(p) = outside the grid || !Tiles.Passable || CreatureAt(p) is another creature. The snapshot function =
        /// outside || !Tiles.Passable || p marked, marks = the cells of every listed creature other than the mover. For a
        /// cell ≠ the mover's cell these agree: CreatureAt answers from the creature list (index or scan, AD-43), so it is
        /// non-null there exactly when some listed creature stands there, and that creature is not the mover. The mover's
        /// own cell is never asked (the BFS treats it as passable, StepPlanner asks neighbours only).</item>
        /// <item>goalBlocked: Approach uses onGoal ≠ null && onGoal ≠ c && ForWild(goal); with a creature on an in-grid goal
        /// ForWild(goal) is true (impassable terrain or another creature), so it is onGoal ≠ null && onGoal ≠ c.</item>
        /// <item>Nothing moves between the marks and the decision (no callbacks run in between).</item>
        /// </list>
        /// No floor → <see cref="InvalidOperationException"/> as in Approach.
        /// </summary>
        internal static StepDecision ApproachWild(World w, Creature c, Pos goal)
        {
            FloorState floor = w.Floor ?? throw new InvalidOperationException("the world has no floor");
            TileGrid g = floor.Grid;
            Creature onGoal = g.InBounds(goal) ? w.CreatureAt(goal) : null;
            bool goalBlocked = onGoal != null && onGoal != c;
            DistanceField buffer = w.PathBuffer;
            Func<Pos, bool> blocked = buffer.BeginBlockedSnapshot(g);
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                Creature other = all[i];
                if (other != c) buffer.MarkBlocked(other.Pos);
            }
            return StepPlanner.Next(g, c.Pos, goal, blocked, goalBlocked, buffer);
        }

        /// <summary>공통 약속 "도착": on the goal, or next to it while a creature that blocks under the policy stands on it.</summary>
        private static bool IsArrived(World w, Creature c, Pos goal, Func<Pos, bool> policy)
        {
            if (c.Pos == goal) return true;
            if (Pos.Chebyshev(c.Pos, goal) != 1 || !w.Floor.Grid.InBounds(goal)) return false;
            Creature onGoal = w.CreatureAt(goal);
            return onGoal != null && onGoal != c && policy(goal);
        }

        /// <summary>StepToward, waiting 1.0 when no step was taken. True if a step was taken.</summary>
        internal static bool StepOrWait(World w, Creature c, Pos goal)
        {
            if (StepToward(w, c, goal) == StepOutcome.Stepped) return true;
            Wait(w, c);
            return false;
        }

        /// <summary>hp% = floor(HP × 100 / max HP) (R-015 definition), computed in long and capped at int.MaxValue (AD-66, review
        /// 041 W-5 — an edited save may hold HP up to World.HpLimit far above the maximum; the plain int cast wrapped to a
        /// negative hp% that passed every "hp% ≤ limit" heal check). Max HP ≤ 0 → 0. Every legal value gives the int result.</summary>
        internal static int HpPct(Creature c)
        {
            int max = c.MaxHp;
            return max <= 0 ? 0 : (int)Math.Min(int.MaxValue, (long)c.Hp * RuleCosts.PercentBase / max);
        }

        /// <summary>
        /// R-016 step 2 for an ally: the first ready heal move (ally shape with a healPct effect, slot order) that has a party
        /// member with hp% ≤ allyHealHpPct in range and sight → used on the lowest hp% one (ties: party order). True if used.
        /// </summary>
        internal static bool TryHealParty(World w, Creature self)
        {
            int limit = w.Content.Balance.Get("allyHealHpPct");
            IReadOnlyList<string> slots = self.MoveSlots;
            IReadOnlyList<Creature> party = w.PartyOrder;
            for (int i = 0; i < slots.Count; i++)
            {
                MoveDef move = HealMove(w, slots[i]);
                if (move == null) continue;
                Creature best = null;
                int bestPct = int.MaxValue;
                for (int p = 0; p < party.Count; p++)
                {
                    Creature m = party[p];
                    int pct = HpPct(m);
                    if (pct > limit || pct >= bestPct) continue; // strict: ties keep party order
                    if (MoveUse.ValidateMove(w, self, move.Id, m.Pos) != RejectReason.None) continue;
                    best = m;
                    bestPct = pct;
                }
                if (best == null) continue;
                MoveUse.Execute(w, self, move.Id, best.Pos);
                return true;
            }
            return false;
        }

        /// <summary>R-018 for a wild: a ready heal move on itself when its own hp% ≤ allyHealHpPct. True if used.</summary>
        internal static bool TryHealSelf(World w, Creature self)
        {
            if (HpPct(self) > w.Content.Balance.Get("allyHealHpPct")) return false;
            IReadOnlyList<string> slots = self.MoveSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                MoveDef move = HealMove(w, slots[i]);
                if (move == null) continue;
                if (MoveUse.ValidateMove(w, self, move.Id, self.Pos) != RejectReason.None) continue;
                MoveUse.Execute(w, self, move.Id, self.Pos);
                return true;
            }
            return false;
        }

        /// <summary>
        /// R-016 step 3 / R-018: the first ready self-buff move (self shape with a selfStatus effect, slot order) whose status
        /// the user does not have, when <paramref name="enemyNear"/> holds. True if used.
        /// </summary>
        internal static bool TrySelfBuff(World w, Creature self, bool enemyNear)
        {
            if (!enemyNear) return false;
            IReadOnlyList<string> slots = self.MoveSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null) continue;
                MoveDef move = w.Content.Move(slots[i]);
                if (move.Shape != MoveShape.Self) continue;
                string buff = SelfStatusOf(move);
                if (buff == null || self.HasStatus(buff)) continue;
                if (MoveUse.ValidateMove(w, self, move.Id, null) != RejectReason.None) continue;
                MoveUse.Execute(w, self, move.Id, null);
                return true;
            }
            return false;
        }

        /// <summary>R-018 then "한 칸 다가가기" toward the target, else wait (R-016 step 4 / R-017 쫓음).</summary>
        internal static void AttackOrApproach(World w, Creature self, Creature target)
        {
            ActionChoice choice = ActionScoring.Choose(w, self, target);
            if (choice.HasAction)
            {
                ActionScoring.Perform(w, self, target, choice);
                return;
            }
            StepOrWait(w, self, target.Pos);
        }

        // ---- private ----

        private static MoveDef HealMove(World w, string id)
        {
            if (id == null) return null;
            MoveDef move = w.Content.Move(id);
            if (move.Shape != MoveShape.Ally) return null;
            for (int i = 0; i < move.Effects.Count; i++)
            {
                if (string.Equals(move.Effects[i].Type, HealEffect, StringComparison.Ordinal)) return move;
            }
            return null;
        }

        private static string SelfStatusOf(MoveDef move)
        {
            for (int i = 0; i < move.Effects.Count; i++)
            {
                MoveEffectDef fx = move.Effects[i];
                if (string.Equals(fx.Type, SelfStatusEffect, StringComparison.Ordinal) && fx.StatusId != null) return fx.StatusId;
            }
            return null;
        }
    }
}
