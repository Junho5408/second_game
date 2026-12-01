using System;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Map
{
    /// <summary>공통 약속 "걸음 거리": 8-direction steps (diagonal 1); only Wall and SecretDoor (hidden) block.
    /// Creatures, traps and closed doors are ignored (measurement only).</summary>
    public static class WalkDistance
    {
        /// <summary>Steps from <paramref name="a"/> to <paramref name="b"/>; no path (or a cell outside the grid) →
        /// <see cref="DistanceField.Unreachable"/>. Allocates a field per call — hot paths should keep a <see cref="DistanceField"/>.</summary>
        public static int Between(TileGrid grid, Pos a, Pos b)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (!grid.InBounds(a) || !grid.InBounds(b)) return DistanceField.Unreachable;
            if (a == b) return 0;
            var field = new DistanceField(grid.Width, grid.Height);
            field.ComputeWalk(grid, b, a);
            return field[a];
        }
    }
}
