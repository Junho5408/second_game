using System;
using System.Globalization;

namespace SpiritDepths.Core.Bot
{
    /// <summary>
    /// One CONTENT §13.1 metric of a <see cref="BalanceSummary"/>. Values are integers in tenths (fixed point, AD-15: no float
    /// in Core) — a rate is tenths of a percent (25.3% = 253), a time is tenths of a turn, a level or ally count tenths of
    /// one. A bound that is null is open.
    /// </summary>
    public sealed class BalanceMetric
    {
        internal BalanceMetric(string id, string name, string unit, int? valueTenths, int? minTenths, int? maxTenths, int samples)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name;
            Unit = unit ?? string.Empty;
            ValueTenths = valueTenths;
            MinTenths = minTenths;
            MaxTenths = maxTenths;
            Samples = samples;
            Pass = valueTenths.HasValue && (!minTenths.HasValue || valueTenths.Value >= minTenths.Value)
                   && (!maxTenths.HasValue || valueTenths.Value <= maxTenths.Value);
        }

        /// <summary>Stable key ("win_rate", "win_rate:sparknut", "death_share:3", …).</summary>
        public string Id { get; }

        /// <summary>Korean label (the §13.1 row).</summary>
        public string Name { get; }

        /// <summary>"%", "턴", "Lv", "마리", "빛" or "".</summary>
        public string Unit { get; }

        /// <summary>Measured value × 10; null = not measurable (no sample — e.g. no win for the win-time median).</summary>
        public int? ValueTenths { get; }

        public int? MinTenths { get; }

        public int? MaxTenths { get; }

        /// <summary>How many runs (or floors) the value is computed from.</summary>
        public int Samples { get; }

        /// <summary>Measured and inside the bounds. Not measurable → false.</summary>
        public bool Pass { get; }

        /// <summary>"25.3%" / "—".</summary>
        public string ValueText => ValueTenths.HasValue ? Format(ValueTenths.Value) + Unit : "—";

        /// <summary>"20.0% ~ 40.0%", "≥ 75.0%", "≤ 15.0%".</summary>
        public string TargetText
        {
            get
            {
                if (MinTenths.HasValue && MaxTenths.HasValue) return Format(MinTenths.Value) + Unit + " ~ " + Format(MaxTenths.Value) + Unit;
                if (MinTenths.HasValue) return "≥ " + Format(MinTenths.Value) + Unit;
                if (MaxTenths.HasValue) return "≤ " + Format(MaxTenths.Value) + Unit;
                return "—";
            }
        }

        /// <summary>Tenths as "12.3" (invariant, a minus sign for negative values).</summary>
        internal static string Format(int tenths)
        {
            string sign = tenths < 0 ? "-" : string.Empty;
            long a = Math.Abs((long)tenths);
            return sign + (a / 10).ToString(CultureInfo.InvariantCulture) + "." + (a % 10).ToString(CultureInfo.InvariantCulture);
        }
    }
}
