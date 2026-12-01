using System;
using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>The 15 content files (DS-1~DS-15), without the ".json" extension, in load order.</summary>
    public static class ContentFiles
    {
        private static readonly IReadOnlyList<string> AllFiles = Array.AsReadOnly(new[]
        {
            "elements", "species", "moves", "statuses", "items", "traps", "names", "floors",
            "regions", "rooms", "item_decks", "bosses", "progression", "balance", "guides",
        });

        public static IReadOnlyList<string> All => AllFiles;
    }
}
