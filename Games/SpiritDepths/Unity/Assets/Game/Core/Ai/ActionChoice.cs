using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Ai
{
    /// <summary>
    /// Result of <see cref="ActionScoring.Choose"/> (R-018). <see cref="HasAction"/> false = no candidate (the caller approaches
    /// or waits). <see cref="MoveId"/> is a move from the user's own slots, or <c>"bump"</c> (<see cref="Content.MoveDef.BumpId"/>)
    /// for the basic attack. <see cref="TargetCell"/> = the cell to aim at (melee/bolt/beam/basic attack: the target's cell;
    /// burst: null).
    /// </summary>
    public readonly struct ActionChoice
    {
        internal ActionChoice(string moveId, Pos? targetCell)
        {
            HasAction = moveId != null;
            MoveId = moveId;
            TargetCell = targetCell;
        }

        /// <summary>No usable move scored above 0.</summary>
        internal static ActionChoice None => default;

        public bool HasAction { get; }

        /// <summary>null when <see cref="HasAction"/> is false.</summary>
        public string MoveId { get; }

        /// <summary>null for a burst (and when there is no action).</summary>
        public Pos? TargetCell { get; }
    }
}
