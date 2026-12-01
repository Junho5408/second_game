using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// Run-wide generation state (R-020, R-024, DS-20 GEN). Serialization order (W-07): RoomDecks/TrapDecks = regions.json order,
    /// GuaranteeRemaining = bundle order then item order inside the bundle. Guarantee keys are "&lt;bundle&gt;:&lt;itemId&gt;" with
    /// bundle = 0-based index in item_decks.json bundles. Empty state: no decks, LampFloor 0.
    /// </summary>
    public sealed class GenState
    {
        private readonly Dictionary<string, Deck> _roomDecks = new Dictionary<string, Deck>(StringComparer.Ordinal);
        private readonly Dictionary<string, Deck> _trapDecks = new Dictionary<string, Deck>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _guarantees = new Dictionary<string, int>(StringComparer.Ordinal);

        internal GenState()
        {
            RoomDecks = new ReadOnlyDictionary<string, Deck>(_roomDecks);
            TrapDecks = new ReadOnlyDictionary<string, Deck>(_trapDecks);
            GuaranteeRemaining = new ReadOnlyDictionary<string, int>(_guarantees);
            GenDecks = new ItemDeckState();
        }

        /// <summary>Region ID → normal room type deck.</summary>
        public IReadOnlyDictionary<string, Deck> RoomDecks { get; }

        /// <summary>null = not set up yet.</summary>
        public Deck SpecialRoomDeck { get; internal set; }

        /// <summary>Region ID → trap deck.</summary>
        public IReadOnlyDictionary<string, Deck> TrapDecks { get; }

        /// <summary>Generation category/kind decks.</summary>
        public ItemDeckState GenDecks { get; internal set; }

        /// <summary>"&lt;bundle&gt;:&lt;itemId&gt;" → remaining count.</summary>
        public IReadOnlyDictionary<string, int> GuaranteeRemaining { get; }

        public int LampFloor { get; internal set; }

        public bool LampPlaced { get; internal set; }

        /// <summary>Deep copy for regeneration rollback (AD-03).</summary>
        public GenState Clone()
        {
            var c = new GenState
            {
                SpecialRoomDeck = SpecialRoomDeck?.Clone(),
                GenDecks = GenDecks.Clone(),
                LampFloor = LampFloor,
                LampPlaced = LampPlaced,
            };
            foreach (KeyValuePair<string, Deck> kv in _roomDecks) c._roomDecks[kv.Key] = kv.Value.Clone();
            foreach (KeyValuePair<string, Deck> kv in _trapDecks) c._trapDecks[kv.Key] = kv.Value.Clone();
            foreach (KeyValuePair<string, int> kv in _guarantees) c._guarantees[kv.Key] = kv.Value;
            return c;
        }

        /// <summary>null removes the region's deck.</summary>
        internal void SetRoomDeck(string regionId, Deck deck) => Set(_roomDecks, regionId, deck);

        /// <summary>null removes the region's deck.</summary>
        internal void SetTrapDeck(string regionId, Deck deck) => Set(_trapDecks, regionId, deck);

        internal void SetGuarantee(int bundle, string itemId, int remaining)
        {
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            if (bundle < 0) throw new ArgumentOutOfRangeException(nameof(bundle));
            _guarantees[GuaranteeKey(bundle, itemId)] = remaining;
        }

        /// <summary>"&lt;bundle&gt;:&lt;itemId&gt;".</summary>
        internal static string GuaranteeKey(int bundle, string itemId) =>
            bundle.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + itemId;

        private static void Set(Dictionary<string, Deck> map, string regionId, Deck deck)
        {
            if (regionId == null) throw new ArgumentNullException(nameof(regionId));
            if (deck == null) map.Remove(regionId);
            else map[regionId] = deck;
        }
    }
}
