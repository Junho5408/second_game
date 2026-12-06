using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Rules.Growth;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    public static partial class RuleSetFactory
    {
        /// <summary>P08 growth module (IC-08, IC-10d, AD-31): the growth slot, the experience kill reward (Order 100) and the
        /// LearnChoice command handler.</summary>
        static partial void InstallGrowth(RuleSet r)
        {
            r.MarkInstalled("growth");
            r.Growth = new GrowthSlot();
            r.KillRewards.Add(new ExpReward());
            r.CommandHandlers[CommandKind.LearnChoice] = new LearnChoiceHandler();
        }
    }
}
