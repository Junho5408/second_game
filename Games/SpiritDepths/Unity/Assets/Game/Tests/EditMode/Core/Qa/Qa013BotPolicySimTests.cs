#if !UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using SpiritDepths.Core.Bot;
using SpiritDepths.Core.Events;
using SpiritDepths.Tests.Bot;

namespace SpiritDepths.Tests.Qa
{
    /// <summary>
    /// QA 013 [Sim] (AD-22, dotnet only): <see cref="Qa013BotPolicyTests"/> on the 900 runs of F-025 (seeds 1–300 per
    /// starter). Every decision follows §13.2 (+ DECISIONS), no stalls, and the runner's Recorder equals QA's measurement on
    /// every run (W-5 at scale). QA 045: every rule-9 decision is checked — the target (frontier / stairs) and the sealed goal
    /// spot, each with the "한 칸 다가가기" tie-break — and F-025 AC-08 (a)(b)(c) hold (checker self-tested in
    /// <see cref="Qa045Rule9OracleTests"/>).
    /// </summary>
    [Category("Sim"), Explicit("Sim — dotnet test --filter TestCategory=Sim")]
    public sealed class Qa013BotPolicySimTests
    {
        private const int SeedsPerStarter = Qa013SimRuns.PolicySeedsPerStarter;

        /// <summary>SPIRITDEPTHS-051: <c>Qa013.Play(seed, starter)</c> on the 900 runs, from the shared run set (played once per test
        /// process; seeds 1–100 also carry the leak fuzz probe of <see cref="Qa013LeakFuzzSimTests"/>).</summary>
        private static IReadOnlyList<Qa013.Trace> Traces()
        {
            IReadOnlyList<Qa013.Trace> t = Qa013SimRuns.Traces();
            Assert.AreEqual(Qa013.Starters.Length * SeedsPerStarter, t.Count);
            return t;
        }

        [Test]
        public void EveryDecisionOf900RunsFollowsTheRuleOrder()
        {
            var bad = new StringBuilder();
            var counts = new Dictionary<string, int>();
            int decisions = 0, waits = 0, searches = 0, fallback = 0, maxWait = 0, maxSearch = 0, maxNoTime = 0, maxFallback = 0;
            int sealedRuns = 0, sealedSegments = 0, sealedDecisions = 0, maxSegment = 0, maxNormalSearch = 0, maxK = 0, maxP = 0, bossSealed = 0;
            int targetDecisions = 0, targetTies = 0, sealedTies = 0, goalNotFirst = 0, revisitChecked = 0, segmentsChecked = 0, allySwapSearches = 0, allySwapTargetSearches = 0;
            foreach (Qa013.Trace t in Traces())
            {
                decisions += t.Decisions;
                waits += t.Waits;
                searches += t.Searches;
                fallback += t.FallbackMoves;
                if (t.MaxWaitStreak > maxWait) maxWait = t.MaxWaitStreak;
                if (t.MaxSearchStreak > maxSearch) maxSearch = t.MaxSearchStreak;
                if (t.MaxNoTimeStreak > maxNoTime) maxNoTime = t.MaxNoTimeStreak;
                if (t.MaxFallbackStreak > maxFallback) maxFallback = t.MaxFallbackStreak;
                if (t.SealedSegments > 0) sealedRuns++;
                sealedSegments += t.SealedSegments;
                sealedDecisions += t.SealedDecisions;
                bossSealed += t.SealedBossFloorDecisions;
                if (t.MaxSealedSegmentTurns > maxSegment) maxSegment = t.MaxSealedSegmentTurns;
                if (t.MaxNormalSearchStreak > maxNormalSearch) maxNormalSearch = t.MaxNormalSearchStreak;
                if (t.MaxSealedSpots > maxK) maxK = t.MaxSealedSpots;
                if (t.MaxSealedPeriod > maxP) maxP = t.MaxSealedPeriod;
                targetDecisions += t.Rule9TargetDecisions;
                targetTies += t.Rule9TieBreaks;
                sealedTies += t.SealedTieBreaks;
                goalNotFirst += t.SealedGoalNotFirst;
                revisitChecked += t.RevisitCheckedMoves;
                segmentsChecked += t.SealedSegmentsChecked;
                allySwapSearches += t.IceboundAllySwapSearches;
                allySwapTargetSearches += t.IceboundAllySwapTargetSearches;
                foreach (KeyValuePair<string, int> kv in t.ActualRuleCounts)
                {
                    counts.TryGetValue(kv.Key, out int c);
                    counts[kv.Key] = c + kv.Value;
                }
                if (t.Violations.Count > 0 || t.LateFloorDecisionsNotHeadingDown > 0 || t.FallbackRevisits > 0 || t.Rejected > 0
                    || t.Result == RunResult.None || t.Ac08Violations.Count > 0)
                {
                    bad.Append(t.Summary()).Append('\n');
                    for (int i = 0; i < t.Violations.Count && i < 3; i++) bad.Append("  ").Append(t.Violations[i]).Append('\n');
                    for (int i = 0; i < t.Ac08Violations.Count && i < 3; i++) bad.Append("  AC-08 ").Append(t.Ac08Violations[i]).Append('\n');
                    if (t.FirstLateExample.Length > 0) bad.Append("  late: ").Append(t.FirstLateExample).Append('\n');
                }
            }
            TestContext.WriteLine("decisions " + decisions + " — " + Qa013.Counts(counts));
            TestContext.WriteLine("waits " + waits + " (longest streak " + maxWait + "), searches " + searches + " (longest " + maxSearch
                                  + "), rule-9 moves " + fallback + " (longest walk " + maxFallback + "), longest streak without time " + maxNoTime);
            TestContext.WriteLine("F-025 AC-08 (normal floors): sealed-search segments " + sealedSegments + " in " + sealedRuns + " runs ("
                                  + sealedDecisions + " decisions, " + bossSealed + " on boss floors), longest segment " + maxSegment
                                  + " turns (≤ 52), longest Search streak " + maxNormalSearch + " (≤ 5), k max " + maxK + ", P max " + maxP
                                  + "; Search streak on any floor " + maxSearch + "; rule-9 Searches exempt as frozen-ally swaps (SPIRITDEPTHS-054): sealed "
                                  + allySwapSearches + ", toward a target " + allySwapTargetSearches);
            TestContext.WriteLine("QA 045 checks: rule-9 decisions with a target (frontier / stairs) " + targetDecisions + " (first step chosen by the"
                                  + " d² / direction tie-break " + targetTies + "), sealed first steps chosen by the tie-break " + sealedTies
                                  + ", sealed decisions toward a spot other than S_0 " + goalNotFirst + ", sealed Moves through the revisit check "
                                  + revisitChecked + ", segments checked against 52 turns (no exemption) " + segmentsChecked);
            // Every decision follows §13.2, and F-025 AC-08 (a) Search streak ≤ 5 (≤ 10 hasted, none icebound), (b) sealed-search
            // segment ≤ 52 turns, (c) no revisit toward one goal spot — all per run in Trace.Ac08Violations (listed in `bad`).
            Assert.AreEqual(string.Empty, bad.ToString());
            Assert.Greater(sealedSegments, 0, "premise: the 900 runs contain sealed-search segments (045 measured 14 sealed runs)");
            // QA 045 (review 045 W-2/W-3/W-4): the new checks are not vacuous on these runs (QA 045 measured 1704 / 427 / 56 / 81
            // / 94 / 25).
            Assert.Greater(targetDecisions, 0, "premise: rule-9 Moves toward a frontier / the stairs were checked");
            Assert.Greater(targetTies, 0, "premise: some rule-9 first steps were decided by the d² / direction tie-break");
            Assert.Greater(sealedTies, 0, "premise: some sealed first steps were decided by the tie-break");
            Assert.Greater(goalNotFirst, 0, "premise: sealed decisions toward a spot other than S_0");
            Assert.Greater(revisitChecked, 0, "premise: sealed Moves went through the AC-08 (c) revisit check");
            Assert.Greater(segmentsChecked, 0, "premise: segments were held to the 52-turn bound (no exemption)");
            Assert.LessOrEqual(maxWait, 30, "no long Wait stall");
            Assert.LessOrEqual(maxNoTime, 10, "no loop without time passing");
        }

