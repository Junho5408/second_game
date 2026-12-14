using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Tests.Support;
using static SpiritDepths.Tests.MediaData.MediaDataFiles;

namespace SpiritDepths.Tests.MediaData
{
    /// <summary>
    /// The real sound files (DS-32/DS-34, SPIRITDEPTHS-061 data, SPIRITDEPTHS-072 tests): the PRESENTATION §9.3 catalogue (78 sounds,
    /// nothing else) with its length / pitch / volume columns and decaying tails, the P-66 music plan (8 tracks, region playlists,
    /// tempo / length / level, instruments, the light-spring motif, finale = boss + 2 semitones), and spot checks of the recipes.
    /// The expected values below are copied from the spec tables, not from <see cref="MediaValidator"/>, so a wrong validator list
    /// and wrong data both fail.
    /// </summary>
    public class AudioDataTests
    {
        /// <summary>One PRESENTATION §9.3 row: length (s), pitch range ("—" = 1.0 .. 1.0) and volume ("계산" = 1.0: P-12's cue volume
        /// is the whole level, SoundBoard multiplies the recipe volume by it).</summary>
        private readonly struct Row
        {
            public readonly string Id;
            public readonly double Length, PitchMin, PitchMax, Volume;

            public Row(string id, double length, double pitchMin, double pitchMax, double volume)
            {
                Id = id;
                Length = length;
                PitchMin = pitchMin;
                PitchMax = pitchMax;
                Volume = volume;
            }

            public override string ToString() => Id;
        }

