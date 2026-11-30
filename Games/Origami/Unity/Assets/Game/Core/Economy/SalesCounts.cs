using System;
using Origami.Core.Catalog;

namespace Origami.Core.Economy
{
    /// <summary>
    /// Immutable sale counts per model of <see cref="ModelCatalog.Models"/> (C-330 [T5], R-020 "작품별 판매 수", input of the boss
    /// demand list R-025). Part of the game snapshot. Value equality.
    /// </summary>
    public sealed class SalesCounts : IEquatable<SalesCounts>
    {
        /// <summary>All counts 0.</summary>
        public static readonly SalesCounts Empty = new SalesCounts(new int[ModelCatalog.Models.Count]);

        // index = catalogue index
        private readonly int[] _counts;

        private SalesCounts(int[] counts)
        {
            _counts = counts;
            int sum = 0;
            foreach (var c in counts) sum += c;
            Sum = sum;
        }

        /// <summary>Number sold of the model; 0 for null/unknown IDs. Never throws.</summary>
        public int Get(string modelId)
        {
            int i = ModelCatalog.IndexOf(modelId);
            return i < 0 ? 0 : _counts[i];
        }

        /// <summary>Total pieces sold (all models).</summary>
        public int Sum { get; }

        /// <summary>Copy with the model set to <paramref name="count"/>.</summary>
        /// <exception cref="ArgumentException">unknown or null model ID.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> &lt; 0.</exception>
        public SalesCounts With(string modelId, int count)
        {
            int i = ModelCatalog.IndexOf(modelId);
            if (i < 0) throw new ArgumentException("unknown model ID " + (modelId ?? "null"), nameof(modelId));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            var copy = (int[])_counts.Clone();
            copy[i] = count;
            return new SalesCounts(copy);
        }

        /// <summary>Copy with the model increased by 1. Same exceptions as <see cref="With"/>.</summary>
        public SalesCounts Increment(string modelId) => With(modelId, Get(modelId) + 1);

        public bool Equals(SalesCounts other)
        {
            if (ReferenceEquals(other, null)) return false;
            for (int i = 0; i < _counts.Length; i++)
                if (_counts[i] != other._counts[i]) return false;
            return true;
        }

        public override bool Equals(object obj) => Equals(obj as SalesCounts);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = 19;
                for (int i = 0; i < _counts.Length; i++) h = h * 31 + _counts[i];
                return h;
            }
        }
    }
}
