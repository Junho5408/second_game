namespace SpiritDepths.Core.Content
{
    /// <summary>names.json entry (DS-7).</summary>
    public sealed class NamePoolEntry
    {
        public NamePoolEntry(string id, string name, string colorHex)
        {
            Id = id;
            Name = name;
            ColorHex = colorHex;
        }

        public string Id { get; }

        public string Name { get; }

        /// <summary>Null for charm glyphs.</summary>
        public string ColorHex { get; }
    }
}
