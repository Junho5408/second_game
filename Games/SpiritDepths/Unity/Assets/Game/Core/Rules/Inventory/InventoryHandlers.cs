using SpiritDepths.Core.Commands;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Inventory
{
    // The four bag command handlers owned by P08 (IC-08 "명령 처리기 소유": PickUp·Drop·UseItem·ChooseItemTarget).
    // Internal and stateless; one file because they are tiny (CODING_CONVENTION §1.1 applies to public types).

    /// <summary>PickUp — R-022, 1.0.</summary>
    internal sealed class PickUpHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => InventoryRules.ValidatePickUp(w);

        public void Execute(World w, Command c) => InventoryRules.PickUp(w);
    }

    /// <summary>Drop(bagSlot) — R-022, 1.0.</summary>
    internal sealed class DropHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => InventoryRules.ValidateDrop(w, c.BagSlot);

        public void Execute(World w, Command c) => InventoryRules.Drop(w, c.BagSlot);
    }

    /// <summary>UseItem(bagSlot, target) — R-022, 1.0 (the effect is the item's IItemEffect).</summary>
    internal sealed class UseItemHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => InventoryRules.ValidateUse(w, c.BagSlot, c.Target);

        public void Execute(World w, Command c) => InventoryRules.Use(w, c.BagSlot, c.Target);
    }

    /// <summary>ChooseItemTarget(choice) — R-022, time 0.</summary>
    internal sealed class ChooseItemTargetHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => InventoryRules.ValidateItemChoice(w, c.Choice);

        public void Execute(World w, Command c) => InventoryRules.ResolveItemChoice(w, c.Choice);
    }
}