        /// <summary>PRESENTATION §9.3, in table order. sfx_faint: the table's "보스 0.70" is a fixed pitch the cue sets for bosses;
        /// the recipe carries the 16 ap species range.</summary>
        private static readonly Row[] Catalogue =
        {
            new Row("sfx_step", 0.18, 0.95, 1.06, 0.30),
            new Row("sfx_step_grass", 0.20, 0.95, 1.08, 0.28),
            new Row("sfx_step_trample", 0.26, 0.92, 1.05, 0.32),
            new Row("sfx_step_water", 0.25, 0.85, 1.20, 0.32),
            new Row("sfx_step_ash", 0.20, 0.92, 1.06, 0.26),
            new Row("sfx_swap", 0.20, 0.95, 1.05, 0.26),
            new Row("sfx_swing", 0.14, 0.90, 1.15, 0.18),
            new Row("sfx_hit", 0.30, 0.87, 1.15, 0.55),
            new Row("sfx_hit_strong", 0.42, 0.92, 1.08, 0.65),
            new Row("sfx_hit_weak", 0.24, 0.90, 1.10, 0.40),
            new Row("sfx_block", 0.20, 0.95, 1.10, 0.40),
            new Row("sfx_miss", 0.32, 0.95, 1.10, 0.38),
            new Row("sfx_cast_fire", 0.40, 0.95, 1.05, 0.45),
            new Row("sfx_cast_water", 0.40, 0.95, 1.05, 0.45),
            new Row("sfx_cast_ice", 0.45, 0.97, 1.03, 0.42),
            new Row("sfx_cast_earth", 0.45, 0.92, 1.05, 0.50),
            new Row("sfx_cast_electric", 0.35, 0.95, 1.08, 0.42),
            new Row("sfx_heal", 0.60, 0.98, 1.04, 0.42),
            new Row("sfx_dot", 0.18, 0.90, 1.10, 0.28),
            new Row("sfx_hurt_warn", 0.60, 1.0, 1.0, 1.0),
            new Row("sfx_hurt_critical", 0.90, 1.0, 1.0, 1.0),
            new Row("sfx_faint", 0.70, 0.95, 1.10, 0.45),
            new Row("sfx_status_burn", 0.40, 0.95, 1.05, 0.40),
            new Row("sfx_status_ice", 0.45, 0.97, 1.03, 0.40),
            new Row("sfx_status_soak", 0.35, 0.95, 1.05, 0.36),
            new Row("sfx_status_sleep", 0.70, 1.0, 1.0, 0.36),
            new Row("sfx_status_bad", 0.40, 0.95, 1.05, 0.38),
            new Row("sfx_status_good", 0.45, 0.97, 1.04, 0.38),
            new Row("sfx_resist", 0.16, 0.95, 1.05, 0.32),
            new Row("sfx_status_off", 0.22, 0.97, 1.04, 0.25),
            new Row("sfx_level_up", 1.20, 1.0, 1.0, 0.50),
            new Row("sfx_evolve", 2.00, 1.0, 1.0, 0.55),
            new Row("sfx_learn", 0.60, 1.0, 1.0, 0.40),
            new Row("sfx_recruit_ok", 0.90, 1.0, 1.0, 0.48),
            new Row("sfx_recruit_fail", 0.60, 1.0, 1.0, 0.42),
            new Row("sfx_release", 0.90, 1.0, 1.0, 0.42),
            new Row("sfx_pickup", 0.40, 0.95, 1.05, 0.38),
            new Row("sfx_use_fruit", 0.35, 0.95, 1.05, 0.38),
            new Row("sfx_use_dew", 0.45, 0.95, 1.05, 0.38),
            new Row("sfx_use_charm", 0.45, 0.97, 1.03, 0.38),
            new Row("sfx_knot", 0.30, 0.97, 1.03, 0.32),
            new Row("sfx_throw", 0.20, 1.20, 1.40, 0.30),
            new Row("sfx_shatter", 0.45, 0.95, 1.05, 0.45),
            new Row("sfx_item_land", 0.15, 1.15, 1.25, 0.30),
            new Row("sfx_identify", 0.50, 1.0, 1.0, 0.40),
            new Row("sfx_door_open", 0.30, 0.93, 1.07, 0.34),
            new Row("sfx_door_close", 0.25, 0.93, 1.07, 0.28),
            new Row("sfx_trap", 0.30, 0.97, 1.03, 0.48),
            new Row("sfx_alarm", 1.00, 1.0, 1.0, 0.50),
            new Row("sfx_secret", 0.80, 1.0, 1.0, 0.45),
            new Row("sfx_search", 0.50, 1.0, 1.0, 0.32),
            new Row("sfx_map_reveal", 1.00, 1.0, 1.0, 0.45),
            new Row("sfx_teleport", 0.50, 0.97, 1.03, 0.42),
            new Row("sfx_spawn", 0.30, 0.95, 1.05, 0.28),
            new Row("sfx_summon", 0.50, 1.0, 1.0, 0.45),
            new Row("sfx_dispel", 0.40, 1.0, 1.0, 0.32),
            new Row("sfx_revive", 1.20, 1.0, 1.0, 0.50),
            new Row("sfx_spring", 1.20, 1.0, 1.0, 0.48),
            new Row("sfx_stairs", 0.35, 1.0, 1.0, 0.40),
            new Row("sfx_stairs_appear", 0.80, 1.0, 1.0, 0.45),
            new Row("sfx_descend_deep", 2.50, 1.0, 1.0, 0.50),
            new Row("sfx_light_dim", 0.80, 1.0, 1.0, 0.40),
            new Row("sfx_light_out", 1.00, 1.0, 1.0, 0.45),
            new Row("sfx_light_up", 0.60, 1.0, 1.0, 0.40),
            new Row("sfx_alert", 0.25, 0.95, 1.08, 0.40),
            new Row("sfx_boss_roar", 1.20, 1.0, 1.0, 0.60),
            new Row("sfx_boss_phase", 1.50, 1.0, 1.0, 0.60),
            new Row("sfx_boss_slain", 3.00, 1.0, 1.0, 0.60),
            new Row("sfx_run_lost", 2.50, 1.0, 1.0, 0.55),
            new Row("sfx_reject", 0.20, 1.0, 1.0, 0.38),
            new Row("sfx_ui_click", 0.08, 0.98, 1.02, 0.35),
            new Row("sfx_ui_soft", 0.06, 0.98, 1.02, 0.25),
            new Row("sfx_ui_open", 0.15, 1.0, 1.0, 0.30),
            new Row("sfx_ui_close", 0.12, 1.0, 1.0, 0.28),
            new Row("sfx_ui_select", 0.20, 1.0, 1.0, 0.35),
            new Row("sfx_ui_confirm", 0.50, 1.0, 1.0, 0.45),
            new Row("sfx_ui_ready", 0.20, 1.0, 1.0, 0.25),
            new Row("sfx_ui_toast", 0.25, 1.0, 1.0, 0.30),
        };

        /// <summary>P-66 table, in table order (bgm_boss in its row).</summary>
        private static readonly string[] PlannedTracks =
        {
            "bgm_title", "bgm_moss_a", "bgm_moss_b", "bgm_kiln_a", "bgm_kiln_b", "bgm_boss", "bgm_boss_finale", "bgm_victory",
        };

        /// <summary>P-66 light-spring motif E5 G5 A5 G5 · E5 D5 C5 D5 (MIDI), quarter notes, the last D5 two beats.</summary>
        private static readonly int[] Motif = { 76, 79, 81, 79, 76, 74, 72, 74 };

        private static readonly int[] MotifQuarters = { 4, 4, 4, 4, 4, 4, 4, 8 };

        private const int C5 = 72;

        /// <summary>P38_EverySoundHasADecayingTail: the last 10 % of a sound peaks at most at this share of its overall peak.</summary>
        private const double TailPeakLimit = 0.5;

