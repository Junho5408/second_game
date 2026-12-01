using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>statuses.json entry (DS-4).</summary>
    public sealed class StatusDef
    {
        public StatusDef(string id, string name, bool isBad, StatusTiming timing, string immuneElementId, bool bossImmune, bool bossHalvedDuration, bool wildOnly, string iconColorHex, IReadOnlyDictionary<string, int> @params)
        {
            Id = id;
            Name = name;
            IsBad = isBad;
            Timing = timing;
            ImmuneElementId = immuneElementId;
            BossImmune = bossImmune;
            BossHalvedDuration = bossHalvedDuration;
            WildOnly = wildOnly;
            IconColorHex = iconColorHex;
            Params = ContentLists.Of(@params);
        }

        public string Id { get; }

        public string Name { get; }

        /// <summary>polarity "bad".</summary>
        public bool IsBad { get; }

        public StatusTiming Timing { get; }

        /// <summary>Null when none.</summary>
        public string ImmuneElementId { get; }

        public bool BossImmune { get; }

        /// <summary>bossHalfDuration.</summary>
        public bool BossHalvedDuration { get; }

        public bool WildOnly { get; }

        public string IconColorHex { get; }

        /// <summary>tickPct, bossTickPct, agiDelta, atkPct, defPct, costPct, immuneTurns.</summary>
        public IReadOnlyDictionary<string, int> Params { get; }
    }
}
