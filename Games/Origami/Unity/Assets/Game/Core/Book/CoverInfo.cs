using System;
using Origami.Core.Folding;

namespace Origami.Core.Book
{
    /// <summary>
    /// Data of a cover page (C-160, C-321, CONTENT §3). Only built for readable books (a locked book's cover page is sealed). Immutable.
    /// </summary>
    public sealed class CoverInfo
    {
        private readonly int _pagePrice;
        private readonly bool _owned;

        internal CoverInfo(string modelId, string name, PaperState silhouette, double rotationDeg, int difficulty, int actionCount,
            string techniques, int basePrice, int pagePrice, bool owned)
        {
            ModelId = modelId;
            Name = name;
            Silhouette = silhouette;
            RotationDeg = rotationDeg;
            Difficulty = difficulty;
            ActionCount = actionCount;
            Techniques = techniques;
            BasePrice = basePrice;
            _pagePrice = pagePrice;
            _owned = owned;
        }

        public string ModelId { get; }
        public string Name { get; }

        /// <summary>Reference state of the model (drawn grey when not owned).</summary>
        public PaperState Silhouette { get; }

        /// <summary>Picture rotation (tulip, cicada 45°).</summary>
        public double RotationDeg { get; }

        /// <summary>Number of ★.</summary>
        public int Difficulty { get; }

        public int ActionCount { get; }
        public string Techniques { get; }
        public int BasePrice { get; }

        /// <summary>[shim T5→T11] The book price (v2: page price).</summary>
        [Obsolete("v3 shim — T11에서 삭제: BookContents.Price")]
        public int PagePrice => _pagePrice;

        /// <summary>[shim T5→T11] Always true in v3 (covers are only shown for readable books).</summary>
        [Obsolete("v3 shim — T11에서 삭제: BookContents.Owned")]
        public bool Owned => _owned;

        /// <summary>[shim T5→T11] = !Owned (always false in v3).</summary>
        [Obsolete("v3 shim — T11에서 삭제: BookContents.Buyable")]
        public bool Buyable => !_owned;
    }
}
