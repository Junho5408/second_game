using System;
using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>
    /// Immutable content database (IC-03). Lists keep the file order. Built only by <see cref="ContentLoader"/>.
    /// Lookups use the first definition of an id (duplicates are reported by the validator).
    /// </summary>
    public sealed class ContentDb
    {
        private readonly Dictionary<string, ElementDef> _elements = new Dictionary<string, ElementDef>(StringComparer.Ordinal);
        private readonly Dictionary<string, SpeciesDef> _species = new Dictionary<string, SpeciesDef>(StringComparer.Ordinal);
        private readonly Dictionary<string, MoveDef> _moves = new Dictionary<string, MoveDef>(StringComparer.Ordinal);
        private readonly Dictionary<string, StatusDef> _statuses = new Dictionary<string, StatusDef>(StringComparer.Ordinal);
        private readonly Dictionary<string, ItemDef> _items = new Dictionary<string, ItemDef>(StringComparer.Ordinal);
        private readonly Dictionary<string, TrapDef> _traps = new Dictionary<string, TrapDef>(StringComparer.Ordinal);
        private readonly Dictionary<string, RegionDef> _regions = new Dictionary<string, RegionDef>(StringComparer.Ordinal);
        private readonly Dictionary<string, RoomTypeDef> _roomTypes = new Dictionary<string, RoomTypeDef>(StringComparer.Ordinal);
        private readonly Dictionary<int, FloorDef> _floors = new Dictionary<int, FloorDef>();
        private readonly Dictionary<int, BossDef> _bossByFloor = new Dictionary<int, BossDef>();

        internal ContentDb(
            ElementChart elements, IEnumerable<ElementDef> elementList, IEnumerable<SpeciesDef> species, IEnumerable<MoveDef> moves,
            IEnumerable<StatusDef> statuses, IEnumerable<ItemDef> items, IEnumerable<TrapDef> traps, NamePools names,
            IEnumerable<FloorDef> floors, IEnumerable<RegionDef> regions, string bossMusicId, IEnumerable<RoomTypeDef> roomTypes,
            IEnumerable<WeightedId> specialRoomDeck, LayoutDef layout, ItemDecksDef itemDecks, IEnumerable<BossDef> bosses,
            ProgressionDef progression, BalanceDef balance, IEnumerable<GuideDef> guides)
        {
            Elements = elements;
            ElementList = ContentLists.Of(elementList);
            SpeciesList = ContentLists.Of(species);
            MoveList = ContentLists.Of(moves);
            StatusList = ContentLists.Of(statuses);
            ItemList = ContentLists.Of(items);
            TrapList = ContentLists.Of(traps);
            Names = names;
            Floors = ContentLists.Of(floors);
            Regions = ContentLists.Of(regions);
            BossMusicId = bossMusicId;
            RoomTypes = ContentLists.Of(roomTypes);
            SpecialRoomDeck = ContentLists.Of(specialRoomDeck);
            Layout = layout;
            ItemDecks = itemDecks;
            Bosses = ContentLists.Of(bosses);
            Progression = progression;
            Balance = balance;
            Guides = ContentLists.Of(guides);

            foreach (ElementDef e in ElementList) AddFirst(_elements, e.Id, e);
            foreach (SpeciesDef s in SpeciesList) AddFirst(_species, s.Id, s);
            foreach (MoveDef m in MoveList) AddFirst(_moves, m.Id, m);
            foreach (StatusDef s in StatusList) AddFirst(_statuses, s.Id, s);
            foreach (ItemDef i in ItemList) AddFirst(_items, i.Id, i);
            foreach (TrapDef t in TrapList) AddFirst(_traps, t.Id, t);
            foreach (RegionDef r in Regions) AddFirst(_regions, r.Id, r);
            foreach (RoomTypeDef r in RoomTypes) AddFirst(_roomTypes, r.Id, r);
            foreach (FloorDef f in Floors)
            {
                if (!_floors.ContainsKey(f.Floor)) _floors.Add(f.Floor, f);
            }
            foreach (BossDef b in Bosses)
            {
                if (!_bossByFloor.ContainsKey(b.Floor)) _bossByFloor.Add(b.Floor, b);
            }

            var starters = new List<SpeciesDef>();
            foreach (SpeciesDef s in SpeciesList)
            {
                if (s.IsStarter) starters.Add(s);
            }
            starters.Sort((a, b) => a.StarterOrder.CompareTo(b.StarterOrder));
            Starters = starters.AsReadOnly();
        }

        public ElementChart Elements { get; }
        public IReadOnlyList<ElementDef> ElementList { get; }

        /// <summary>File order.</summary>
        public IReadOnlyList<SpeciesDef> SpeciesList { get; }

        public IReadOnlyList<MoveDef> MoveList { get; }
        public IReadOnlyList<StatusDef> StatusList { get; }
        public IReadOnlyList<ItemDef> ItemList { get; }
        public IReadOnlyList<TrapDef> TrapList { get; }
        public NamePools Names { get; }

        /// <summary>Floors 1..10 in file order.</summary>
        public IReadOnlyList<FloorDef> Floors { get; }

        public IReadOnlyList<RegionDef> Regions { get; }

        /// <summary>regions.json "bossMusic" (music track id of boss floors). Addition to IC-03 (DS-9 has the key, IC-03 had no member).</summary>
        public string BossMusicId { get; }

        public IReadOnlyList<RoomTypeDef> RoomTypes { get; }
        public IReadOnlyList<WeightedId> SpecialRoomDeck { get; }
        public LayoutDef Layout { get; }
        public ItemDecksDef ItemDecks { get; }
        public IReadOnlyList<BossDef> Bosses { get; }
        public ProgressionDef Progression { get; }
        public BalanceDef Balance { get; }
        public IReadOnlyList<GuideDef> Guides { get; }

        /// <summary>Starters in StarterOrder (= file order).</summary>
        public IReadOnlyList<SpeciesDef> Starters { get; }

        /// <summary>Unknown id → <see cref="KeyNotFoundException"/>.</summary>
        public SpeciesDef Species(string id) => Get(_species, id, "species");

        public MoveDef Move(string id) => Get(_moves, id, "move");
        public StatusDef Status(string id) => Get(_statuses, id, "status");
        public ItemDef Item(string id) => Get(_items, id, "item");
        public TrapDef Trap(string id) => Get(_traps, id, "trap");
        public RegionDef Region(string id) => Get(_regions, id, "region");
        public RoomTypeDef RoomType(string id) => Get(_roomTypes, id, "room type");

        /// <summary>Unknown floor number → <see cref="KeyNotFoundException"/>.</summary>
        public FloorDef Floor(int number)
        {
            if (_floors.TryGetValue(number, out FloorDef f)) return f;
            throw new KeyNotFoundException("floor not found: " + number);
        }

        /// <summary>Boss of a floor; null when the floor has no boss.</summary>
        public BossDef BossForFloor(int floor) => _bossByFloor.TryGetValue(floor, out BossDef b) ? b : null;

        public bool TryGetElement(string id, out ElementDef d) => TryGet(_elements, id, out d);
        public bool TryGetSpecies(string id, out SpeciesDef d) => TryGet(_species, id, out d);
        public bool TryGetMove(string id, out MoveDef d) => TryGet(_moves, id, out d);
        public bool TryGetStatus(string id, out StatusDef d) => TryGet(_statuses, id, out d);
        public bool TryGetItem(string id, out ItemDef d) => TryGet(_items, id, out d);
        public bool TryGetTrap(string id, out TrapDef d) => TryGet(_traps, id, out d);
        public bool TryGetRegion(string id, out RegionDef d) => TryGet(_regions, id, out d);
        public bool TryGetRoomType(string id, out RoomTypeDef d) => TryGet(_roomTypes, id, out d);

        /// <summary>need(L) = NeedMul × (L + NeedAdd) = 5 × (L + 1).</summary>
        public int NeedExp(int level) => Progression.NeedMul * (level + Progression.NeedAdd);

        private static void AddFirst<T>(Dictionary<string, T> map, string id, T value)
        {
            if (id != null && !map.ContainsKey(id)) map.Add(id, value);
        }

        private static T Get<T>(Dictionary<string, T> map, string id, string what)
        {
            if (id != null && map.TryGetValue(id, out T v)) return v;
            throw new KeyNotFoundException(what + " not found: " + id);
        }

        private static bool TryGet<T>(Dictionary<string, T> map, string id, out T value) where T : class
        {
            if (id != null && map.TryGetValue(id, out value)) return true;
            value = null;
            return false;
        }
    }
}