        /// <summary>Rendered loops by track id (see <see cref="Loop"/>), dropped after the fixture (~45 MB for all 8 tracks).</summary>
        private static readonly Dictionary<string, float[]> Loops = new Dictionary<string, float[]>(StringComparer.Ordinal);

        [OneTimeTearDown]
        public void DropRenderedLoops()
        {
            lock (Loops) Loops.Clear();
        }

        [Test]
        public void DS32_AudioFilesAreUtf8WithoutBomAndParse()
        {
            Assert.AreEqual('{', ReadAudio("sfx")[0], "sfx.json must start with '{' (no BOM)");
            Assert.AreEqual('{', ReadAudio("music")[0], "music.json must start with '{' (no BOM)");
            Assert.DoesNotThrow(() => Assert.IsNotNull(Audio));
        }

        /// <summary>
        /// P-38 AC-04: exactly the §9.3 catalogue ids, in table order, and they pass MediaValidator. The legacy sfx_move / sfx_item are
        /// gone (renamed sfx_step / sfx_pickup, §9.3). CONTENT §14: no extra sound that could depend on the real kind of an
        /// unidentified item (exact list, item use sounds are per category: fruit, dew, charm).
        /// </summary>
        [Test]
        public void P38_AC04_ExactlyTheCatalogue()
        {
            var expected = new List<string>();
            foreach (Row row in Catalogue) expected.Add(row.Id);
            Assert.AreEqual(78, expected.Count, "§9.3 has 78 rows");
            var ids = new List<string>();
            foreach (SoundRecipe r in Audio.Sounds) ids.Add(r.Id);
            CollectionAssert.AreEqual(expected, ids);
            CollectionAssert.AreEqual(expected, MediaValidator.SfxCatalogue, "the validator's catalogue is the §9.3 table");
            Assert.IsFalse(Audio.TryGetSound("sfx_move", out _), "renamed to sfx_step");
            Assert.IsFalse(Audio.TryGetSound("sfx_item", out _), "renamed to sfx_pickup");
            CollectionAssert.IsEmpty(AudioErrors(), "MediaValidator: no sfx.json / music.json errors");
        }

        /// <summary>PRESENTATION §9.3 columns for every row: length (latest layer end + echo tail), pitch range, volume.</summary>
        [Test]
        public void P38_TheCatalogueColumns()
        {
            foreach (Row row in Catalogue)
            {
                Assert.IsTrue(Audio.TryGetSound(row.Id, out SoundRecipe r), row.Id);
                Assert.AreEqual(row.Length, r.Duration, 1e-6, row.Id + " length");
                Assert.AreEqual(row.PitchMin, r.PitchMin, 1e-9, row.Id + " pitch min");
                Assert.AreEqual(row.PitchMax, r.PitchMax, 1e-9, row.Id + " pitch max");
                Assert.AreEqual(row.Volume, r.Volume, 1e-9, row.Id + " volume");
            }
        }

