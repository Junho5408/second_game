using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Map
{
    /// <summary>Sight blocking per cell (IC-06). The world implements it including door occupancy (an occupied door is open).</summary>
    public interface ISightBlocker
    {
        /// <summary>Called only for cells inside the grid.</summary>
        bool BlocksSight(Pos p);
    }
}
