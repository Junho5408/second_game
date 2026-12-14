using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Media;

namespace SpiritDepths.Tests.Media
{
    /// <summary>DS-32 sound recipes and music (IC-17): parsing, format errors, deterministic synthesis in [−1, 1].</summary>
    public class SynthTests
    {
        internal const string Sfx =
            "{\"version\": 1, \"sounds\": [" +
            " {\"id\": \"sfx_hit\", \"volume\": 0.6, \"layers\": [" +
            "  {\"wave\": \"noise\", \"start\": 0.0, \"length\": 0.06, \"attack\": 0.002, \"release\": 0.05, \"gain\": 0.5}," +
            "  {\"wave\": \"square\", \"duty\": 0.25, \"freq\": [220, 110], \"start\": 0.0, \"length\": 0.10, \"attack\": 0.002, \"release\": 0.08, \"gain\": 0.6}]}," +
            " {\"id\": \"sfx_loud\", \"volume\": 1, \"layers\": [" +
            "  {\"wave\": \"square\", \"freq\": [440, 440], \"start\": 0, \"length\": 0.2, \"attack\": 0, \"release\": 0, \"gain\": 1}," +
            "  {\"wave\": \"saw\", \"freq\": [300, 900], \"start\": 0.05, \"length\": 0.2, \"attack\": 0, \"release\": 0, \"gain\": 1}," +
            "  {\"wave\": \"triangle\", \"freq\": [100, 100], \"start\": 0, \"length\": 0.3, \"attack\": 0.01, \"release\": 0.01, \"gain\": 1}," +
            "  {\"wave\": \"sine\", \"freq\": [660, 330], \"start\": 0.1, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 1}]}" +
            "]}";

        internal const string Music =
            "{\"version\": 1, \"tracks\": [" +
            " {\"id\": \"bgm_test\", \"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 2, \"volume\": 0.35, \"voices\": [" +
            "  {\"wave\": \"triangle\", \"gain\": 0.5, \"notes\": \"C4/1 E4/1 G4/2 R/1 A3/1 C#4/1.5 Bb3/0.5\"}," +
            "  {\"wave\": \"square\", \"duty\": 0.25, \"gain\": 0.25, \"notes\": \"C3/4 G2/4\"}]}" +
            "]}";

        private static string OneSound(string layer, string volume = "0.5") =>
            "{\"version\": 1, \"sounds\": [{\"id\": \"sfx_a\", \"volume\": " + volume + ", \"layers\": [" + layer + "]}]}";

        private static string OneTrack(string fields, string voice) =>
            "{\"version\": 1, \"tracks\": [{\"id\": \"bgm_a\", " + fields + ", \"voices\": [" + voice + "]}]}";

        private const string OkLayer = "{\"wave\": \"sine\", \"freq\": [440, 440], \"start\": 0, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 0.5}";
        private const string OkTrackFields = "\"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.5";
        private const string OkVoice = "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"C4/4\"}";

        [Test]
        public void DS32_ParsesSoundsAndTracks()
        {
            AudioLibrary lib = AudioLibrary.Parse(Sfx, Music);
            Assert.AreEqual(2, lib.Sounds.Count);
            SoundRecipe hit = lib.Sounds[0];
            Assert.AreEqual("sfx_hit", hit.Id);
            Assert.AreEqual(0.6, hit.Volume, 1e-9);
            Assert.AreEqual(2, hit.Layers.Count);
            Assert.AreEqual(Waveform.Noise, hit.Layers[0].Wave);
            Assert.AreEqual(Waveform.Square, hit.Layers[1].Wave);
            Assert.AreEqual(0.25, hit.Layers[1].Duty, 1e-9);
            Assert.AreEqual(220.0, hit.Layers[1].FreqStart, 1e-9);
            Assert.AreEqual(110.0, hit.Layers[1].FreqEnd, 1e-9);
            Assert.AreEqual(0.5, lib.Sounds[1].Layers[0].Duty, 1e-9, "duty default 0.5");
            Assert.IsTrue(lib.TryGetSound("sfx_loud", out SoundRecipe loud));
            Assert.AreSame(lib.Sounds[1], loud);
            Assert.IsFalse(lib.TryGetSound("nope", out _));

            Assert.AreEqual(1, lib.Tracks.Count);
            MusicTrack t = lib.Tracks[0];
            Assert.AreEqual("bgm_test", t.Id);
            Assert.AreEqual(2, t.Voices.Count);
            Assert.AreEqual(7, t.Voices[0].Notes.Count);
            Assert.AreEqual(60, t.Voices[0].Notes[0].Midi, "C4 = MIDI 60");
            Assert.AreEqual(4, t.Voices[0].Notes[0].Quarters, "1 beat = 4 quarters");
            Assert.IsTrue(t.Voices[0].Notes[3].IsRest);
            Assert.AreEqual(57, t.Voices[0].Notes[4].Midi, "A3 = 57");
            Assert.AreEqual(61, t.Voices[0].Notes[5].Midi, "C#4 = 61");
            Assert.AreEqual(6, t.Voices[0].Notes[5].Quarters);
            Assert.AreEqual(58, t.Voices[0].Notes[6].Midi, "Bb3 = 58");
            Assert.IsTrue(lib.TryGetTrack("bgm_test", out _));
        }

