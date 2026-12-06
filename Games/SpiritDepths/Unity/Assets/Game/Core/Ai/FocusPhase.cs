using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Ai
{
    /// <summary>
    /// TimePhases, Order <see cref="RuleOrder.FocusCount"/> (IC-11, R-016 집중 해제). At every whole time t (the engine also runs
    /// phases at fractional status-tick times — those are skipped): a focus target in party vision resets the count; out of
    /// party vision → count + 1, and at focusUnseenTurns consecutive whole times the focus is released (FocusChanged(null)).
    /// A focus whose creature is gone or no longer a wild (recruited) is released at the next whole time too (review 008 B-2).
    /// Announces no extra event times (<see cref="NextTime"/> = null).
    /// </summary>
    internal sealed class FocusPhase : ITimePhase
    {
        public int Order => RuleOrder.FocusCount;

        public GameTime? NextTime(World w, GameTime after) => null;

        public void Run(World w, GameTime t)
        {
            if (w.Run.Ended || !t.IsWhole) return;
            Party party = w.Party;
            if (!party.FocusId.HasValue) return;
            Creature c = w.Get(party.FocusId.Value);
            bool wild = c != null && c.Side == Side.Wild; // R-016 "집중 대상(야생 하나)": gone or recruited → released
            if (wild && w.IsPartyVisible(c.Pos))
            {
                party.FocusUnseenTurns = 0;
                return;
            }
            if (wild)
            {
                party.FocusUnseenTurns++;
                if (party.FocusUnseenTurns < w.Content.Balance.Get("focusUnseenTurns")) return;
            }
            PartyCommands.ClearFocus(w);
        }
    }
}
