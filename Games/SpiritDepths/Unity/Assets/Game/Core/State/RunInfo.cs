using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;

namespace SpiritDepths.Core.State
{
    /// <summary>Run identity and result (IC-07, DS-20 "run").</summary>
    public sealed class RunInfo
    {
        private readonly List<string> _finalAllies = new List<string>();

        internal RunInfo(uint seed, string starterId)
        {
            Seed = seed;
            StarterId = starterId;
            Result = RunResult.None;
            FinalAllySpeciesIds = _finalAllies.AsReadOnly();
        }

        public uint Seed { get; internal set; }

        public string StarterId { get; internal set; }

        public RunResult Result { get; internal set; }

        /// <summary>Death cause text ("흙강아지 · 기본 공격"); null while alive or on victory.</summary>
        public string DeathCause { get; internal set; }

        public int MaxFloorReached { get; internal set; }

        /// <summary>Allies in the party at the moment the run ended (recruit order); empty = "없음" (F-001 AC-08).</summary>
        public IReadOnlyList<string> FinalAllySpeciesIds { get; }

        public bool Ended => Result != RunResult.None;

        internal void SetFinalAllies(IEnumerable<string> speciesIds)
        {
            if (speciesIds == null) throw new ArgumentNullException(nameof(speciesIds));
            _finalAllies.Clear();
            _finalAllies.AddRange(speciesIds);
        }
    }
}
