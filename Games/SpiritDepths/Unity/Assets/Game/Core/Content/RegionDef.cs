using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>regions.json entry (DS-9).</summary>
    public sealed class RegionDef
    {
        public RegionDef(string id, string name, IReadOnlyList<int> floors, IReadOnlyList<WeightedId> roomDeck, IReadOnlyList<WeightedId> trapDeck, string paletteId, string musicId)
        {
            Id = id;
            Name = name;
            Floors = ContentLists.Of(floors);
            RoomDeck = ContentLists.Of(roomDeck);
            TrapDeck = ContentLists.Of(trapDeck);
            PaletteId = paletteId;
            MusicId = musicId;
        }

        public string Id { get; }

        public string Name { get; }

        public IReadOnlyList<int> Floors { get; }

        public IReadOnlyList<WeightedId> RoomDeck { get; }

        public IReadOnlyList<WeightedId> TrapDeck { get; }

        public string PaletteId { get; }

        public string MusicId { get; }
    }
}
