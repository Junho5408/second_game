using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Media;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Tests.PlayMode.Screens;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// 062: the P-26 music model on the real <see cref="SoundBoard"/> (IC-21f/IC-21l — 2 music sources, DS-34 playlists, crossfades,
    /// Prewarm / LateRenders) with short injected tracks, and P-66 AC-03 on the shipped music.json (every track synthesizes and plays —
    /// the one test that renders the full tracks).
    /// </summary>
    public class MusicTests
    {
        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.Destroy(_go);
            _go = null;
            GameApp.Shutdown();
        }

        private SoundBoard Board(AudioLibrary lib = null)
        {
            _go = new GameObject("MusicTest");
            return new SoundBoard(_go, lib ?? Wp3Rig.ShortLibrary());
        }

        private static void Run(SoundBoard b, float seconds, float dt = 0.01f)
        {
            int n = Mathf.RoundToInt(seconds / dt);
            for (int i = 0; i < n; i++) b.Tick(dt);
        }

        /// <summary>The music source started with <paramref name="track"/> (its clip set, bound — not <c>isPlaying</c>, which needs an audio
        /// device the CI runner may not have); none → null.</summary>
        private AudioSource Playing(string track, SoundBoard b)
        {
            AudioSource[] all = _go.GetComponents<AudioSource>();
            IReadOnlyList<string> bound = b.MusicSourceTracks;
            foreach (AudioSource s in all)
            {
                if (s.clip == null || s.clip.name != track) continue;
                for (int i = 0; i < bound.Count; i++)
                {
                    if (bound[i] == track) return s;
                }
            }
            return null;
        }

        /// <summary>P-26 AC-04: a crossfade from a track at f 1 — at 0.30 the old track at f 0.50 and the new one not started; at 0.70 the
        /// old one gone and the new one at f 0.50; at 1.00 f 1.0. Both play on the two music sources meanwhile.</summary>
        [Test]
        public void P26_AC04_TheCrossfade()
        {
            SoundBoard b = Board();
            b.Prewarm(new[] { "bgm_title", "bgm_victory" });
            b.Music.Request("bgm_victory", MusicCue.Cut());
            b.Tick(0.01f);
            Assert.AreEqual(1f, b.Music.FadeGain);
            b.Music.Request("bgm_title", MusicCue.Crossfade());
            b.Tick(0f);   // the request frame = 0 s
            Run(b, 0.30f);
            Assert.AreEqual("bgm_victory", b.Music.CurrentTrack);
            Assert.AreEqual(0.50f, b.Music.FadeGain, 0.02f, "0.30: old f 0.50");
            Assert.AreEqual("bgm_title", b.Music.PendingTrack, "the new track has not started");
            Run(b, 0.20f);   // 0.50: both sound
            Assert.AreEqual("bgm_title", b.Music.CurrentTrack);
            Assert.AreEqual("bgm_victory", b.Music.OutgoingTrack);
            Assert.IsNotNull(Playing("bgm_title", b), "source B plays the new track");
            Assert.IsNotNull(Playing("bgm_victory", b), "source A still plays the old one");
            Run(b, 0.20f);   // 0.70
            Assert.IsNull(b.Music.OutgoingTrack, "0.70: the old track is gone");
            Assert.AreEqual(0.50f, b.Music.FadeGain, 0.02f, "0.70: new f 0.50");
            Assert.IsNull(Playing("bgm_victory", b), "its source stopped");
            Run(b, 0.30f);
            Assert.AreEqual(1f, b.Music.FadeGain, 0.02f, "1.00: f 1.0");
            Assert.AreEqual(0, b.LateRenders);
            b.Destroy();
        }

        /// <summary>P-26 AC-05: the frame bgm_moss_a's position reaches its length, the playlist plays bgm_moss_b at the overflow time
        /// (0 ≤ overflow &lt; dt); B then wraps to A. The source switches its clip (no loop on a playlist track).</summary>
        [Test]
        public void P26_AC05_ThePlaylistStepsAToBWithTheOverflow()
        {
            SoundBoard b = Board();
            b.Prewarm(new[] { "bgm_moss" });
            b.Music.Request("bgm_moss", MusicCue.Cut());
            b.Tick(0f);
            Assert.AreEqual("bgm_moss_a", b.Music.CurrentTrack);
            Assert.IsFalse(Playing("bgm_moss_a", b).loop, "a playlist track does not loop on its own");
            const float dt = 0.03f;
            double before = 0;
            while (b.Music.CurrentTrack == "bgm_moss_a")
            {
                before = b.Music.Position;
                b.Tick(dt);
            }
            Assert.AreEqual("bgm_moss_b", b.Music.CurrentTrack);
            Assert.AreEqual(before + dt - Wp3Rig.ShortLength, b.Music.Position, 1e-4, "position = the overflow");
            Assert.GreaterOrEqual(b.Music.Position, 0d);
            Assert.Less(b.Music.Position, (double)dt);
            Assert.IsNotNull(Playing("bgm_moss_b", b));
            Run(b, 2.0f, dt);
            Assert.AreEqual("bgm_moss_a", b.Music.CurrentTrack, "B → A");
            Assert.AreEqual(0, b.LateRenders, "both tracks were prewarmed");
            b.Destroy();
        }

        /// <summary>P-26 AC-07: bgm_boss (fade-in 0.50) and bgm_boss_finale (crossfade) asked in one frame → only bgm_boss_finale.</summary>
        [Test]
        public void P26_AC07_TheLastRequestOfAFrameWins()
        {
            SoundBoard b = Board();
            b.Music.Request("bgm_boss", MusicCue.FadeIn(0.5f));
            b.Music.Request("bgm_boss_finale", MusicCue.Crossfade());
            Run(b, 1.0f);
            Assert.AreEqual("bgm_boss_finale", b.Music.CurrentTrack);
            Assert.IsNull(b.Music.OutgoingTrack);
            CollectionAssert.DoesNotContain(b.Music.StartedTracks, "bgm_boss");
            b.Destroy();
        }

        /// <summary>IC-21f (AD-84): a track not prewarmed is synthesized late — counted and warned, not an error; a prewarmed one is not.</summary>
        [Test]
        public void AD84_LateRendersCountsUnprewarmedTracks()
        {
            SoundBoard b = Board();
            b.Prewarm(new[] { "bgm_title" });
            b.Music.Request("bgm_title", MusicCue.Cut());
            b.Tick(0.01f);
            Assert.AreEqual(0, b.LateRenders);
            Assert.IsNotNull(Playing("bgm_title", b));
            b.Music.Request("bgm_victory", MusicCue.Cut());
            b.Tick(0.01f);
            Assert.AreEqual(1, b.LateRenders);
            Assert.IsNotNull(Playing("bgm_victory", b));
            b.Destroy();
        }

        /// <summary>
        /// P-66 AC-03 (061 review F-3): <c>SoundBoard.FromResources</c> on the shipped Audio/sfx + Audio/music — every
        /// <c>MediaValidator.MusicPlan</c> track, <c>bgm_boss</c> and both <c>MusicPlaylists</c> are prewarmed and played, every
        /// <c>SfxCatalogue</c> id is played; each clip exists with its loop length (music: round(beats × 60 / bpm × 22050); sounds:
        /// ceil(duration × 22050)); no error and no SoundBoard warning (Application.logMessageReceived — LogAssert misses warnings).
        /// Data-driven, strict once the data declares the new sets: the planned music set (tracks + playlists) is required as a whole when
        /// music.json has any of it (DS-34 "all or none" — 061's data); when sfx.json has any catalogue id that is not a legacy id, every
        /// <c>SfxCatalogue</c> id must resolve to itself with a clip (no skip, no fallback — review 062 W-6). Before that (pre-061 data)
        /// a catalogue id is checked through its legacy fallback (IC-21f) or stays silent.
        /// </summary>
        [Test]
        public void P66_AC03_EveryShippedTrackSynthesizesAndPlays()
        {
            var warnings = new List<string>();
            void OnLog(string condition, string stackTrace, LogType type)
            {
                if (type != LogType.Log && condition != null && condition.Contains("[SoundBoard]")) warnings.Add(type + ": " + condition);
            }
            Application.logMessageReceived += OnLog;
            try
            {
                EveryShippedTrack(warnings);
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }
        }

        private void EveryShippedTrack(List<string> warnings)
        {
            _go = new GameObject("MusicTest");
            SoundBoard b = SoundBoard.FromResources(_go);
            Assert.IsFalse(b.Unavailable, "premise: the shipped data parses and the sources exist");
            AudioLibrary lib = b.Library;

            var tracks = new List<string>();
            bool planned = false;
            foreach (string id in MediaValidator.MusicPlan) planned |= lib.TryGetTrack(id, out _);
            foreach (string id in MediaValidator.MusicPlaylists) planned |= lib.TryGetPlaylist(id, out _);
            if (planned)
            {
                tracks.AddRange(MediaValidator.MusicPlan);
                foreach (string id in MediaValidator.MusicPlaylists)
                    Assert.IsTrue(lib.TryGetPlaylist(id, out _), "the planned set is complete: playlist " + id);
            }
            tracks.Add("bgm_boss");
            foreach (string id in tracks) Assert.IsTrue(lib.TryGetTrack(id, out _), "track " + id + " is in music.json");

            var music = new List<string>(tracks);
            if (planned) music.AddRange(MediaValidator.MusicPlaylists);
            b.Prewarm(music);
            foreach (string id in music)
            {
                b.Music.Request(id, MusicCue.Cut());
                b.Tick(0.05f);
                string track = b.Music.CurrentTrack;
                Assert.AreEqual(b.Music.TracksOf(id)[0], track, id + " plays");
                Assert.IsNotNull(Playing(track, b), id + ": a music source has its clip");
            }
            foreach (string id in tracks)
            {
                lib.TryGetTrack(id, out MusicTrack t);
                AudioClip clip = b.CachedClip(id);
                Assert.IsNotNull(clip, id + " synthesised");
                int expected = (int)System.Math.Round(t.TotalBeats * 60.0 / t.Bpm * Synth.SampleRate);
                Assert.AreEqual(expected, clip.samples, id + ": one loop");
            }
            if (planned)
            {
                foreach (string list in MediaValidator.MusicPlaylists)
                {
                    foreach (string id in b.Music.TracksOf(list)) Assert.IsNotNull(b.CachedClip(id), list + " → " + id);
                }
            }
            Assert.AreEqual(0, b.LateRenders, "everything was prewarmed");

            bool catalogued = false;
            foreach (string id in MediaValidator.SfxCatalogue)
            {
                bool legacy = false;
                foreach (string l in MediaValidator.LegacySounds) legacy |= l == id;
                if (!legacy && lib.TryGetSound(id, out _)) catalogued = true;
            }
            foreach (string id in MediaValidator.SfxCatalogue)
            {
                b.Play(new SfxCue(id, SfxGrade.Always), 0);
                b.Tick(0.05f);
                string played = b.Resolve(id);
                if (catalogued)
                {
                    Assert.AreEqual(id, played, id + ": the catalogue is in sfx.json, so every catalogue id is its own sound");
                    Assert.IsNotNull(b.CachedClip(id), id + " synthesised and played");
                }
                if (played == null) continue;   // pre-061 data: not in this sfx.json and no legacy fallback — silent
                Assert.IsTrue(lib.TryGetSound(played, out SoundRecipe r), id);
                AudioClip clip = b.CachedClip(played);
                Assert.IsNotNull(clip, id + " → " + played + " synthesised");
                Assert.AreEqual((int)System.Math.Ceiling(r.Duration * Synth.SampleRate - 1e-9), clip.samples, id + ": its length");
            }
            b.Destroy();
            CollectionAssert.IsEmpty(warnings, "no SoundBoard warning or error");
            UnityEngine.TestTools.LogAssert.NoUnexpectedReceived();
        }
    }
}
