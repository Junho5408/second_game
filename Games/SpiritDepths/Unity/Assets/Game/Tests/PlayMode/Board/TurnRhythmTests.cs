using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// F-027 (SPIRITDEPTHS-055 turn rhythm, implemented by 058 — IC-21d router): the input buffer (AC-02~05), hold-to-walk and the
    /// two-key diagonal (AC-06~09, AC-21), input during an automatic action (AC-23 (b), HUD buttons through <c>SubmitRaw</c>), the
    /// run-end gate (AC-24's run-end part, P-03 AC-06 (a), review 057 R-4r HUD window button) and skill keys during playback
    /// (review 057 R-13). Key timing follows F-027 "버퍼 시험 키 타이밍" through <see cref="KeyDriver"/> (0.01 s frames).
    /// </summary>
    public class TurnRhythmTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static GameTime T(int turns) => GameTime.FromTurns(turns);

        private static GameSession Ac02Room(GameApp app)
        {
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 1, 2);
            b.Put("clodpup", 3, Side.Ally, 1, 1);
            return AppRig.Attach(app, b);
        }

        private static void AssertMove(Command c, Dir d, string what)
        {
            Assert.IsNotNull(c, what);
            Assert.AreEqual(CommandKind.Move, c.Kind, what);
            Assert.AreEqual(d, c.Dir, what);
            Assert.IsTrue(c.Pickup, what + " (pickup)");
        }

        /// <summary>F-027 AC-02 = F-024 AC-04: a D tapped inside the move clip is buffered (no Core command that frame), the clip plays
        /// to its end and the buffered Move(E, pickup) goes out on the frame it ends.</summary>
        [Test]
        public void F027_AC02_ATapDuringTheClipIsBuffered()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Ac02Room(app);
            var d = new KeyDriver(app, false);
            int c0 = AppRig.Commands(app);
            d.Tap(GameKey.D);
            Assert.AreEqual(c0 + 1, AppRig.Commands(app));
            Assert.IsTrue(app.IsPlaying, "the move clip plays");
            d.Tap(GameKey.D);
            Assert.AreEqual(c0 + 1, AppRig.Commands(app), "no command inside the clip");
            Assert.AreEqual(T(1), s.World.Now);
            Assert.IsTrue(app.Services.Router.Buffer.HasValue);
            int finished = app.Services.Player.StepsFinished;
            int frames = 0;
            while (app.Services.Player.StepsFinished == finished && frames++ < 50)
            {
                Assert.AreEqual(c0 + 1, AppRig.Commands(app), "nothing goes out before the clip ends");
                d.Idle(d.Dt);
            }
            Assert.AreEqual(c0 + 2, AppRig.Commands(app), "the buffered move went out on the frame the clip ended");
            d.Settle();
            AssertMove(app.Services.Router.LastIssued, Dir.E, "Move(E, pickup)");
            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos);
            Assert.AreEqual(T(2), s.World.Now);
        }

        /// <summary>F-027 AC-03: the last input wins — D then S (not overlapping) inside the clip → only Move(S, pickup).</summary>
        [Test]
        public void F027_AC03_TheLastInputWins()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Ac02Room(app);
            var d = new KeyDriver(app, false);
            int c0 = AppRig.Commands(app);
            d.Tap(GameKey.D);
            d.Tap(GameKey.D);
            d.Tap(GameKey.S);
            Assert.IsTrue(app.IsPlaying, "premise: both taps fell inside the clip");
            Assert.AreEqual(c0 + 1, AppRig.Commands(app));
            d.Settle();
            Assert.AreEqual(c0 + 2, AppRig.Commands(app), "one buffered command");
            AssertMove(app.Services.Router.LastIssued, Dir.S, "Move(S, pickup)");
            Assert.AreEqual(new Pos(2, 3), s.World.Hero.Pos);
            Assert.AreEqual(T(2), s.World.Now);
        }

        /// <summary>F-027 AC-04: a step that shows a new wild (stop event ①) drops the buffered D; without the wild it runs.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void F027_AC04_ANewWildDropsTheBuffer(bool withWild)
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 5, 1, 2);
            PutSpec wild = withWild ? b.Put("frostcap", 1, Side.Wild, 10, 2).Ai(WildAiState.Sleeping).Next(100) : null;
            GameSession s = AppRig.Attach(app, b);
            if (withWild) Assert.IsFalse(s.World.IsPartyVisible(new Pos(10, 2)), "premise: not seen from (1,2)");
            var d = new KeyDriver(app, false);
            int c0 = AppRig.Commands(app);
            d.Tap(GameKey.D);
            if (withWild) Assert.IsTrue(s.World.IsPartyVisible(s.World.Get(wild.Id).Pos), "premise: first seen from (2,2)");
            d.Tap(GameKey.D);
            Assert.IsTrue(app.Services.Router.Buffer.HasValue || !app.IsPlaying, "buffered during the clip");
            d.Settle();
            if (withWild)
            {
                Assert.AreEqual(c0 + 1, AppRig.Commands(app), "the buffered D was dropped");
                Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos);
                Assert.AreEqual(T(1), s.World.Now);
                Assert.AreEqual(BufferDrop.StopEvent, app.Services.Router.Buffer.LastDrop);
            }
            else
            {
                Assert.AreEqual(c0 + 2, AppRig.Commands(app));
                Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos);
                Assert.AreEqual(T(2), s.World.Now);
            }
        }

        /// <summary>F-027 AC-05: D (buffered) then I during the clip → the playback ends that frame, the bag opens, the buffer is empty
        /// and closing the bag moves nobody.</summary>
        [Test]
        public void F027_AC05_AWindowKeyFinishesThePlaybackAndDropsTheBuffer()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Ac02Room(app);
            var d = new KeyDriver(app, false);
            d.Tap(GameKey.D);
            d.Tap(GameKey.D);
            Assert.IsTrue(app.Services.Router.Buffer.HasValue);
            d.Down(GameKey.I);
            Assert.IsFalse(app.IsPlaying, "the playback ended in the same frame");
            Assert.IsTrue(app.Services.Windows.Get(WindowId.Bag).IsOpen, "the bag opened");
            Assert.IsFalse(app.Services.Router.Buffer.HasValue, "the buffer is empty");
            Assert.AreEqual(BufferDrop.WindowKey, app.Services.Router.Buffer.LastDrop);
            d.Up(GameKey.I);
            d.Tap(GameKey.I);
            Assert.IsFalse(app.Services.Windows.Get(WindowId.Bag).IsOpen, "closed");
            d.Settle();
            Assert.AreEqual(T(1), s.World.Now, "no move after closing");
            Assert.AreEqual(new Pos(2, 2), s.World.Hero.Pos);
        }

        /// <summary>F-027 AC-06 + P-04 AC-02: holding D walks to the wall; the wall bump is quiet and stops the repeat once.</summary>
        [Test]
        public void F027_AC06_HoldToWalkRepeatsUntilTheWall_P04_AC02()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 5, 1, 1);
            GameSession s = AppRig.Attach(app, b);
            var d = new KeyDriver(app, true);
            int rejects = app.Services.Sound.PlayCount("sfx_reject");
            int c0 = AppRig.Commands(app);
            int bumps = app.Services.Board.BumpsStarted;
            d.Down(GameKey.D);
            d.Idle(2f);
            Assert.AreEqual(new Pos(9, 1), s.World.Hero.Pos);
            Assert.AreEqual(T(8), s.World.Now, "8 accepted moves");
            Assert.AreEqual(c0 + 9, AppRig.Commands(app), "8 moves + the quiet Blocked one");
            Assert.IsNotNull(app.Services.Router.LastSilentReject, "the wall move was quietly rejected");
            Assert.AreEqual(RejectReason.Blocked, app.Services.Router.LastSilentReject.Reject);
            Assert.AreEqual(rejects, app.Services.Sound.PlayCount("sfx_reject"), "no reject sound");
            Assert.IsFalse(app.Services.Router.Walker.Repeating, "the repeat stopped");
            d.Idle(1f);
            Assert.AreEqual(c0 + 9, AppRig.Commands(app), "still holding D sends nothing more");
            Assert.AreEqual(bumps + 1, app.Services.Board.BumpsStarted, "P-04 AC-02: one bump");
            d.Up(GameKey.D);
        }

        /// <summary>F-027 AC-07: the combo wait — (a) W then D 0.03 s later → north-east; (b) W alone → north; (c) W + S → nothing;
        /// (d) keypad 9 → north-east.</summary>
        [TestCase("a")]
        [TestCase("b")]
        [TestCase("c")]
        [TestCase("d")]
        public void F027_AC07_ComboWait(string which)
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(3, 3);
            b.Hero("sparknut", 5, 2, 2);
            GameSession s = AppRig.Attach(app, b);
            var d = new KeyDriver(app, true);
            int c0 = AppRig.Commands(app);
            switch (which)
            {
                case "a":
                    d.Down(GameKey.W);
                    d.Idle(0.02f);
                    d.Down(GameKey.D);   // 0.03 s after W
                    d.Idle(0.01f);
                    d.Up(GameKey.W, GameKey.D);   // both up inside 0.06 s
                    d.Settle();
                    Assert.AreEqual(c0 + 1, AppRig.Commands(app));
                    AssertMove(app.Services.Router.LastIssued, Dir.NE, "(a)");
                    Assert.AreEqual(new Pos(3, 1), s.World.Hero.Pos);
                    break;
                case "b":
                    d.Down(GameKey.W);
                    d.Idle(0.03f);
                    d.Up(GameKey.W);   // 0.04 s
                    d.Settle();
                    Assert.AreEqual(c0 + 1, AppRig.Commands(app));
                    AssertMove(app.Services.Router.LastIssued, Dir.N, "(b)");
                    Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
                    break;
                case "c":
                    d.Down(GameKey.W, GameKey.S);
                    d.Idle(0.09f);
                    d.Up(GameKey.W, GameKey.S);
                    d.Settle();
                    Assert.AreEqual(c0, AppRig.Commands(app), "W + S cancel out");
                    Assert.AreEqual(GameTime.Zero, s.World.Now);
                    break;
                default:
                    d.Tap(GameKey.Num9);
                    d.Settle();
                    Assert.AreEqual(c0 + 1, AppRig.Commands(app));
                    AssertMove(app.Services.Router.LastIssued, Dir.NE, "(d)");
                    break;
            }
        }

        /// <summary>F-027 AC-08: the repeat never attacks — it stops before a seen wild; a new press attacks once and does not repeat.</summary>
        [Test]
        public void F027_AC08_TheRepeatDoesNotAttack()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 1, 1, 1);
            PutSpec pup = b.Put("clodpup", 1, Side.Wild, 6, 1).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = AppRig.Attach(app, b);
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(6, 1)), "premise: seen from the start");
            int hp = s.World.Get(pup.Id).Hp;
            var d = new KeyDriver(app, true);
            d.Down(GameKey.D);
            d.Idle(2f);
            Assert.AreEqual(new Pos(5, 1), s.World.Hero.Pos, "stopped next to the wild");
            Assert.AreEqual(T(4), s.World.Now);
            Assert.AreEqual(hp, s.World.Get(pup.Id).Hp, "not attacked");
            d.Up(GameKey.D);
            int c = AppRig.Commands(app);
            d.Down(GameKey.D);
            d.Idle(1f);
            Assert.AreEqual(c + 1, AppRig.Commands(app), "one attack, no repeat");
            Assert.AreEqual(T(5), s.World.Now);
            Assert.AreEqual(new Pos(5, 1), s.World.Hero.Pos);
            Creature after = s.World.Get(pup.Id);
            Assert.IsTrue(after == null || after.Hp < hp, "the basic attack hit");
        }

        /// <summary>F-027 AC-09: the setting off → holding D for 1 s is one Move.</summary>
        [Test]
        public void F027_AC09_SettingOffIsOneCellPerPress()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 1);
            b.Hero("sparknut", 5, 1, 1);
            GameSession s = AppRig.Attach(app, b);
            var d = new KeyDriver(app, false);
            int c0 = AppRig.Commands(app);
            d.Down(GameKey.D);
            d.Idle(1f);
            Assert.AreEqual(c0 + 1, AppRig.Commands(app));
            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
        }

        /// <summary>F-027 AC-21 (setting on): S pressed while walking east is no command; the next repeats go south-east until the
        /// quiet wall.</summary>
        [Test]
        public void F027_AC21_AKeyAddedWhileWalkingTurnsTheNextStep()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 1, 1);
            GameSession s = AppRig.Attach(app, b);
            var d = new KeyDriver(app, true);
            d.Down(GameKey.D);
            for (int i = 0; i < 300 && s.World.Hero.Pos != new Pos(3, 1); i++) d.Idle(d.Dt);
            Assert.IsTrue(app.IsPlaying, "the step into (3,1) is playing");
            int puts = app.Services.Router.Buffer.Puts, c = AppRig.Commands(app);
            d.Down(GameKey.S);
            Assert.AreEqual(c, AppRig.Commands(app), "pressing S sends nothing");
            d.Idle(2f);
            Assert.AreEqual(puts, app.Services.Router.Buffer.Puts, "nothing was buffered");
            Assert.AreEqual(new Pos(5, 3), s.World.Hero.Pos);
            Assert.AreEqual(T(4), s.World.Now, "4 accepted moves");
            Assert.AreEqual(RejectReason.Blocked, app.Services.Router.LastSilentReject?.Reject, "the south-east wall, quietly");
            Assert.IsFalse(app.Services.Router.Walker.Repeating);
        }

        /// <summary>F-027 AC-21 (setting off): W pressed while D is held → one Move(NE) (D counts) into the wall; releasing sends
        /// nothing; S → Move(SE).</summary>
        [Test]
        public void F027_AC21_SettingOffHeldKeysJoinTheCombo()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 1, 1);
            GameSession s = AppRig.Attach(app, b);
            var d = new KeyDriver(app, false);
            d.Down(GameKey.D);
            d.Idle(1.1f);
            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            int c = AppRig.Commands(app);
            d.Down(GameKey.W);
            d.Idle(0.2f);
            Assert.AreEqual(c + 1, AppRig.Commands(app));
            Assert.AreEqual(Dir.NE, app.Services.Router.LastIssued.Dir, "D is in the sum");
            Assert.AreEqual(RejectReason.Blocked, app.Services.Router.LastSilentReject?.Reject, "(3,0) is the wall");
            Assert.AreEqual(new Pos(2, 1), s.World.Hero.Pos);
            d.Up(GameKey.W);
            d.Idle(0.2f);
            Assert.AreEqual(c + 1, AppRig.Commands(app), "releasing sends nothing");
            d.Down(GameKey.S);
            d.Idle(0.3f);
            Assert.AreEqual(c + 2, AppRig.Commands(app));
            AssertMove(app.Services.Router.LastIssued, Dir.SE, "Move(SE, pickup)");
            Assert.AreEqual(new Pos(3, 2), s.World.Hero.Pos);
            Assert.AreEqual(T(2), s.World.Now);
        }

        /// <summary>F-027 AC-23 (b): during the playback of Travel's last (arriving) step a D does nothing — no command, no buffer.</summary>
        [Test]
        public void F027_AC23b_AKeyDuringTheArrivingStepDoesNothing()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 5, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            var d = new KeyDriver(app, false);
            d.Click(new Pos(5, 2));
            Assert.AreEqual(SessionState.AutoActive, s.State, "Travel started");
            int c = AppRig.Commands(app);
            for (int i = 0; i < 400 && s.World.Hero.Pos != new Pos(5, 2); i++) d.Idle(d.Dt);
            Assert.IsTrue(app.IsPlaying, "the arriving step plays");
            Assert.AreEqual(T(4), s.World.Now);
            d.Tap(GameKey.D);
            Assert.IsFalse(app.Services.Router.Buffer.HasValue, "not buffered");
            d.Settle();
            Assert.AreEqual(c, AppRig.Commands(app), "no Core command");
            Assert.AreEqual(T(4), s.World.Now);
            Assert.AreEqual(new Pos(5, 2), s.World.Hero.Pos);
        }

        /// <summary>IC-21m 058: a HUD command button during Travel only stops it (Interrupted) — 0 commands (SubmitRaw).</summary>
        [Test]
        public void IC21d_HudButtonDuringTravelOnlyInterrupts()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 5, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            var d = new KeyDriver(app, false);
            d.Click(new Pos(15, 2));
            for (int i = 0; i < 400 && s.World.Hero.Pos.X < 3; i++) d.Idle(d.Dt);
            int c = AppRig.Commands(app);
            UiItem wait = app.Services.Ui.Find(UiNames.HudBtnWait);
            Assert.IsNotNull(wait);
            app.Services.Ui.Press(wait);
            d.Idle(d.Dt);
            Assert.AreEqual(SessionState.AwaitingCommand, s.State);
            Assert.AreEqual(AutoStopReason.Interrupted, s.LastResult.AutoStop);
            GameTime t = s.World.Now;
            Pos at = s.World.Hero.Pos;
            d.Settle();
            Assert.AreEqual(c, AppRig.Commands(app), "the button sent no command");
            Assert.AreEqual(t, s.World.Now, "no wait either");
            Assert.AreEqual(at, s.World.Hero.Pos);
        }

        /// <summary>Review 057 R-13: a skill key during the playback is buffered; the aim opens at the input-ready moment.</summary>
        [Test]
        public void R13_SkillKeyDuringPlaybackAimsWhenInputIsReady()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 1, 2).Moves("spark_flick", "cinder_nip", "hearth_glow");
            b.Put("frostcap", 1, Side.Wild, 6, 2).Ai(WildAiState.Sleeping).Next(100);
            GameSession s = AppRig.Attach(app, b);
            var cursor = (CursorWindow)app.Services.Windows.Get(WindowId.Cursor);
            var d = new KeyDriver(app, false);
            d.Tap(GameKey.D);
            Assert.IsTrue(app.IsPlaying);
            int finished = app.Services.Player.StepsFinished;
            d.Tap(GameKey.Alpha1);
            Assert.AreEqual(CursorMode.None, cursor.Mode, "no aim during the playback");
            Assert.IsTrue(app.Services.Router.Buffer.HasValue, "the skill key is buffered");
            Assert.AreEqual(finished, app.Services.Player.StepsFinished, "the playback was not finished");
            d.Settle();
            Assert.AreEqual(CursorMode.Aim, cursor.Mode, "aiming at the input-ready moment");
            Assert.AreEqual(1, cursor.Slot);
            Assert.AreEqual(T(1), s.World.Now, "aiming takes no time");
        }

        /// <summary>
        /// F-027 AC-24 (run-end part) + P-03 AC-06 (a) + review 057 R-4r: during the run-ending step's attack clip I, Esc and the HUD
        /// bag button open nothing, the playback is not finished (Busy stays true) and no command goes out.
        /// </summary>
        [Test]
        public void F027_AC24_P03_AC06a_WindowInputDuringTheRunEndingStepOpensNothing()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(5, 3);
            b.Hero("sparknut", 1, 1, 2).Hp(1);
            b.Put("clodpup", 1, Side.Wild, 2, 2).Ai(WildAiState.Hunting).Next(0.5);
            b.Roll(1, 100, 1, 100, 1, 100, 1, 100);
            GameSession s = AppRig.Attach(app, b);
            UiItem bag = app.Services.Ui.Find(UiNames.HudBtnBag);
            Assert.IsNotNull(bag, "premise: the HUD bag button");
            EventPlayer player = app.Services.Player;

            app.ProcessFrame(InputFrame.Key(GameKey.Space), 0f);   // Wait → the wild's hit ends the run
            Assert.AreEqual(SessionState.RunEnded, s.State, "premise: the wild's hit ends the run");
            // 060 rewrite: the clip kind follows the move shape (the wild's move may be a bolt) — any combat clip.
            Assert.IsTrue(player.Current != null && ClipPlanner.IsCombat(player.Current.Kind), "premise: the wild's attack clip plays");
            string kind = player.Current.Kind;
            float length = player.ClipLength;
            Assert.Greater(length, 0.12f, "premise: the attack clip is longer than the inputs below");
            int c = AppRig.Commands(app);
            int finished = player.StepsFinished;

            app.ProcessFrame(InputFrame.None, 0.05f);
            Assert.AreEqual(0.05f, player.ClipTime, 1e-4f);
            app.ProcessFrame(InputFrame.Key(GameKey.I), 0f);   // I at 0.05 s
            Assert.IsTrue(app.IsPlaying, "I did not finish the playback (Busy stays true)");
            Assert.AreEqual(kind, player.Current?.Kind);
            Assert.AreEqual(0.05f, player.ClipTime, 1e-4f);
            app.Services.Ui.Press(bag);                          // R-4r: the HUD bag button (runs at frame step 1)
            app.ProcessFrame(InputFrame.None, 0.05f);
            Assert.AreEqual(kind, player.Current?.Kind, "the HUD bag button did not finish it");
            Assert.AreEqual(0.10f, player.ClipTime, 1e-4f);
            app.ProcessFrame(InputFrame.Key(GameKey.Escape), 0f); // Esc at 0.10 s
            Assert.IsTrue(app.IsPlaying, "Esc did not finish the playback");
            Assert.AreEqual(kind, player.Current?.Kind);
            Assert.AreEqual(0.10f, player.ClipTime, 1e-4f);
            Assert.AreEqual(finished, player.StepsFinished, "the run-ending step was not finished early");
            foreach (WindowId id in new[] { WindowId.Bag, WindowId.EscMenu, WindowId.Party, WindowId.Log })
                Assert.IsFalse(app.Services.Windows.IsRegistered(id) && app.Services.Windows.Get(id).IsOpen, id + " stayed closed");
            Assert.AreEqual(c, AppRig.Commands(app), "no command");
            Assert.IsFalse(app.Services.Router.RequestWindow(WindowId.Bag), "the window path is shut after the run ended");

            app.ProcessFrame(InputFrame.None, length - 0.11f);
            Assert.AreEqual(kind, player.Current?.Kind, "0.01 s before its end: still the attack clip");
            app.ProcessFrame(InputFrame.None, 0.02f);
            Assert.AreNotEqual(kind, player.Current?.Kind, "the attack clip ended at its length");
        }

        /// <summary>
        /// Review 058 R-1 (F-023 AC-09, F-027 2): a real click during Travel — the button goes down on one frame (it stops Travel)
        /// and up on a later one (the click cell). The release is no input: no command and nothing buffered, while the stop's
        /// playback runs and after it.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void R1_AClickDuringTravelOnlyStopsIt(bool releaseAfterThePlayback)
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(15, 3);
            b.Hero("sparknut", 5, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            var d = new KeyDriver(app, false);
            d.Click(new Pos(15, 2));
            Assert.AreEqual(SessionState.AutoActive, s.State, "premise: Travel started by a two-frame click");
            Command travel = app.Services.Router.LastIssued;
            for (int i = 0; i < 400 && s.World.Hero.Pos.X < 3; i++) d.Idle(d.Dt);
            int c = AppRig.Commands(app);

            d.LeftDown(new Pos(1, 1));
            Assert.AreEqual(SessionState.AwaitingCommand, s.State, "the press stopped Travel");
            Assert.AreEqual(AutoStopReason.Interrupted, s.LastResult.AutoStop);
            Pos at = s.World.Hero.Pos;
            GameTime t = s.World.Now;
            if (releaseAfterThePlayback)
            {
                d.Idle(0.5f);
                Assert.IsFalse(app.IsPlaying, "premise: the playback is over before the release");
                Assert.IsFalse(app.Services.Router.AutoPhase);
            }
            d.LeftUp(new Pos(1, 1));
            Assert.AreEqual(c, AppRig.Commands(app), "the release is no command");
            Assert.IsFalse(app.Services.Router.Buffer.HasValue, "and not buffered");
            d.Settle();
            Assert.AreEqual(c, AppRig.Commands(app), "no command afterwards");
            Assert.IsFalse(app.Services.Router.Buffer.HasValue);
            Assert.AreSame(travel, app.Services.Router.LastIssued, "the last command is still the Travel");
            Assert.AreEqual(at, s.World.Hero.Pos);
            Assert.AreEqual(t, s.World.Now);

            d.Click(new Pos(1, 1));
            Assert.AreEqual(c + 1, AppRig.Commands(app), "a new click afterwards works again");
        }

        /// <summary>Review 058 R-1 (P-01 AC-04): a press at fader alpha ≥ 0.5 released below 0.5 is not a click.</summary>
        [Test]
        public void R1_APressUnderTheFaderIsNoClickWhenReleasedLater()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 5, 1, 2);
            GameSession s = AppRig.Attach(app, b);
            var fader = app.Services.Fader;
            int c = AppRig.Commands(app);
            fader.FadeOut(1f, null);
            app.ProcessFrame(InputFrame.None, 0.8f);
            Assert.AreEqual(0.64f, fader.Alpha, 0.01f, "premise: alpha 0.64");
            app.ProcessFrame(InputFrame.LeftPress(new Pos(3, 2)), 0f);
            fader.SetBlack();
            fader.FadeIn(1f);
            app.ProcessFrame(InputFrame.None, 0.4f);
            Assert.AreEqual(0.36f, fader.Alpha, 0.01f, "premise: alpha 0.36");
            app.ProcessFrame(InputFrame.LeftRelease(new Pos(3, 2)), 0f);
            Assert.AreEqual(c, AppRig.Commands(app), "no command");
            Assert.IsFalse(app.Services.Router.Buffer.HasValue);
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            AppRig.ClickCell(app, new Pos(3, 2));
            Assert.AreEqual(c + 1, AppRig.Commands(app), "a whole click at alpha 0.36 works");
        }

        /// <summary>R-4r: the HUD bag button takes the router's window path — during a move clip it finishes the playback and opens the
        /// bag, dropping the buffer (same as the I key, F-027 AC-05).</summary>
        [Test]
        public void R4r_HudBagButtonTakesTheWindowPath()
        {
            GameApp app = AppRig.Boot();
            GameSession s = Ac02Room(app);
            var d = new KeyDriver(app, false);
            d.Tap(GameKey.D);
            d.Tap(GameKey.D);
            Assert.IsTrue(app.Services.Router.Buffer.HasValue);
            app.Services.Ui.Press(app.Services.Ui.Find(UiNames.HudBtnBag));
            d.Idle(d.Dt);
            Assert.IsFalse(app.IsPlaying, "finished");
            Assert.IsTrue(app.Services.Windows.Get(WindowId.Bag).IsOpen);
            Assert.AreEqual(BufferDrop.WindowKey, app.Services.Router.Buffer.LastDrop);
            Assert.AreEqual(T(1), s.World.Now);
        }
    }
}
