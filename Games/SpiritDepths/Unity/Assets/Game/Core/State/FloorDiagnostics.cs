using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace SpiritDepths.Core.State
{
    /// <summary>Generation diagnostics of a floor (C-02, DS-20 FLOOR "diagnostics"). Written by the generator (P07).</summary>
    public sealed class FloorDiagnostics
    {
        private readonly List<RoomInfo> _rooms = new List<RoomInfo>();
        private readonly Dictionary<string, int> _deckDraws = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<ItemPlacement> _placements = new List<ItemPlacement>();

        internal FloorDiagnostics()
        {
            Rooms = _rooms.AsReadOnly();
            DeckDraws = new ReadOnlyDictionary<string, int>(_deckDraws);
            Placements = _placements.AsReadOnly();
        }

        /// <summary>Generation attempts (AD-03).</summary>
        public int Attempts { get; internal set; }

        public IReadOnlyList<RoomInfo> Rooms { get; }

        /// <summary>"roomDeck", "specialDeck", "trapDeck", "genCategory", "genKind:dew", … → draws on this floor.
        /// Serialized in ordinal key order (W-07).</summary>
        public IReadOnlyDictionary<string, int> DeckDraws { get; }

        public int SecretExtraKnots { get; internal set; }

        public IReadOnlyList<ItemPlacement> Placements { get; }

        internal void AddRoom(RoomInfo room) => _rooms.Add(room ?? throw new ArgumentNullException(nameof(room)));

        internal void SetDeckDraws(string key, int draws)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            _deckDraws[key] = draws;
        }

        internal void AddPlacement(ItemPlacement p) => _placements.Add(p ?? throw new ArgumentNullException(nameof(p)));
    }
}
