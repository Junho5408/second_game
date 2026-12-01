using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>One item placed by generation (diagnostics).</summary>
    public sealed class ItemPlacement
    {
        internal ItemPlacement(Pos cell, string itemId, PlacementSource source)
        {
            Cell = cell;
            ItemId = itemId;
            Source = source;
        }

        public Pos Cell { get; }

        public string ItemId { get; }

        public PlacementSource Source { get; }
    }
}
