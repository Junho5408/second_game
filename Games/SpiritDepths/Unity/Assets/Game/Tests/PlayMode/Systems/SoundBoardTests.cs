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
    /// Sound only listens (ARCHITECTURE §5, F-024 AC-06) and maps events to effects per the IC-18 table, once per step.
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

        [Test]
        public void IC18_EventToSoundTable()
        {
            GameApp app = AppRig.Boot();
            World w = Room(app, out int hero).World;
            var t = GameTime.Zero;
            Assert.AreEqual("sfx_move", SoundBoard.SfxFor(new CreatureMovedEvent(t, hero, new Pos(1, 2), new Pos(2, 2), MoveKind.Step), w));
            Assert.IsNull(SoundBoard.SfxFor(new CreatureMovedEvent(t, hero + 1, new Pos(1, 2), new Pos(2, 2), MoveKind.Step), w), "not the hero");
            Assert.IsNull(SoundBoard.SfxFor(new CreatureMovedEvent(t, hero, new Pos(1, 2), new Pos(2, 2), MoveKind.Teleport), w), "not a step");
            Assert.AreEqual("sfx_hit", SoundBoard.SfxFor(new AttackResolvedEvent(t, 1, 2, "tackle", true, false, 5, 100, 10), w));
            Assert.AreEqual("sfx_hit_strong", SoundBoard.SfxFor(new AttackResolvedEvent(t, 1, 2, "tackle", true, false, 5, 150, 10), w));
            Assert.AreEqual("sfx_miss", SoundBoard.SfxFor(new AttackResolvedEvent(t, 1, 2, "tackle", false, false, 0, 150, 10), w));
            Assert.AreEqual("sfx_reject", SoundBoard.SfxFor(new CommandRejectedEvent(t, Command.Wait(), RejectReason.RunEnded), w));
            Assert.AreEqual("sfx_level_up", SoundBoard.SfxFor(new LeveledUpEvent(t, hero, 2, 3), w));
            Assert.AreEqual("sfx_evolve", SoundBoard.SfxFor(new EvolvedEvent(t, hero, "sparknut", "hearthtail"), w));
            Assert.AreEqual("sfx_recruit_ok", SoundBoard.SfxFor(new RecruitAttemptedEvent(t, 5, 30, true, 3), w));
            Assert.AreEqual("sfx_recruit_fail", SoundBoard.SfxFor(new RecruitAttemptedEvent(t, 5, 30, false, 3), w));
            Assert.AreEqual("sfx_item", SoundBoard.SfxFor(new ItemPickedUpEvent(t, "glow_fruit", 1, 0), w));
            Assert.AreEqual("sfx_item", SoundBoard.SfxFor(new ItemUsedEvent(t, hero, "glow_fruit", null), w));
            Assert.AreEqual("sfx_stairs", SoundBoard.SfxFor(new FloorEnteredEvent(t, 2, "moss", false, new Pos(1, 1)), w));
            Assert.IsNull(SoundBoard.SfxFor(new VisionChangedEvent(t), w));
        }

        [Test]
        public void F024_AC07_Part_SameEffectOncePerStep()
        {
            // _Part: the counting rule only; AC-07 as a whole (every listed event in play) is P15's.
            // Volume 0: requests are counted, no AudioClip is synthesised (keeps the batch-mode CI editor away from audio).
            _go = new GameObject("SoundTest");
            var board = new SoundBoard(_go, AudioLibrary.Parse(Sfx, null));
            board.SetVolumes(0, 0);
            var e = new CommandRejectedEvent(GameTime.Zero, Command.Wait(), RejectReason.RunEnded);
            board.BeginStep();
            board.OnEvent(e, null);
            board.OnEvent(e, null);
            Assert.AreEqual(1, board.PlayCount("sfx_reject"));
            board.BeginStep();
            board.OnEvent(e, null);
            Assert.AreEqual(2, board.PlayCount("sfx_reject"));
            board.Destroy();
        }

        [Test]
        public void F024_AC06_MissingDataAndNoDeviceAreSilentNotErrors()
        {
            _go = new GameObject("SoundTest");
            var empty = new SoundBoard(_go, null);   // no sound data at all
            empty.BeginStep();
            Assert.DoesNotThrow(() => empty.OnEvent(new CommandRejectedEvent(GameTime.Zero, Command.Wait(), RejectReason.RunEnded), null));
            Assert.DoesNotThrow(() => empty.PlayMusic("bgm_moss"));
            var none = new SoundBoard(null, AudioLibrary.Parse(Sfx, null));   // no AudioSource at all
            Assert.DoesNotThrow(() => none.OnEvent(new CommandRejectedEvent(GameTime.Zero, Command.Wait(), RejectReason.RunEnded), null));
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
                Assert.Greater(r.MoveRequests, 0, r.Condition + ": hero steps asked for sfx_move");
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
                MoveRequests = sound.PlayCount("sfx_move"),
                Clips = sound.ClipCount,
                OneShots = sound.OneShots,
            };
        }

        [Test]
        public void L3_EventWithoutMusicKeepsTheCurrentMusic()
        {
            GameApp app = AppRig.Boot();
            World w = Room(app, out _).World;
            _go = new GameObject("SoundTest");
            var board = new SoundBoard(_go, null);
            board.PlayMusic("bgm_test");
            board.OnEvent(new FloorEnteredEvent(GameTime.Zero, 2, "no_such_region", false, new Pos(1, 1)), w);
            Assert.AreEqual("bgm_test", board.CurrentMusic, "no music id → the current music stays (review L3)");
            board.OnEvent(new FloorEnteredEvent(GameTime.Zero, 2, w.Content.Regions[0].Id, false, new Pos(1, 1)), w);
            Assert.AreEqual(w.Content.Regions[0].MusicId, board.CurrentMusic);
            board.Destroy();
        }
    }
}
