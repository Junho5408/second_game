namespace SpiritDepths.Core.Content
{
    /// <summary>guides.json entry (DS-15).</summary>
    public sealed class GuideDef
    {
        public GuideDef(string id, string text)
        {
            Id = id;
            Text = text;
        }

        /// <summary>G01..G12</summary>
        public string Id { get; }

        public string Text { get; }
    }
}