        [Test]
        public void DS32_NullFilesGiveEmptyLists()
        {
            AudioLibrary lib = AudioLibrary.Parse(null, null);
            Assert.AreEqual(0, lib.Sounds.Count);
            Assert.AreEqual(0, lib.Tracks.Count);
        }

        [Test]
        public void IC17_RenderIsDeterministic()
        {
            SoundRecipe hit = AudioLibrary.Parse(Sfx, null).Sounds[0];
            float[] a = Synth.Render(hit);
            float[] b = Synth.Render(AudioLibrary.Parse(Sfx, null).Sounds[0]);
            CollectionAssert.AreEqual(a, b, "same recipe → same array (noise uses a fixed PCG32 seed)");
            bool nonZero = false;
            foreach (float v in a) nonZero |= v != 0f;
            Assert.IsTrue(nonZero);
        }

        [Test]
        public void IC17_RenderLengthIsTheLatestLayerEnd()
        {
            AudioLibrary lib = AudioLibrary.Parse(Sfx, null);
            Assert.AreEqual((int)Math.Ceiling(0.10 * Synth.SampleRate), Synth.Render(lib.Sounds[0]).Length);
            Assert.AreEqual((int)Math.Ceiling(0.30 * Synth.SampleRate), Synth.Render(lib.Sounds[1]).Length);
        }

        [Test]
        public void IC17_RenderStaysInMinusOneToOne()
        {
            // Four full-gain layers overlap: the raw sum exceeds 1 and must be clipped.
            float[] s = Synth.Render(AudioLibrary.Parse(Sfx, null).Sounds[1]);
            float max = 0f;
            foreach (float v in s)
            {
                Assert.That(v, Is.InRange(-1f, 1f));
                Assert.IsFalse(float.IsNaN(v));
                max = Math.Max(max, Math.Abs(v));
            }
            Assert.AreEqual(1f, max, 1e-6, "clipped at full scale");
        }

        [Test]
        public void IC17_RenderLoopIsDeterministicAndInRange()
        {
            MusicTrack t = AudioLibrary.Parse(null, Music).Tracks[0];
            float[] a = Synth.RenderLoop(t);
            float[] b = Synth.RenderLoop(AudioLibrary.Parse(null, Music).Tracks[0]);
            // 2 bars × 4 beats at 120 bpm = 4 s.
            Assert.AreEqual(4 * Synth.SampleRate, a.Length);
            CollectionAssert.AreEqual(a, b);
            foreach (float v in a) Assert.That(v, Is.InRange(-1f, 1f));
            Assert.AreEqual(0f, a[0], 1e-6, "notes start at zero envelope (seamless loop)");
            Assert.AreEqual(0f, a[a.Length - 1], 1e-3, "and end at zero envelope");
        }

        [Test]
        public void IC17_SynthRejectsNull()
        {
            Assert.Throws<ArgumentNullException>(() => Synth.Render(null));
            Assert.Throws<ArgumentNullException>(() => Synth.RenderLoop(null));
        }

