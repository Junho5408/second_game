using SpiritDepths.Core.Commands;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Items
{
    // The three command handlers owned by P09 Items (IC-08 "명령 처리기 소유": Throw · Equip · Unequip). Internal and
    // stateless; one file because they are tiny (CODING_CONVENTION §1.1 applies to public types).

    internal sealed class ThrowHandler : ICommandHandler
    {
        /// <summary>A Throw without a cell → InvalidItemTarget.</summary>
        public RejectReason Validate(World w, Command c) =>
            c.Cell.HasValue ? ItemRules.ValidateThrow(w, c.BagSlot, c.Cell.Value) : RejectReason.InvalidItemTarget;

        public void Execute(World w, Command c) => ItemRules.Throw(w, c.BagSlot, c.Cell.Value);
    }

    internal sealed class EquipHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => ItemRules.ValidateEquip(w, c.BagSlot, c.CreatureId);

        public void Execute(World w, Command c) => ItemRules.Equip(w, c.BagSlot, c.CreatureId);
    }

    internal sealed class UnequipHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => ItemRules.ValidateUnequip(w, c.CreatureId);

        public void Execute(World w, Command c) => ItemRules.Unequip(w, c.CreatureId);
    }
}
