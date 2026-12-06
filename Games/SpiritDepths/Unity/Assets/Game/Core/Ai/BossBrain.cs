using System;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Ai
{
    /// <summary>
    /// Brain "boss" (R-017 보스 줄, R-026, IC-11). Only two states: 자는 중 and 쫓음 (any other stored state is treated as 쫓음).
    /// <list type="bullet">
    /// <item>자는 중: a party member visible → 쫓음 without a roll (last seen by R-017 ①); the turn is a wait either way.</item>
    /// <item>쫓음: first <see cref="IBossRules.TryScriptedAction"/> (R-026 forced moves come before R-018); then, with a visible
    /// target, the same hunt as a wild (last seen = target cell, self heal / self buff / R-018 / one step / wait). Nobody
    /// visible → one step toward the last seen cell; arrived (공통 약속) or no candidate → wait. Never 살핌·돌아다님·도망.</item>
    /// </list>
    /// Scared, alarms and calls do not affect bosses (<see cref="AlarmRules"/>; scared is boss-immune in statuses.json).
    /// </summary>
    public sealed class BossBrain : IAiBrain
    {
        public void TakeTurn(World w, Creature self)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (self == null) throw new ArgumentNullException(nameof(self));
            if (self.Ai == WildAiState.Sleeping)
            {
                if (Perception.ChaseTarget(w, self) != null) Perception.BecomeHunting(w, self, null); // R-017: no roll
                AiActions.Wait(w, self);
                return;
            }
            if (self.Ai != WildAiState.Hunting)
            {
                self.LastSeen = self.LastSeen ?? self.Pos;
                Perception.SetState(w, self, WildAiState.Hunting);
            }
            if (w.Rules.Boss.TryScriptedAction(w, self)) return;
            Creature seen = Perception.ChaseTarget(w, self);
            if (seen != null)
            {
                WildBrain.HuntTurn(w, self, seen);
                return;
            }
            // F-018 AC-11: go to the last seen cell and wait there, still hunting.
            AiActions.StepOrWait(w, self, self.LastSeen ?? self.Pos);
        }
    }
}
