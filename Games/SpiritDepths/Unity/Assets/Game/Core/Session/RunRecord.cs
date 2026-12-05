using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;

namespace SpiritDepths.Core.Session
{
    /// <summary>One entry of the recent-runs list (R-027, R-028, DS-21 "recent"). Immutable.</summary>
    public sealed class RunRecord
    {
        /// <param name="time">GameTime string ("2981.5").</param>
        /// <param name="allySpeciesIds">null → empty ("없음").</param>
        /// <param name="cause">Death cause; null on victory/abandon.</param>
        public RunRecord(RunResult result, int floor, string starterId, string heroSpeciesId, int heroLevel, string time,
                         IEnumerable<string> allySpeciesIds, string cause, uint seed)
        {
            Result = result;
            Floor = floor;
            StarterId = starterId ?? throw new ArgumentNullException(nameof(starterId));
            HeroSpeciesId = heroSpeciesId ?? throw new ArgumentNullException(nameof(heroSpeciesId));
            HeroLevel = heroLevel;
            Time = time ?? throw new ArgumentNullException(nameof(time));
            AllySpeciesIds = new List<string>(allySpeciesIds ?? new string[0]).AsReadOnly();
            Cause = cause;
            Seed = seed;
        }

        public RunResult Result { get; }
        public int Floor { get; }
        public string StarterId { get; }
        public string HeroSpeciesId { get; }
        public int HeroLevel { get; }

        /// <summary>GameTime string.</summary>
        public string Time { get; }

        public IReadOnlyList<string> AllySpeciesIds { get; }

        /// <summary>null when there is none.</summary>
        public string Cause { get; }

        public uint Seed { get; }
    }
}