        [TestCase("{\"wave\": \"buzz\", \"freq\": [440, 440], \"start\": 0, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_UnknownWave")]
        [TestCase("{\"wave\": \"sine\", \"freq\": [10, 440], \"start\": 0, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_FreqBelow20")]
        [TestCase("{\"wave\": \"sine\", \"freq\": [440, 9000], \"start\": 0, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_FreqAbove8000")]
        [TestCase("{\"wave\": \"sine\", \"freq\": [440], \"start\": 0, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_FreqOneValue")]
        [TestCase("{\"wave\": \"sine\", \"start\": 0, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_FreqMissing")]
        [TestCase("{\"wave\": \"noise\", \"freq\": [440, 440], \"start\": 0, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_NoiseWithFreq")]
        [TestCase("{\"wave\": \"sine\", \"duty\": 0.5, \"freq\": [440, 440], \"start\": 0, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_DutyNotSquare")]
        [TestCase("{\"wave\": \"square\", \"duty\": 0.95, \"freq\": [440, 440], \"start\": 0, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_DutyRange")]
        [TestCase("{\"wave\": \"sine\", \"freq\": [440, 440], \"start\": 3.0, \"length\": 0.6, \"attack\": 0, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_LongerThan3_5s")]
        [TestCase("{\"wave\": \"sine\", \"freq\": [440, 440], \"start\": 0, \"length\": 0, \"attack\": 0, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_LengthZero")]
        [TestCase("{\"wave\": \"sine\", \"freq\": [440, 440], \"start\": -0.1, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_StartNegative")]
        [TestCase("{\"wave\": \"sine\", \"freq\": [440, 440], \"start\": 0, \"length\": 0.1, \"attack\": -1, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_AttackNegative")]
        [TestCase("{\"wave\": \"sine\", \"freq\": [440, 440], \"start\": 0, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 1.5}", TestName = "DS32_Error_GainAbove1")]
        [TestCase("{\"wave\": \"sine\", \"freq\": [440, 440], \"start\": 0, \"length\": 0.1, \"attack\": 0, \"gain\": 0.5}", TestName = "DS32_Error_ReleaseMissing")]
        [TestCase("{\"wave\": \"sine\", \"freq\": [440, 440], \"start\": 0, \"length\": 0.1, \"attack\": 0, \"release\": 0, \"gain\": 0.5, \"pan\": 0}", TestName = "DS32_Error_UnknownLayerKey")]
        public void DS32_LayerErrors(string layer)
        {
            MediaException e = Assert.Throws<MediaException>(() => AudioLibrary.Parse(OneSound(layer), null));
            Assert.AreEqual("sfx.json", e.File);
            Assert.AreEqual("sfx_a", e.SpriteId, "the failing recipe id is reported");
        }

        [Test]
        public void DS32_SoundLevelErrors()
        {
            Assert.Throws<MediaException>(() => AudioLibrary.Parse(OneSound(OkLayer, "2"), null), "volume > 1");
            Assert.Throws<MediaException>(() => AudioLibrary.Parse("{\"version\": 1, \"sounds\": [{\"id\": \"sfx_a\", \"volume\": 0.5, \"layers\": []}]}", null), "no layers");
            Assert.Throws<MediaException>(() => AudioLibrary.Parse("{\"version\": 2, \"sounds\": []}", null), "version");
            Assert.Throws<MediaException>(() => AudioLibrary.Parse("{\"version\": 1, \"sounds\": [], \"x\": 1}", null), "unknown key");
            Assert.Throws<MediaException>(() => AudioLibrary.Parse("not json", null), "json");
            string dup = "{\"version\": 1, \"sounds\": [{\"id\": \"sfx_a\", \"volume\": 0.5, \"layers\": [" + OkLayer + "]}, {\"id\": \"sfx_a\", \"volume\": 0.5, \"layers\": [" + OkLayer + "]}]}";
            Assert.Throws<MediaException>(() => AudioLibrary.Parse(dup, null), "duplicate id");
            Assert.Throws<MediaException>(() => AudioLibrary.Parse("{\"version\": 1, \"sounds\": [{\"id\": \"Sfx\", \"volume\": 0.5, \"layers\": [" + OkLayer + "]}]}", null), "id format");
            Assert.DoesNotThrow(() => AudioLibrary.Parse(OneSound(OkLayer), null));
        }

        [TestCase("\"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.5", "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"C4/3\"}", TestName = "DS32_Error_BeatSumMismatch")]
        [TestCase("\"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.5", "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"H4/4\"}", TestName = "DS32_Error_BadNoteName")]
        [TestCase("\"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.5", "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"C8/4\"}", TestName = "DS32_Error_OctaveAbove7")]
        [TestCase("\"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.5", "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"C4/3.9 R/0.1\"}", TestName = "DS32_Error_BeatNotQuarterMultiple")]
        [TestCase("\"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.5", "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"C4\"}", TestName = "DS32_Error_TokenWithoutBeats")]
        [TestCase("\"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.5", "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"\"}", TestName = "DS32_Error_NoNotes")]
        [TestCase("\"bpm\": 60, \"beatsPerBar\": 4, \"bars\": 31, \"volume\": 0.5", "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"C4/124\"}", TestName = "DS32_Error_LoopLongerThan120s")]
        [TestCase("\"bpm\": 0, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.5", "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"C4/4\"}", TestName = "DS32_Error_BpmZero")]
        [TestCase("\"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.5", "{\"wave\": \"sine\", \"duty\": 0.3, \"gain\": 0.5, \"notes\": \"C4/4\"}", TestName = "DS32_Error_VoiceDutyNotSquare")]
        [TestCase("\"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1", "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"C4/4\"}", TestName = "DS32_Error_TrackVolumeMissing")]
        public void DS32_TrackErrors(string fields, string voice)
        {
            MediaException e = Assert.Throws<MediaException>(() => AudioLibrary.Parse(null, OneTrack(fields, voice)));
            Assert.AreEqual("music.json", e.File);
        }

