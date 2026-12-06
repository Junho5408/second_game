using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Rules.Inventory;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Session
{
    public static partial class RuleSetFactory
    {
        /// <summary>P08 inventory module (IC-08, IC-10f): the PickUp / Drop / UseItem / ChooseItemTarget command handlers and
        /// the ribbon item effect.</summary>
        static partial void InstallInventory(RuleSet r)
        {
            r.MarkInstalled("inventory");
            r.CommandHandlers[CommandKind.PickUp] = new PickUpHandler();
            r.CommandHandlers[CommandKind.Drop] = new DropHandler();
            r.CommandHandlers[CommandKind.UseItem] = new UseItemHandler();
            r.CommandHandlers[CommandKind.ChooseItemTarget] = new ChooseItemTargetHandler();
            r.ItemEffects[RibbonEffect.ItemId] = new RibbonEffect();
        }
    }
}
