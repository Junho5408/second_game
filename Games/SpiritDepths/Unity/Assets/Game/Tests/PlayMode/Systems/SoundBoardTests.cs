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

        [Test]
        public void F024_AC06_ResultsAreTheSameWithSoundOffOrUnavailable()
        {
            string withSound = RunSequence(s => s.SetVolumes(80, 80), out string posA, out int hpA, out int timeA);
            GameApp.Shutdown();
            string without = RunSequence(s =>
            {
                s.SetVolumes(0, 0);
                s.ForceUnavailable();
            }, out string posB, out int hpB, out int timeB);
            Assert.AreEqual(withSound, without, "same state fingerprint");
            Assert.AreEqual(posA, posB);
            Assert.AreEqual(hpA, hpB);
            Assert.AreEqual(timeA, timeB);
        }

        private static string RunSequence(System.Action<SoundBoard> sound, out string pos, out int hp, out int quarters)
        {
            GameApp app = AppRig.Boot();
            sound(app.Services.Sound);
            GameSession s = Room(app, out _);
            GameKey[] keys = { GameKey.D, GameKey.D, GameKey.Space, GameKey.S, GameKey.A, GameKey.Num5, GameKey.E, GameKey.R };
            foreach (GameKey k in keys)
            {
                app.ProcessFrame(InputFrame.Key(k), 0.05f);
                for (int i = 0; i < 3; i++) app.ProcessFrame(InputFrame.Empty, 0.2f);
            }
            app.Services.Player.FinishAll();
            pos = s.World.Hero.Pos.ToString();
            hp = s.World.Hero.Hp;
            quarters = s.World.Now.Quarters;
            return s.Fingerprint();
        }
    }
}
