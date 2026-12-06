using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Rules.Status;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Ai
{
    /// <summary>Alarms, calls and scaring (R-017, IC-11) — called by the alarm trap and the call/dread charms (P09).</summary>
    public static class AlarmRules
    {
        /// <summary>
        /// Every non-boss wild that is 자는 중, 돌아다님 or 살핌 becomes 살핌 with goal <paramref name="goal"/> and count 0 (Id
        /// order; AiStateChanged when the state changed). 쫓음·도망 wilds and bosses are unchanged. Then
        /// AlarmRaised(<paramref name="cell"/>, affected Ids) — this method emits it, the caller does not.
        /// </summary>
        public static void Raise(World w, Pos cell, Pos goal)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            var affected = new List<int>();
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                Creature c = all[i];
                if (c.Side != Side.Wild || c.IsBoss) continue;
                if (c.Ai != WildAiState.Sleeping && c.Ai != WildAiState.Wandering && c.Ai != WildAiState.Investigating) continue;
                c.AiGoal = goal;
                c.InvestigateWaits = 0;
                Perception.SetState(w, c, WildAiState.Investigating);
                affected.Add(c.Id);
            }
            w.Emit(new AlarmRaisedEvent(w.Now, cell, affected));
        }

        /// <summary>
        /// Scared for <paramref name="turns"/> through the status rules (R-009: bosses and party members are immune →
        /// StatusResisted). Applied or restarted on a non-boss wild → 도망 at once (the next action time is kept).
        /// </summary>
        public static void Scare(World w, Creature wild, int turns)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (wild == null) throw new ArgumentNullException(nameof(wild));
            StatusApplyResult r = w.Rules.Status.Apply(w, wild, StatusIds.Scared, turns, null);
            if (r != StatusApplyResult.Applied && r != StatusApplyResult.Restarted) return;
            if (wild.Side != Side.Wild || wild.IsBoss) return;
            wild.AiGoal = null;
            Perception.SetState(w, wild, WildAiState.Fleeing);
        }
    }
}
