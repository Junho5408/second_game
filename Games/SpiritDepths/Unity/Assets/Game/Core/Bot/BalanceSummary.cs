using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpiritDepths.Core.Bot
{
    /// <summary>
    /// CONTENT §13.1 bot metrics of a set of runs (IC-16, F-025 AC-03): each value with its target range and verdict, made by
    /// <see cref="BalanceReport.Aggregate"/>. The two human rows of §13.1 (playtest) are not measured here.
    /// </summary>
    public sealed class BalanceSummary
    {
        internal BalanceSummary(int runs, int finished, int rejectedCommands, IReadOnlyList<string> starters,
            IReadOnlyList<BalanceMetric> metrics, IReadOnlyList<string> extraMarkdown)
        {
            Runs = runs;
            Finished = finished;
            RejectedCommands = rejectedCommands;
            Starters = starters;
            Metrics = metrics;
            _extra = extraMarkdown;
        }

        private readonly IReadOnlyList<string> _extra;

        public int Runs { get; }

        /// <summary>Runs that ended (victory or defeat) inside the runner's limits (F-025 AC-01 wants all).</summary>
        public int Finished { get; }

        /// <summary>Sum of <see cref="BotRunResult.RejectedCommands"/> (diagnostic).</summary>
        public int RejectedCommands { get; }

        /// <summary>Starter ids in first-appearance order of the runs.</summary>
        public IReadOnlyList<string> Starters { get; }

        /// <summary>The §13.1 metrics in table order.</summary>
        public IReadOnlyList<BalanceMetric> Metrics { get; }

        /// <summary>Every metric passes (and every run finished).</summary>
        public bool AllPass
        {
            get
            {
                if (Finished != Runs) return false;
                for (int i = 0; i < Metrics.Count; i++)
                {
                    if (!Metrics[i].Pass) return false;
                }
                return true;
            }
        }

        /// <summary>The metric with <paramref name="id"/>; none → null.</summary>
        public BalanceMetric Find(string id)
        {
            for (int i = 0; i < Metrics.Count; i++)
            {
                if (string.Equals(Metrics[i].Id, id, System.StringComparison.Ordinal)) return Metrics[i];
            }
            return null;
        }

        /// <summary>A Markdown report: header line, the metric table (값 · 목표 · 판정) and the per-starter / death-floor tables.</summary>
        public string ToMarkdown()
        {
            var sb = new StringBuilder();
            sb.Append("## 밸런스 보고 (기준 봇, CONTENT §13.1)\n\n");
            sb.Append("- 런 ").Append(I(Runs)).Append(" · 제한 안에 끝남 ").Append(I(Finished)).Append('/').Append(I(Runs))
              .Append(" · 거부된 봇 명령 ").Append(I(RejectedCommands)).Append(" · 전체 판정 ").Append(AllPass ? "통과" : "벗어남 있음").Append("\n\n");
            sb.Append("| 지표 | 값 | 목표 | 판정 | 표본 |\n|---|---|---|---|---|\n");
            for (int i = 0; i < Metrics.Count; i++)
            {
                BalanceMetric m = Metrics[i];
                string verdict = !m.ValueTenths.HasValue ? "측정 불가" : m.Pass ? "OK" : "벗어남";
                sb.Append("| ").Append(m.Name).Append(" | ").Append(m.ValueText).Append(" | ").Append(m.TargetText).Append(" | ")
                  .Append(verdict).Append(" | ").Append(I(m.Samples)).Append(" |\n");
            }
            for (int i = 0; i < _extra.Count; i++) sb.Append('\n').Append(_extra[i]);
            return sb.ToString();
        }

        private static string I(int v) => v.ToString(CultureInfo.InvariantCulture);
    }
}
