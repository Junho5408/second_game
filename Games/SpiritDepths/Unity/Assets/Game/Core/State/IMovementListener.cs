using SpiritDepths.Core.Events;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>Called when a creature enters a cell (step, swap, Travel step, teleport arrival), ordered by Order. Stateless.</summary>
    public interface IMovementListener
    {
        int Order { get; }

        void OnEntered(World w, Creature c, Pos from, Pos to, MoveKind how);
    }
}