        [Test]
        public void DS32_HugeNoteLengthsCannotWrapTheBeatSum()
        {
            // Review L2: four tokens of 2^30 beats (2^32 quarters each) once wrapped the int sum back to the right total.
            const string notes = "C4/1073741824 C4/1073741824 C4/1073741824 C4/1073741824 C4/4";
            MediaException e = Assert.Throws<MediaException>(() => AudioLibrary.Parse(null, OneTrack(OkTrackFields, "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"" + notes + "\"}")));
            StringAssert.Contains("longer than the loop", e.Message);
        }

        [Test]
        public void DS32_ValidTrackParses()
        {
            Assert.DoesNotThrow(() => AudioLibrary.Parse(null, OneTrack(OkTrackFields, OkVoice)));
        }
            // ------------------------------------------------------------------ IC-20c (060): decay, low-pass, echo, pitch, vibrato,
        // playlists, longer limits. Every new field is optional: pre-060 recipes render bit for bit as before.

        /// <summary>FNV-1a 64 over the float bits (little endian).</summary>
        private static ulong Hash(float[] a)
        {
            ulong h = 1469598103934665603UL;
            foreach (float f in a)
            {
                uint b = unchecked((uint)BitConverter.SingleToInt32Bits(f));
                for (int i = 0; i < 4; i++)
                {
                    h ^= (byte)(b >> (8 * i));
                    h *= 1099511628211UL;
                }
            }
            return h;
        }

        private static string Layer(string extra, string wave = "square", string freq = "[440, 440]", double start = 0, double length = 1.0, double attack = 0.01) =>
            "{\"wave\": \"" + wave + "\"" + (wave == "noise" ? "" : ", \"freq\": " + freq) + ", \"start\": " + Inv(start) + ", \"length\": " + Inv(length) +
            ", \"attack\": " + Inv(attack) + ", \"release\": 0, \"gain\": 0.5" + extra + "}";

