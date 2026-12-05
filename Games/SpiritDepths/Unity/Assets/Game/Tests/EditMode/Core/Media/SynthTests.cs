using System;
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
        [TestCase("{\"wave\": \"sine\", \"freq\": [440, 440], \"start\": 1.0, \"length\": 0.6, \"attack\": 0, \"release\": 0, \"gain\": 0.5}", TestName = "DS32_Error_LongerThan1_5s")]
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
        [TestCase("\"bpm\": 60, \"beatsPerBar\": 4, \"bars\": 9, \"volume\": 0.5", "{\"wave\": \"sine\", \"gain\": 0.5, \"notes\": \"C4/36\"}", TestName = "DS32_Error_LoopLongerThan32s")]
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
    }
}