        /// <summary>
        /// §9.3 "not a short beep — a decaying tail (exponential decay envelope, low-passed noise, a short echo if needed)". Two checks
        /// per sound (review 072 F-1):
        /// <list type="number">
        /// <item>Structural — the sound ends in a tail: unless it has an echo, the loudest (largest gain, every one on a tie) of the
        /// layers that end at the latest layer end (±1e-9 s) carries one of the §9.3 tail means, an exponential decay
        /// (Decay &gt; 0) or low-passed noise. Not "every last-ending layer": 061's sfx_cast_earth ends on its loud decaying
        /// low-passed noise together with two quieter plain 60/64 Hz sines; sfx_status_burn and sfx_boss_roar end on low-passed
        /// noise without a decay.</item>
        /// <item>Rendered — the sound dies away: the peak of the last 10 % of <see cref="Synth.Render"/> samples is at most
        /// <see cref="TailPeakLimit"/> × the overall peak. Calibration (061 data after its fix round 1): worst sound sfx_cast_fire at
        /// 0.162, limit 0.5; the old flat sfx_alarm (commit dd60fe6) was 0.708.</item>
        /// </list>
        /// </summary>
        [Test]
        public void P38_EverySoundHasADecayingTail()
        {
            foreach (SoundRecipe r in Audio.Sounds)
            {
                if (r.Echo == null)
                {
                    double end = 0, loudest = 0;
                    foreach (SoundLayer l in r.Layers) end = Math.Max(end, l.Start + l.Length);
                    foreach (SoundLayer l in r.Layers)
                    {
                        if (Math.Abs(l.Start + l.Length - end) <= 1e-9) loudest = Math.Max(loudest, l.Gain);
                    }
                    foreach (SoundLayer l in r.Layers)
                    {
                        if (Math.Abs(l.Start + l.Length - end) > 1e-9 || l.Gain < loudest) continue;
                        Assert.IsTrue(l.Decay > 0 || (l.Wave == Waveform.Noise && l.Lowpass > 0),
                            r.Id + ": no echo, so the loudest last-ending layer must decay (or be low-passed noise)");
                    }
                }
                float[] pcm = Synth.Render(r);
                int from = pcm.Length - pcm.Length / 10;
                double last = 0;
                for (int i = from; i < pcm.Length; i++) last = Math.Max(last, Math.Abs(pcm[i]));
                Assert.LessOrEqual(last, TailPeakLimit * Peak(pcm), r.Id + ": peak of the last 10 % vs the overall peak");
            }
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

        /// <summary>§9.3 timbre column, spot checks of the recipes that other rules lean on.</summary>
        [Test]
        public void P38_RecipeSpotChecks()
        {
            // sfx_step: "low sine 140→90 Hz, fast decay + low-passed noise tail".
            SoundRecipe step = Sound("sfx_step");
            Assert.IsTrue(HasSweep(step, Waveform.Sine, 140, 90), "sfx_step sine 140→90 Hz");
            Assert.IsTrue(HasLowpassNoise(step), "sfx_step low-passed noise tail");

            // sfx_hit: "low sine 180→70 Hz + decaying noise + one echo tap (80 ms, 0.25)"; the strong hit is lower, longer, louder,
            // with two clear bell tones on top.
            SoundRecipe hit = Sound("sfx_hit");
            SoundRecipe strong = Sound("sfx_hit_strong");
            Assert.AreEqual(Waveform.Noise, hit.Layers[0].Wave, "sfx_hit opens with its noise burst");
            Assert.Greater(hit.Layers[0].Decay, 0.0, "the noise decays");
            Assert.IsTrue(HasSweep(hit, Waveform.Sine, 180, 70), "sfx_hit sine 180→70 Hz");
            Assert.IsNotNull(hit.Echo, "sfx_hit has an echo");
            Assert.AreEqual(1, hit.Echo.Taps);
            Assert.AreEqual(0.08, hit.Echo.Delay, 1e-9);
            Assert.AreEqual(0.25, hit.Echo.Feedback, 1e-9);
            Assert.Greater(strong.Duration, hit.Duration, "the effective hit rings longer");
            Assert.Greater(strong.Volume, hit.Volume, "and louder");
            Assert.Less(LowestSweepStart(strong), LowestSweepStart(hit), "and lower");
            int bells = 0;
            foreach (SoundLayer l in strong.Layers)
            {
                if (l.Wave != Waveform.Noise && l.FreqStart == l.FreqEnd && l.FreqStart >= 1000) bells++;
            }
            Assert.AreEqual(2, bells, "sfx_hit_strong: two bell tones on top");

            // sfx_level_up rises in steps ("4 notes up"), sfx_stairs steps down to the low rumble.
            SoundRecipe up = Sound("sfx_level_up");
            Assert.GreaterOrEqual(AssertSteps(up, rising: true), 3, "sfx_level_up: 4 rising notes = 3+ steps");
            AssertSteps(Sound("sfx_stairs"), rising: false);

            // P-33: the bell chord of sfx_evolve lands at 0.90 s, after a rising sweep.
            SoundRecipe evolve = Sound("sfx_evolve");
            int chime = 0;
            bool sweep = false;
            foreach (SoundLayer l in evolve.Layers)
            {
                if (Math.Abs(l.Start - 0.90) < 1e-9 && l.Wave != Waveform.Noise) chime++;
                if (l.Start == 0 && l.Wave != Waveform.Noise && l.FreqEnd > l.FreqStart && Math.Abs(l.Start + l.Length - 0.90) < 1e-9) sweep = true;
            }
            Assert.GreaterOrEqual(chime, 3, "a chord (3+ tones) starts at 0.90 s");
            Assert.IsTrue(sweep, "a rising sweep runs 0 .. 0.90 s");

            // sfx_ui_soft is sfx_ui_click at pitch 1.2 (the volume column already has the 0.7).
            SoundRecipe click = Sound("sfx_ui_click");
            SoundRecipe soft = Sound("sfx_ui_soft");
            Assert.AreEqual(click.Layers.Count, soft.Layers.Count);
            for (int i = 0; i < click.Layers.Count; i++)
            {
                Assert.AreEqual(click.Layers[i].Wave, soft.Layers[i].Wave, "layer " + i);
                Assert.AreEqual(click.Layers[i].FreqStart * 1.2, soft.Layers[i].FreqStart, 1e-6, "layer " + i);
                Assert.AreEqual(click.Layers[i].FreqEnd * 1.2, soft.Layers[i].FreqEnd, 1e-6, "layer " + i);
            }
            Assert.IsTrue(HasSweep(click, Waveform.Square, 1200, 1200), "sfx_ui_click: 1200 Hz square");
        }

        /// <summary>P-66 AC-01 part 1 (ids): the 8 track ids of the P-66 table and nothing else (the old single region tracks
        /// bgm_moss / bgm_kiln are now playlists); every region / boss music id of the content resolves; the validator's plan is the
        /// same table. Part 2 — per-track tempo, length (bars × beats × 60 / bpm) and the validator's length ranges — is
        /// <see cref="P66_AC01_Part_TempoLengthLevel"/>.</summary>
        [Test]
        public void P66_AC01_Part_PlannedTracks()
        {
            var ids = new List<string>();
            foreach (MusicTrack t in Audio.Tracks) ids.Add(t.Id);
            CollectionAssert.AreEqual(PlannedTracks, ids);
            var plan = new List<string>(MediaValidator.MusicPlan) { "bgm_boss" };
            CollectionAssert.AreEquivalent(PlannedTracks, plan, "MediaValidator.MusicPlan + bgm_boss = the P-66 table");

            IReadOnlyList<string> required = MediaValidator.RequiredMusic(TestContent.Db);
            CollectionAssert.AreEqual(new[] { "bgm_moss", "bgm_kiln", "bgm_boss" }, required);
            Assert.IsTrue(Audio.TryGetPlaylist("bgm_moss", out _), "bgm_moss is a playlist");
            Assert.IsTrue(Audio.TryGetPlaylist("bgm_kiln", out _), "bgm_kiln is a playlist");
            Assert.IsTrue(Audio.TryGetTrack("bgm_boss", out _), "bgm_boss is a track");
            Assert.IsFalse(Audio.TryGetTrack("bgm_moss", out _), "no old bgm_moss track");
            Assert.IsFalse(Audio.TryGetTrack("bgm_kiln", out _), "no old bgm_kiln track");
        }

        /// <summary>
        /// P-66 AC-01 part 2 (per track): the table's tempo and length (bars × beats × 60 / bpm) ranges, music level 0.35..0.45 (P-66
        /// mix), the validator's length range equals the table, and the exact 061 values (bpm, bars, 4/4, voices) with the loop sample
        /// count worked out by hand: round(bars × 4 × 60 / bpm × 22050). Part 1 — the 8 ids are there, nothing else, and the content's
        /// music ids resolve — is <see cref="P66_AC01_Part_PlannedTracks"/>.
        /// </summary>
        [TestCase("bgm_title", 84, 84, 60, 90, 84, 30, 5, 1890000)]
        [TestCase("bgm_moss_a", 88, 92, 60, 90, 90, 28, 5, 1646400)]
        [TestCase("bgm_moss_b", 88, 92, 60, 90, 90, 28, 5, 1646400)]
        [TestCase("bgm_kiln_a", 96, 100, 60, 90, 98, 28, 6, 1512000)]
        [TestCase("bgm_kiln_b", 96, 100, 60, 90, 98, 28, 6, 1512000)]
        [TestCase("bgm_boss", 132, 140, 40, 60, 140, 32, 6, 1209600)]
        [TestCase("bgm_boss_finale", 150, 150, 40, 60, 150, 32, 7, 1128960)]
        [TestCase("bgm_victory", 76, 76, 20, 30, 76, 8, 5, 557053)]
        public void P66_AC01_Part_TempoLengthLevel(string id, int bpmMin, int bpmMax, int secondsMin, int secondsMax, int bpm, int bars,
            int voices, int samples)
        {
            MusicTrack t = Track(id);
            Assert.That(t.Bpm, Is.InRange((double)bpmMin, (double)bpmMax), id + " P-66 tempo");
            double seconds = t.Bars * t.BeatsPerBar * 60.0 / t.Bpm;
            Assert.That(seconds, Is.InRange((double)secondsMin, (double)secondsMax), id + " P-66 length");
            Assert.That(t.Volume, Is.InRange(0.35, 0.45), id + " P-66 mix: music volume 0.35..0.45");
            Assert.IsTrue(MediaValidator.TryLengthRange(id, out double min, out double max), id + " has a validator length range");
            Assert.AreEqual((double)secondsMin, min, id);
            Assert.AreEqual((double)secondsMax, max, id);

            Assert.AreEqual((double)bpm, t.Bpm, id);
            Assert.AreEqual(bars, t.Bars, id);
            Assert.AreEqual(4, t.BeatsPerBar, id);
            Assert.AreEqual(voices, t.Voices.Count, id);
            float[] loop = Loop(id);
            Assert.AreEqual(samples, loop.Length, id);
            Assert.Greater(Peak(loop), 0.05, id + " is audible");
            Assert.Less(Peak(loop), 0.99, id + " must not clip");
        }

        /// <summary>P-66 AC-02: the regions' music ids are playlists moss = [a, b], kiln = [a, b]; A and B of a region join seamlessly
        /// (same tempo and length) and are different music.</summary>
        [Test]
        public void P66_AC02_RegionPlaylists()
        {
            CollectionAssert.AreEqual(new[] { "bgm_moss", "bgm_kiln" }, Audio.Playlists);
            CollectionAssert.AreEqual(Audio.Playlists, MediaValidator.MusicPlaylists);
            var expected = new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                { "moss", new[] { "bgm_moss_a", "bgm_moss_b" } },
                { "kiln", new[] { "bgm_kiln_a", "bgm_kiln_b" } },
            };
            Assert.AreEqual(expected.Count, TestContent.Db.Regions.Count, "one playlist per region");
            foreach (RegionDef region in TestContent.Db.Regions)
            {
                Assert.IsTrue(expected.TryGetValue(region.Id, out string[] tracks), region.Id);
                Assert.IsTrue(Audio.TryGetPlaylist(region.MusicId, out IReadOnlyList<string> list), region.Id + " music " + region.MusicId + " is a playlist");
                CollectionAssert.AreEqual(tracks, list, region.Id);
                MusicTrack a = Track(list[0]), b = Track(list[1]);
                Assert.AreEqual(a.Bpm, b.Bpm, list[0] + " / " + list[1] + " same tempo");
                Assert.AreEqual(a.TotalBeats, b.TotalBeats, list[0] + " / " + list[1] + " same length");
                CollectionAssert.AreNotEqual(Loop(list[0]), Loop(list[1]), list[0] + " and " + list[1] + " are different music");
            }
        }

