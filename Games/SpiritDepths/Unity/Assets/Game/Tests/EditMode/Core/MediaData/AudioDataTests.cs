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
        public void DS32_EverySoundIsShortAudibleAndInRange()
        {
            foreach (SoundRecipe r in Audio.Sounds)
            {
                Assert.Greater(r.Duration, 0.0, r.Id);
                Assert.IsTrue(r.Duration <= 1.5, r.Id + " lasts at most 1.5 s");
                float[] pcm = Synth.Render(r);
                Assert.Greater(pcm.Length, 0, r.Id);
                Assert.Greater(Peak(pcm), 0.05, r.Id + " is audible");
                Assert.IsTrue(Peak(pcm) <= 1.0, r.Id);
                foreach (SoundLayer l in r.Layers)
                {
                    if (l.Wave == Waveform.Noise)
                    {
                        Assert.AreEqual(0.0, l.FreqStart, r.Id + ": noise has no freq");
                        continue;
                    }
                    Assert.IsTrue(l.FreqStart >= 20 && l.FreqStart <= 8000 && l.FreqEnd >= 20 && l.FreqEnd <= 8000, r.Id);
                }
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

        [Test]
        public void DS32_TracksLoopWithinLimitsAndSeamsAreSilent()
        {
            foreach (MusicTrack t in Audio.Tracks)
            {
                Assert.AreEqual(4, t.BeatsPerBar, t.Id);
                Assert.AreEqual(8, t.Bars, t.Id);
                Assert.AreEqual(32, t.TotalBeats, t.Id);
                Assert.IsTrue(t.LoopSeconds <= 32.0, t.Id + " loop at most 32 s");
                Assert.Greater(t.Voices.Count, 1, t.Id);
                foreach (MusicVoice v in t.Voices)
                {
                    int q = 0;
                    foreach (MusicNote n in v.Notes) q += n.Quarters;
                    Assert.AreEqual(32 * 4, q, t.Id + ": beats of every voice = bars × beatsPerBar");
                }
                float[] loop = Synth.RenderLoop(t);
                Assert.AreEqual((int)Math.Round(32 * 60.0 / t.Bpm * Synth.SampleRate), loop.Length, t.Id);
                Assert.Greater(Peak(loop), 0.05, t.Id + " is audible");
                Assert.IsTrue(Math.Abs(loop[0]) < 1e-6, t.Id + " starts silent");
                Assert.IsTrue(Math.Abs(loop[loop.Length - 1]) < 1e-6, t.Id + " ends silent (no click at the loop seam)");
            }
            Assert.IsTrue(Audio.TryGetTrack("bgm_boss", out MusicTrack boss));
            Assert.IsTrue(Audio.TryGetTrack("bgm_moss", out MusicTrack moss));
            Assert.Greater(boss.Bpm, moss.Bpm, "the boss track is faster than the calm moss track");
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
