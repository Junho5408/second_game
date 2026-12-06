using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Ai
{
    /// <summary>
    /// Brain "ally" (R-016 steps 2–5, IC-11). Step 1 (dazed/asleep → wait) is the turn engine's forced wait.
    /// <list type="number">
    /// <item value="2">a ready heal move (ally shape, healPct) and a party member in range/sight with hp% ≤ allyHealHpPct →
    /// heal the lowest hp% (ties: party order).</item>
    /// <item value="3">a ready self buff it does not have and a party-visible wild within buffRange → use it.</item>
    /// <item value="4">target candidates (wilds in party vision): the focus target if it is visible (only it); otherwise by mode —
    /// 따라와: distance to the hero ≤ followTargetRange or adjacent to this ally; 싸워: all; 기다려: reachable without moving
    /// (a known move or the basic attack). Target = the focus, else the smallest walking distance (공통 약속 "걸음 거리")
    /// → lower hp% → creation order. R-018 from the current cell; nothing usable → one step toward it
    /// (기다려 without focus → wait).</item>
    /// <item value="5">no candidate: 따라와·싸워 → one step toward the hero when the distance is &gt; allyFollowDistance, else
    /// wait; 기다려 → wait.</item>
    /// </list>
    /// Movement uses the party policy (party-visible creatures and revealed traps block, AD-09). Allies never pick up, use items
    /// or take stairs.
    /// </summary>
    public sealed class AllyBrain : IAiBrain
    {
        public void TakeTurn(World w, Creature self)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (self == null) throw new ArgumentNullException(nameof(self));
            if (AiActions.TryHealParty(w, self)) return;
            if (AiActions.TrySelfBuff(w, self, VisibleWildWithin(w, self, w.Content.Balance.Get("buffRange")))) return;

            bool focused;
            Creature target = PickTarget(w, self, out focused);
            PartyMode mode = w.Party.Mode;
            if (target != null)
            {
                ActionChoice choice = ActionScoring.Choose(w, self, target);
                if (choice.HasAction)
                {
                    ActionScoring.Perform(w, self, target, choice);
                    return;
                }
                if (mode == PartyMode.Hold && !focused)
                {
                    AiActions.Wait(w, self);
                    return;
                }
                AiActions.StepOrWait(w, self, target.Pos);
                return;
            }
            Creature hero = w.Hero;
            if (mode != PartyMode.Hold && hero != null && Pos.Chebyshev(self.Pos, hero.Pos) > w.Content.Balance.Get("allyFollowDistance"))
            {
                AiActions.StepOrWait(w, self, hero.Pos);
                return;
            }
            AiActions.Wait(w, self);
        }

        // =====================================================================================
        // internal
        // =====================================================================================

        /// <summary>R-016 step 4 target (class summary); none → null. <paramref name="focused"/> = the focus target was chosen.</summary>
        internal static Creature PickTarget(World w, Creature self, out bool focused)
        {
            focused = false;
            Party party = w.Party;
            if (party.FocusId.HasValue)
            {
                Creature f = w.Get(party.FocusId.Value);
                if (f != null && f.Side == Side.Wild && w.IsPartyVisible(f.Pos))
                {
                    focused = true;
                    return f;
                }
            }
            Creature hero = w.Hero;
            int followRange = w.Content.Balance.Get("followTargetRange");
            IReadOnlyList<Creature> all = w.Creatures;
            Creature best = null;
            int bestWalk = int.MaxValue;
            int bestPct = int.MaxValue;
            DistanceField walk = null;
            for (int i = 0; i < all.Count; i++) // Id order = creation order (last tie-break)
            {
                Creature c = all[i];
                if (c.Side != Side.Wild || !w.IsPartyVisible(c.Pos)) continue;
                if (!IsCandidate(w, self, hero, c, party.Mode, followRange)) continue;
                if (walk == null)
                {
                    walk = w.PathBuffer;
                    walk.ComputeWalk(w.Floor.Grid, self.Pos, null); // walking distance from the ally (only walls/secret doors block)
                }
                int dist = walk[c.Pos];
                int pct = AiActions.HpPct(c);
                if (best == null || dist < bestWalk || (dist == bestWalk && pct < bestPct))
                {
                    best = c;
                    bestWalk = dist;
                    bestPct = pct;
                }
            }
            return best;
        }

        // =====================================================================================
        // private
        // =====================================================================================

        private static bool IsCandidate(World w, Creature self, Creature hero, Creature wild, PartyMode mode, int followRange)
        {
            switch (mode)
            {
                case PartyMode.Fight:
                    return true;
                case PartyMode.Hold:
                    return ActionScoring.CanReach(w, self, wild);
                default: // Follow
                    return (hero != null && Pos.Chebyshev(hero.Pos, wild.Pos) <= followRange) || Pos.Chebyshev(self.Pos, wild.Pos) <= 1;
            }
        }

        /// <summary>A wild in party vision within Chebyshev <paramref name="range"/> of the ally.</summary>
        private static bool VisibleWildWithin(World w, Creature self, int range)
        {
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                Creature c = all[i];
                if (c.Side == Side.Wild && Pos.Chebyshev(self.Pos, c.Pos) <= range && w.IsPartyVisible(c.Pos)) return true;
            }
            return false;
        }
    }
}