        /// <summary>
        /// P-66 voices column / CONTENT §7.2: moss = plucked triangle, water-drop and pad sines, no percussion; kiln = low bell (sine),
        /// hammer rhythm (noise) and square bass; boss = square bass and noise drums; title = vibrato triangle melody, sine pad, noise
        /// shaker; victory = bell + pad. No track carries its melody on the square of the UI click (P-66 mix). The region tracks
        /// sound different from each other.
        /// </summary>
        [Test]
        public void P66_RegionTracksUseTheirOwnInstruments()
        {
            foreach (string id in new[] { "bgm_moss_a", "bgm_moss_b" })
            {
                MusicTrack moss = Track(id);
                Assert.AreEqual(Waveform.Triangle, moss.Voices[0].Wave, id + " plucked triangle melody");
                Assert.IsTrue(HasWave(moss, Waveform.Sine), id + " water drops");
                Assert.IsFalse(HasWave(moss, Waveform.Noise), id + " has no percussion");
            }
            foreach (string id in new[] { "bgm_kiln_a", "bgm_kiln_b" })
            {
                MusicTrack kiln = Track(id);
                Assert.AreEqual(Waveform.Sine, kiln.Voices[0].Wave, id + " low bell melody");
                Assert.IsTrue(HasWave(kiln, Waveform.Noise), id + " hammer");
                Assert.IsTrue(HasWave(kiln, Waveform.Square), id + " square bass");
            }
            foreach (string id in new[] { "bgm_boss", "bgm_boss_finale" })
            {
                MusicTrack boss = Track(id);
                Assert.IsTrue(HasWave(boss, Waveform.Square), id + " square bass");
                Assert.IsTrue(HasWave(boss, Waveform.Noise), id + " drums");
            }
            MusicTrack title = Track("bgm_title");
            Assert.AreEqual(Waveform.Triangle, title.Voices[0].Wave, "title triangle melody");
            Assert.Greater(title.Voices[0].VibratoDepth, 0.0, "title melody has vibrato");
            Assert.IsTrue(HasWave(title, Waveform.Sine), "title pad");
            Assert.IsTrue(HasWave(title, Waveform.Noise), "title shaker");
            Assert.IsTrue(HasWave(Track("bgm_victory"), Waveform.Sine), "victory bell");
            Assert.IsFalse(HasWave(Track("bgm_victory"), Waveform.Noise), "victory has no drums");
            foreach (string id in PlannedTracks) Assert.AreNotEqual(Waveform.Square, Track(id).Voices[0].Wave, id + " melody is not the UI square");

            string[] region = { "bgm_moss_a", "bgm_moss_b", "bgm_kiln_a", "bgm_kiln_b" };
            for (int i = 0; i < region.Length; i++)
            {
                for (int j = i + 1; j < region.Length; j++)
                    CollectionAssert.AreNotEqual(Loop(region[i]), Loop(region[j]), region[i] + " vs " + region[j]);
            }
        }