        private static string Inv(double v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

        private static SoundRecipe Sound(string layer, string soundExtra = "") =>
            AudioLibrary.Parse("{\"version\": 1, \"sounds\": [{\"id\": \"sfx_a\", \"volume\": 1" + soundExtra + ", \"layers\": [" + layer + "]}]}", null).Sounds[0];

        [Test]
        public void IC20c_RecipesWithoutNewFieldsRenderExactlyAsBefore060()
        {
            // Hashes recorded from the pre-060 Synth (same recipes as Sfx/Music above): decay 0, no low-pass, no echo, no vibrato
            // must not change a single sample of the existing sounds and music.
            AudioLibrary lib = AudioLibrary.Parse(Sfx, Music);
            Assert.AreEqual(0xE1A0C6BFEABC2B32UL, Hash(Synth.Render(lib.Sounds[0])), "sfx_hit");
            Assert.AreEqual(0x011709AF080C60B7UL, Hash(Synth.Render(lib.Sounds[1])), "sfx_loud");
            Assert.AreEqual(0xF2BB750DD67954CAUL, Hash(Synth.RenderLoop(lib.Tracks[0])), "bgm_test");
            Assert.AreEqual(0.0, lib.Sounds[0].Layers[0].Decay);
            Assert.AreEqual(0.0, lib.Sounds[0].Layers[0].Lowpass);
            Assert.IsNull(lib.Sounds[0].Echo);
            Assert.AreEqual(1.0, lib.Sounds[0].PitchMin);
            Assert.AreEqual(1.0, lib.Sounds[0].PitchMax);
            Assert.IsNull(lib.Tracks[0].Echo);
            Assert.AreEqual(0.0, lib.Tracks[0].Voices[0].VibratoDepth);
            Assert.AreEqual(0, lib.Playlists.Count);
        }

        [Test]
        public void IC20c_DecayIsOneOverEAtTauAfterTheAttack()
        {
            // Square wave: |sample| = gain × envelope exactly, so the envelope can be read off the samples.
            float[] s = Synth.Render(Sound(Layer(", \"decay\": 0.2")));
            int attackEnd = (int)Math.Round(0.01 * Synth.SampleRate);
            int atTau = attackEnd + (int)Math.Round(0.2 * Synth.SampleRate);
            double ratio = Math.Abs(s[atTau]) / Math.Abs(s[attackEnd]);
            Assert.AreEqual(Math.Exp(-1), ratio, Math.Exp(-1) * 0.02, "e^-1 at t = attack + τ (±2%)");
            float[] flat = Synth.Render(Sound(Layer("")));
            Assert.AreEqual(Math.Abs(flat[attackEnd]), Math.Abs(flat[atTau]), 1e-6, "no decay → flat");
        }

        [Test]
        public void IC20c_LowpassReducesHighFrequencyEnergy()
        {
            float[] raw = Synth.Render(Sound(Layer("", "noise", length: 0.5, attack: 0)));
            float[] low = Synth.Render(Sound(Layer(", \"lowpass\": 500", "noise", length: 0.5, attack: 0)));
            Assert.AreEqual(raw.Length, low.Length);
            Assert.Less(DiffEnergy(low), DiffEnergy(raw) * 0.1, "first-difference energy (high band) drops by > 10×");
        }

        private static double DiffEnergy(float[] x)
        {
            double e = 0;
            for (int i = 1; i < x.Length; i++) e += (x[i] - x[i - 1]) * (double)(x[i] - x[i - 1]);
            return e;
        }

        [Test]
        public void IC20c_EchoPutsPeaksAtEachTap()
        {
            // A 5 ms click, echo 0.1 s × 2 taps, feedback 0.5 → copies at 0.1 s (× 0.5) and 0.2 s (× 0.25), silence between.
            SoundRecipe r = Sound(Layer("", length: 0.005, attack: 0), ", \"echo\": {\"delay\": 0.1, \"taps\": 2, \"feedback\": 0.5}");
            Assert.AreEqual(0.205, r.Duration, 1e-9, "duration includes the echo tail delay × taps");
            float[] s = Synth.Render(r);
            int d = (int)Math.Round(0.1 * Synth.SampleRate);
            Assert.AreEqual(Math.Ceiling(0.205 * Synth.SampleRate - 1e-9), s.Length);
            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(s[i] * 0.5, s[d + i], 1e-6, "tap 1 at " + i);
                Assert.AreEqual(s[i] * 0.25, s[2 * d + i], 1e-6, "tap 2 at " + i);
            }
            Assert.AreEqual(0.5f, Math.Abs(s[10]), 1e-6);
            Assert.AreEqual(0f, s[d / 2], "silence between the taps");
            float[] dry = Synth.Render(Sound(Layer("", length: 0.005, attack: 0)));
            Assert.AreEqual((int)Math.Ceiling(0.005 * Synth.SampleRate - 1e-9), dry.Length, "no echo → no tail");
        }

        [Test]
        public void IC20c_MusicEchoWrapsAroundTheLoopSeam()
        {
            // One note in the last beat only: without the wrapped echo the loop's first samples are silent.
            string track = "{\"version\": 1, \"tracks\": [{\"id\": \"bgm_a\", \"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 1, " +
                           "\"echo\": {\"delay\": 0.2, \"taps\": 1, \"feedback\": 0.5}, " +
                           "\"voices\": [{\"wave\": \"square\", \"gain\": 0.5, \"notes\": \"R/3 A4/1\"}]}]}";
            MusicTrack t = AudioLibrary.Parse(null, track).Tracks[0];
            Assert.IsNotNull(t.Echo);
            float[] s = Synth.RenderLoop(t);
            Assert.AreEqual(2 * Synth.SampleRate, s.Length, "the echo does not lengthen a loop");
            int d = (int)Math.Round(0.2 * Synth.SampleRate);
            int n = s.Length;
            bool heard = false;
            for (int i = 0; i < d; i++) heard |= s[i] != 0f;
            Assert.IsTrue(heard, "the last note's echo lands at the start of the loop");
            float[] dry = Synth.RenderLoop(AudioLibrary.Parse(null, track.Replace("\"echo\": {\"delay\": 0.2, \"taps\": 1, \"feedback\": 0.5}, ", "")).Tracks[0]);
            for (int i = 0; i < d; i++) Assert.AreEqual(dry[(i - d + n) % n] * 0.5f + dry[i], s[i], 1e-6, "wrapped tap at " + i);
        }

