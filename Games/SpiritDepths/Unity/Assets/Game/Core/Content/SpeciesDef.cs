using System.Collections.Generic;

namespace SpiritDepths.Core.Content
{
    /// <summary>species.json entry (DS-2).</summary>
    public sealed class SpeciesDef
    {
        public SpeciesDef(string id, string name, string elementId, SpeciesStage stage, string evolvesToId, string evolvesFromId, StatBlock @base, GrowthBlock growth, bool fast, int? fleeThresholdPct, bool recruitable, IReadOnlyList<LearnEntry> learnset, bool isStarter, int starterOrder, IReadOnlyList<BossPhaseDef> bossPhases, int bossDisplayLevel, string bossScriptId)
        {
            Id = id;
            Name = name;
            ElementId = elementId;
            Stage = stage;
            EvolvesToId = evolvesToId;
            EvolvesFromId = evolvesFromId;
            Base = @base;
            Growth = growth;
            Fast = fast;
            FleeThresholdPct = fleeThresholdPct;
            Recruitable = recruitable;
            Learnset = ContentLists.Of(learnset);
            IsStarter = isStarter;
            StarterOrder = starterOrder;
            BossPhases = ContentLists.Of(bossPhases);
            BossDisplayLevel = bossDisplayLevel;
            BossScriptId = bossScriptId;
        }

        public string Id { get; }

        public string Name { get; }

        /// <summary>Boss: phase 1 element.</summary>
        public string ElementId { get; }

        public SpeciesStage Stage { get; }

        /// <summary>Null when none.</summary>
        public string EvolvesToId { get; }

        /// <summary>Filled by the loader. Null when none.</summary>
        public string EvolvesFromId { get; }

        public StatBlock Base { get; }

        /// <summary>All zeros for bosses.</summary>
        public GrowthBlock Growth { get; }

        /// <summary>speed "fast" (move cost 0.5).</summary>
        public bool Fast { get; }

        /// <summary>Null when the species does not flee.</summary>
        public int? FleeThresholdPct { get; }

        public bool Recruitable { get; }

        public IReadOnlyList<LearnEntry> Learnset { get; }

        public bool IsStarter { get; }

        /// <summary>0..2 for starters (file order), −1 otherwise.</summary>
        public int StarterOrder { get; }

        /// <summary>Bosses only: [phase 1, phase 2]; empty otherwise.</summary>
        public IReadOnlyList<BossPhaseDef> BossPhases { get; }

        /// <summary>Display only; 0 for non-bosses.</summary>
        public int BossDisplayLevel { get; }

        /// <summary>Boss script behaviour ID; null for non-bosses.</summary>
        public string BossScriptId { get; }
    }
}
