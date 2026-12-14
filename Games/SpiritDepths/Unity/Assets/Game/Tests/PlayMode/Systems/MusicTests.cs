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

        /// <summary>P-66 AC-03: every track of the shipped music.json (today's or 061's) synthesizes and plays — prewarmed, so no late
        /// render and no warning; the playlists too.</summary>
        [Test]
        public void P66_AC03_EveryShippedTrackSynthesizesAndPlays()
        {
            _go = new GameObject("MusicTest");
            SoundBoard b = SoundBoard.FromResources(_go);
            Assert.IsFalse(b.Unavailable, "premise: an audio device (or the test stand-in)");
            var ids = new List<string>();
            foreach (MusicTrack t in b.Library.Tracks) ids.Add(t.Id);
            Assert.IsNotEmpty(ids, "the shipped music.json has tracks");
            b.Prewarm(ids);
            foreach (string id in ids)
            {
                b.Music.Request(id, MusicCue.Cut());
                b.Tick(0.05f);
                Assert.AreEqual(id, b.Music.CurrentTrack, id);
                AudioSource s = Playing(id, b);
                Assert.IsNotNull(s, id + " plays");
                Assert.Greater(s.clip.samples, 0, id + " has samples");
            }
            foreach (string list in b.Library.Playlists)
            {
                b.Music.Request(list, MusicCue.Cut());
                b.Tick(0.05f);
                Assert.AreEqual(b.Music.TracksOf(list)[0], b.Music.CurrentTrack, list);
            }
            Assert.AreEqual(0, b.LateRenders, "no late render");
            b.Destroy();
        }
    }
}
