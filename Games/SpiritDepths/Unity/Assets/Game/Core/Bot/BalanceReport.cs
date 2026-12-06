using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Bot
{
    /// <summary>
    /// CONTENT §13.1 aggregation (IC-16, F-025 AC-03). Pure integer arithmetic in tenths (AD-15): a rate = floor(count × 1000 /
    /// total); a median of an even count = floor of the mean of the two middle values; a mean = floor(sum × 10 / n).
    /// <list type="bullet">
    /// <item>승률 = victories / runs; 스타터별 승률 within the overall rate ± 10%p.</item>
    /// <item>5층 보스 도달률 = runs that entered the first boss floor; 보스1 승리율 = of those, the ones that defeated it.</item>
    /// <item>승리 런 총 시각 = median EndTime of victories; 일반 층당 시각 = median of all <see cref="BotRunResult.FloorDurations"/>.</item>
    /// <item>보스 입장 Lv (median) and 동료 수 (mean) over the runs that entered that boss floor; 보스2 입장 빛 = median.</item>
    /// <item>빛 0 비율, 희미함 + 열매 없음 비율 = flagged runs / runs. The latter's name shows the runs' lightDim
    /// (<see cref="BotRunResult.LightDim"/>, all runs must share it).</item>
    /// <item>층별 사망 비율 = defeats on floor n / all defeats, for every normal floor (1–4, 6–9 — R-019), overall and per
    /// starter; plus the floor-1 share gap between starters (≤ 10%p).</item>
    /// </list>
    /// </summary>
    public static class BalanceReport
    {
        // CONTENT §13.1 targets, in tenths.
        private const int WinRateMin = 200, WinRateMax = 400;
        private const int StarterWinRateSpread = 100;
        private const int Boss1ReachMin = 750;
        private const int Boss1WinMin = 700;
        private const int WinTimeMin = 24000, WinTimeMax = 36000;
        private const int FloorTimeMin = 1800, FloorTimeMax = 4000;
        private const int Boss1LevelMin = 60, Boss1LevelMax = 80;
        private const int Boss2LevelMin = 120, Boss2LevelMax = 140;
        private const int Boss1AlliesMin = 10;
        private const int Boss2AlliesMin = 13;
        private const int LightZeroMax = 150;
        private const int DimNoFruitMin = 250, DimNoFruitMax = 600;
        private const int Boss2LightMin = 1000, Boss2LightMax = 3500;
        private const int DeathShareMax = 250;
        private const int Floor1GapMax = 100;

        /// <summary>R-019: floors 1–10, bosses on 5 and 10.</summary>
        private const int FloorCount = 10;
        private const int Boss1Floor = 5;
        private const int Boss2Floor = 10;

        private const int Tenths = 10;
        private const int PerMille = 1000;

        /// <summary>The §13.1 summary of <paramref name="runs"/> (order matters only for the starter order). Null or an empty
        /// list, or runs measured with different <see cref="BotRunResult.LightDim"/> values → <see cref="ArgumentException"/>-family
        /// exception.</summary>
        public static BalanceSummary Aggregate(IReadOnlyList<BotRunResult> runs)
        {
            if (runs == null) throw new ArgumentNullException(nameof(runs));
            if (runs.Count == 0) throw new ArgumentException("no runs", nameof(runs));
            var starters = new List<string>();
            int finished = 0, rejected = 0;
            int lightDim = 0;
            for (int i = 0; i < runs.Count; i++)
            {
                BotRunResult r = runs[i] ?? throw new ArgumentException("null run at " + i, nameof(runs));
                if (i == 0) lightDim = r.LightDim;
                else if (r.LightDim != lightDim) throw new ArgumentException("runs measured with different lightDim values", nameof(runs));
                if (!starters.Contains(r.StarterId)) starters.Add(r.StarterId);
                if (r.Result == RunResult.Victory || r.Result == RunResult.Defeat) finished++;
                rejected += r.RejectedCommands;
            }

            var metrics = new List<BalanceMetric>();
            int wins = Count(runs, r => r.Result == RunResult.Victory);
            int winRate = Rate(wins, runs.Count);
            metrics.Add(new BalanceMetric("win_rate", "기준 봇 승률(전체)", "%", winRate, WinRateMin, WinRateMax, runs.Count));
            for (int s = 0; s < starters.Count; s++)
            {
                List<BotRunResult> mine = Of(runs, starters[s]);
                int rate = Rate(Count(mine, r => r.Result == RunResult.Victory), mine.Count);
                metrics.Add(new BalanceMetric("win_rate:" + starters[s], "스타터별 승률 " + starters[s] + " (전체 ±10%p)", "%", rate,
                    winRate - StarterWinRateSpread, winRate + StarterWinRateSpread, mine.Count));
            }
            int reached = Count(runs, r => r.ReachedBoss1);
            metrics.Add(new BalanceMetric("boss1_reach", "5층 보스 도달률", "%", Rate(reached, runs.Count), Boss1ReachMin, null, runs.Count));
            metrics.Add(new BalanceMetric("boss1_win", "보스1 승리율(도달 대비)", "%",
                reached == 0 ? (int?)null : Rate(Count(runs, r => r.ReachedBoss1 && r.Boss1Won), reached), Boss1WinMin, null, reached));

            var winTimes = new List<int>();
            var floorTimes = new List<int>();
            var boss1Levels = new List<int>();
            var boss2Levels = new List<int>();
            var boss2Lights = new List<int>();
            int boss1Allies = 0, boss1N = 0, boss2Allies = 0, boss2N = 0;
            for (int i = 0; i < runs.Count; i++)
            {
                BotRunResult r = runs[i];
                if (r.Result == RunResult.Victory) winTimes.Add(TurnTenths(r.EndTime));
                for (int k = 0; k < r.FloorDurations.Count; k++) floorTimes.Add(TurnTenths(r.FloorDurations[k]));
                if (r.Boss1EntryLevel.HasValue)
                {
                    boss1Levels.Add(r.Boss1EntryLevel.Value * Tenths);
                    boss1Allies += r.Boss1EntryAllies;
                    boss1N++;
                }
                if (r.Boss2EntryLevel.HasValue)
                {
                    boss2Levels.Add(r.Boss2EntryLevel.Value * Tenths);
                    boss2Allies += r.Boss2EntryAllies;
                    boss2N++;
                }
                if (r.Boss2EntryLight.HasValue) boss2Lights.Add(r.Boss2EntryLight.Value * Tenths);
            }
            metrics.Add(new BalanceMetric("win_time_median", "승리 런 총 시각(중앙값)", "턴", Median(winTimes), WinTimeMin, WinTimeMax, winTimes.Count));
            metrics.Add(new BalanceMetric("floor_time_median", "일반 층당 시각(중앙값)", "턴", Median(floorTimes), FloorTimeMin, FloorTimeMax, floorTimes.Count));
            metrics.Add(new BalanceMetric("boss1_level_median", "보스1 입장 Lv(중앙값)", "", Median(boss1Levels), Boss1LevelMin, Boss1LevelMax, boss1Levels.Count));
            metrics.Add(new BalanceMetric("boss2_level_median", "보스2 입장 Lv(중앙값)", "", Median(boss2Levels), Boss2LevelMin, Boss2LevelMax, boss2Levels.Count));
            metrics.Add(new BalanceMetric("boss1_allies_mean", "보스1 입장 시 동료 수(평균)", "", Mean(boss1Allies, boss1N), Boss1AlliesMin, null, boss1N));
            metrics.Add(new BalanceMetric("boss2_allies_mean", "보스2 입장 시 동료 수(평균)", "", Mean(boss2Allies, boss2N), Boss2AlliesMin, null, boss2N));
            metrics.Add(new BalanceMetric("light_zero_rate", "빛 0에 도달한 런 비율", "%", Rate(Count(runs, r => r.LightHitZero), runs.Count), null, LightZeroMax, runs.Count));
            metrics.Add(new BalanceMetric("dim_no_fruit_rate", "빛 ≤ 희미함 기준(" + I(lightDim) + ") + 열매 없음 차례가 있었던 런 비율", "%",
                Rate(Count(runs, r => r.DimWithoutFruit), runs.Count), DimNoFruitMin, DimNoFruitMax, runs.Count));
            metrics.Add(new BalanceMetric("boss2_light_median", "보스2 입장 시 빛(중앙값)", "", Median(boss2Lights), Boss2LightMin, Boss2LightMax, boss2Lights.Count));

            int deaths = Count(runs, r => r.DeathFloor.HasValue);
            for (int floor = 1; floor <= FloorCount; floor++)
            {
                if (IsBossFloor(floor)) continue;
                int f = floor;
                metrics.Add(new BalanceMetric("death_share:" + I(floor), I(floor) + "층 사망 비율(전체 사망 대비)", "%",
                    deaths == 0 ? (int?)null : Rate(Count(runs, r => r.DeathFloor == f), deaths), null, DeathShareMax, deaths));
            }
            int? minFirst = null, maxFirst = null;
            for (int s = 0; s < starters.Count; s++)
            {
                List<BotRunResult> mine = Of(runs, starters[s]);
                int myDeaths = Count(mine, r => r.DeathFloor.HasValue);
                for (int floor = 1; floor <= FloorCount; floor++)
                {
                    if (IsBossFloor(floor)) continue;
                    int f = floor;
                    int? share = myDeaths == 0 ? (int?)null : Rate(Count(mine, r => r.DeathFloor == f), myDeaths);
                    metrics.Add(new BalanceMetric("death_share:" + starters[s] + ":" + I(floor), starters[s] + " " + I(floor) + "층 사망 비율", "%",
                        share, null, DeathShareMax, myDeaths));
                    if (floor != 1 || !share.HasValue) continue;
                    minFirst = minFirst.HasValue ? Math.Min(minFirst.Value, share.Value) : share.Value;
                    maxFirst = maxFirst.HasValue ? Math.Max(maxFirst.Value, share.Value) : share.Value;
                }
            }
            metrics.Add(new BalanceMetric("floor1_death_gap", "1층 사망 비율의 스타터 간 차이", "%p",
                minFirst.HasValue ? maxFirst.Value - minFirst.Value : (int?)null, null, Floor1GapMax, starters.Count));

            return new BalanceSummary(runs.Count, finished, rejected, starters.AsReadOnly(), metrics.AsReadOnly(),
                Extra(runs, starters).AsReadOnly());
        }

        // ---- markdown tables beyond the metric table ----

        private static List<string> Extra(IReadOnlyList<BotRunResult> runs, List<string> starters)
        {
            var parts = new List<string>();
            var sb = new StringBuilder();
            sb.Append("### 스타터별\n\n| 스타터 | 런 | 승률 | 5층 도달 | 보스1 승리(도달 대비) | 승리 시각 중앙값 | 보스1 Lv 중앙값 | 보스1 동료 평균 | 빛 0 | 평균 도달 층 |\n");
            sb.Append("|---|---|---|---|---|---|---|---|---|---|\n");
            for (int s = 0; s < starters.Count; s++)
            {
                List<BotRunResult> mine = Of(runs, starters[s]);
                int reached = Count(mine, r => r.ReachedBoss1);
                var winTimes = new List<int>();
                var levels = new List<int>();
                int allies = 0, floors = 0;
                for (int i = 0; i < mine.Count; i++)
                {
                    if (mine[i].Result == RunResult.Victory) winTimes.Add(TurnTenths(mine[i].EndTime));
                    if (mine[i].Boss1EntryLevel.HasValue)
                    {
                        levels.Add(mine[i].Boss1EntryLevel.Value * Tenths);
                        allies += mine[i].Boss1EntryAllies;
                    }
                    floors += mine[i].FloorReached;
                }
                sb.Append("| ").Append(starters[s]).Append(" | ").Append(I(mine.Count))
                  .Append(" | ").Append(Pct(Rate(Count(mine, r => r.Result == RunResult.Victory), mine.Count)))
                  .Append(" | ").Append(Pct(Rate(reached, mine.Count)))
                  .Append(" | ").Append(reached == 0 ? "—" : Pct(Rate(Count(mine, r => r.ReachedBoss1 && r.Boss1Won), reached)))
                  .Append(" | ").Append(Opt(Median(winTimes)))
                  .Append(" | ").Append(Opt(Median(levels)))
                  .Append(" | ").Append(Opt(Mean(allies, levels.Count)))
                  .Append(" | ").Append(Pct(Rate(Count(mine, r => r.LightHitZero), mine.Count)))
                  .Append(" | ").Append(BalanceMetric.Format(Mean(floors, mine.Count) ?? 0))
                  .Append(" |\n");
            }
            parts.Add(sb.ToString());

            sb.Clear();
            sb.Append("### 사망 층 분포 (사망 수)\n\n| 층 | 전체 |");
            for (int s = 0; s < starters.Count; s++) sb.Append(' ').Append(starters[s]).Append(" |");
            sb.Append("\n|---|---|");
            for (int s = 0; s < starters.Count; s++) sb.Append("---|");
            sb.Append('\n');
            for (int floor = 1; floor <= FloorCount; floor++)
            {
                int f = floor;
                sb.Append("| ").Append(I(floor)).Append(IsBossFloor(floor) ? " (보스)" : string.Empty).Append(" | ")
                  .Append(I(Count(runs, r => r.DeathFloor == f))).Append(" |");
                for (int s = 0; s < starters.Count; s++) sb.Append(' ').Append(I(Count(Of(runs, starters[s]), r => r.DeathFloor == f))).Append(" |");
                sb.Append('\n');
            }
            int unfinished = Count(runs, r => r.Result != RunResult.Victory && r.Result != RunResult.Defeat);
            sb.Append("\n제한에 걸린 런: ").Append(I(unfinished)).Append('\n');
            parts.Add(sb.ToString());
            return parts;
        }

        // ---- integer statistics ----

        private static bool IsBossFloor(int floor) => floor == Boss1Floor || floor == Boss2Floor;

        /// <summary>floor(count × 1000 / total) — tenths of a percent; total 0 → 0.</summary>
        internal static int Rate(int count, int total) => total <= 0 ? 0 : (int)((long)count * PerMille / total);

        /// <summary>Median of tenths (sorted copy); even count → floor of the two middle values' mean; empty → null.</summary>
        internal static int? Median(List<int> values)
        {
            if (values.Count == 0) return null;
            var sorted = new List<int>(values);
            sorted.Sort();
            int n = sorted.Count;
            if (n % 2 == 1) return sorted[n / 2];
            return (int)(((long)sorted[n / 2 - 1] + sorted[n / 2]) / 2);
        }

        /// <summary>floor(sum × 10 / n) tenths; n 0 → null.</summary>
        internal static int? Mean(int sum, int n) => n <= 0 ? (int?)null : (int)((long)sum * Tenths / n);

        /// <summary>GameTime in tenths of a turn (quarters × 10 / 4, floor).</summary>
        internal static int TurnTenths(GameTime t) => (int)((long)t.Quarters * Tenths / GameTime.QuartersPerTurn);

        private static int Count(IReadOnlyList<BotRunResult> runs, Func<BotRunResult, bool> pred)
        {
            int n = 0;
            for (int i = 0; i < runs.Count; i++)
            {
                if (pred(runs[i])) n++;
            }
            return n;
        }

        private static List<BotRunResult> Of(IReadOnlyList<BotRunResult> runs, string starter)
        {
            var list = new List<BotRunResult>();
            for (int i = 0; i < runs.Count; i++)
            {
                if (string.Equals(runs[i].StarterId, starter, StringComparison.Ordinal)) list.Add(runs[i]);
            }
            return list;
        }

        private static string Pct(int tenths) => BalanceMetric.Format(tenths) + "%";

        private static string Opt(int? tenths) => tenths.HasValue ? BalanceMetric.Format(tenths.Value) : "—";

        private static string I(int v) => v.ToString(CultureInfo.InvariantCulture);
    }
}
