using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Ai
{
    /// <summary>
    /// What a wild sees and the moment it starts hunting (R-017, IC-11). "A wild sees a party member" = that member's field of
    /// view holds the wild's cell (AD-14, <see cref="World.Sees"/> — vision is symmetric, wilds have no field of view of their own).
    /// </summary>
    public static class Perception
    {
        /// <summary>Party members (party order) the wild sees. Allocates a list — brains use <see cref="ChaseTarget"/>.</summary>
        public static IReadOnlyList<Creature> VisiblePartyMembers(World w, Creature wild)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (wild == null) throw new ArgumentNullException(nameof(wild));
            var list = new List<Creature>();
            IReadOnlyList<Creature> party = w.PartyOrder;
            for (int i = 0; i < party.Count; i++)
            {
                if (w.Sees(wild, party[i])) list.Add(party[i]);
            }
            return list.AsReadOnly();
        }

        /// <summary>R-017 쫓음 target: the visible party member with the smallest distance (Chebyshev); ties → party order
        /// (strict &lt; keeps the earlier). None visible → null.</summary>
        public static Creature ChaseTarget(World w, Creature wild)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (wild == null) throw new ArgumentNullException(nameof(wild));
            if (w.Floor == null) return null;
            Creature best = null;
            int bestDist = int.MaxValue;
            IReadOnlyList<Creature> party = w.PartyOrder;
            for (int i = 0; i < party.Count; i++)
            {
                Creature m = party[i];
                if (!w.Sees(wild, m)) continue;
                int d = Pos.Chebyshev(wild.Pos, m.Pos);
                if (d < bestDist)
                {
                    best = m;
                    bestDist = d;
                }
            }
            return best;
        }

        /// <summary>
        /// The wild becomes "쫓음" now (R-017 마지막 본 칸): ① a visible party member → the <see cref="ChaseTarget"/>'s cell;
        /// ② else the damage source's current cell (<paramref name="damageSource"/>, null = none); ③ else its own cell.
        /// AiStateChanged when the state changed. The next action time is not touched (a transition outside the wild's turn
        /// keeps it, R-017). The goal and the 살핌 wait count are kept: R-017 counts arrived waits "파티원을 못 본 채", so only
        /// seeing a party member (<see cref="WildBrain"/> 쫓음 turn), a new 살핌 goal or an alarm resets the count — a wild hit
        /// by an unseen burn tick while waiting at its goal keeps counting (F-010 AC-16).
        /// </summary>
        public static void BecomeHunting(World w, Creature wild, Creature damageSource)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (wild == null) throw new ArgumentNullException(nameof(wild));
            Creature seen = ChaseTarget(w, wild);
            wild.LastSeen = seen != null ? seen.Pos : damageSource != null ? damageSource.Pos : wild.Pos;
            SetState(w, wild, WildAiState.Hunting);
        }

        // =====================================================================================
        // internal
        // =====================================================================================

        /// <summary>Sets the AI state; AiStateChanged (after the change) only when it differs.</summary>
        internal static void SetState(World w, Creature c, WildAiState state)
        {
            if (c.Ai == state) return;
            WildAiState from = c.Ai;
            c.Ai = state;
            w.Emit(new AiStateChangedEvent(w.Now, c.Id, from, state));
        }

        /// <summary>The party member closest to <paramref name="c"/> (Chebyshev, ties party order), seen or not; none → null.</summary>
        internal static Creature NearestPartyMember(World w, Creature c)
        {
            Creature best = null;
            int bestDist = int.MaxValue;
            IReadOnlyList<Creature> party = w.PartyOrder;
            for (int i = 0; i < party.Count; i++)
            {
                int d = Pos.Chebyshev(c.Pos, party[i].Pos);
                if (d < bestDist)
                {
                    best = party[i];
                    bestDist = d;
                }
            }
            return best;
        }
    }
}
