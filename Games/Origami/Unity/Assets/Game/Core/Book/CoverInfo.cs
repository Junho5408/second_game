using Origami.Core.Folding;

namespace Origami.Core.Book
{
    /// <summary>
    /// Data of a cover page (C-160, C-321, CONTENT §3). Only built for readable books (a locked book's cover page is sealed). Immutable.
    /// </summary>
    public sealed class CoverInfo
    {
        internal CoverInfo(string modelId, string name, PaperState silhouette, double rotationDeg, int difficulty, int actionCount,
            string techniques, int basePrice)
        {
            ModelId = modelId;
            Name = name;
            Silhouette = silhouette;
            RotationDeg = rotationDeg;
            Difficulty = difficulty;
            ActionCount = actionCount;
            Techniques = techniques;
            BasePrice = basePrice;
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
    }
}
