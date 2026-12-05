using System.Collections.Generic;

namespace SpiritDepths.Core.Media
{
    /// <summary>A sound effect recipe (DS-32 sfx.json). Immutable.</summary>
    public sealed class SoundRecipe
    {
        internal SoundRecipe(string id, double volume, IReadOnlyList<SoundLayer> layers)
        {
            Id = id;
            Volume = volume;
            Layers = layers;
        }

        public string Id { get; }

        /// <summary>0..1, applied after mixing the layers.</summary>
        public double Volume { get; }

        public IReadOnlyList<SoundLayer> Layers { get; }

        /// <summary>Latest layer end in seconds (≤ 1.5).</summary>
        public double Duration
        {
            get
            {
                double d = 0;
                for (int i = 0; i < Layers.Count; i++)
                {
                    double end = Layers[i].Start + Layers[i].Length;
                    if (end > d) d = end;
                }
                return d;
            }
        }
    }
}