        /// <summary>
        /// P-66 light-spring motif: whole in bgm_title's melody; bgm_victory's melody closes it with a C5 whole note; sfx_boss_slain
        /// plays the 8 notes fast and closes on C5 with a chord; sfx_run_lost plays it in C minor (E → E♭, A → A♭), slower.
        /// </summary>
        [Test]
        public void P66_TheLightSpringMotif()
        {
            Assert.IsTrue(Quotes(Track("bgm_title").Voices[0], Motif, MotifQuarters), "bgm_title quotes the whole motif");
            int[] closed = { 76, 79, 81, 79, 76, 74, 72, 74, C5 };
            int[] closedQuarters = { 4, 4, 4, 4, 4, 4, 4, 8, 16 };
            Assert.IsTrue(Quotes(Track("bgm_victory").Voices[0], closed, closedQuarters), "bgm_victory completes the motif with a C5 whole note");

            List<KeyValuePair<double, int>> slain = MelodyOnsets(Sound("sfx_boss_slain"));
            Assert.GreaterOrEqual(slain.Count, 9, "sfx_boss_slain: motif + closing C5");
            for (int i = 0; i < 9; i++) Assert.AreEqual(closed[i], slain[i].Value, "sfx_boss_slain note " + i);
            int chord = 0;
            foreach (SoundLayer l in Sound("sfx_boss_slain").Layers)
            {
                if (l.Wave != Waveform.Noise && Math.Abs(l.Start - slain[8].Key) < 1e-9) chord++;
            }
            Assert.GreaterOrEqual(chord, 3, "the closing C5 is a chord");

            int[] minor = { 75, 79, 80, 79, 75, 74, 72, 74 };
            List<KeyValuePair<double, int>> lost = MelodyOnsets(Sound("sfx_run_lost"));
            Assert.GreaterOrEqual(lost.Count, 8, "sfx_run_lost: the motif");
            for (int i = 0; i < 8; i++) Assert.AreEqual(minor[i], lost[i].Value, "sfx_run_lost note " + i);
            Assert.Greater(lost[7].Key - lost[0].Key, slain[7].Key - slain[0].Key, "the defeat motif is slower than the boss-slain one");
        }

