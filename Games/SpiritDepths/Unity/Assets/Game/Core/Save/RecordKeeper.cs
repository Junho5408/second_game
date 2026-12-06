using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Save
{
    /// <summary>
    /// Updates the records of a <see cref="Profile"/> (R-027, R-028, DS-21, IC-14b). Stateless.
    /// <list type="bullet">
    /// <item>Every recorded run: total runs +1, best floor = max(best, floor reached), one entry at the front of
    /// <c>recent</c> (capacity 10).</item>
    /// <item>Victory: wins +1 and the starter's wins +1. Defeat and abandon leave the wins unchanged.</item>
    /// <item>Floor reached = max(<c>Run.MaxFloorReached</c>, current floor number). Hero gone (should not happen) → the
    /// starter species at level 1.</item>
    /// <item>Allies: run end → <c>Run.FinalAllySpeciesIds</c> (the party at the moment the run ended, R-027); abandon → the
    /// saved world's allies in recruit order. Cause: the death cause on defeat, otherwise null.</item>
    /// </list>
    /// </summary>
    public static class RecordKeeper
    {
        /// <summary>Victory or defeat. A world whose run has not ended → InvalidOperationException.</summary>
        public static void OnRunEnd(Profile p, World w)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            if (w == null) throw new ArgumentNullException(nameof(w));
            RunResult result = w.Run.Result;
            if (result != RunResult.Victory && result != RunResult.Defeat)
                throw new InvalidOperationException("the run has not ended in victory or defeat (" + result + ")");
            Record(p, w, result, w.Run.FinalAllySpeciesIds, result == RunResult.Defeat ? w.Run.DeathCause : null);
            if (result == RunResult.Victory)
            {
                p.Wins = p.Wins + 1;
                p.SetWins(w.Run.StarterId, p.WinsOf(w.Run.StarterId) + 1);
            }
        }

        /// <summary>Abandon (R-028): the resumable run replaced by a new run.</summary>
        public static void OnAbandon(Profile p, World saved)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            if (saved == null) throw new ArgumentNullException(nameof(saved));
            var allies = new List<string>();
            foreach (Creature a in saved.Allies) allies.Add(a.SpeciesId);
            Record(p, saved, RunResult.Abandon, allies, null);
        }

        private static void Record(Profile p, World w, RunResult result, IEnumerable<string> allies, string cause)
        {
            int floor = Math.Max(w.Run.MaxFloorReached, w.Floor != null ? w.Floor.Number : 0);
            Creature hero = w.Hero;
            string heroSpecies = hero != null ? hero.SpeciesId : w.Run.StarterId;
            int heroLevel = hero != null ? hero.Level : 1;
            p.TotalRuns = p.TotalRuns + 1;
            if (floor > p.BestFloor) p.BestFloor = floor;
            p.AddRecent(new RunRecord(result, floor, w.Run.StarterId, heroSpecies, heroLevel, w.Now.ToString(), allies, cause,
                                      w.Run.Seed));
        }
    }
}
