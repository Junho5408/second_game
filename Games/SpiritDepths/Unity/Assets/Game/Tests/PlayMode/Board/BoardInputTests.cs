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
    /// Keys and mouse → commands (F-024 key table, SPIRITDEPTHS-058: <c>KeyMap</c> + <c>InputMapper.Resolve</c>), the input buffer
    /// (F-024 AC-04 rewritten by SPIRITDEPTHS-055), Travel by click and its stop (F-023 AC-09), the move clip (P-02) and the quiet
    /// wall bump (F-027 4, P-04). Frames are driven with ProcessFrame (no real time).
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

        /// <summary>What the router would send for one key of the default table at the input-ready moment.</summary>
        internal static Command Map(GameKey key, World w, KeyMap keys = null)
        {
            keys = keys ?? KeyMap.Default();
            KeyAction a;
            if (key == GameKey.Num5) a = KeyAction.WaitOrPickUp;
            else if (HoldWalker.TryVector(key, keys, out int dx, out int dy))
            {
                if (!Dirs.TryBetween(new Pos(0, 0), new Pos(dx, dy), out Dir d)) return null;
                a = HoldWalker.ActionOf(d);
            }
            else if (!keys.TryAction(key, out a)) return null;
            return InputMapper.Resolve(RawInput.OfAction(a), new MapContext { World = w, Keys = keys });
        }

        private static Command MapClick(Pos cell, World w) =>
            InputMapper.Resolve(RawInput.OfClick(cell), new MapContext { World = w, Keys = KeyMap.Default() });

        /// <summary>F-024 AC-04 (rewritten — was "a key during playback finishes it"): the second D during the move clip is buffered;
        /// the clip plays to its end on the interpolated path and the buffered Move(E, pickup) goes out on the frame it ends.</summary>
        [Test]
        public void F024_AC04_KeyDuringPlaybackIsBufferedAndRunsWhenTheClipEnds()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app, 9);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            Assert.IsTrue(app.IsPlaying, "the move clip is playing (0.10 s)");
            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos, "the rules already moved the hero");
            int finished = app.Services.Player.StepsFinished;
            int commands = AppRig.Commands(app);

            app.ProcessFrame(InputFrame.Key(GameKey.D), 0.02f);   // pressed and released inside the clip
            Assert.AreEqual(commands, AppRig.Commands(app), "no Core command on that frame");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now, "time 1 unchanged");
            Assert.IsTrue(app.Services.Router.Buffer.HasValue, "buffered");
            Assert.AreEqual(finished, app.Services.Player.StepsFinished, "the playback was not finished");

            float x = app.Services.Board.CreaturePosition(s.World.Hero.Id).Value.x;
            Assert.AreEqual(1.5f + 0.2f, x, 1f / 16f, "on the clip's path (20 %)");
            app.ProcessFrame(InputFrame.None, 0.05f);
            Assert.AreEqual(1.5f + 0.7f, app.Services.Board.CreaturePosition(s.World.Hero.Id).Value.x, 1f / 16f, "70 % — no jump to the end");
            Assert.AreEqual(GameTime.FromTurns(1), s.World.Now);

            app.ProcessFrame(InputFrame.None, 0.04f);   // 0.11 s: the clip ends on this frame
            Assert.AreEqual(commands + 1, AppRig.Commands(app), "the buffered Move went out on the frame the clip ended");
            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(2), s.World.Now);
            Command sent = app.Services.Router.LastIssued;
            Assert.AreEqual(CommandKind.Move, sent.Kind);
            Assert.AreEqual(Dir.E, sent.Dir);
            Assert.IsTrue(sent.Pickup, "Move(E, pickup)");
            Assert.IsFalse(app.Services.Router.Buffer.HasValue);

            app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.IsFalse(app.IsPlaying);
            Assert.AreEqual(3.5f, app.Services.Board.CreaturePosition(s.World.Hero.Id).Value.x, 1e-4, "the board ends where the rules are");
        }

        /// <summary>P-02 (was P12 "0.12 s"): a move-only step is one 0.10 s move clip; fast moves halve it (P-02 AC-02).</summary>
        [Test]
        public void P02_MoveClipLastsMoveSecondsAndFastHalvesIt()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app, 6);
            Assert.AreEqual(0.10f, EventPlayer.MoveSeconds, 1e-6);
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            app.ProcessFrame(InputFrame.Empty, 0.05f);
            Assert.IsTrue(app.IsPlaying, "half way");
            UnityEngine.Vector3? mid = app.Services.Board.CreaturePosition(s.World.Hero.Id);
            Assert.IsTrue(mid.HasValue);
            Assert.Greater(mid.Value.x, 1.5f);
            Assert.Less(mid.Value.x, 2.5f, "between the two cell centres");
            app.ProcessFrame(InputFrame.Empty, 0.06f);
            Assert.IsFalse(app.IsPlaying, "0.11 s > 0.10 s");

            app.Services.Fx.Fast = true;
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            app.ProcessFrame(InputFrame.Empty, 0.04f);
            Assert.IsTrue(app.IsPlaying, "0.04 s < 0.05 s");
            app.ProcessFrame(InputFrame.Empty, 0.02f);
            Assert.IsFalse(app.IsPlaying, "fast: 0.05 s");
        }

        [Test]
        public void F023_AC09_ClickStartsTravelAtOnceAndAnyKeyStopsItBeforeTheNextStep()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app);
            AppRig.ClickCell(app, new Pos(15, 2));   // down, then up (R-1)
            Assert.AreEqual(SessionState.AutoActive, s.State, "Travel started");
            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos, "the first step is immediate (no path preview)");
            Assert.IsTrue(app.Services.Router.AutoPhase);

            for (int i = 0; i < 3; i++) app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "one step at each input-ready moment");
            GameTime before = s.World.Now;

            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);   // any key
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "stopped before the next step");
            Assert.AreEqual(before, s.World.Now, "the key only stopped Travel (no Wait)");
            Assert.AreEqual(AutoStopReason.Interrupted, s.LastResult.AutoStop);
            Assert.IsFalse(app.Services.Router.Buffer.HasValue, "the key was not buffered either");

            for (int i = 0; i < 3; i++) app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos, "no more steps");
            Assert.AreEqual(before, s.World.Now);
            Assert.IsFalse(app.Services.Router.AutoPhase, "the automatic action phase ended with its playback");
        }

        [Test]
        public void F023_AC09_AClickAlsoStopsTravel()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app);
            AppRig.ClickCell(app, new Pos(15, 2));   // down, then up (R-1)
            app.ProcessFrame(InputFrame.Empty, 1f);
            Pos at = s.World.Hero.Pos;
            AppRig.ClickCell(app, new Pos(1, 1));   // down, then up (R-1)
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.AreEqual(at, s.World.Hero.Pos);
            app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.AreEqual(at, s.World.Hero.Pos, "the click was not run afterwards");
        }

        [Test]
        public void F023_AC09_AnUnmappedKeyOrAClickOffTheMapAlsoStopsTravel()
        {
            // Review F2: InputReader reports keys without a GameKey, clicks outside the map and clicks on UI only as AnyPress.
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app);
            AppRig.ClickCell(app, new Pos(15, 2));   // down, then up (R-1)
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
            int commands = AppRig.Commands(app);
            app.ProcessFrame(InputFrame.AnyKey(), 0f);
            app.ProcessFrame(InputFrame.None, 1f);
            Assert.AreEqual(before, s.Fingerprint());
            Assert.AreEqual(commands, AppRig.Commands(app), "no Core command");
            Assert.IsFalse(app.Services.Router.Buffer.HasValue);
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
            AppRig.ClickCell(app, new Pos(15, 2));   // down, then up (R-1)
            for (int i = 0; i < 40 && s.State == SessionState.AutoActive; i++) app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.AreEqual(new Pos(15, 2), s.World.Hero.Pos);
            Assert.AreEqual(GameTime.FromTurns(14), s.World.Now, "same as F-023 AC-01 in Core");
        }

        /// <summary>F-024 AC-01 (rewritten for the SPIRITDEPTHS-055 key table): every key of the default table gives its command;
        /// the old diagonal keys Q·E·Z·C give no move (Q = approach, 059; E = examine, a window; Z = rest; C = nothing).</summary>
        [Test]
        public void F024_AC01_DefaultKeyTableMapsToCommands()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 4);
            b.Stairs(4, 2);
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
            Expect(w, GameKey.Num7, CommandKind.Move, Dir.NW);
            Expect(w, GameKey.Num9, CommandKind.Move, Dir.NE);
            Expect(w, GameKey.Num1, CommandKind.Move, Dir.SW);
            Expect(w, GameKey.Num3, CommandKind.Move, Dir.SE);
            Assert.IsTrue(Map(GameKey.D, w).Pickup, "moves step on and pick up (R-031 ①)");
            Expect(w, GameKey.Space, CommandKind.Wait);
            Expect(w, GameKey.Num5, CommandKind.Wait);
            Expect(w, GameKey.Z, CommandKind.Rest);
            Expect(w, GameKey.G, CommandKind.PickUp);
            Expect(w, GameKey.F, CommandKind.Search);
            Expect(w, GameKey.Period, CommandKind.Descend);
            Expect(w, GameKey.Enter, CommandKind.Descend);   // off the stairs Core rejects it with its reason line
            Expect(w, GameKey.F1, CommandKind.SetPartyMode);
            Expect(w, GameKey.F2, CommandKind.SetPartyMode);
            Expect(w, GameKey.F3, CommandKind.SetPartyMode);
            Assert.AreEqual(PartyMode.Follow, Map(GameKey.F1, w).Mode);
            Assert.AreEqual(PartyMode.Fight, Map(GameKey.F2, w).Mode);
            Assert.AreEqual(PartyMode.Hold, Map(GameKey.F3, w).Mode);

            // Old diagonal keys: no move.
            Assert.IsNull(Map(GameKey.Q, w), "Q = approach (059)");
            Assert.IsNull(Map(GameKey.E, w), "E = examine (a window, not a command)");
            Assert.IsNull(Map(GameKey.C, w), "C = nothing");
            Assert.IsFalse(KeyMap.Default().TryAction(GameKey.C, out _));
            // Router-handled actions: skills, focus, next target, resume give no mapped command.
            Assert.IsNull(Map(GameKey.Alpha1, w), "skills go through CursorWindow.TrySkill");
            Assert.IsNull(Map(GameKey.F4, w), "Focus is the cursor's");
            Assert.IsNull(Map(GameKey.Tab, w));
            Assert.IsNull(Map(GameKey.R, w), "R = resume (059)");
            Assert.IsNull(InputMapper.Resolve(RawInput.OfAction(KeyAction.MoveE), new MapContext { World = null }));
        }

        /// <summary>F-028 Space rule (058 part): with an item underfoot that fits the bag Space / keypad 5 pick it up, else wait.</summary>
        [Test]
        public void F028_SpacePicksUpAFittingItemUnderfootElseWaits()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(6, 4);
            b.Item(2, 2, "glow_fruit");
            b.Hero("sparknut", 1, 2, 2);
            World w = AppRig.Attach(app, b).World;
            Expect(w, GameKey.Space, CommandKind.PickUp);
            Expect(w, GameKey.Num5, CommandKind.PickUp);
            Assert.AreEqual(CommandKind.PickUp, InputMapper.Resolve(RawInput.OfButton(InputMapper.ButtonWait), new MapContext { World = w }).Kind);

            var full = new ScenarioBuilder(AppRig.Db(app));
            full.RoomKnown(6, 4);
            full.Item(2, 2, "glow_fruit");
            full.FillBag();
            full.Hero("sparknut", 1, 2, 2);
            World w2 = AppRig.Attach(app, full).World;
            Expect(w2, GameKey.Space, CommandKind.Wait, null, "a full bag: wait");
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
            GameSession s = AppRig.Attach(app, b);
            World w = s.World;

            Assert.AreEqual(CommandKind.PickUp, MapClick(new Pos(2, 2), w).Kind, "own cell with items → pick up");
            Command adj = MapClick(new Pos(3, 1), w);
            Assert.AreEqual(CommandKind.Move, adj.Kind, "adjacent → move");
            Assert.AreEqual(Dir.NE, adj.Dir);
            Assert.IsTrue(adj.Pickup);
            Command far = MapClick(new Pos(7, 4), w);
            Assert.AreEqual(CommandKind.Travel, far.Kind, "farther → Travel");
            Assert.AreEqual(new Pos(7, 4), far.Cell);
            Assert.IsNull(MapClick(new Pos(40, 40), w), "outside the map");

            // A right click is never a command: it opens the info panel (fixed window input, F-027 2).
            int commands = AppRig.Commands(app);
            string before = s.Fingerprint();
            app.ProcessFrame(InputFrame.RightClickAt(new Pos(4, 4)), 0f);
            Assert.AreEqual(commands, AppRig.Commands(app));
            Assert.AreEqual(before, s.Fingerprint());
            if (app.Services.Windows.IsRegistered(WindowId.Info))
            {
                Assert.IsTrue(app.Services.Windows.Get(WindowId.Info).IsOpen, "info panel");
                app.ProcessFrame(InputFrame.Key(GameKey.Escape), 0f);
            }

            // 059 (F-028 click rule 4, rewritten — was "the click walks onto the stairs and stays"): a stairs click is
            // Travel(cell, descend) and goes down on arrival.
            Command stairs = MapClick(new Pos(6, 3), w);
            Assert.AreEqual(CommandKind.Travel, stairs.Kind);
            Assert.IsTrue(stairs.ThenDescend, "stairs click → Travel(cell, descend)");
            app.ProcessFrame(InputFrame.Click(new Pos(6, 3)), 0f);
            for (int i = 0; i < 20 && app.Services.Host.Session.State == SessionState.AutoActive; i++) app.ProcessFrame(InputFrame.Empty, 1f);
            Assert.AreEqual(2, w.Floor.Number, "arrived and went down");

            // On the stairs: own-cell click and Enter both descend.
            var on = new ScenarioBuilder(AppRig.Db(app));
            on.RoomKnown(8, 4);
            on.Stairs(6, 3);
            on.Hero("sparknut", 1, 6, 3);
            World w2 = AppRig.Attach(app, on).World;
            Assert.AreEqual(CommandKind.Descend, MapClick(new Pos(6, 3), w2).Kind);
            Assert.AreEqual(CommandKind.Descend, Map(GameKey.Enter, w2).Kind);
        }

        /// <summary>F-027 2: the window actions (bag, party, log, examine — default I·P·L·E·X) and Esc / right click open windows;
        /// they are not commands.</summary>
        [Test]
        public void F024_WindowKeysAreNotCommands()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app, 6);
            KeyMap keys = KeyMap.Default();
            void Window(GameKey k, WindowId expected)
            {
                Assert.IsTrue(keys.TryAction(k, out KeyAction a), k.ToString());
                Assert.IsTrue(InputMapper.IsWindowAction(a), k + " opens a window");
                Assert.AreEqual(expected, InputMapper.WindowOf(a), k.ToString());
                Assert.IsNull(Map(k, s.World), k + " is not a command");
            }
            Window(GameKey.I, WindowId.Bag);
            Window(GameKey.P, WindowId.Party);
            Window(GameKey.L, WindowId.Log);
            Window(GameKey.E, WindowId.Cursor);
            Window(GameKey.X, WindowId.Cursor);
            Assert.IsTrue(KeyMap.IsFixed(GameKey.Escape), "Esc is fixed (menu)");
            Assert.IsTrue(keys.TryAction(GameKey.D, out KeyAction d));
            Assert.IsFalse(InputMapper.IsWindowAction(d));

            // With no window registered (P15 not installed) the key changes nothing in the run.
            if (app.Services.Windows.IsRegistered(WindowId.Bag)) Assert.Ignore("windows installed (P15)");
            string before = s.Fingerprint();
            app.ProcessFrame(InputFrame.Key(GameKey.I), 0f);
            Assert.AreEqual(before, s.Fingerprint());
        }

        /// <summary>F-024 AC-03 / F-027 4 (a) / P-04 AC-01 (was "a rejected command keeps the time"): moving into a wall is a quiet
        /// rejection — the time stays, no reason line, no reject sound, only the 2 ap bump (0.04 s out, 0.08 s back).</summary>
        [Test]
        public void F027_4_WallBumpIsQuiet_P04_AC01()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Corridor(app, 6);
            GameTime t = s.World.Now;
            app.ProcessFrame(InputFrame.Key(GameKey.Up), 0f);   // (1,2) → (1,1); (1,0) above it is the wall
            app.ProcessFrame(InputFrame.None, 0.2f);
            Assert.AreEqual(new Pos(1, 1), s.World.Hero.Pos);
            int rejects = app.Services.Sound.PlayCount("sfx_reject");
            int lines = s.World.Log.Lines.Count;
            int bumps = app.Services.Board.BumpsStarted;
            UnityEngine.Vector3 rest = app.Services.Board.CreaturePosition(s.World.Hero.Id).Value;

            app.ProcessFrame(InputFrame.Key(GameKey.Up), 0f);
            Assert.IsFalse(s.LastResult.Accepted, "moving into the wall is rejected");
            Assert.AreEqual(RejectReason.Blocked, s.LastResult.Reject);
            Assert.AreSame(s.LastResult, app.Services.Router.LastSilentReject, "a quiet rejection");
            Assert.AreEqual(t + GameTime.FromTurns(1), s.World.Now, "only the accepted move took time");
            Assert.AreEqual(bumps + 1, app.Services.Board.BumpsStarted, "the bump gesture");
            app.ProcessFrame(InputFrame.None, 0.04f);
            UnityEngine.Vector3 bumped = app.Services.Board.CreaturePosition(s.World.Hero.Id).Value;
            Assert.AreEqual(rest.x, bumped.x, 1e-4);
            Assert.AreEqual(rest.y + 2f / 16f, bumped.y, 1e-3, "2 ap north at 0.04 s");
            app.ProcessFrame(InputFrame.None, 0.04f);
            Assert.AreEqual(rest.y, app.Services.Board.CreaturePosition(s.World.Hero.Id).Value.y, 1e-3, "back at 0.08 s");
            app.ProcessFrame(InputFrame.None, 0.5f);
            Assert.AreEqual(rejects, app.Services.Sound.PlayCount("sfx_reject"), "no reject sound");
            Assert.AreEqual(lines, s.World.Log.Lines.Count, "no log line");
            if (AppRig.ScreensInstalled(app))
            {
                string log = app.Services.Ui.Find("hud-log").Text;
                Assert.IsFalse(log.Contains(SpiritDepths.Runtime.UI.HudTexts.RejectLine(s.LastResult) ?? "\u0001"), "no reason line in the HUD log: " + log);
            }
        }

        private static void Expect(World w, GameKey key, CommandKind kind, Dir? dir = null, string what = null)
        {
            Command c = Map(key, w);
            Assert.IsNotNull(c, key + " gives a command");
            Assert.AreEqual(kind, c.Kind, what ?? key.ToString());
            if (dir.HasValue) Assert.AreEqual(dir.Value, c.Dir, key.ToString());
        }
    }
}
