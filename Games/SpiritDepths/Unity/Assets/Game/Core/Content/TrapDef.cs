using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>traps.json entry (DS-6).</summary>
    public sealed class TrapDef
    {
        public TrapDef(string id, string name, string description, IReadOnlyDictionary<string, int> @params)
        {
            Id = id;
            Name = name;
            Description = description;
            Params = ContentLists.Of(@params);
        }

        public string Id { get; }

        public string Name { get; }

        public string Description { get; }

        public IReadOnlyDictionary<string, int> Params { get; }
    }
}
