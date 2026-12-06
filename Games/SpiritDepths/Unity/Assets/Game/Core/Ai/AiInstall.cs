using SpiritDepths.Core.Ai;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    public static partial class RuleSetFactory
    {
        /// <summary>P06 AI module (IC-08, IC-11): the three brains, the AI damage listener, the focus count phase and the
        /// party command handlers.</summary>
        static partial void InstallAi(RuleSet r)
        {
            r.MarkInstalled("ai");
            r.Brains["wild"] = new WildBrain();
            r.Brains["ally"] = new AllyBrain();
            r.Brains["boss"] = new BossBrain();
            r.DamageListeners.Add(new AiOnDamageListener());
            r.TimePhases.Add(new FocusPhase());
            r.CommandHandlers[CommandKind.SetPartyMode] = new SetPartyModeHandler();
            r.CommandHandlers[CommandKind.Focus] = new FocusHandler();
        }
    }
}
