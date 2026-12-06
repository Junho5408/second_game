using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Rules.Recruit;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    public static partial class RuleSetFactory
    {
        /// <summary>P08 recruit module (IC-08, IC-10e): the Release command handler. The recruit attempt itself is the ribbon
        /// item effect (InventoryInstall).</summary>
        static partial void InstallRecruit(RuleSet r)
        {
            r.MarkInstalled("recruit");
            r.CommandHandlers[CommandKind.Release] = new ReleaseHandler();
        }
    }
}
