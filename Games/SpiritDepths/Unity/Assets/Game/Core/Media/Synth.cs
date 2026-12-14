using System;
using SpiritDepths.Core.Util;

namespace SpiritDepths.Core.Media
{
    /// <summary>
    /// Offline synthesis of DS-32/DS-34 recipes into mono PCM (IC-17, IC-20c, AD-12). Deterministic: noise comes from a PCG32 with a
    /// fixed seed per layer/voice, so the same recipe always gives the same array. Output is clipped to [−1, 1].
    /// Envelopes are linear and sample-based: the first sample of an attack and the last sample of a release are exactly 0,
    /// so notes and loops start and end silent (no click at the loop seam).
    /// <para><see cref="Render"/> (IC-20c): per layer wave → × (attack·release linear) × (decay e^(−(t − attack)/τ), t from the layer
    /// start) → one-pole low-pass → sum → echo y[n] += Σ_k fb^k · x[n − k·d] → volume → clip. <see cref="RenderLoop"/>: per voice
    /// vibrato f × 2^(depth·sin(2π·rate·t)/12) (t = loop time), per-note decay, voice low-pass, then the track echo wrapped around
    /// the loop seam (the taps of the last samples land at the start, so the loop has no seam). Fields that are absent (0 / null)
    /// skip their stage entirely, so pre-060 recipes give the same samples bit for bit.</para>
    /// </summary>
    public static class Synth
    {
        public const int SampleRate = 22050;

        /// <summary>Attack/release of each music note (seconds) — the music format has no per-note envelope.</summary>
        public const double NoteAttack = 0.005, NoteRelease = 0.03;

        private const ulong NoiseSeed = 0x5EED5EEDUL;

        /// <summary>Length = ceil(<see cref="SoundRecipe.Duration"/> (layers + echo tail) × <see cref="SampleRate"/>).</summary>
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
                var tone = new Tone
                {
                    Wave = l.Wave, F0 = l.FreqStart, F1 = l.FreqEnd, Duty = l.Duty, Gain = l.Gain,
                    Attack = (int)Math.Round(l.Attack * SampleRate), Release = (int)Math.Round(l.Release * SampleRate),
                    Decay = l.Decay, AttackSeconds = l.Attack,
                };
                if (l.Lowpass > 0)
                {
                    var layer = new double[mix.Length];
                    AddTone(layer, s0, len, tone, Pcg32.Seed(NoiseSeed, (ulong)li));
                    LowPass(layer, l.Lowpass, 0, layer.Length);
                    for (int i = 0; i < mix.Length; i++) mix[i] += layer[i];
                }
                else
                {
                    AddTone(mix, s0, len, tone, Pcg32.Seed(NoiseSeed, (ulong)li));
                }
            }
            if (r.Echo != null) Echo(mix, r.Echo, false);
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
                double[] target = v.Lowpass > 0 ? new double[n] : mix;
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
                    int a = Math.Min(attack, len / 2);
                    var tone = new Tone
                    {
                        Wave = v.Wave, F0 = f, F1 = f, Duty = v.Duty, Gain = v.Gain, Attack = a, Release = release,
                        Decay = v.Decay, AttackSeconds = a / (double)SampleRate, VibratoDepth = v.VibratoDepth, VibratoRate = v.VibratoRate,
                    };
                    AddTone(target, s0, len, tone, noise);
                }
                if (v.Lowpass > 0)
                {
                    LowPass(target, v.Lowpass, 0, n);
                    for (int i = 0; i < n; i++) mix[i] += target[i];
                }
            }
            if (t.Echo != null) Echo(mix, t.Echo, true);
            return ToFloats(mix, t.Volume);
        }

        /// <summary>One tone's parameters (internal — keeps AddTone's argument list readable).</summary>
        private struct Tone
        {
            public Waveform Wave;
            public double F0, F1, Duty, Gain;
            public int Attack, Release;
            public double Decay, AttackSeconds;
            public double VibratoDepth, VibratoRate;
        }

        private static void AddTone(double[] mix, int s0, int len, Tone t, Pcg32 noise)
        {
            double phase = 0;
            for (int i = 0; i < len; i++)
            {
                int idx = s0 + i;
                if (idx < 0) continue;
                if (idx >= mix.Length) break;
                double env = 1.0;
                if (t.Attack > 0 && i < t.Attack) env = i / (double)t.Attack;
                int fromEnd = len - 1 - i;
                if (t.Release > 0 && fromEnd < t.Release) env = Math.Min(env, fromEnd / (double)t.Release);
                if (t.Decay > 0)
                {
                    double since = i / (double)SampleRate - t.AttackSeconds;
                    if (since > 0) env *= Math.Exp(-since / t.Decay);
                }
                double v = Oscillator(t.Wave, phase, t.Duty, noise);
                double u = len > 1 ? i / (double)(len - 1) : 0;
                double f = t.F0 + (t.F1 - t.F0) * u;
                if (t.VibratoDepth > 0)
                    f *= Math.Pow(2.0, t.VibratoDepth * Math.Sin(2.0 * Math.PI * t.VibratoRate * idx / SampleRate) / 12.0);
                phase += f / SampleRate;
                phase -= Math.Floor(phase);
                mix[idx] += v * env * t.Gain;
            }
        }

        /// <summary>One-pole low-pass y += α(x − y), α = 1 − e^(−2π·fc/SR), in place over [from, to).</summary>
        private static void LowPass(double[] x, double cutoff, int from, int to)
        {
            double alpha = 1.0 - Math.Exp(-2.0 * Math.PI * cutoff / SampleRate);
            double y = 0;
            for (int i = from; i < to; i++)
            {
                y += alpha * (x[i] - y);
                x[i] = y;
            }
        }

        /// <summary>y[n] = x[n] + Σ_{k=1..taps} fb^k · x[n − k·d] over the dry signal; <paramref name="wrap"/> → indices before 0
        /// wrap to the end (music loops).</summary>
        private static void Echo(double[] mix, EchoSpec e, bool wrap)
        {
            int d = (int)Math.Round(e.Delay * SampleRate);
            if (d <= 0 || mix.Length == 0) return;
            var dry = (double[])mix.Clone();
            int n = dry.Length;
            for (int k = 1; k <= e.Taps; k++)
            {
                double g = Math.Pow(e.Feedback, k);
                if (g == 0) continue;
                int shift = k * d;
                for (int i = 0; i < n; i++)
                {
                    int src = i - shift;
                    if (src < 0)
                    {
                        if (!wrap) continue;
                        src = ((src % n) + n) % n;
                    }
                    mix[i] += g * dry[src];
                }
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