        [Test]
        public void IC20c_VibratoRepeatsAtItsRate()
        {
            // A4 for 2 s with vibrato 1 semitone at 2 Hz: zero crossings per 0.1 s window are highest at sin = +1 (0.125 s, 0.625 s)
            // and lowest at sin = −1 (0.375 s, 0.875 s) — the pattern repeats every 1/rate = 0.5 s.
            string track = "{\"version\": 1, \"tracks\": [{\"id\": \"bgm_a\", \"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 1, " +
                           "\"voices\": [{\"wave\": \"sine\", \"gain\": 0.5, \"vibrato\": [1, 2], \"notes\": \"A4/4\"}]}]}";
            MusicTrack t = AudioLibrary.Parse(null, track).Tracks[0];
            Assert.AreEqual(1.0, t.Voices[0].VibratoDepth);
            Assert.AreEqual(2.0, t.Voices[0].VibratoRate);
            float[] s = Synth.RenderLoop(t);
            int high1 = Crossings(s, 0.125), low1 = Crossings(s, 0.375), high2 = Crossings(s, 0.625), low2 = Crossings(s, 0.875);
            Assert.That(Math.Abs(high1 - high2), Is.LessThanOrEqualTo(1), "one period later the same pitch");
            Assert.That(Math.Abs(low1 - low2), Is.LessThanOrEqualTo(1));
            Assert.Greater(high1, low1 + 5, "pitch rises and falls by about a semitone");
            float[] plain = Synth.RenderLoop(AudioLibrary.Parse(null, track.Replace("\"vibrato\": [1, 2], ", "")).Tracks[0]);
            Assert.That(Math.Abs(Crossings(plain, 0.125) - Crossings(plain, 0.375)), Is.LessThanOrEqualTo(1), "no vibrato → steady pitch");
        }

        private static int Crossings(float[] s, double centre)
        {
            int from = (int)((centre - 0.05) * Synth.SampleRate), to = (int)((centre + 0.05) * Synth.SampleRate);
            int c = 0;
            for (int i = from + 1; i < to; i++)
            {
                if ((s[i - 1] < 0) != (s[i] < 0)) c++;
            }
            return c;
        }

        [Test]
        public void IC20c_NewFieldsRenderDeterministically()
        {
            const string sfx = "{\"version\": 1, \"sounds\": [{\"id\": \"sfx_a\", \"volume\": 0.8, \"pitch\": [0.9, 1.1], " +
                               "\"echo\": {\"delay\": 0.06, \"taps\": 3, \"feedback\": 0.4}, \"layers\": [" +
                               "{\"wave\": \"noise\", \"start\": 0, \"length\": 0.3, \"attack\": 0.01, \"release\": 0.1, \"gain\": 0.6, \"decay\": 0.1, \"lowpass\": 1200}," +
                               "{\"wave\": \"saw\", \"freq\": [300, 150], \"start\": 0.02, \"length\": 0.2, \"attack\": 0, \"release\": 0.05, \"gain\": 0.4, \"decay\": 0.05}]}]}";
            const string music = "{\"version\": 1, \"tracks\": [{\"id\": \"bgm_a\", \"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.5, " +
                                 "\"echo\": {\"delay\": 0.1, \"taps\": 2, \"feedback\": 0.3}, \"voices\": [" +
                                 "{\"wave\": \"noise\", \"gain\": 0.3, \"decay\": 0.05, \"lowpass\": 800, \"notes\": \"C4/1 R/1 C4/1 R/1\"}," +
                                 "{\"wave\": \"triangle\", \"gain\": 0.5, \"vibrato\": [0.3, 5], \"decay\": 0.6, \"notes\": \"C4/2 G4/2\"}]}]}";
            AudioLibrary a = AudioLibrary.Parse(sfx, music), b = AudioLibrary.Parse(sfx, music);
            CollectionAssert.AreEqual(Synth.Render(a.Sounds[0]), Synth.Render(b.Sounds[0]));
            CollectionAssert.AreEqual(Synth.RenderLoop(a.Tracks[0]), Synth.RenderLoop(b.Tracks[0]));
            foreach (float v in Synth.Render(a.Sounds[0])) Assert.That(v, Is.InRange(-1f, 1f));
            foreach (float v in Synth.RenderLoop(a.Tracks[0])) Assert.That(v, Is.InRange(-1f, 1f));
            Assert.AreEqual(0.9, a.Sounds[0].PitchMin, 1e-9);
            Assert.AreEqual(1.1, a.Sounds[0].PitchMax, 1e-9);
            Assert.AreEqual(0.06, a.Sounds[0].Echo.Delay, 1e-9);
            Assert.AreEqual(3, a.Sounds[0].Echo.Taps);
            Assert.AreEqual(0.4, a.Sounds[0].Echo.Feedback, 1e-9);
            Assert.AreEqual(0.1, a.Sounds[0].Layers[0].Decay, 1e-9);
            Assert.AreEqual(1200, a.Sounds[0].Layers[0].Lowpass, 1e-9);
            Assert.AreEqual(0.05, a.Tracks[0].Voices[0].Decay, 1e-9);
            Assert.AreEqual(800, a.Tracks[0].Voices[0].Lowpass, 1e-9);
            Assert.AreEqual(0.3, a.Tracks[0].Voices[1].VibratoDepth, 1e-9);
            Assert.AreEqual(5, a.Tracks[0].Voices[1].VibratoRate, 1e-9);
        }

