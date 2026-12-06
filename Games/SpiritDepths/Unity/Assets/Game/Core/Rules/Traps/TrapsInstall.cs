using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Rules.Traps;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    public static partial class RuleSetFactory
    {
        /// <summary>P09 traps module (IC-10g): the trap trigger (MovementListener 100) with the four trap behaviours (a TrapEffect
        /// sub-catalog), manual discovery (MovementListener 300) and the Search command handler.</summary>
        static partial void InstallTraps(RuleSet r)
        {
            r.MarkInstalled("traps");
            var effects = new TrapEffectCatalog();
            r.SubCatalogs.Add(effects);
            r.MovementListeners.Add(new TrapTriggerListener(effects));
            r.MovementListeners.Add(new ManualDiscoveryListener());
            r.CommandHandlers[CommandKind.Search] = new SearchHandler();
        }
    }
}
