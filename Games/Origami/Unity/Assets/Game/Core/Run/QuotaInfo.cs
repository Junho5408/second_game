using System;

namespace Origami.Core.Run
{
    /// <summary>One quota of the debt (C-331, D-315, R-022). Immutable, value equality. Instances come from <see cref="RunCalendar"/>.</summary>
    public sealed class QuotaInfo : IEquatable<QuotaInfo>
    {
        internal QuotaInfo(int number, int night, int amount)
        {
            Number = number;
            Night = night;
            Amount = amount;
        }

        /// <summary>1..4 (the n of QuotaPaid(n), R-024).</summary>
        public int Number { get; }

        /// <summary>Night it is checked on: 3, 6, 9, 12.</summary>
        public int Night { get; }

        /// <summary>30, 100, 260, 610.</summary>
        public int Amount { get; }

        public bool Equals(QuotaInfo other) =>
            other != null && Number == other.Number && Night == other.Night && Amount == other.Amount;

        public override bool Equals(object obj) => Equals(obj as QuotaInfo);

        public override int GetHashCode()
        {
            unchecked
            {
                return ((Number * 397) ^ Night) * 397 ^ Amount;
            }
        }
    }
}
