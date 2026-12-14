using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Tests.PlayMode.Board;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// SPIRITDEPTHS-060 P-18 effect playback (IC-21f <c>SoundBoard</c>): one hit sound per attack clip, the pitch wobble from the
    /// catalogue range, the squared volume curve, the 0.04 s filter, 8 voices with the oldest cut, and the source count (IC-21l ⑤).
    /// Pitch and voice choice use presentation randomness only (the rules check in the played test).
    /// </summary>
    public class SfxPoolTests
    {
        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.Destroy(_go);
            _go = null;
            GameApp.Shutdown();
        }

        private static string Sound(string id, double volume, string pitch, double length) =>
            "{\"id\": \"" + id + "\", \"volume\": " + volume.ToString(CultureInfo.InvariantCulture) + (pitch != null ? ", \"pitch\": " + pitch : "") +
            ", \"layers\": [{\"wave\": \"square\", \"freq\": [440, 220], \"start\": 0, \"length\": " + length.ToString(CultureInfo.InvariantCulture) +
            ", \"attack\": 0.002, \"release\": 0.01, \"gain\": 0.5}]}";

        /// <summary>A test library: sfx_hit (volume 0.6, pitch [0.87, 1.15]) and sfx_v0..sfx_v8 (0.5 s each).</summary>
        private static AudioLibrary Library()
        {
            var sb = new StringBuilder("{\"version\": 1, \"sounds\": [");
            sb.Append(Sound("sfx_hit", 0.6, "[0.87, 1.15]", 0.1));
            for (int i = 0; i < 9; i++) sb.Append(',').Append(Sound("sfx_v" + i, 0.5, null, 0.5));
            sb.Append("]}");
            return AudioLibrary.Parse(sb.ToString(), null);
        }

        private SoundBoard Board()
        {
            _go = new GameObject("sfx-pool-test");
            var board = new SoundBoard(_go, Library());
            board.Random = new FxRandom(12345UL);
            return board;
        }

        /// <summary>P-18 AC-01: a step with three attack clips (the hero's bump and two wilds' bumps, all normal hits) → sfx_hit
        /// requested three times (once per clip, not once per step).</summary>
        [Test]
        public void P18_AC01_ThreeAttackClipsThreeHitSounds()
        {
            FxRig rig = FxRig.Start(db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 3);
                b.Hero("sparknut", 5, 4, 2).Stats(200, null, null, null);
                b.Put("clodpup", 1, Side.Wild, 5, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(0.5);
                b.Put("clodpup", 1, Side.Wild, 3, 2).Stats(200, null, null, null).Moves().Ai(WildAiState.Hunting).Next(0.5);
                b.Roll(1, 100, 1, 100, 1, 100);
                return b;
            });
            var attackClips = new List<Clip>();
            rig.Player.ClipStarted += c =>
            {
                if (ClipPlanner.IsCombat(c.Kind)) attackClips.Add(c);
            };
            int req0 = rig.Sound.Requests.Count;
            rig.Press(GameKey.D);
            Assert.AreEqual(3, FxRig.Count<AttackResolvedEvent>(rig.Session.LastResult, a => a.Hit && a.Damage > 0 && a.Effectiveness == 100),
                "premise: three normal hits in one step");
            rig.Settle(0.02f);
            Assert.AreEqual(3, attackClips.Count, "three attack clips");
            Assert.AreEqual(3, rig.RequestsOf("sfx_hit", req0), "sfx_hit three times");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-18 AC-02: 20 plays of sfx_hit → every pitch within [0.87, 1.15] and at least 5 different values.</summary>
        [Test]
        public void P18_AC02_PitchWobble()
        {
            SoundBoard board = Board();
            var pitches = new HashSet<float>();
            for (int i = 0; i < 20; i++)
            {
                board.Play(new SfxCue("sfx_hit", SfxGrade.Always), 0);
                SfxRequest r = board.Requests[board.Requests.Count - 1];
                Assert.GreaterOrEqual(r.Pitch, 0.87f);
                Assert.LessOrEqual(r.Pitch, 1.15f);
                pitches.Add(r.Pitch);
                board.Tick(0.05f);
            }
            Assert.AreEqual(20, board.PlayCount("sfx_hit"), "every play passed the filters");
            Assert.GreaterOrEqual(pitches.Count, 5, "at least 5 different pitches");
        }

        /// <summary>P-18 AC-03: effect volume 50 → actual volume = catalogue volume × 0.25 (80 → 0.64).</summary>
        [Test]
        public void P18_AC03_TheSquaredVolumeCurve()
        {
            SoundBoard board = Board();
            board.SetVolumes(80, 50);
            board.Play(new SfxCue("sfx_hit", SfxGrade.Always), 0);
            Assert.AreEqual(0.6f * 0.25f, board.Requests[board.Requests.Count - 1].Gain, 1e-4f);
            board.Tick(0.1f);
            board.SetVolumes(80, 80);
            board.Play(new SfxCue("sfx_hit", SfxGrade.Always), 0);
            Assert.AreEqual(0.6f * 0.64f, board.Requests[board.Requests.Count - 1].Gain, 1e-4f);
            Assert.AreEqual(0.25f, SoundBoard.Curve(50), 1e-6f);
            Assert.AreEqual(0.64f, SoundBoard.Curve(80), 1e-6f);
        }

        /// <summary>P-18 AC-04: the same id twice 0.02 s apart → one play; 0.05 s apart → two.</summary>
        [TestCase(0.02f, 1)]
        [TestCase(0.05f, 2)]
        public void P18_AC04_The0_04sFilter(float gap, int plays)
        {
            SoundBoard board = Board();
            board.Play(new SfxCue("sfx_hit", SfxGrade.Always), 0);
            board.Tick(gap);
            board.Play(new SfxCue("sfx_hit", SfxGrade.Always), 0);
            Assert.AreEqual(plays, board.PlayCount("sfx_hit"));
        }

        /// <summary>P-18 3: within one clip the same id plays once even after the 0.04 s window; another clip plays it again.</summary>
        [Test]
        public void P18_3_OncePerClip()
        {
            SoundBoard board = Board();
            board.Play(new SfxCue("sfx_hit", SfxGrade.Always), 7);
            board.Tick(0.1f);
            board.Play(new SfxCue("sfx_hit", SfxGrade.Always), 7);
            Assert.AreEqual(1, board.PlayCount("sfx_hit"), "same clip: once");
            board.Play(new SfxCue("sfx_hit", SfxGrade.Always), 8);
            Assert.AreEqual(2, board.PlayCount("sfx_hit"), "a new clip: again");
        }

        /// <summary>P-18 AC-05: nine different sounds requested in one frame → eight sound at once and the first one requested in
        /// that frame is the one cut.</summary>
        [Test]
        public void P18_AC05_EightVoicesTheOldestIsCut()
        {
            SoundBoard board = Board();
            for (int i = 0; i < 9; i++) board.Play(new SfxCue("sfx_v" + i, SfxGrade.Always), 0);
            Assert.AreEqual(SoundBoard.Voices, board.ActiveVoices, "8 sounding");
            Assert.AreEqual(8, board.ActiveVoices);
            CollectionAssert.DoesNotContain(board.SoundingIds, "sfx_v0", "the first one requested was cut");
            for (int i = 1; i < 9; i++) CollectionAssert.Contains(board.SoundingIds, "sfx_v" + i);
        }

        /// <summary>IC-21l ⑤ (060 part): the effect voices are 8 AudioSources plus the music source (062 adds the second music
        /// source for cross-fades).</summary>
        [Test]
        public void IC21l_TheSourceCount()
        {
            SoundBoard board = Board();
            // 062 (IC-21l): 8 effect voices + 2 music sources (crossfade, DS-34 playlists)
            Assert.AreEqual(SoundBoard.Voices + SoundBoard.MusicSources, board.SourceCount);
            Assert.AreEqual(SoundBoard.Voices + 2, _go.GetComponents<AudioSource>().Length);
        }

        /// <summary>IC-21f fallback: while the sound data has only the legacy sounds, a catalogue id is requested (and recorded)
        /// and the legacy sound plays (sfx_block → sfx_hit).</summary>
        [Test]
        public void IC21f_CatalogueIdsFallBackToLegacySounds()
        {
            SoundBoard board = Board();
            board.Play(new SfxCue("sfx_block", SfxGrade.Always), 0);
            SfxRequest r = board.Requests[board.Requests.Count - 1];
            Assert.AreEqual("sfx_block", r.Id, "the catalogue id is what was requested");
            Assert.AreEqual("sfx_hit", r.Played, "the legacy sound plays");
            Assert.AreEqual(1, board.ActiveVoices);
            board.Play(new SfxCue("sfx_unknown_thing", SfxGrade.Always), 0);
            Assert.IsNull(board.Requests[board.Requests.Count - 1].Played, "no sound → silent, still recorded");
            Assert.AreEqual(1, board.ActiveVoices);
        }
    }
}
