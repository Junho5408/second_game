using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Rules.Combat;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    public static partial class RuleSetFactory
    {
        /// <summary>P05 combat module (IC-08, IC-10a): the combat slot and the UseMove command handler.</summary>
        static partial void InstallCombat(RuleSet r)
        {
            r.MarkInstalled("combat");
            r.Combat = new CombatRules();
            r.CommandHandlers[CommandKind.UseMove] = new UseMoveHandler();
        }
    }
}