        [Test]
        public void IC20c_LengthLimitsAre3_5And120Seconds()
        {
            Assert.AreEqual(3.5, AudioLibrary.MaxSoundSeconds);
            Assert.AreEqual(120.0, AudioLibrary.MaxLoopSeconds);
            Assert.DoesNotThrow(() => Sound(Layer("", start: 2.9, length: 0.6)), "exactly 3.5 s");
            Assert.Throws<MediaException>(() => Sound(Layer("", start: 2.95, length: 0.6)), "3.55 s");
            Assert.DoesNotThrow(() => Sound(Layer("", start: 3.0, length: 0.3), ", \"echo\": {\"delay\": 0.1, \"taps\": 2, \"feedback\": 0.3}"), "3.3 + tail 0.2 = 3.5 s");
            Assert.Throws<MediaException>(() => Sound(Layer("", start: 3.1, length: 0.3), ", \"echo\": {\"delay\": 0.1, \"taps\": 2, \"feedback\": 0.3}"), "the echo tail counts");
            Assert.DoesNotThrow(() => AudioLibrary.Parse(null, OneTrack("\"bpm\": 60, \"beatsPerBar\": 4, \"bars\": 30, \"volume\": 0.5", "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"C4/120\"}")), "exactly 120 s");
            Assert.Throws<MediaException>(() => AudioLibrary.Parse(null, OneTrack("\"bpm\": 60, \"beatsPerBar\": 1, \"bars\": 121, \"volume\": 0.5", "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"C4/121\"}")), "121 s");
        }

        [TestCase(", \"decay\": 0.001", TestName = "IC20c_Error_DecayBelowMin")]
        [TestCase(", \"decay\": 3.5", TestName = "IC20c_Error_DecayAboveMax")]
        [TestCase(", \"lowpass\": 20", TestName = "IC20c_Error_LowpassBelow50")]
        [TestCase(", \"lowpass\": 9000", TestName = "IC20c_Error_LowpassAbove8000")]
        [TestCase(", \"decay\": \"long\"", TestName = "IC20c_Error_DecayNotANumber")]
        public void IC20c_LayerFieldErrors(string extra)
        {
            MediaException e = Assert.Throws<MediaException>(() => AudioLibrary.Parse(OneSound(Layer(extra, length: 0.1)), null));
            Assert.AreEqual("sfx.json", e.File);
            Assert.AreEqual("sfx_a", e.SpriteId);
        }

        [TestCase(", \"pitch\": [1.2, 1.0]", TestName = "IC20c_Error_PitchMinAboveMax")]
        [TestCase(", \"pitch\": [0.4, 1.0]", TestName = "IC20c_Error_PitchBelow0_5")]
        [TestCase(", \"pitch\": [1.0, 2.5]", TestName = "IC20c_Error_PitchAbove2")]
        [TestCase(", \"pitch\": [1.0]", TestName = "IC20c_Error_PitchOneValue")]
        [TestCase(", \"pitch\": 1.0", TestName = "IC20c_Error_PitchNotAnArray")]
        [TestCase(", \"echo\": {\"delay\": 0.03, \"taps\": 1, \"feedback\": 0.3}", TestName = "IC20c_Error_EchoDelayBelow0_04")]
        [TestCase(", \"echo\": {\"delay\": 0.25, \"taps\": 1, \"feedback\": 0.3}", TestName = "IC20c_Error_EchoDelayAbove0_2")]
        [TestCase(", \"echo\": {\"delay\": 0.1, \"taps\": 4, \"feedback\": 0.3}", TestName = "IC20c_Error_EchoTapsAbove3")]
        [TestCase(", \"echo\": {\"delay\": 0.1, \"taps\": 0, \"feedback\": 0.3}", TestName = "IC20c_Error_EchoTapsZero")]
        [TestCase(", \"echo\": {\"delay\": 0.1, \"taps\": 1, \"feedback\": 0.7}", TestName = "IC20c_Error_EchoFeedbackAbove0_6")]
        [TestCase(", \"echo\": {\"delay\": 0.1, \"taps\": 1}", TestName = "IC20c_Error_EchoFeedbackMissing")]
        [TestCase(", \"echo\": {\"delay\": 0.1, \"taps\": 1, \"feedback\": 0.3, \"wet\": 1}", TestName = "IC20c_Error_EchoUnknownKey")]
        public void IC20c_SoundFieldErrors(string extra)
        {
            MediaException e = Assert.Throws<MediaException>(() => Sound(OkLayer, extra));
            Assert.AreEqual("sfx.json", e.File);
            Assert.AreEqual("sfx_a", e.SpriteId);
        }

