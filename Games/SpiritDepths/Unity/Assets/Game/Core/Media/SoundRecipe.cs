using System.Collections.Generic;

namespace SpiritDepths.Core.Media
{
    /// <summary>A sound effect recipe (DS-32 sfx.json, DS-34 additions). Immutable.</summary>
    public sealed class SoundRecipe
    {
        internal SoundRecipe(string id, double volume, IReadOnlyList<SoundLayer> layers, EchoSpec echo = null, double pitchMin = 1.0,
            double pitchMax = 1.0)
        {
            Id = id;
            Volume = volume;
            Layers = layers;
            Echo = echo;
            PitchMin = pitchMin;
            PitchMax = pitchMax;
        }

        public string Id { get; }

        /// <summary>0..1, applied after mixing the layers.</summary>
        public double Volume { get; }

        public IReadOnlyList<SoundLayer> Layers { get; }

        /// <summary>DS-34 "echo"; null = none.</summary>
        public EchoSpec Echo { get; }

        /// <summary>DS-34 "pitch" [min, max] (0.5..2.0), [1, 1] when absent: the per-play wobble range (P-18). Synth does not use it —
        /// the Runtime SoundBoard draws a pitch per play.</summary>
        public double PitchMin { get; }

        public double PitchMax { get; }

        /// <summary>Latest layer end plus the echo tail (Delay × Taps) in seconds (≤ <see cref="AudioLibrary.MaxSoundSeconds"/>).</summary>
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
                return Echo == null ? d : d + Echo.Tail;
            }
        }
    }
}