        /// <summary>P-66: bgm_boss_finale = the bgm_boss material two semitones up (the melody and the square bass: same wave, same
        /// rhythm, every note + 2) + a high bell + denser drums (the drum voices, kick included, may change their rhythm).</summary>
        [Test]
        public void P66_FinaleIsTheBossTwoSemitonesUp()
        {
            MusicTrack boss = Track("bgm_boss");
            MusicTrack finale = Track("bgm_boss_finale");
            Assert.AreEqual(boss.TotalBeats, finale.TotalBeats);
            Assert.AreEqual(boss.Voices[0].Wave, finale.Voices[0].Wave, "same melody instrument");
            Assert.IsTrue(IsTransposed(boss.Voices[0], finale.Voices[0], 2), "the finale melody is the boss melody two semitones up");
            int basses = 0;
            foreach (MusicVoice v in boss.Voices)
            {
                if (v.Wave != Waveform.Square) continue;
                basses++;
                bool found = false;
                foreach (MusicVoice w in finale.Voices) found |= w.Wave == Waveform.Square && IsTransposed(v, w, 2);
                Assert.IsTrue(found, "the boss square bass appears in the finale two semitones up");
            }
            Assert.GreaterOrEqual(basses, 1, "bgm_boss has a square bass");

            bool bell = false;
            foreach (MusicVoice w in finale.Voices)
            {
                if (w.Wave != Waveform.Sine) continue;
                int lowest = int.MaxValue;
                foreach (MusicNote n in w.Notes)
                {
                    if (!n.IsRest) lowest = Math.Min(lowest, n.Midi);
                }
                bell |= lowest >= 84 && lowest != int.MaxValue;
            }
            Assert.IsTrue(bell, "a high bell voice (every note C6 or above)");
            Assert.Greater(DrumHitsPerSecond(finale), DrumHitsPerSecond(boss), "denser drums");
        }

        private static IReadOnlyList<string> AudioErrors()
        {
            var errors = new List<string>();
            foreach (string e in MediaValidator.Validate(null, Audio, TestContent.Db))
            {
                if (e.StartsWith("sfx.json", StringComparison.Ordinal) || e.StartsWith("music.json", StringComparison.Ordinal) ||
                    e.StartsWith("audio", StringComparison.Ordinal))
                    errors.Add(e);
            }
            return errors;
        }

        private static SoundRecipe Sound(string id)
        {
            Assert.IsTrue(Audio.TryGetSound(id, out SoundRecipe r), id);
            return r;
        }

