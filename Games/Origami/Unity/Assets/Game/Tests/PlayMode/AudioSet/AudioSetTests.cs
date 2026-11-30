using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Origami.Tests.PlayMode.AudioSet
{
    /// <summary>
    /// ORIGAMI-030 (v3 set: ORIGAMI-053 adds `hit` ×2 and `lamp_out` ×1): the sound set (CONTENT_SPECS §6.9,
    /// ARCHITECTURE §14.10, Audio/CREDITS.md). Every key loads from
    /// Resources as an AudioClip that is mono 44.1 kHz with a length in range; the two loops are at least 10 s long and
    /// run from the last sample into the first without a click; the folder holds exactly these files, ≤ 3 MB in total,
    /// each listed in Audio/CREDITS.md. Keys are written out here (not taken from SoundIds, which the sound-wiring task
    /// owns) so a typo in either list fails.
    /// </summary>
    public class AudioSetTests
    {
        /// <summary>Sound id → variant count (CONTENT_SPECS §6.9). 0 = loop, file <c>&lt;id&gt;.ogg</c>.</summary>
        public static readonly (string Id, int Variants)[] Sounds =
        {
            ("amb_room", 0), ("amb_fire", 0), ("step", 4), ("chair", 2), ("paper_take", 1), ("paper_fold", 3),
            ("paper_crease", 2), ("paper_flip", 1), ("paper_unfold", 2), ("paper_crumple", 2), ("finish_chime", 1),
            ("book", 2), ("page_turn", 2), ("coin", 3), ("sleep", 1), ("hit", 2), ("lamp_out", 1),
        };

        public const int Frequency = 44100;
        public const float OneShotMin = 0.1f, OneShotMax = 2.0f, LoopMin = 10f, LoopMax = 30f;
        public const long BudgetBytes = 3_000_000;

        public static IEnumerable<string> OneShotKeys =>
            Sounds.Where(s => s.Variants > 0).SelectMany(s => Enumerable.Range(1, s.Variants).Select(n => $"{s.Id}_{n}"));

        public static IEnumerable<string> LoopKeys => Sounds.Where(s => s.Variants == 0).Select(s => s.Id);

        public static IEnumerable<string> AllKeys => LoopKeys.Concat(OneShotKeys);

        private static string AudioFolder => Path.Combine(Application.dataPath, "Game", "Audio", "Resources", "Audio");

        private static AudioClip Load(string key)
        {
            var clip = Resources.Load<AudioClip>("Audio/" + key);
            Assert.IsNotNull(clip, $"Resources.Load<AudioClip>(\"Audio/{key}\") returned null");
            return clip;
        }

        [Test]
        public void ListHas17IdsAnd31Files()
        {
            Assert.AreEqual(17, Sounds.Length);
            Assert.AreEqual(2, LoopKeys.Count());
            Assert.AreEqual(29, OneShotKeys.Count());
            Assert.AreEqual(31, AllKeys.Count());
            Assert.AreEqual(AllKeys.Count(), AllKeys.Distinct().Count(), "duplicate key");
        }

        [Test, TestCaseSource(nameof(OneShotKeys))]
        public void OneShotLoadsMonoInRange(string key)
        {
            var clip = Load(key);
            Assert.AreEqual(1, clip.channels, "channels (lamp_out is a 3D sound and must be mono)");
            Assert.AreEqual(Frequency, clip.frequency, "frequency");
            Assert.That(clip.length, Is.InRange(OneShotMin, OneShotMax), "length (s)");
            Assert.Greater(clip.samples, 0);
        }

        [Test, TestCaseSource(nameof(LoopKeys))]
        public void LoopLoadsMonoAtLeast10Seconds(string key)
        {
            var clip = Load(key);
            Assert.AreEqual(1, clip.channels, "channels (amb_fire is a 3D sound and must be mono)");
            Assert.AreEqual(Frequency, clip.frequency, "frequency");
            Assert.That(clip.length, Is.InRange(LoopMin, LoopMax), "length (s)");
        }

        /// <summary>
        /// The loop seam: the step from the last sample to the first is no larger than twice the clip's own 99.9th-percentile
        /// sample step, and the level of the last and first 0.1 s matches within a factor of 2. Waits (bounded by a frame
        /// count, not time) only if the clip data is not loaded yet.
        /// Headless CI (review W-2): if the sample data cannot be read (audio disabled, load state not Loaded, a load
        /// type other than DecompressOnLoad, or GetData returns false) the result is Inconclusive with the reason,
        /// never a pass; loops whose data does load are still checked (and fail normally) first. The offline check of
        /// the same seam is in Reports/review/ORIGAMI-030.md.
        /// </summary>
        [UnityTest]
        public IEnumerator LoopsAreSeamless()
        {
            var unavailable = new List<string>();
            foreach (string key in LoopKeys)
            {
                var clip = Load(key);
                if (clip.loadState != AudioDataLoadState.Loaded)
                    clip.LoadAudioData();
                for (int i = 0; i < 600 && clip.loadState == AudioDataLoadState.Loading; i++)
                    yield return null;

                if (clip.loadState != AudioDataLoadState.Loaded)
                {
                    unavailable.Add($"{key}: loadState {clip.loadState} (outputSampleRate {AudioSettings.outputSampleRate})");
                    continue;
                }
                if (clip.loadType != AudioClipLoadType.DecompressOnLoad)
                {
                    unavailable.Add($"{key}: loadType {clip.loadType}, GetData needs DecompressOnLoad");
                    continue;
                }
                var data = new float[clip.samples * clip.channels];
                if (!clip.GetData(data, 0))
                {
                    unavailable.Add($"{key}: AudioClip.GetData returned false");
                    continue;
                }
                CheckSeam(key, data);
            }
            if (unavailable.Count > 0)
                Assert.Inconclusive("Loop seam not checked, clip sample data unavailable in this environment: " +
                                    string.Join("; ", unavailable));
        }

        private static void CheckSeam(string key, float[] data)
        {
            int n = data.Length;

            var steps = new float[n - 1];
            for (int i = 0; i < n - 1; i++)
                steps[i] = Math.Abs(data[i + 1] - data[i]);
            Array.Sort(steps);
            float p999 = steps[(int)(0.999 * (steps.Length - 1))];
            float seam = Math.Abs(data[0] - data[n - 1]);
            Assert.LessOrEqual(seam, 2f * p999 + 1e-3f, $"{key}: seam step {seam} vs p99.9 step {p999}");

            int w = Frequency / 10;
            double Rms(int from)
            {
                double s = 0;
                for (int i = from; i < from + w; i++)
                    s += data[i] * (double)data[i];
                return Math.Sqrt(s / w);
            }

            double head = Rms(0), tail = Rms(n - w);
            Assert.Greater(head, 1e-4, $"{key}: loop start is not silent");
            Assert.That(tail / head, Is.InRange(0.5, 2.0), $"{key}: level tail/head = {tail / head:0.00}");
        }

        [Test]
        public void FolderHoldsExactlyTheSetWithinBudget()
        {
            Assert.IsTrue(Directory.Exists(AudioFolder), AudioFolder);
            var files = Directory.GetFiles(AudioFolder).Where(f => !f.EndsWith(".meta", StringComparison.Ordinal)).ToArray();
            var names = files.Select(f => Path.GetFileName(f)).OrderBy(s => s, StringComparer.Ordinal).ToArray();
            var expected = AllKeys.Select(k => k + ".ogg").OrderBy(s => s, StringComparer.Ordinal).ToArray();
            CollectionAssert.AreEqual(expected, names);
            long total = files.Sum(f => new FileInfo(f).Length);
            Assert.LessOrEqual(total, BudgetBytes, $"sound files total {total} B");
        }

        [Test]
        public void EveryFileIsCreditedAsCc0()
        {
            string credits = File.ReadAllText(Path.Combine(Application.dataPath, "Game", "Audio", "CREDITS.md"));
            StringAssert.Contains("CC0", credits);
            foreach (string key in AllKeys)
                StringAssert.Contains($"`{key}.ogg`", credits, $"{key}.ogg missing from Audio/CREDITS.md");
        }
    }
}
