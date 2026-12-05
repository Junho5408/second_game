using SpiritDepths.Core.Commands;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Combat
{
    /// <summary>UseMove(slot, target) for the hero (R-008, IC-08 "명령 처리기 소유": P05). Player-driven move choice (R-018 is
    /// for allies and wilds only). Rejections: NoMove / OnCooldown / NoTarget (state unchanged).</summary>
    internal sealed class UseMoveHandler : ICommandHandler
    {
        public RejectReason Validate(World w, Command c) => MoveUse.Validate(w, w.Hero, c.Slot, c.Cell);

        public void Execute(World w, Command c)
        {
            Creature hero = w.Hero;
            MoveUse.Execute(w, hero, hero.MoveSlots[c.Slot - 1], c.Cell);
        }
    }
}
