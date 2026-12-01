namespace SpiritDepths.Core.Content
{
    /// <summary>moves.json effects entry. Fields a type does not use are null/0.</summary>
    public sealed class MoveEffectDef
    {
        public MoveEffectDef(string type, string statusId, int turns, int? chancePct, int pct, string speciesId, int level, int max, int cap)
        {
            Type = type;
            StatusId = statusId;
            Turns = turns;
            ChancePct = chancePct;
            Pct = pct;
            SpeciesId = speciesId;
            Level = level;
            Max = max;
            Cap = cap;
        }

        /// <summary>status | selfStatus | healPct | drain | summon</summary>
        public string Type { get; }

        public string StatusId { get; }

        public int Turns { get; }

        /// <summary>status only.</summary>
        public int? ChancePct { get; }

        /// <summary>healPct / drain.</summary>
        public int Pct { get; }

        /// <summary>summon.</summary>
        public string SpeciesId { get; }

        /// <summary>summon.</summary>
        public int Level { get; }

        /// <summary>summon: per use.</summary>
        public int Max { get; }

        /// <summary>summon: alive at once.</summary>
        public int Cap { get; }
    }
}