        private static MusicTrack Track(string id)
        {
            Assert.IsTrue(Audio.TryGetTrack(id, out MusicTrack t), id);
            return t;
        }

        /// <summary>One rendered loop per track id, shared by the tests (rendering a 60–90 s loop is the slow part).</summary>
        private static float[] Loop(string id)
        {
            lock (Loops)
            {
                if (!Loops.TryGetValue(id, out float[] pcm))
                {
                    pcm = Synth.RenderLoop(Track(id));
                    Loops.Add(id, pcm);
                }
                return pcm;
            }
        }

        private static bool HasSweep(SoundRecipe r, Waveform w, double from, double to)
        {
            foreach (SoundLayer l in r.Layers)
            {
                if (l.Wave == w && Math.Abs(l.FreqStart - from) < 1e-6 && Math.Abs(l.FreqEnd - to) < 1e-6) return true;
            }
            return false;
        }

        private static bool HasLowpassNoise(SoundRecipe r)
        {
            foreach (SoundLayer l in r.Layers)
            {
                if (l.Wave == Waveform.Noise && l.Lowpass > 0) return true;
            }
            return false;
        }

        /// <summary>The start frequency of the lowest falling sine sweep (the body of a hit).</summary>
        private static double LowestSweepStart(SoundRecipe r)
        {
            double f = double.MaxValue;
            foreach (SoundLayer l in r.Layers)
            {
                if (l.Wave == Waveform.Sine && l.FreqEnd < l.FreqStart) f = Math.Min(f, l.FreqStart);
            }
            Assert.Less(f, double.MaxValue, r.Id + " has a falling sine sweep");
            return f;
        }

        /// <summary>The melody of a jingle: per onset time (ascending), the lowest tonal layer at or above A4 (pads and bass lie
        /// below), as a MIDI note (the layer's start frequency must be a tempered pitch within 0.05 semitone).</summary>
        private static List<KeyValuePair<double, int>> MelodyOnsets(SoundRecipe r)
        {
            var best = new SortedDictionary<double, double>();
            foreach (SoundLayer l in r.Layers)
            {
                if (l.Wave == Waveform.Noise || l.FreqStart < 440 - 1e-6) continue;
                if (!best.TryGetValue(l.Start, out double f) || l.FreqStart < f) best[l.Start] = l.FreqStart;
            }
            var list = new List<KeyValuePair<double, int>>();
            foreach (KeyValuePair<double, double> kv in best)
            {
                double midi = 69 + 12 * Math.Log(kv.Value / 440.0, 2);
                int m = (int)Math.Round(midi);
                Assert.AreEqual(m, midi, 0.05, r.Id + " tone at " + kv.Key + " s is a tempered pitch");
                list.Add(new KeyValuePair<double, int>(kv.Key, m));
            }
            return list;
        }

        private static bool Quotes(MusicVoice v, int[] midi, int[] quarters)
        {
            IReadOnlyList<MusicNote> n = v.Notes;
            for (int s = 0; s + midi.Length <= n.Count; s++)
            {
                bool ok = true;
                for (int k = 0; k < midi.Length && ok; k++) ok = !n[s + k].IsRest && n[s + k].Midi == midi[k] && n[s + k].Quarters == quarters[k];
                if (ok) return true;
            }
            return false;
        }

        private static bool IsTransposed(MusicVoice a, MusicVoice b, int semitones)
        {
            if (a.Notes.Count != b.Notes.Count) return false;
            for (int i = 0; i < a.Notes.Count; i++)
            {
                MusicNote x = a.Notes[i], y = b.Notes[i];
                if (x.Quarters != y.Quarters || x.IsRest != y.IsRest) return false;
                if (!x.IsRest && x.Midi + semitones != y.Midi) return false;
            }
            return true;
        }

        private static double DrumHitsPerSecond(MusicTrack t)
        {
            int hits = 0;
            foreach (MusicVoice v in t.Voices)
            {
                if (v.Wave != Waveform.Noise) continue;
                foreach (MusicNote n in v.Notes)
                {
                    if (!n.IsRest) hits++;
                }
            }
            return hits / t.LoopSeconds;
        }

        private static bool HasWave(MusicTrack t, Waveform w)
        {
            foreach (MusicVoice v in t.Voices)
            {
                if (v.Wave == w) return true;
            }
            return false;
        }

        /// <summary>Asserts the constant-pitch tones of <paramref name="r"/> move in one direction from onset to onset; returns the
        /// number of steps (at least 2).</summary>
        private static int AssertSteps(SoundRecipe r, bool rising)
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
            return steps;
        }

        private static double Peak(float[] pcm)
        {
            double p = 0;
            foreach (float f in pcm) p = Math.Max(p, Math.Abs(f));
            return p;
        }
    }
}
