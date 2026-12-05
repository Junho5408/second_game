using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// Keys and mouse → commands (F-024 game-screen table), playback fast-forward (F-024 AC-04), Travel by click and its stop
    /// (F-023 AC-09), event playback timing (ARCHITECTURE §5). Frames are driven with ProcessFrame (no real time).
    /// </summary>
    public class BoardInputTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static GameSession Corridor(GameApp app, int width = 15)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(width, 3);
            b.Hero("sparknut", 1, 1, 2);
            return AppRig.Attach(app, b);
        }

        [Test]
        public void F024_AC04_KeyDuringPlaybackFinishesItAndRunsTheNextCommand()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app, 6);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            Assert.IsTrue(app.IsPlaying, "the move clip is playing (0.12 s)");
            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos, "the rules already moved the hero");
            int finished = app.Services.Player.StepsFinished;

            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);   // next key while the first move still plays
            Assert.AreEqual(finished + 1, app.Services.Player.StepsFinished, "the first playback was finished at once");
            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos, "the second key was not lost");
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);

            app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.IsFalse(app.IsPlaying);
            UnityEngine.Vector3? p = app.Services.Board.CreaturePosition(s.World.Hero.Id);
            Assert.IsTrue(p.HasValue);
            Assert.AreEqual(3.5f, p.Value.x, 1e-4, "the board ends where the rules are");
        }

        [Test]
        public void P12_MoveClipLastsMoveSeconds()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app, 6);
            Assert.AreEqual(EventPlayer.NormalMoveSeconds, app.Services.Player.MoveSeconds, 1e-6);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            app.ProcessFrame(InputFrame.Empty, 0.06f);
            Assert.IsTrue(app.IsPlaying, "half way");
            UnityEngine.Vector3? mid = app.Services.Board.CreaturePosition(s.World.Hero.Id);
            Assert.IsTrue(mid.HasValue);
            Assert.Greater(mid.Value.x, 1.5f);
            Assert.Less(mid.Value.x, 2.5f, "between the two cell centres");
            app.ProcessFrame(InputFrame.Empty, 0.07f);
            Assert.IsFalse(app.IsPlaying, "0.13 s > 0.12 s");
        }

        [Test]
        public void F023_AC09_ClickStartsTravelAtOnceAndAnyKeyStopsItBeforeTheNextStep()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app);
            app.ProcessFrame(InputFrame.Click(new Pos(15, 2)), 0f);
            Assert.AreEqual(SessionState.AutoActive, s.State, "Travel started");
            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos, "the first step is immediate (no path preview)");

            for (int i = 0; i < 3; i++) app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "one step per idle frame after the playback");
            GameTime before = s.World.Now;

            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);   // any key
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "stopped before the next step");
            Assert.AreEqual(before, s.World.Now, "the key only stopped Travel (no Wait)");
            Assert.AreEqual(AutoStopReason.Interrupted, s.LastResult.AutoStop);

            for (int i = 0; i < 3; i++) app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "no more steps");
        }

        [Test]
        public void F023_AC09_AClickAlsoStopsTravel()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app);
            app.ProcessFrame(InputFrame.Click(new Pos(15, 2)), 0f);
            app.ProcessFrame(InputFrame.Empty, 1f);
            Pos at = s.World.Hero.Pos;
            app.ProcessFrame(InputFrame.Click(new Pos(1, 1)), 0f);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.AreEqual(at, s.World.Hero.Pos);
        }

        [Test]
        public void F023_AC09_AnUnmappedKeyOrAClickOffTheMapAlsoStopsTravel()
        {
            // Review F2: InputReader reports keys without a GameKey, clicks outside the map and clicks on UI only as AnyPress.
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app);
            app.ProcessFrame(InputFrame.Click(new Pos(15, 2)), 0f);
            app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.AreEqual(SessionState.AutoActive, s.State);
            Pos at = s.World.Hero.Pos;
            GameTime t = s.World.Now;
            app.ProcessFrame(InputFrame.AnyKey(), 0f);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State, "any press stops Travel");
            Assert.AreEqual(AutoStopReason.Interrupted, s.LastResult.AutoStop);
            for (int i = 0; i < 3; i++) app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.AreEqual(at, s.World.Hero.Pos, "no further step");
            Assert.AreEqual(t, s.World.Now, "the press itself did nothing in the rules");
        }

        [Test]
        public void F024_AnyPressAloneIsNotACommand()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app, 6);
            string before = s.Fingerprint();
            Assert.IsNull(InputMapper.Map(InputFrame.AnyKey(), s.World));
            app.ProcessFrame(InputFrame.AnyKey(), 0f);
            Assert.AreEqual(before, s.Fingerprint());
        }

        [Test]
        public void P12_NoGameInputAfterTheRunEnded()
        {
            // Pre-review: on the result screen keys and clicks are not mapped (no RunEnded reject line/sound, no windows).
            Assert.IsFalse(InputMapper.AcceptsGameInput(SessionState.RunEnded));
            Assert.IsTrue(InputMapper.AcceptsGameInput(SessionState.AwaitingCommand));
            Assert.IsTrue(InputMapper.AcceptsGameInput(SessionState.AutoActive));
            Assert.IsTrue(InputMapper.AcceptsGameInput(SessionState.AwaitingLearnChoice));
            Assert.IsTrue(InputMapper.AcceptsGameInput(SessionState.AwaitingItemChoice));

            // A real ended run needs a rule that can end it (burn ticks, P05); P12 alone has none — then this part is ignored.
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 3);
            b.Hero("puddlit", 1, 2, 2).Hp(1).Status("burn", 3);
            GameSession s = AppRig.Attach(app, b);
            for (int i = 0; i < 6 && s.State != SessionState.RunEnded; i++)
            {
                app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
                app.Services.Player.FinishAll();
            }
            if (s.State != SessionState.RunEnded) Assert.Ignore("no rule ends the run yet (burn = P05)");
            app.ProcessFrame(InputFrame.Empty, 1f);
            StepResult last = s.LastResult;
            int rejects = app.Services.Sound.PlayCount("sfx_reject");
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);
            app.ProcessFrame(InputFrame.Click(new Pos(3, 2)), 0f);
            app.ProcessFrame(InputFrame.Key(GameKey.I), 0f);
            Assert.AreSame(last, s.LastResult, "nothing was submitted");
            Assert.AreEqual(rejects, app.Services.Sound.PlayCount("sfx_reject"), "no reject sound");
        }

        [Test]
        public void F023_TravelArrives()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app);
            app.ProcessFrame(InputFrame.Click(new Pos(15, 2)), 0f);
            for (int i = 0; i < 40 && s.State == SessionState.AutoActive; i++) app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.AreEqual(new Pos(15, 2), s.World.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(14), s.World.Now, "same as F-023 AC-01 in Core");
        }

        [Test]
        public void F024_GameScreenKeysMapToCommands()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 4);
            b.Stairs(4, 2);
            b.Item(2, 2, "glow_fruit");
            b.Hero("sparknut", 1, 2, 2);
            World w = AppRig.Attach(app, b).World;

            Expect(w, GameKey.Up, CommandKind.Move, Dir.N);
            Expect(w, GameKey.W, CommandKind.Move, Dir.N);
            Expect(w, GameKey.Num8, CommandKind.Move, Dir.N);
            Expect(w, GameKey.Down, CommandKind.Move, Dir.S);
            Expect(w, GameKey.S, CommandKind.Move, Dir.S);
            Expect(w, GameKey.Num2, CommandKind.Move, Dir.S);
            Expect(w, GameKey.Left, CommandKind.Move, Dir.W);
            Expect(w, GameKey.A, CommandKind.Move, Dir.W);
            Expect(w, GameKey.Num4, CommandKind.Move, Dir.W);
            Expect(w, GameKey.Right, CommandKind.Move, Dir.E);
            Expect(w, GameKey.D, CommandKind.Move, Dir.E);
            Expect(w, GameKey.Num6, CommandKind.Move, Dir.E);
            Expect(w, GameKey.Q, CommandKind.Move, Dir.NW);
            Expect(w, GameKey.Num7, CommandKind.Move, Dir.NW);
            Expect(w, GameKey.E, CommandKind.Move, Dir.NE);
            Expect(w, GameKey.Num9, CommandKind.Move, Dir.NE);
            Expect(w, GameKey.Z, CommandKind.Move, Dir.SW);
            Expect(w, GameKey.Num1, CommandKind.Move, Dir.SW);
            Expect(w, GameKey.C, CommandKind.Move, Dir.SE);
            Expect(w, GameKey.Num3, CommandKind.Move, Dir.SE);
            Expect(w, GameKey.Space, CommandKind.Wait);
            Expect(w, GameKey.Num5, CommandKind.Wait);
            Expect(w, GameKey.R, CommandKind.Rest);
            Expect(w, GameKey.G, CommandKind.PickUp);
            Expect(w, GameKey.F, CommandKind.Search);
            Expect(w, GameKey.Greater, CommandKind.Descend);
            Expect(w, GameKey.F1, CommandKind.SetPartyMode);
            Expect(w, GameKey.F2, CommandKind.SetPartyMode);
            Expect(w, GameKey.F3, CommandKind.SetPartyMode);
            Assert.AreEqual(PartyMode.Follow, InputMapper.Map(InputFrame.Key(GameKey.F1), w).Mode);
            Assert.AreEqual(PartyMode.Fight, InputMapper.Map(InputFrame.Key(GameKey.F2), w).Mode);
            Assert.AreEqual(PartyMode.Hold, InputMapper.Map(InputFrame.Key(GameKey.F3), w).Mode);
            for (int slot = 1; slot <= 3; slot++)
            {
                Command c = InputMapper.Map(InputFrame.Key(GameKey.Alpha1 + (slot - 1)), w);
                Assert.AreEqual(CommandKind.UseMove, c.Kind);
                Assert.AreEqual(slot, c.Slot, "moves 1..3");
            }
            Assert.IsNull(InputMapper.Map(InputFrame.Key(GameKey.Enter), w), "Enter descends only on the stairs");
            Assert.IsNull(InputMapper.Map(InputFrame.Key(GameKey.F4), w), "Focus needs a target");
            Assert.IsNull(InputMapper.Map(InputFrame.Empty, w));
            Assert.IsNull(InputMapper.Map(InputFrame.Hover(new Pos(3, 3)), w));
            Assert.IsNull(InputMapper.Map(InputFrame.Key(GameKey.D), null));
        }

        [Test]
        public void F024_MouseColumn()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 4);
            b.Stairs(6, 3);
            b.Item(2, 2, "glow_fruit");
            b.Hero("sparknut", 1, 2, 2);
            World w = AppRig.Attach(app, b).World;

            Assert.AreEqual(CommandKind.PickUp, InputMapper.Map(InputFrame.Click(new Pos(2, 2)), w).Kind, "own cell with items → pick up");
            Command adj = InputMapper.Map(InputFrame.Click(new Pos(3, 1)), w);
            Assert.AreEqual(CommandKind.Move, adj.Kind, "adjacent → move");
            Assert.AreEqual(Dir.NE, adj.Dir);
            Command far = InputMapper.Map(InputFrame.Click(new Pos(7, 4)), w);
            Assert.AreEqual(CommandKind.Travel, far.Kind, "farther → Travel");
            Assert.AreEqual(new Pos(7, 4), far.Cell);
            Assert.IsNull(InputMapper.Map(InputFrame.Click(new Pos(40, 40)), w), "outside the map");
            Assert.IsNull(InputMapper.Map(InputFrame.Click(new Pos(4, 4), true), w), "right click is the info panel (P15)");
            Assert.IsTrue(InputMapper.TryWindow(InputFrame.Click(new Pos(4, 4), true), out WindowId id, out object arg));
            Assert.AreEqual(WindowId.Info, id);
            Assert.AreEqual(new Pos(4, 4), arg);

            // On the stairs: own-cell click and Enter both descend.
            app.ProcessFrame(InputFrame.Click(new Pos(6, 3)), 0f);
            for (int i = 0; i < 20 && app.Services.Host.Session.State == SessionState.AutoActive; i++) app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.AreEqual(new Pos(6, 3), w.Hero.Pos);
            Assert.AreEqual(CommandKind.Descend, InputMapper.Map(InputFrame.Click(new Pos(6, 3)), w).Kind);
            Assert.AreEqual(CommandKind.Descend, InputMapper.Map(InputFrame.Key(GameKey.Enter), w).Kind);
        }

        [Test]
        public void F024_WindowKeysAreNotCommands()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app, 6);
            Assert.IsTrue(InputMapper.TryWindow(InputFrame.Key(GameKey.I), out WindowId id, out _));
            Assert.AreEqual(WindowId.Bag, id);
            Assert.IsTrue(InputMapper.TryWindow(InputFrame.Key(GameKey.P), out id, out _));
            Assert.AreEqual(WindowId.Party, id);
            Assert.IsTrue(InputMapper.TryWindow(InputFrame.Key(GameKey.L), out id, out _));
            Assert.AreEqual(WindowId.Log, id);
            Assert.IsTrue(InputMapper.TryWindow(InputFrame.Key(GameKey.Escape), out id, out _));
            Assert.AreEqual(WindowId.EscMenu, id);
            Assert.IsTrue(InputMapper.TryWindow(InputFrame.Key(GameKey.X), out id, out _));
            Assert.AreEqual(WindowId.Cursor, id);
            Assert.IsFalse(InputMapper.TryWindow(InputFrame.Key(GameKey.D), out _, out _));

            // With no window registered (P15 not installed) the key changes nothing in the run.
            if (app.Services.Windows.IsRegistered(WindowId.Bag)) Assert.Ignore("windows installed (P15)");
            string before = s.Fingerprint();
            app.ProcessFrame(InputFrame.Key(GameKey.I), 0f);
            Assert.AreEqual(before, s.Fingerprint());
        }

        [Test]
        public void F024_RejectedCommandKeepsTheTime()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app, 6);
            GameTime t = s.World.Now;
            app.ProcessFrame(InputFrame.Key(GameKey.Up), 0f);   // (1,1) is floor; (1,0) above it would be the wall
            app.ProcessFrame(InputFrame.Key(GameKey.Up), 0f);
            app.Services.Player.FinishAll();
            Assert.AreEqual(new Pos(1, 1), s.World.Hero.Pos);
            Assert.IsFalse(s.LastResult.Accepted, "moving into the wall is rejected");
            Assert.AreEqual(t + GameTime.FromTurns(1), s.World.Now, "only the accepted move took time");
        }

        private static void Expect(World w, GameKey key, CommandKind kind, Dir? dir = null)
        {
            Command c = InputMapper.Map(InputFrame.Key(key), w);
            Assert.IsNotNull(c, key + " gives a command");
            Assert.AreEqual(kind, c.Kind, key.ToString());
            if (dir.HasValue) Assert.AreEqual(dir.Value, c.Dir, key.ToString());
        }
    }
}
