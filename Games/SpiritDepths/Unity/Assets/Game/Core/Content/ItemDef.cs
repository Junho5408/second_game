using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>items.json entry (DS-5).</summary>
    public sealed class ItemDef
    {
        public ItemDef(string id, string name, ItemCategory category, bool unidentified, int stackMax, string description, IReadOnlyDictionary<string, int> @params)
        {
            Id = id;
            Name = name;
            Category = category;
            Unidentified = unidentified;
            StackMax = stackMax;
            Description = description;
            Params = ContentLists.Of(@params);
        }

        public string Id { get; }

        public string Name { get; }

        public ItemCategory Category { get; }

        public bool Unidentified { get; }

        public int StackMax { get; }

        public string Description { get; }

        public IReadOnlyDictionary<string, int> Params { get; }
    }
}
