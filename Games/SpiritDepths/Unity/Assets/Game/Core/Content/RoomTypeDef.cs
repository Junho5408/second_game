using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>rooms.json roomTypes entry (DS-10). Id = room painter behaviour id.</summary>
    public sealed class RoomTypeDef
    {
        public RoomTypeDef(string id, string name, string kind, IReadOnlyDictionary<string, int> @params)
        {
            Id = id;
            Name = name;
            Kind = kind;
            Params = ContentLists.Of(@params);
        }

        public string Id { get; }

        public string Name { get; }

        /// <summary>normal | special | secret | end</summary>
        public string Kind { get; }

        public IReadOnlyDictionary<string, int> Params { get; }
    }
}