        [TestCase("\"vibrato\": [1.5, 5], ", TestName = "IC20c_Error_VibratoDepthAbove1")]
        [TestCase("\"vibrato\": [0.5, 0.2], ", TestName = "IC20c_Error_VibratoRateBelow0_5")]
        [TestCase("\"vibrato\": [0.5, 12], ", TestName = "IC20c_Error_VibratoRateAbove10")]
        [TestCase("\"vibrato\": [0.5], ", TestName = "IC20c_Error_VibratoOneValue")]
        [TestCase("\"decay\": 4, ", TestName = "IC20c_Error_VoiceDecayAbove3")]
        [TestCase("\"lowpass\": 10, ", TestName = "IC20c_Error_VoiceLowpassBelow50")]
        public void IC20c_VoiceFieldErrors(string extra)
        {
            MediaException e = Assert.Throws<MediaException>(() => AudioLibrary.Parse(null, OneTrack(OkTrackFields, "{\"wave\": \"sine\", \"gain\": 0.5, " + extra + "\"notes\": \"C4/4\"}")));
            Assert.AreEqual("music.json", e.File);
        }

        private const string TwoTracks =
            "{\"id\": \"bgm_a\", \"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.5, \"voices\": [{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"C4/4\"}]}," +
            "{\"id\": \"bgm_b\", \"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.5, \"voices\": [{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"E4/4\"}]}";

        private static AudioLibrary WithPlaylists(string playlists) =>
            AudioLibrary.Parse(null, "{\"version\": 1, \"tracks\": [" + TwoTracks + "], \"playlists\": [" + playlists + "]}");

        [Test]
        public void IC20c_PlaylistsListTracksInOrder()
        {
            AudioLibrary lib = WithPlaylists("{\"id\": \"bgm_moss\", \"tracks\": [\"bgm_b\", \"bgm_a\"]}, {\"id\": \"bgm_one\", \"tracks\": [\"bgm_a\"]}");
            CollectionAssert.AreEqual(new[] { "bgm_moss", "bgm_one" }, lib.Playlists);
            Assert.IsTrue(lib.TryGetPlaylist("bgm_moss", out IReadOnlyList<string> ids));
            CollectionAssert.AreEqual(new[] { "bgm_b", "bgm_a" }, ids);
            Assert.IsFalse(lib.TryGetPlaylist("bgm_a", out IReadOnlyList<string> none), "a track is not a playlist");
            Assert.IsNull(none);
            Assert.IsFalse(lib.TryGetPlaylist(null, out _));
        }

        [TestCase("{\"id\": \"bgm_moss\", \"tracks\": [\"bgm_c\"]}", TestName = "IC20c_Error_PlaylistUnknownTrack")]
        [TestCase("{\"id\": \"bgm_moss\", \"tracks\": []}", TestName = "IC20c_Error_PlaylistEmpty")]
        [TestCase("{\"id\": \"bgm_moss\", \"tracks\": [\"bgm_a\", \"bgm_b\", \"bgm_a\", \"bgm_b\", \"bgm_a\"]}", TestName = "IC20c_Error_PlaylistMoreThan4")]
        [TestCase("{\"id\": \"bgm_a\", \"tracks\": [\"bgm_b\"]}", TestName = "IC20c_Error_PlaylistIdIsATrackId")]
        [TestCase("{\"id\": \"bgm_moss\", \"tracks\": [\"bgm_a\"]}, {\"id\": \"bgm_moss\", \"tracks\": [\"bgm_b\"]}", TestName = "IC20c_Error_PlaylistDuplicate")]
        [TestCase("{\"id\": \"bgm_moss\", \"tracks\": [\"bgm_a\"], \"shuffle\": true}", TestName = "IC20c_Error_PlaylistUnknownKey")]
        [TestCase("{\"id\": \"bgm_moss\", \"tracks\": [1]}", TestName = "IC20c_Error_PlaylistTrackNotAString")]
        public void IC20c_PlaylistErrors(string playlists)
        {
            MediaException e = Assert.Throws<MediaException>(() => WithPlaylists(playlists));
            Assert.AreEqual("music.json", e.File);
        }
    }
}
