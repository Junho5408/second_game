using System;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// Offline synthesis of DS-32 recipes into mono PCM (IC-17, AD-12). Deterministic: noise comes from a PCG32 with a fixed
    /// seed per layer/voice, so the same recipe always gives the same array. Output is clipped to [−1, 1].
    /// Envelopes are linear and sample-based: the first sample of an attack and the last sample of a release are exactly 0,
    /// so notes and loops start and end silent (no click at the loop seam).
    /// </summary>
    public static class Synth
    {
        public const int SampleRate = 22050;

        /// <summary>Attack/release of each music note (seconds) — the music format has no per-note envelope.</summary>
        public const double NoteAttack = 0.005, NoteRelease = 0.03;

        private const ulong NoiseSeed = 0x5EED5EEDUL;

        /// <summary>Length = ceil(latest layer end × <see cref="SampleRate"/>).</summary>
        public static float[] Render(SoundRecipe r)
        {
            if (r == null) throw new ArgumentNullException(nameof(r));
            int n = (int)Math.Ceiling(r.Duration * SampleRate - 1e-9);
            var mix = new double[Math.Max(0, n)];
            for (int li = 0; li < r.Layers.Count; li++)
            {
                SoundLayer l = r.Layers[li];
                int s0 = (int)Math.Round(l.Start * SampleRate);
                int len = (int)Math.Round(l.Length * SampleRate);
                AddTone(mix, s0, len, l.Wave, l.FreqStart, l.FreqEnd, l.Duty, l.Gain,
                    (int)Math.Round(l.Attack * SampleRate), (int)Math.Round(l.Release * SampleRate), Pcg32.Seed(NoiseSeed, (ulong)li));
            }
            return ToFloats(mix, r.Volume);
        }

        /// <summary>One loop of the track: round(totalBeats × 60 / bpm × <see cref="SampleRate"/>) samples.</summary>
        public static float[] RenderLoop(MusicTrack t)
        {
            if (t == null) throw new ArgumentNullException(nameof(t));
            double samplesPerQuarter = SampleRate * 60.0 / t.Bpm / 4.0;
            int n = (int)Math.Round(t.TotalBeats * 4 * samplesPerQuarter);
            var mix = new double[n];
            int attack = (int)Math.Round(NoteAttack * SampleRate);
            for (int vi = 0; vi < t.Voices.Count; vi++)
            {
                MusicVoice v = t.Voices[vi];
                Pcg32 noise = Pcg32.Seed(NoiseSeed, 1000UL + (ulong)vi);
                long q = 0;
                foreach (MusicNote note in v.Notes)
                {
                    int s0 = (int)Math.Round(q * samplesPerQuarter);
                    q += note.Quarters;
                    int s1 = Math.Min(n, (int)Math.Round(q * samplesPerQuarter));
                    if (note.IsRest || s1 <= s0) continue;
                    int len = s1 - s0;
                    double f = 440.0 * Math.Pow(2.0, (note.Midi - 69) / 12.0);
                    int release = Math.Min((int)Math.Round(NoteRelease * SampleRate), len / 2);
                    AddTone(mix, s0, len, v.Wave, f, f, v.Duty, v.Gain, Math.Min(attack, len / 2), release, noise);
                }
            }
            return ToFloats(mix, t.Volume);
        }

        private static void AddTone(double[] mix, int s0, int len, Waveform wave, double f0, double f1, double duty, double gain,
            int attack, int release, Pcg32 noise)
        {
            double phase = 0;
            for (int i = 0; i < len; i++)
            {
                int idx = s0 + i;
                if (idx < 0) continue;
                if (idx >= mix.Length) break;
                double env = 1.0;
                if (attack > 0 && i < attack) env = i / (double)attack;
                int fromEnd = len - 1 - i;
                if (release > 0 && fromEnd < release) env = Math.Min(env, fromEnd / (double)release);
                double v = Oscillator(wave, phase, duty, noise);
                double u = len > 1 ? i / (double)(len - 1) : 0;
                double f = f0 + (f1 - f0) * u;
                phase += f / SampleRate;
                phase -= Math.Floor(phase);
                mix[idx] += v * env * gain;
            }
        }

        private static double Oscillator(Waveform wave, double phase, double duty, Pcg32 noise)
        {
            switch (wave)
            {
                case Waveform.Square: return phase < duty ? 1.0 : -1.0;
                case Waveform.Triangle: return 4.0 * Math.Abs(phase - 0.5) - 1.0;
                case Waveform.Saw: return 2.0 * phase - 1.0;
                case Waveform.Sine: return Math.Sin(2.0 * Math.PI * phase);
                case Waveform.Noise: return noise.NextUInt() / (double)uint.MaxValue * 2.0 - 1.0;
                default: throw new ArgumentOutOfRangeException(nameof(wave));
            }
        }

        private static float[] ToFloats(double[] mix, double volume)
        {
            var o = new float[mix.Length];
            for (int i = 0; i < mix.Length; i++)
            {
                double v = mix[i] * volume;
                if (v > 1.0) v = 1.0;
                else if (v < -1.0) v = -1.0;
                o[i] = (float)v;
            }
            return o;
        }
    }
}
