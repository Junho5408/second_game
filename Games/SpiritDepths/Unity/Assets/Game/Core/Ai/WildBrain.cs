using System;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Rules.Movement;
using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Ai
{
    /// <summary>
    /// Brain "wild" (R-017, AD-08, IC-11) for every non-boss wild, summons included. Stateless; all AI state is on the creature
    /// (<see cref="Creature.Ai"/>, AiGoal, LastSeen, InvestigateWaits, FleeUntil, TraitFleeUsed).
    /// <para>Turn start (R-017 "전환 시점"): scared (status) → 도망; 도망 that is over (no scared status and the trait flee time
    /// reached) → 쫓음. Then by state, a transition at turn start is followed by the new state's action in the same turn:</para>
    /// <list type="bullet">
    /// <item>자는 중: a party member visible → d100 ≤ wakePct → 쫓음; the turn is a wait either way. Nobody visible → wait, no roll.</item>
    /// <item>돌아다님: someone visible → 쫓음. Otherwise one step toward the goal; no goal / arrived → a new goal (progress stream,
    /// uniform among floor-like cells other than its own with a finite walking distance, (y, x) order) and one step toward it.
    /// No candidate → wait and drop the goal (AD-08).</item>
    /// <item>쫓음: target = <see cref="Perception.ChaseTarget"/>, last seen cell = its cell; self heal (hp% ≤ allyHealHpPct) →
    /// self buff (a party member visible within buffRange) → R-018 → one step toward the target → wait. Nobody visible →
    /// 살핌 (goal = last seen cell; the count restarts only for a different goal) and act as 살핌.</item>
    /// <item>살핌: someone visible → 쫓음. investigateWaits waits counted → 돌아다님 (goal dropped) and act. Otherwise arrived at
    /// the goal or no candidate (AD-08) → wait and count +1; else one step. The count is "waits without seeing a party
    /// member" (R-017): seeing one, an alarm or a new goal resets it; an unseen hit (쫓음 → 살핌, same goal) does not.</item>
    /// <item>도망: away from the nearest party member (Chebyshev; the adjacent cell with the largest distance that increases it →
    /// largest d² to it → direction order); none → R-018 on an adjacent party member (nearest first); else wait.</item>
    /// </list>
    /// Wilds never use stairs or items and walk over traps without triggering them (that is the traps module's rule).
    /// </summary>
    public sealed class WildBrain : IAiBrain
    {
        public void TakeTurn(World w, Creature self)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (self == null) throw new ArgumentNullException(nameof(self));
            UpdateFlee(w, self);
            switch (self.Ai)
            {
                case WildAiState.Sleeping:
                    SleepingTurn(w, self);
                    return;
                case WildAiState.Fleeing:
                    FleeTurn(w, self);
                    return;
                case WildAiState.Wandering:
                {
                    Creature seen = Perception.ChaseTarget(w, self);
                    if (seen != null)
                    {
                        Perception.BecomeHunting(w, self, null);
                        HuntTurn(w, self, seen);
                        return;
                    }
                    WanderTurn(w, self);
                    return;
                }
                case WildAiState.Investigating:
                {
                    Creature seen = Perception.ChaseTarget(w, self);
                    if (seen != null)
                    {
                        Perception.BecomeHunting(w, self, null);
                        HuntTurn(w, self, seen);
                        return;
                    }
                    if (self.InvestigateWaits >= w.Content.Balance.Get("investigateWaits"))
                    {
                        StartWandering(w, self);
                        WanderTurn(w, self);
                        return;
                    }
                    InvestigateTurn(w, self);
                    return;
                }
                default: // Hunting
                {
                    Creature seen = Perception.ChaseTarget(w, self);
                    if (seen != null)
                    {
                        HuntTurn(w, self, seen);
                        return;
                    }
                    StartInvestigating(w, self, self.LastSeen ?? self.Pos);
                    InvestigateTurn(w, self);
                    return;
                }
            }
        }

        // =====================================================================================
        // states
        // =====================================================================================

        /// <summary>Scared → 도망; 도망 over (no scared, trait flee time reached) → 쫓음 (last seen by ①/③).</summary>
        private static void UpdateFlee(World w, Creature self)
        {
            if (self.HasStatus(StatusIds.Scared))
            {
                if (self.Ai != WildAiState.Fleeing)
                {
                    self.AiGoal = null;
                    Perception.SetState(w, self, WildAiState.Fleeing);
                }
                return;
            }
            if (self.Ai != WildAiState.Fleeing) return;
            if (self.FleeUntil.HasValue && w.Now < self.FleeUntil.Value) return;
            self.FleeUntil = null;
            Perception.BecomeHunting(w, self, null);
        }

        private static void SleepingTurn(World w, Creature self)
        {
            // R-017: only a visible party member makes it roll (F-010 AC-13); the waking turn is a wait.
            if (Perception.ChaseTarget(w, self) != null && w.Progress.Chance(w.Content.Balance.Get("wakePct")))
            {
                Perception.BecomeHunting(w, self, null);
            }
            AiActions.Wait(w, self);
        }

        /// <summary>쫓음 with a visible target (R-017, R-018).</summary>
        internal static void HuntTurn(World w, Creature self, Creature target)
        {
            self.LastSeen = target.Pos;
            self.InvestigateWaits = 0; // a party member is seen: the 살핌 count starts over
            if (AiActions.TryHealSelf(w, self)) return;
            if (AiActions.TrySelfBuff(w, self, PartyMemberSeenWithin(w, self, w.Content.Balance.Get("buffRange")))) return;
            AiActions.AttackOrApproach(w, self, target);
        }

        private static void InvestigateTurn(World w, Creature self)
        {
            Pos goal = self.AiGoal ?? self.Pos;
            self.AiGoal = goal;
            StepOutcome o = AiActions.StepToward(w, self, goal);
            if (o == StepOutcome.Stepped) return;
            AiActions.Wait(w, self);
            // R-017 arrived waits + AD-08 no-candidate waits count; an icebound wait (Frozen) does not (review 008 B-1).
            if (o == StepOutcome.Arrived || o == StepOutcome.NoCandidate) self.InvestigateWaits++;
        }

        private static void WanderTurn(World w, Creature self)
        {
            if (self.AiGoal.HasValue)
            {
                StepOutcome o = AiActions.StepToward(w, self, self.AiGoal.Value);
                if (o == StepOutcome.Stepped) return;
                if (o == StepOutcome.Frozen)
                {
                    AiActions.Wait(w, self); // icebound: keep the goal, no new draw (review 008 B-1)
                    return;
                }
                if (o == StepOutcome.NoCandidate)
                {
                    // AD-08: wait and drop the goal; the next turn picks a new one.
                    self.AiGoal = null;
                    AiActions.Wait(w, self);
                    return;
                }
            }
            Pos? goal = PickWanderGoal(w, self);
            self.AiGoal = goal;
            if (!goal.HasValue)
            {
                AiActions.Wait(w, self);
                return;
            }
            StepOutcome first = AiActions.StepToward(w, self, goal.Value);
            if (first == StepOutcome.Stepped) return;
            if (first != StepOutcome.Frozen) self.AiGoal = null; // AD-08 (an icebound wild keeps the new goal)
            AiActions.Wait(w, self);
        }

        private static void FleeTurn(World w, Creature self)
        {
            Creature from = Perception.NearestPartyMember(w, self);
            if (from == null)
            {
                AiActions.Wait(w, self);
                return;
            }
            if (TryFleeStep(w, self, from)) return;
            // "인접 파티원 공격": `from` is the nearest member (ties: party order), so if any member is adjacent, `from` is.
            if (Pos.Chebyshev(self.Pos, from.Pos) == 1)
            {
                ActionChoice choice = ActionScoring.Choose(w, self, from);
                if (choice.HasAction)
                {
                    ActionScoring.Perform(w, self, from, choice);
                    return;
                }
            }
            AiActions.Wait(w, self);
        }

        // =====================================================================================
        // helpers
        // =====================================================================================

        /// <summary>쫓음 → 살핌. A different goal starts the count over; the same goal keeps it (see
        /// <see cref="Perception.BecomeHunting"/>).</summary>
        private static void StartInvestigating(World w, Creature self, Pos goal)
        {
            if (self.AiGoal != goal) self.InvestigateWaits = 0;
            self.AiGoal = goal;
            Perception.SetState(w, self, WildAiState.Investigating);
        }

        private static void StartWandering(World w, Creature self)
        {
            self.AiGoal = null;
            self.InvestigateWaits = 0;
            Perception.SetState(w, self, WildAiState.Wandering);
        }

        /// <summary>A party member the wild sees within Chebyshev <paramref name="range"/>.</summary>
        internal static bool PartyMemberSeenWithin(World w, Creature self, int range)
        {
            var party = w.PartyOrder;
            for (int i = 0; i < party.Count; i++)
            {
                if (Pos.Chebyshev(self.Pos, party[i].Pos) <= range && w.Sees(self, party[i])) return true;
            }
            return false;
        }

        /// <summary>
        /// R-017 돌아다님 goal: uniform (progress stream <c>Below</c>, never a forced roll — AD-17) among floor-like cells other
        /// than its own with a finite walking distance from its own cell, in (y, x) order. None → null (no roll).
        /// <para>Performance (SPIRITDEPTHS-033, AD-44 ②): the candidate set depends only on the terrain (walking distance
        /// ignores creatures), so it is read from the path buffer's walking-component snapshot (rebuilt only when the grid's
        /// Version changes) — same count, same <c>Below(count)</c> call, same k-th cell as the BFS + two scans below, which
        /// stay as the fallback for a wild standing on an impassable cell.</para>
        /// </summary>
        private static Pos? PickWanderGoal(World w, Creature self)
        {
            TileGrid g = w.Floor.Grid;
            DistanceField walk = w.PathBuffer;
            int candidates = walk.WalkCandidateCount(g, self.Pos);
            if (candidates >= 0)
            {
                if (candidates == 0) return null;
                return walk.WalkCandidateAt(g, self.Pos, w.Progress.Below(candidates));
            }
            return PickWanderGoalByScan(w, self, g, walk);
        }

        /// <summary>The plain form of <see cref="PickWanderGoal"/>: walking-distance BFS from its own cell, count, roll, pick.</summary>
        private static Pos? PickWanderGoalByScan(World w, Creature self, TileGrid g, DistanceField walk)
        {
            walk.ComputeWalk(g, self.Pos, null);
            int count = 0;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    if (IsWanderGoal(g, walk, self, new Pos(x, y))) count++;
                }
            }
            if (count == 0) return null;
            int k = w.Progress.Below(count);
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    if (!IsWanderGoal(g, walk, self, p)) continue;
                    if (k == 0) return p;
                    k--;
                }
            }
            return null;
        }

        private static bool IsWanderGoal(TileGrid g, DistanceField walk, Creature self, Pos p) =>
            p != self.Pos && Tiles.IsFloorLike(g[p]) && walk[p] != DistanceField.Unreachable;

        /// <summary>도망 step: an adjacent cell the wild may enter (AD-09 wild policy) whose distance to <paramref name="from"/>
        /// is larger than now; best = largest distance → largest d² → direction order. True if it stepped. An icebound wild
        /// cannot step (R-009 "이동 없이 행동"): it falls through to attacking an adjacent party member, else it waits.</summary>
        private static bool TryFleeStep(World w, Creature self, Creature from)
        {
            Func<Pos, bool> blocked = MovePolicy.ForWild(w, self);
            int now = Pos.Chebyshev(self.Pos, from.Pos);
            bool found = false;
            Dir bestDir = Dir.N;
            int bestDist = now;
            int bestD2 = -1;
            for (int i = 0; i < Dirs.All.Count; i++)
            {
                Dir d = Dirs.All[i];
                Pos n = self.Pos.Step(d);
                if (blocked(n)) continue;
                int dist = Pos.Chebyshev(n, from.Pos);
                if (dist <= now) continue;
                int d2 = Pos.DistSq(n, from.Pos);
                if (dist > bestDist || (dist == bestDist && d2 > bestD2))
                {
                    found = true;
                    bestDir = d;
                    bestDist = dist;
                    bestD2 = d2;
                }
            }
            if (!found || self.HasStatus(StatusIds.Icebound)) return false;
            if (!MovementRules.Step(w, self, bestDir)) return false;
            ActionClock.Spend(w, self, RuleCosts.Move, ActionKind.Move);
            return true;
        }
    }
}
