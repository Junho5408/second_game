using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;

namespace SpiritDepths.Core.Gen
{
    /// <summary>
    /// Room painter registry (IC-12, DS-10: room type id = painter id). Added to RuleSet.SubCatalogs by the gen install so that
    /// ContentValidator.ValidateBehaviours sees the nine painters. Immutable after construction.
    /// </summary>
    internal sealed class RoomPainterCatalog : IBehaviourCatalog
    {
        internal const string Empty = "room_empty";
        internal const string Nest = "room_nest";
        internal const string Vault = "room_vault";
        internal const string Secret = "room_secret";

        private readonly Dictionary<string, IRoomPainter> _painters = new Dictionary<string, IRoomPainter>(StringComparer.Ordinal);
        private readonly List<string> _ids = new List<string>();

        private RoomPainterCatalog()
        {
        }

        /// <summary>The nine painters of rooms.json (CONTENT §7.2, §8).</summary>
        internal static RoomPainterCatalog CreateDefault()
        {
            var c = new RoomPainterCatalog();
            c.Add(new PlainRoomPainter(Empty));
            c.Add(new PillarsRoomPainter());
            c.Add(new GrassRoomPainter());
            c.Add(new PondRoomPainter());
            c.Add(new AshRoomPainter());
            c.Add(new ShrineRoomPainter());
            c.Add(new PlainRoomPainter(Nest));
            c.Add(new PlainRoomPainter(Vault));
            c.Add(new PlainRoomPainter(Secret));
            return c;
        }

        /// <summary>Registered ids in registration order.</summary>
        internal IReadOnlyList<string> Ids => _ids;

        public bool Has(BehaviourKind kind, string id) => kind == BehaviourKind.RoomPainter && id != null && _painters.ContainsKey(id);

        /// <summary>Unknown id → <see cref="KeyNotFoundException"/>.</summary>
        internal IRoomPainter Get(string id)
        {
            if (id != null && _painters.TryGetValue(id, out IRoomPainter p)) return p;
            throw new KeyNotFoundException("no room painter registered for '" + id + "'");
        }

        private void Add(IRoomPainter p)
        {
            _painters.Add(p.RoomTypeId, p);
            _ids.Add(p.RoomTypeId);
        }
    }
}
