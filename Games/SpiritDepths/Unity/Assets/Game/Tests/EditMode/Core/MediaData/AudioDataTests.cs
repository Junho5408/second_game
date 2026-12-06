using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Media;
using SpiritDepths.Tests.Support;
using static SpiritDepths.Tests.MediaData.MediaDataFiles;

namespace SpiritDepths.Tests.MediaData
{
    /// <summary>The real sound files (P13, DS-32, CONTENT §14): required ids, lengths, beat sums and spot checks of the recipes.</summary>
    public class AudioDataTests
    {
        [Test]
        public void DS32_AudioFilesAreUtf8WithoutBomAndParse()
        {
            Assert.AreEqual('{', ReadAudio("sfx")[0], "sfx.json must start with '{' (no BOM)");
            Assert.AreEqual('{', ReadAudio("music")[0], "music.json must start with '{' (no BOM)");
            Assert.DoesNotThrow(() => Assert.IsNotNull(Audio));
        }

        [Test]
        public void DS32_ExactlyTheElevenRequiredSounds()
        {
            var ids = new List<string>();
            foreach (SoundRecipe r in Audio.Sounds) ids.Add(r.Id);
            // CONTENT §14: no extra sound that could depend on the real kind of an unidentified item.
            CollectionAssert.AreEquivalent(new[]
            {
                "sfx_move", "sfx_hit", "sfx_hit_strong", "sfx_miss", "sfx_reject", "sfx_level_up", "sfx_evolve",
                "sfx_recruit_ok", "sfx_recruit_fail", "sfx_item", "sfx_stairs",
            }, ids);
            CollectionAssert.AreEquivalent(MediaValidator.RequiredSounds, ids);
        }

        [Test]
        public void DS32_ThreeTracksForTheContent()
        {
            var ids = new List<string>();
            foreach (MusicTrack t in Audio.Tracks) ids.Add(t.Id);
            CollectionAssert.AreEqual(new[] { "bgm_moss", "bgm_kiln", "bgm_boss" }, ids);
            CollectionAssert.AreEqual(MediaValidator.RequiredMusic(TestContent.Db), ids);
        }

        [Test]
        public void DS32_EverySoundIsAudibleDistinctAndDoesNotClip()
        {
            // Lengths, frequency ranges and "noise has no freq" are enforced by AudioLibrary.Parse; this checks what the
            // recipe values decide: audible, below full scale (Synth clips at ±1), and no two effects sound the same.
            var rendered = new List<float[]>();
            foreach (SoundRecipe r in Audio.Sounds)
            {
                float[] pcm = Synth.Render(r);
                Assert.Greater(Peak(pcm), 0.05, r.Id + " is audible");
                Assert.Less(Peak(pcm), 0.99, r.Id + " must not clip");
                for (int i = 0; i < rendered.Count; i++) CollectionAssert.AreNotEqual(rendered[i], pcm, r.Id + " differs from " + Audio.Sounds[i].Id);
                rendered.Add(pcm);
            }
        }

        [Test]
        public void DS32_SoundSpotChecks()
        {
            Assert.IsTrue(Audio.TryGetSound("sfx_hit", out SoundRecipe hit));
            Assert.IsTrue(Audio.TryGetSound("sfx_hit_strong", out SoundRecipe strong));
            Assert.Greater(strong.Duration, hit.Duration, "the effective hit rings longer");
            Assert.Greater(strong.Volume, hit.Volume, "and louder");
            Assert.AreEqual(Waveform.Noise, hit.Layers[0].Wave);

            Assert.IsTrue(Audio.TryGetSound("sfx_level_up", out SoundRecipe up));
            AssertSteps(up, rising: true);
            Assert.IsTrue(Audio.TryGetSound("sfx_stairs", out SoundRecipe stairs));
            AssertSteps(stairs, rising: false);

            Assert.IsTrue(Audio.TryGetSound("sfx_move", out SoundRecipe move));
            Assert.Less(move.Duration, 0.12, "a step sound is shorter than one move animation (0.12 s)");
        }

        // Samples per loop = 32 beats × 60 / bpm × 22050 Hz, rounded: moss 92 bpm → 460173.9 → 460174, kiln 100 bpm → 423360,
        // boss 140 bpm → 302400. Beat sums and the 32 s limit are enforced by AudioLibrary.Parse.
        [TestCase("bgm_moss", 92, 3, 460174)]
        [TestCase("bgm_kiln", 100, 4, 423360)]
        [TestCase("bgm_boss", 140, 3, 302400)]
        public void DS32_TrackTempoLengthAndLevel(string id, int bpm, int voices, int samples)
        {
            Assert.IsTrue(Audio.TryGetTrack(id, out MusicTrack t), id);
            Assert.AreEqual((double)bpm, t.Bpm, id);
            Assert.AreEqual(8, t.Bars, id);
            Assert.AreEqual(4, t.BeatsPerBar, id);
            Assert.AreEqual(voices, t.Voices.Count, id);
            float[] loop = Synth.RenderLoop(t);
            Assert.AreEqual(samples, loop.Length, id);
            Assert.Greater(Peak(loop), 0.05, id + " is audible");
            Assert.Less(Peak(loop), 0.99, id + " must not clip");
        }

        [Test]
        public void DS32_RegionTracksUseTheirOwnInstruments()
        {
            // CONTENT §7.2: moss = calm with water drops (a high sine voice), kiln = low bell and hammer rhythm (sine + noise).
            Assert.IsTrue(Audio.TryGetTrack("bgm_moss", out MusicTrack moss));
            Assert.IsTrue(Audio.TryGetTrack("bgm_kiln", out MusicTrack kiln));
            Assert.IsTrue(HasWave(moss, Waveform.Sine), "moss water drops");
            Assert.IsFalse(HasWave(moss, Waveform.Noise), "moss has no percussion");
            Assert.IsTrue(HasWave(kiln, Waveform.Noise), "kiln hammer");
            Assert.IsTrue(HasWave(kiln, Waveform.Sine), "kiln bell");
            CollectionAssert.AreNotEqual(Synth.RenderLoop(moss), Synth.RenderLoop(kiln));
        }

        private static bool HasWave(MusicTrack t, Waveform w)
        {
            foreach (MusicVoice v in t.Voices)
            {
                if (v.Wave == w) return true;
            }
            return false;
        }

        private static void AssertSteps(SoundRecipe r, bool rising)
        {
            var tones = new List<SoundLayer>();
            foreach (SoundLayer l in r.Layers)
            {
                if (l.Wave != Waveform.Noise && l.FreqStart == l.FreqEnd) tones.Add(l);
            }
            tones.Sort((a, b) => a.Start.CompareTo(b.Start));
            int steps = 0;
            for (int i = 1; i < tones.Count; i++)
            {
                if (tones[i].Start <= tones[i - 1].Start) continue;
                steps++;
                if (rising) Assert.Greater(tones[i].FreqStart, tones[i - 1].FreqStart, r.Id + " rises");
                else Assert.Less(tones[i].FreqStart, tones[i - 1].FreqStart, r.Id + " falls");
            }
            Assert.Greater(steps, 1, r.Id);
        }

        private static double Peak(float[] pcm)
        {
            double p = 0;
            foreach (float f in pcm) p = Math.Max(p, Math.Abs(f));
            return p;
        }
    }
}
