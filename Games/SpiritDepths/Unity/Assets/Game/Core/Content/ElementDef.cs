namespace SpiritDepths.Core.Content
{
    /// <summary>elements.json entry (DS-1).</summary>
    public sealed class ElementDef
    {
        public const string PlainId = "plain";

        public ElementDef(string id, string name, string colorHex, string immuneStatusId)
        {
            Id = id;
            Name = name;
            ColorHex = colorHex;
            ImmuneStatusId = immuneStatusId;
        }

        public string Id { get; }
        public string Name { get; }
        public string ColorHex { get; }

        /// <summary>Status this element is immune to; null when none.</summary>
        public string ImmuneStatusId { get; }

        public bool IsPlain => Id == PlainId;
    }
}
