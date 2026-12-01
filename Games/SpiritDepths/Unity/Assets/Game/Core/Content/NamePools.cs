using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>names.json (DS-7): unidentified name pools.</summary>
    public sealed class NamePools
    {
        public NamePools(IReadOnlyList<NamePoolEntry> dewColors, IReadOnlyList<NamePoolEntry> charmGlyphs)
        {
            DewColors = ContentLists.Of(dewColors);
            CharmGlyphs = ContentLists.Of(charmGlyphs);
        }

        public IReadOnlyList<NamePoolEntry> DewColors { get; }

        public IReadOnlyList<NamePoolEntry> CharmGlyphs { get; }
    }
}
