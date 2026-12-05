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

        /// <summary>Rules never write this directly — <see cref="World.EndInDefeat"/> / <see cref="World.EndInVictory"/> (AD-35).
        /// The internal setter is for the save decoder (P10) and test setup.</summary>
        public RunResult Result { get; internal set; }

        /// <summary>Death cause text ("흙강아지 · 기본 공격"); null while alive or on victory. Written by the Session's run-end
        /// announcement (IC-09c, AD-35) and the save decoder.</summary>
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

        // ---- run-end hand-over (AD-35): rules → Session within one step. Not saved, not in the fingerprint (DS-20):
        //      between steps EndPending is always false. ----

        /// <summary>Set by <see cref="SetEnded"/>; cleared by the Session (<see cref="ClearEndPending"/>) once it announced the end.</summary>
        internal bool EndPending { get; private set; }

        /// <summary>Structured cause of a defeat; victory / none → null.</summary>
        internal DeathRecord PendingDeath { get; private set; }

        /// <summary>Only World.EndIn… calls this: Result = <paramref name="result"/>, PendingDeath = <paramref name="death"/>,
        /// EndPending = true. A result other than Victory/Defeat → <see cref="ArgumentOutOfRangeException"/>.</summary>
        internal void SetEnded(RunResult result, DeathRecord death)
        {
            if (result != RunResult.Victory && result != RunResult.Defeat)
                throw new ArgumentOutOfRangeException(nameof(result), "a rule ends the run only in Victory or Defeat");
            Result = result;
            PendingDeath = death;
            EndPending = true;
        }

        /// <summary>EndPending = false, PendingDeath = null (Result, DeathCause and the final allies stay).</summary>
        internal void ClearEndPending()
        {
            EndPending = false;
            PendingDeath = null;
        }
    }
}