        [Test]
        public void TheRecorderEqualsQasMeasurementOnAll900Runs()
        {
            IReadOnlyList<Qa013.Trace> traces = Traces();
            // SPIRITDEPTHS-051: the runner's runs are the shared F-025 run set — BotRunner.Run(Db, RuleSetFactory.CreateDefault(),
            // seed, starter) on the same 900 (seed, starter) pairs, the runs BotSimTests aggregates — instead of a second replay.
            IReadOnlyList<BotRunResult> runs = BotSimRuns.F025.Items;
            Assert.AreEqual(traces.Count, runs.Count);
            var bad = new List<string>();
            for (int i = 0; i < traces.Count; i++)
            {
                Qa013.Trace t = traces[i];
                BotRunResult r = runs[i];
                Assert.AreEqual(t.Starter + "#" + t.Seed, r.StarterId + "#" + r.Seed, "the same run");
                string d = string.Empty;
                if (r.Result != t.Result || r.EndTime != t.EndTime || r.Fingerprints[0] != BotRunner.Digest(t.FinalFingerprint)) d += " run";
                if (r.LightHitZero != t.LightHitZero) d += " LightHitZero";
                if (r.DimWithoutFruit != t.DimWithoutFruit) d += " DimWithoutFruit";
                if (r.ReachedBoss1 != t.ReachedBoss1 || r.Boss1Won != t.Boss1Won) d += " boss1";
                if (r.Boss1EntryLevel != t.Boss1Level || r.Boss1EntryAllies != t.Boss1Allies) d += " boss1 entry";
                if (r.Boss2EntryLevel != t.Boss2Level || r.Boss2EntryAllies != t.Boss2Allies || r.Boss2EntryLight != t.Boss2Light) d += " boss2 entry";
                if (r.DeathFloor != t.DeathFloor) d += " DeathFloor";
                if (r.FloorDurations.Count != t.FloorDurations.Count) d += " FloorDurations";
                else
                {
                    for (int k = 0; k < r.FloorDurations.Count; k++)
                    {
                        if (r.FloorDurations[k] != t.FloorDurations[k]) d += " FloorDurations[" + k + "]";
                    }
                }
                if (d.Length > 0) bad.Add(t.Starter + "#" + t.Seed + d);
            }
            CollectionAssert.IsEmpty(bad);
        }
    }
}
#endif
