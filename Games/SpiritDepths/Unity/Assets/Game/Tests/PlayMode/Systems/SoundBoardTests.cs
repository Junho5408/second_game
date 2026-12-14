using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using UnityEngine;
using SessionSettings = SpiritDepths.Core.Session.Settings;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// Sound only listens (ARCHITECTURE §5, F-024 AC-06) and maps events to effects per the §9.2 table (IC-21f <c>SfxTable</c>), once
    /// per clip and 0.04 s (060 rewrote the IC-18 tests: <c>SfxFor</c> → <c>SfxTable.For</c>, <c>BeginStep</c> → per clip).
    /// </summary>
    public class SoundBoardTests
    {
        private const string Sfx =
            "{\"version\": 1, \"sounds\": [{\"id\": \"sfx_reject\", \"volume\": 0.5, \"layers\": [" +
            "{\"wave\": \"square\", \"freq\": [200, 100], \"start\": 0, \"length\": 0.08, \"attack\": 0, \"release\": 0.02, \"gain\": 0.5}]}]}";

        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            if (_go != null) UnityEngine.Object.Destroy(_go);
            _go = null;
            GameApp.Shutdown();
        }

        private static GameSession Room(GameApp app, out int heroId)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            heroId = s.World.Hero.Id;
            return s;
        }

        /// <summary>AD-67: the volumes read back as the last SetVolumes values clamped to 0..100, 80 before any call.</summary>
        [Test]
        public void AD67_VolumesReadBackClampedAndStartAt80()
        {
            var board = new SoundBoard(null, null);
            Assert.AreEqual(80, board.BgmVolume);
            Assert.AreEqual(80, board.SfxVolume);
            board.SetVolumes(30, 120);
            Assert.AreEqual(30, board.BgmVolume);
            Assert.AreEqual(100, board.SfxVolume);
            board.SetVolumes(-5, 0);
            Assert.AreEqual(0, board.BgmVolume);
            Assert.AreEqual(0, board.SfxVolume);
            board.SetVolumes(100, 55);
            Assert.AreEqual(100, board.BgmVolume);
            Assert.AreEqual(55, board.SfxVolume);
        }

        /// <summary>060 rewrite of IC18_EventToSoundTable: the same events through <see cref="SfxTable.For"/> (catalogue ids, §9.2).</summary>
        [Test]
        public void IC21f_EventToSoundTable()
        {
            GameApp app = AppRig.Boot();
            World w = Room(app, out int hero).World;
            var t = GameTime.Zero;
            var ctx = new SfxContext { HeroId = hero, CreatureShown = _ => true };
            string One(GameEvent e)
            {
                var cues = SfxTable.For(e, w, ctx);
                return cues.Count == 0 ? null : cues[0].Id;
            }
            Assert.AreEqual("sfx_step", One(new CreatureMovedEvent(t, hero, new Pos(1, 2), new Pos(2, 2), MoveKind.Step)));
            Assert.IsNull(One(new CreatureMovedEvent(t, hero + 1, new Pos(1, 2), new Pos(2, 2), MoveKind.Step)), "not the hero");
            // 064: a teleport is not a footstep — it has its own sound (§9.2 row 4, sfx_teleport).
            Assert.AreEqual("sfx_teleport", One(new CreatureMovedEvent(t, hero, new Pos(1, 2), new Pos(2, 2), MoveKind.Teleport)),
                "a teleport has its own sound");
            Assert.AreEqual("sfx_hit", One(new AttackResolvedEvent(t, 1, 2, "tackle", true, false, 5, 100, 10)));
            Assert.AreEqual("sfx_hit_strong", One(new AttackResolvedEvent(t, 1, 2, "tackle", true, false, 5, 150, 10)));
            Assert.AreEqual("sfx_hit_weak", One(new AttackResolvedEvent(t, 1, 2, "tackle", true, false, 5, 50, 10)));
            Assert.AreEqual("sfx_block", One(new AttackResolvedEvent(t, 1, 2, "tackle", true, false, 0, 100, 10)));
            Assert.AreEqual("sfx_miss", One(new AttackResolvedEvent(t, 1, 2, "tackle", false, false, 0, 150, 10)));
            Assert.AreEqual("sfx_reject", One(new CommandRejectedEvent(t, Command.Wait(), RejectReason.RunEnded)));
            Assert.AreEqual("sfx_level_up", One(new LeveledUpEvent(t, hero, 2, 3)));
            Assert.AreEqual("sfx_evolve", One(new EvolvedEvent(t, hero, "sparknut", "hearthtail")));
            Assert.AreEqual("sfx_recruit_ok", One(new RecruitAttemptedEvent(t, 5, 30, true, 3)));
            Assert.AreEqual("sfx_recruit_fail", One(new RecruitAttemptedEvent(t, 5, 30, false, 3)));
            Assert.AreEqual("sfx_pickup", One(new ItemPickedUpEvent(t, "glow_fruit", 1, 0)));
            Assert.AreEqual("sfx_use_fruit", One(new ItemUsedEvent(t, hero, "glow_fruit", null)));
            Assert.AreEqual("sfx_stairs", One(new FloorEnteredEvent(t, 2, "moss", false, new Pos(1, 1))));
            Assert.IsNull(One(new VisionChangedEvent(t)));
        }

        /// <summary>060 rewrite of F024_AC07_Part_SameEffectOncePerStep: once per clip id (IC-21f) and the 0.04 s filter (P-18 AC-04).</summary>
        [Test]
        public void F024_AC07_Part_SameEffectOncePerClip()
        {
            // Volume 0: requests are counted, no AudioClip is synthesised (keeps the batch-mode CI editor away from audio).
            _go = new GameObject("SoundTest");
            var board = new SoundBoard(_go, AudioLibrary.Parse(Sfx, null));
            board.SetVolumes(0, 0);
            var cue = new SfxCue("sfx_reject", SfxGrade.Ui);
            board.Play(cue, 1);
            board.Play(cue, 1);
            Assert.AreEqual(1, board.PlayCount("sfx_reject"), "same clip: once");
            board.Tick(0.05f);
            board.Play(cue, 2);
            Assert.AreEqual(2, board.PlayCount("sfx_reject"), "next clip 0.05 s later: again");
            board.Destroy();
        }

        [Test]
        public void F024_AC06_MissingDataAndNoDeviceAreSilentNotErrors()
        {
            _go = new GameObject("SoundTest");
            var empty = new SoundBoard(_go, null);   // no sound data at all
            var cue = new SfxCue("sfx_reject", SfxGrade.Ui);
            Assert.DoesNotThrow(() => empty.Play(cue, 1));
            Assert.AreEqual(1, empty.PlayCount("sfx_reject"), "the request is recorded even without data");
            Assert.DoesNotThrow(() => empty.Music.Request("bgm_moss", MusicCue.FadeIn(1f)));
            Assert.DoesNotThrow(() => empty.Tick(0.1f));
            Assert.IsNull(empty.Music.CurrentTrack, "062: a track missing from the data → silence, not an error (IC-21f)");
            var none = new SoundBoard(null, AudioLibrary.Parse(Sfx, null));   // no AudioSource at all
            Assert.DoesNotThrow(() => none.Play(cue, 1));
            Assert.DoesNotThrow(() => none.Tick(0.1f));
            empty.Destroy();
            none.Destroy();
        }

        /// <summary>Inline DS-32 recipes for the effects a walk produces (P13 data is not needed — review F1).</summary>
        private const string WalkSfx =
            "{\"version\": 1, \"sounds\": [" +
            "{\"id\": \"sfx_move\", \"volume\": 0.4, \"layers\": [{\"wave\": \"noise\", \"start\": 0, \"length\": 0.04, \"attack\": 0.002, \"release\": 0.03, \"gain\": 0.5}]}," +
            "{\"id\": \"sfx_reject\", \"volume\": 0.5, \"layers\": [{\"wave\": \"square\", \"freq\": [200, 100], \"start\": 0, \"length\": 0.08, \"attack\": 0, \"release\": 0.02, \"gain\": 0.5}]}" +
            "]}";

        private enum SoundCondition
        {
            On,
            VolumeZero,
            Unavailable,
        }

        [Test]
        public void F024_AC06_ResultsAreTheSameWithSoundOffOrUnavailable()
        {
            SoundRun on = RunSequence(SoundCondition.On);
            GameApp.Shutdown();
            SoundRun zero = RunSequence(SoundCondition.VolumeZero);
            GameApp.Shutdown();
            SoundRun none = RunSequence(SoundCondition.Unavailable);

            foreach (SoundRun r in new[] { on, zero, none })
            {
                Assert.Greater(r.MoveRequests, 0, r.Condition + ": hero steps asked for sfx_step (060: catalogue id, played as sfx_move)");
            }
            Assert.Greater(on.Clips, 0, "sound on: a clip was really synthesised from the inline recipe");
            Assert.Greater(on.OneShots, 0, "sound on: PlayOneShot was really called");
            Assert.AreEqual(0, zero.OneShots, "volume 0 (profile settings 0/0 applied by AttachHost) plays nothing");
            Assert.AreEqual(0, none.OneShots, "no device plays nothing");

            foreach (SoundRun r in new[] { zero, none })
            {
                Assert.AreEqual(on.Fingerprint, r.Fingerprint, r.Condition + ": same state fingerprint");
                Assert.AreEqual(on.Pos, r.Pos, r.Condition + ": same position");
                Assert.AreEqual(on.Hp, r.Hp, r.Condition + ": same HP");
                Assert.AreEqual(on.Quarters, r.Quarters, r.Condition + ": same time");
            }
        }

        private sealed class SoundRun
        {
            public SoundCondition Condition;
            public string Fingerprint, Pos;
            public int Hp, Quarters, MoveRequests, Clips, OneShots;
        }

        private static SoundRun RunSequence(SoundCondition condition)
        {
            AppOptions o = AppOptions.ForTests();
            o.Audio = AudioLibrary.Parse(WalkSfx, null);
            GameApp app = GameApp.Boot(o);
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 3);
            b.Hero("sparknut", 1, 1, 2);
            GameSession s = b.Build();
            GameHost host = GameHost.Attach(s, new MemorySaveStore());
            // The sound condition is set up after/through AttachHost, which applies the profile settings (review F1).
            if (condition == SoundCondition.VolumeZero) host.UpdateSettings(new SessionSettings(0, 0, false, false));
            app.AttachHost(host);
            SoundBoard sound = app.Services.Sound;
            if (condition == SoundCondition.Unavailable) sound.ForceUnavailable();

            GameKey[] keys = { GameKey.D, GameKey.D, GameKey.Space, GameKey.S, GameKey.A, GameKey.Num5, GameKey.E, GameKey.Up, GameKey.R };
            foreach (GameKey k in keys)
            {
                app.ProcessFrame(InputFrame.Key(k), 0.05f);
                for (int i = 0; i < 3; i++) app.ProcessFrame(InputFrame.Empty, 0.2f);
            }
            app.Services.Player.FinishAll();
            return new SoundRun
            {
                Condition = condition,
                Fingerprint = s.Fingerprint(),
                Pos = s.World.Hero.Pos.ToString(),
                Hp = s.World.Hero.Hp,
                Quarters = s.World.Now.Quarters,
                MoveRequests = sound.PlayCount("sfx_step"),
                Clips = sound.ClipCount,
                OneShots = sound.OneShots,
            };
        }

        /// <summary>
        /// Review L3 under 062's music model: no floor / no music id asks for nothing (<c>RegionRequest</c> → null), so the
        /// card makes no request and what plays continues; a known region asks for its music id (a track or a DS-34 playlist).
        /// </summary>
        [Test]
        public void L3_AFloorWithoutMusicKeepsTheCurrentMusic()
        {
            GameApp app = AppRig.Boot();
            World w = Room(app, out _).World;
            Assert.AreEqual(w.Content.Regions[0].MusicId, MusicDirector.RegionRequest(w, w.Content, false, false),
                "premise: the room's floor is in the first region");
            Assert.IsNull(MusicDirector.RegionRequest(null, w.Content, false, false), "no floor → no music id → no request (review L3)");
        }
    }
}
