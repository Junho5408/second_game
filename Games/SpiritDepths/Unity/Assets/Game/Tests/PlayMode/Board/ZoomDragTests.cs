using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-068 — P-65 board zoom and drag-look (F-027 8, AC-15, AC-16), P-65 AC-01..04, and the zoom-step-3 half of P-57 AC-02
    /// (review 057 N-3). Every test sets <c>Ui.ScreenSize</c> (CI batch mode is 640×480) — 1280×720 gives the automatic step 2.
    /// Mouse frames are built with the public <see cref="InputFrame"/> constructor the way <c>InputReader</c> does: GUI point (top-left
    /// origin) and the hover cell from <see cref="CameraRig.CellAt"/>. The release frame always carries the click cell, so the router —
    /// not the reader's own distance limit — is what turns a drag release into "no click". Zoom and pan are presentation only: each
    /// test that plays commands ends with the CODING_CONVENTION §4 rules-unchanged check.
    /// </summary>
    public class ZoomDragTests
    {
        private const int W = 1280, H = 720;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>Room*(15,9), hero sparknut (7,4), no wild.</summary>
        private static ScenarioBuilder Open(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(15, 9);
            b.Hero("sparknut", 1, 7, 4);
            return b;
        }

        private static GameApp Boot(ISaveStore store = null)
        {
            GameApp app = AppRig.Boot(store);
            app.Services.Ui.ScreenSize = new Vector2Int(W, H);
            return app;
        }

        private static GameSession Start(GameApp app, System.Func<ContentDb, ScenarioBuilder> scenario)
        {
            GameSession s = AppRig.Attach(app, scenario(AppRig.Db(app)));
            app.ProcessFrame(InputFrame.None, 0.5f);
            Assert.AreEqual(2, app.Services.Camera.Zoom, "premise: 1280×720 → automatic step 2");
            return s;
        }

        /// <summary>The cell under a GUI point the way InputReader reports it (null off the map).</summary>
        private static Pos? HoverAt(GameApp app, Vector2 gui)
        {
            Pos p = app.Services.Camera.CellAt(gui);
            World w = app.Services.Board.World;
            return w != null && w.Floor.Grid.InBounds(p) ? p : (Pos?)null;
        }

        private static InputFrame Press(GameApp app, Vector2 gui) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, gui, HoverAt(app, gui), true, true, false, null, null, false, 0f, true);

        private static InputFrame Hold(GameApp app, Vector2 gui) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, gui, HoverAt(app, gui), false, true, false, null, null, false, 0f, false);

        private static InputFrame Release(GameApp app, Vector2 gui)
        {
            Pos? cell = HoverAt(app, gui);
            return new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, gui, cell, false, false, true, cell, null, false, 0f, false);
        }

        /// <summary>The GUI point where world point (x, −y) — a point inside cell (x, y) — is drawn now (the camera as written).</summary>
        private static Vector2 GuiOfCellPoint(CameraRig cam, float x, float y) => cam.GuiPointOf(new Vector2(x, -y), cam.PixelPosition);

        /// <summary>The same point from the Unity camera's own transform and orthographic size (no rig maths).</summary>
        private static Vector2 GuiOfCamera(Camera cam, Vector2 world)
        {
            float unit = H / (2f * cam.orthographicSize);
            Vector3 c = cam.transform.position;
            return new Vector2((world.x - c.x) * unit + W / 2f, (c.y - world.y) * unit + H / 2f);
        }

        /// <summary>One frame; records the command the router issued (for the rules check).</summary>
        private static void Step(GameApp app, InputFrame f, float dt, List<Command> issued)
        {
            Command before = app.Services.Router.LastIssued;
            app.ProcessFrame(f, dt);
            Command after = app.Services.Router.LastIssued;
            if (after != null && !ReferenceEquals(before, after)) issued.Add(after);
        }

        private static void Drive(GameApp app, List<Command> issued, float dt = 0.05f, int max = 2000)
        {
            GameSession s = app.Services.Host?.Session;
            for (int i = 0; i < max; i++)
            {
                bool busy = app.IsPlaying || app.Services.Router.Buffer.HasValue || app.Services.Router.AutoPhase ||
                            (s != null && s.State == SessionState.AutoActive);
                if (!busy) return;
                Step(app, InputFrame.None, dt, issued);
            }
        }

        private static void AssertRulesUnchanged(GameSession played, ScenarioBuilder bare, List<Command> commands)
        {
            GameSession core = bare.Build();
            foreach (Command c in commands)
            {
                core.Submit(c);
                if (core.State == SessionState.AutoActive) core.RunAuto();
            }
            Assert.AreEqual(core.Fingerprint(), played.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>Press at <paramref name="from"/>, move by <paramref name="move"/> in one held frame, release there.</summary>
        private static void DragBy(GameApp app, Vector2 from, Vector2 move, List<Command> issued)
        {
            Step(app, Press(app, from), 0f, issued);
            Step(app, Hold(app, from + move), 0.01f, issued);
            Step(app, Release(app, from + move), 0.01f, issued);
        }

        // ------------------------------------------------------------------ P-65 AC-01, F-027 AC-15

        /// <summary>P-65 AC-01: at 1280×720 (auto 2) wheel up → step 3; the drawn scale moves 0.15 s OutQuad (at 0.075 s between 2 and 3:
        /// 2 + OutQuad(0.5) = 2.75) and is 3 at 0.15 s; the hero stays at the safe-area centre; a second wheel up → still 3 and no
        /// transition. Restarting on the same store → 3 (F-027 AC-15).</summary>
        [Test]
        public void P65_AC01_WheelUpZoomsInOverPoint15Seconds()
        {
            var store = new MemorySaveStore();
            GameApp app = Boot(store);
            ScenarioBuilder Scenario(ContentDb db) => Open(db);
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            app.AttachHost(GameHost.Attach(s, store));
            app.ProcessFrame(InputFrame.None, 0.5f);
            CameraRig cam = app.Services.Camera;
            Assert.AreEqual(2, cam.Zoom, "premise: automatic step 2");
            Vector2 focus = cam.FocusAt(cam.Position);
            int commands = AppRig.Commands(app);

            app.ProcessFrame(InputFrame.Wheel(1f, s.World.Hero.Pos), 0f);
            Assert.AreEqual(3, cam.Zoom, "the step is 3");
            Assert.AreEqual(1, cam.ZoomOffset);
            Assert.IsTrue(cam.ZoomTransitioning, "the transition runs");
            Assert.AreEqual(2f, cam.Scale, 1e-4f, "0 s: still drawn at 2");
            for (int i = 0; i < 5; i++) app.ProcessFrame(InputFrame.None, 0.015f);
            Assert.Greater(cam.Scale, 2f, "0.075 s: between 2 and 3");
            Assert.Less(cam.Scale, 3f, "0.075 s: between 2 and 3");
            Assert.AreEqual(2.75f, cam.Scale, 1e-3f, "OutQuad(0.5) = 0.75");
            Vector2 mid = cam.FocusAt(cam.Position);
            Assert.AreEqual(focus.x, mid.x, 0.05f, "the hero stays at the safe-area centre");
            Assert.AreEqual(focus.y, mid.y, 0.05f);
            for (int i = 0; i < 5; i++) app.ProcessFrame(InputFrame.None, 0.015f);
            Assert.IsFalse(cam.ZoomTransitioning, "0.15 s: done");
            Assert.AreEqual(3f, cam.Scale, 1e-6f, "an integer scale at the end");
            Assert.AreEqual(H / (2f * 16f * 3f), cam.Camera.orthographicSize, 1e-4f, "the camera draws at 3");

            app.ProcessFrame(InputFrame.Wheel(1f, s.World.Hero.Pos), 0f);
            Assert.AreEqual(3, cam.Zoom, "a second wheel up: still 3");
            Assert.AreEqual(1, cam.ZoomOffset);
            Assert.IsFalse(cam.ZoomTransitioning, "no transition");
            Assert.AreEqual(commands, AppRig.Commands(app), "zoom is no command");
            Assert.AreEqual(1, app.Services.Host.Profile.Settings.ZoomOffset, "saved in the profile settings");
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), new List<Command>());

            GameApp.Shutdown();
            GameApp again = Boot(store);
            again.ProcessFrame(InputFrame.None, 0.1f);
            Assert.AreEqual(1, again.Services.Camera.ZoomOffset, "F-027 AC-15: the offset survives a restart");
            Assert.AreEqual(3, again.Services.Camera.Zoom, "F-027 AC-15: step 3 after a restart");
        }

        /// <summary>F-027 AC-15: at 720 two wheel downs → step 1 (offset −1); a restart that boots at 640×360 (auto 1) applies the saved
        /// −1 (review 068 W-6) — step max(1, 1 − 1) = 1, and at 720 max(1, 2 − 1) = 1, not 2; at 360 the saved −1 stays, step 1;
        /// wheel up → offset 0, step 1; wheel down at offset 0 and 360 → ignored; back to 720 → step 2 + 0. The zoom keys and the
        /// keypad +/− step the same way.</summary>
        [Test]
        public void F027_AC15_OffsetsAndTheirLimits()
        {
            var store = new MemorySaveStore();
            GameApp app = Boot(store);
            GameSession s = AppRig.Attach(app, Open(AppRig.Db(app)));
            app.AttachHost(GameHost.Attach(s, store));
            app.ProcessFrame(InputFrame.None, 0.5f);
            CameraRig cam = app.Services.Camera;
            Pos hero = s.World.Hero.Pos;
            app.ProcessFrame(InputFrame.Wheel(-1f, hero), 0f);
            app.ProcessFrame(InputFrame.Wheel(-1f, hero), 0f);
            Assert.AreEqual(-1, cam.ZoomOffset, "two wheel downs → −1");
            Assert.AreEqual(1, cam.Zoom, "step 1");
            Assert.AreEqual(-1, app.Services.Host.Profile.Settings.ZoomOffset, "saved");
            AssertRulesUnchanged(s, Open(AppRig.Db(app)), new List<Command>());

            // review 068 W-6: restart on the same store with the window 640×360 from the first frame (automatic step 1)
            GameApp.Shutdown();
            app = AppRig.BootRaw(store);
            app.Services.Ui.ScreenSize = new Vector2Int(640, 360);
            AppRig.Settle(app);
            app.ProcessFrame(InputFrame.None, 0.1f);
            cam = app.Services.Camera;
            Assert.AreEqual(1, CameraRig.ZoomFor(360), "premise: 360 → automatic step 1");
            Assert.AreEqual(-1, app.Services.Host.Profile.Settings.ZoomOffset, "premise: the profile read back has −1");
            Assert.AreEqual(-1, cam.ZoomOffset, "the boot at 360 applied the saved −1");
            Assert.AreEqual(1, cam.Zoom, "360: max(1, 1 − 1) = 1");
            s = AppRig.Attach(app, Open(AppRig.Db(app)));
            app.AttachHost(GameHost.Attach(s, store));
            app.ProcessFrame(InputFrame.None, 0.2f);
            Assert.AreEqual(-1, cam.ZoomOffset, "the run keeps the saved −1");
            app.Services.Ui.ScreenSize = new Vector2Int(W, H);
            app.ProcessFrame(InputFrame.None, 0.2f);
            Assert.AreEqual(1, cam.Zoom, "720 after the 360 boot: max(1, 2 − 1) = 1 — the −1 is in effect");

            app.Services.Ui.ScreenSize = new Vector2Int(640, 360);
            app.ProcessFrame(InputFrame.None, 0.2f);
            Assert.AreEqual(1, cam.Zoom, "360: max(1, 1 − 1) = 1");
            Assert.AreEqual(-1, cam.ZoomOffset, "the saved −1 stays");
            app.ProcessFrame(InputFrame.Wheel(1f, hero), 0f);
            Assert.AreEqual(0, cam.ZoomOffset, "wheel up → 0");
            Assert.AreEqual(1, cam.Zoom, "step 1");
            Assert.IsFalse(cam.ZoomTransitioning, "the step did not change: nothing plays");
            app.ProcessFrame(InputFrame.Wheel(-1f, hero), 0f);
            Assert.AreEqual(0, cam.ZoomOffset, "offset 0 at 360: wheel down ignored");
            Assert.AreEqual(1, cam.Zoom);
            app.Services.Ui.ScreenSize = new Vector2Int(W, H);
            app.ProcessFrame(InputFrame.None, 0.2f);
            Assert.AreEqual(2, cam.Zoom, "720: 2 + 0");

            app.ProcessFrame(InputFrame.Key(GameKey.NumPlus), 0f);
            Assert.AreEqual(3, cam.Zoom, "keypad + zooms in");
            app.ProcessFrame(InputFrame.Key(GameKey.NumMinus), 0f);
            Assert.AreEqual(2, cam.Zoom, "keypad − zooms out");
            // review 068 W-3: the 확대 / 축소 actions' default keys (F-024: = and −)
            Assert.AreEqual(GameKey.Equals, app.Services.Keys.Get(KeyAction.ZoomIn, 0), "premise: 확대 = '='");
            Assert.AreEqual(GameKey.Minus, app.Services.Keys.Get(KeyAction.ZoomOut, 0), "premise: 축소 = '-'");
            app.ProcessFrame(InputFrame.Key(GameKey.Equals), 0f);
            Assert.AreEqual(3, cam.Zoom, "= zooms in");
            Assert.AreEqual(1, app.Services.Host.Profile.Settings.ZoomOffset, "and is saved");
            app.ProcessFrame(InputFrame.Key(GameKey.Minus), 0f);
            Assert.AreEqual(2, cam.Zoom, "- zooms out");
            Assert.AreEqual(0, app.Services.Host.Profile.Settings.ZoomOffset);
            Assert.AreEqual(0, AppRig.Commands(app), "zoom is no command");
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            AssertRulesUnchanged(s, Open(AppRig.Db(app)), new List<Command>());
        }

        // ------------------------------------------------------------------ P-65 AC-02, F-027 AC-16

        /// <summary>P-65 AC-02: at step 2 a 20-screen-pixel drag sends no command and the camera moved 20 screen pixels (the cursor grabs
        /// while dragging); 16 px (exactly half a cell) and 10 px are ordinary clicks (that cell's command).</summary>
        [TestCase(20f, false)]
        [TestCase(16f, true)]
        [TestCase(10f, true)]
        public void P65_AC02_HalfACellSeparatesAClickFromADrag(float px, bool click)
        {
            GameApp app = Boot();
            GameSession s = Start(app, Open);
            CameraRig cam = app.Services.Camera;
            var issued = new List<Command>();
            Assert.AreEqual(16f, InputRouter.DragThreshold(2), "half a cell at step 2 = 8 × 2");
            // a point in the left quarter of cell (10,4) — 3 cells east of the hero — so a 20 px move stays inside the cell
            Vector2 from = GuiOfCellPoint(cam, 10.25f, 4.5f);
            Assert.AreEqual(new Pos(10, 4), cam.CellAt(from), "premise: the press is over (10,4)");
            Assert.AreEqual(new Pos(10, 4), cam.CellAt(from + new Vector2(px, 0f)), "premise: the release is over (10,4)");
            Vector2 camBefore = cam.PixelPosition;
            int commands = AppRig.Commands(app);

            Step(app, Press(app, from), 0f, issued);
            Step(app, Hold(app, from + new Vector2(px, 0f)), 0.01f, issued);
            bool grabbing = app.Services.PixelCursor != null && app.Services.PixelCursor.Grabbing;
            Assert.AreEqual(!click, app.Services.Router.Dragging, "a drag-look only beyond half a cell");
            if (app.Services.PixelCursor != null) Assert.AreEqual(!click, grabbing, "cursor_grab while dragging");
            Step(app, Release(app, from + new Vector2(px, 0f)), 0.01f, issued);

            if (click)
            {
                Assert.AreEqual(commands + 1, AppRig.Commands(app), "an ordinary click");
                Assert.AreEqual(CommandKind.Travel, app.Services.Router.LastIssued.Kind, "that cell's command");
                Assert.AreEqual(new Pos(10, 4), app.Services.Router.LastIssued.Cell);
                Drive(app, issued);
            }
            else
            {
                Assert.AreEqual(commands, AppRig.Commands(app), "no command");
                Assert.AreEqual(GameTime.Zero, s.World.Now);
                float moved = (camBefore.x - cam.PixelPosition.x) * 16f * cam.Scale;
                Assert.AreEqual(px, moved, 0.5f, "the camera moved 20 screen pixels (the board follows the hand)");
                Assert.AreEqual(camBefore.y, cam.PixelPosition.y, 1e-4f);
                Assert.IsTrue(cam.Looking, "the camera stays where it was dragged");
                Assert.IsFalse(app.Services.Router.Dragging, "the release ended the drag");
                if (app.Services.PixelCursor != null) Assert.IsFalse(app.Services.PixelCursor.Grabbing, "the grab cursor ends");
            }
            AssertRulesUnchanged(s, Open(AppRig.Db(app)), issued);
        }

        /// <summary>F-027 AC-16: a 2-cell drag (over several frames) moves the camera centre 2 cells with 0 commands and the same time;
        /// then Space sends Wait and the camera goes back to the hero. A 3-pixel move is the click on that cell.</summary>
        [Test]
        public void F027_AC16_DragTwoCellsThenSpaceReturns()
        {
            GameApp app = Boot();
            GameSession s = Start(app, Open);
            CameraRig cam = app.Services.Camera;
            var issued = new List<Command>();
            Vector2 from = GuiOfCellPoint(cam, 9.5f, 6.5f);
            Vector2 before = cam.Position;
            float cell = 16f * cam.Scale;

            Step(app, Press(app, from), 0f, issued);
            for (int i = 1; i <= 8; i++) Step(app, Hold(app, from + new Vector2(-cell * 2f * i / 8f, 0f)), 0.01f, issued);
            Step(app, Release(app, from + new Vector2(-cell * 2f, 0f)), 0.01f, issued);
            Assert.AreEqual(2f, cam.Position.x - before.x, 1e-3f, "the camera centre moved 2 cells");
            Assert.AreEqual(before.y, cam.Position.y, 1e-3f);
            Assert.AreEqual(0, issued.Count, "no Core command");
            Assert.AreEqual(GameTime.Zero, s.World.Now, "the same time");
            Assert.IsTrue(cam.Looking);

            Step(app, InputFrame.Key(GameKey.Space), 0f, issued);
            Assert.AreEqual(1, issued.Count);
            Assert.AreEqual(CommandKind.Wait, issued[0].Kind, "Space → Wait");
            Assert.IsFalse(cam.Looking, "back to the hero");
            Vector2 heroCentre = cam.CentreFor(app.Services.Board.FocusPoint());
            Assert.AreEqual(heroCentre.x, cam.Target.x, 1e-3f, "the target is the hero again");
            Assert.AreEqual(CameraRig.ReturnK, cam.CurrentK, 1e-4f, "the P-65 return speed");
            Drive(app, issued);
            for (int i = 0; i < 40; i++) Step(app, InputFrame.None, 0.05f, issued);
            Assert.AreEqual(cam.Target.x, cam.Position.x, 1e-3f, "arrived");

            // a 3-pixel move is a click on that cell
            Vector2 at = GuiOfCellPoint(cam, 10.5f, 4.5f);
            int n = issued.Count;
            DragBy(app, at, new Vector2(3f, 0f), issued);
            Assert.AreEqual(n + 1, issued.Count, "a click");
            Assert.AreEqual(CommandKind.Travel, issued[n].Kind);
            Assert.AreEqual(new Pos(10, 4), issued[n].Cell);
            Drive(app, issued);
            AssertRulesUnchanged(s, Open(AppRig.Db(app)), issued);
        }

        // ------------------------------------------------------------------ review 068 R-1: zoom frames and hold-walk

        private static InputFrame Keys(KeySet pressed, KeySet held, KeySet released, float wheel = 0f, Vector2 mouse = default, Pos? hover = null) =>
            new InputFrame(pressed, held, released, mouse, hover, false, false, false, null, null, false, wheel, !pressed.IsEmpty);

        /// <summary>Review 068 R-1 (F-027 hold-to-walk "떼면 멈춘다", zoom is presentation only): walking east with D held, D goes up on a
        /// frame that also carries a wheel delta, and the wheel keeps scrolling for 1 s (a smooth-scroll mouse) → no Move after the
        /// release; the hero stays where the last accepted Move put it. The rules are those of the commands sent.</summary>
        [Test]
        public void R1_AReleaseWithAWheelDeltaStopsHoldWalk()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(30, 3);
                b.Hero("sparknut", 1, 1, 2);
                return b;
            }
            GameSession s = Start(app, Scenario);
            app.Services.Router.HoldToWalk = true;
            var issued = new List<Command>();
            KeySet d = KeySet.Empty.Union(InputFrame.Key(GameKey.D).Pressed);
            Step(app, Keys(d, d, KeySet.Empty), 0.01f, issued);
            for (int i = 0; i < 600 && s.World.Hero.Pos.X < 5; i++) Step(app, Keys(KeySet.Empty, d, KeySet.Empty), 0.01f, issued);
            Assert.GreaterOrEqual(s.World.Hero.Pos.X, 5, "premise: hold-walking east");
            Assert.IsTrue(app.Services.Router.Walker.Repeating, "premise: repeating");
            int commands = AppRig.Commands(app);
            Pos at = s.World.Hero.Pos;
            Vector2 mouse = GuiOfCellPoint(app.Services.Camera, 10.5f, 2.5f);

            Step(app, Keys(KeySet.Empty, KeySet.Empty, d, 1f, mouse, new Pos(10, 2)), 0.01f, issued);
            Assert.AreEqual(3, app.Services.Camera.Zoom, "premise: the wheel zoomed on that frame");
            for (int i = 0; i < 100; i++) Step(app, Keys(KeySet.Empty, KeySet.Empty, KeySet.Empty, 1f, mouse, new Pos(10, 2)), 0.01f, issued);
            for (int i = 0; i < 100; i++) Step(app, InputFrame.None, 0.02f, issued);

            Assert.AreEqual(commands, AppRig.Commands(app), "no Move after the release");
            Assert.AreEqual(at, s.World.Hero.Pos, "the hero stopped");
            Assert.IsFalse(app.Services.Router.Walker.Repeating, "hold-walk ended");
            Assert.AreEqual(AppRig.Commands(app), issued.Count, "premise: every command recorded");
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), issued);
        }

        /// <summary>Review 068 R-1: a zoom key (=) pressed while hold-walking does not stop the walk (only the release does).</summary>
        [Test]
        public void R1_AZoomKeyDoesNotStopHoldWalk()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(30, 3);
                b.Hero("sparknut", 1, 1, 2);
                return b;
            }
            GameSession s = Start(app, Scenario);
            app.Services.Router.HoldToWalk = true;
            var issued = new List<Command>();
            KeySet d = KeySet.Empty.Union(InputFrame.Key(GameKey.D).Pressed);
            KeySet eq = KeySet.Empty.Union(InputFrame.Key(GameKey.Equals).Pressed);
            Step(app, Keys(d, d, KeySet.Empty), 0.01f, issued);
            for (int i = 0; i < 600 && s.World.Hero.Pos.X < 4; i++) Step(app, Keys(KeySet.Empty, d, KeySet.Empty), 0.01f, issued);
            Assert.IsTrue(app.Services.Router.Walker.Repeating, "premise: repeating");
            Step(app, Keys(eq, d.Union(eq), KeySet.Empty), 0.01f, issued);
            Assert.AreEqual(3, app.Services.Camera.Zoom, "= zoomed in");
            Step(app, Keys(KeySet.Empty, d, eq), 0.01f, issued);
            Assert.IsTrue(app.Services.Router.Walker.Repeating, "the walk goes on");
            int x = s.World.Hero.Pos.X;
            for (int i = 0; i < 600 && s.World.Hero.Pos.X < x + 2; i++) Step(app, Keys(KeySet.Empty, d, KeySet.Empty), 0.01f, issued);
            Assert.GreaterOrEqual(s.World.Hero.Pos.X, x + 2, "still walking east");
            Step(app, Keys(KeySet.Empty, KeySet.Empty, d), 0.01f, issued);
            Drive(app, issued);
            Assert.AreEqual(AppRig.Commands(app), issued.Count, "premise: every command recorded");
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), issued);
        }

        // ------------------------------------------------------------------ review 068 R-5: the drag-look clamp

        /// <summary>Review 068 R-5 (P-65 "카메라 중심은 지도 사각형 + 바깥 4칸 안"): on a small room, a drag far past each edge stops the
        /// camera centre at x = −4 / W + 4 and y = 4 / −H − 4 (world units; y is −row); dragging further does not move it, dragging back
        /// does. No command, no time.</summary>
        [Test]
        public void R5_TheDragLookStopsFourCellsOutsideTheMap()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(5, 3);
                b.Hero("sparknut", 1, 2, 2);
                return b;
            }
            GameSession s = Start(app, Scenario);
            CameraRig cam = app.Services.Camera;
            var issued = new List<Command>();
            int mw = s.World.Floor.Grid.Width, mh = s.World.Floor.Grid.Height;
            float m = CameraRig.DragMarginCells;
            Assert.AreEqual(4f, m, "P-65: 4 cells");
            float unit = 16f * cam.Scale;

            // mouse left → camera right (x max); mouse right → x min; mouse down → camera up (y max); mouse up → y min
            DragPast(app, cam, new Vector2(-200f, 0f), issued, () => cam.Position.x, mw + m, unit);
            DragPast(app, cam, new Vector2(200f, 0f), issued, () => cam.Position.x, -m, unit);
            DragPast(app, cam, new Vector2(0f, 200f), issued, () => cam.Position.y, m, unit);
            DragPast(app, cam, new Vector2(0f, -200f), issued, () => cam.Position.y, -mh - m, unit);

            Assert.AreEqual(0, issued.Count, "no command");
            Assert.AreEqual(0, AppRig.Commands(app));
            Assert.AreEqual(GameTime.Zero, s.World.Now);
            AssertRulesUnchanged(s, Scenario(AppRig.Db(app)), issued);
        }

        /// <summary>One drag from the hero's cell: 40 frames of <paramref name="step"/> → the coordinate sits at <paramref name="limit"/>;
        /// one more step → unchanged; 64 px back → it moved back by 64 px; release.</summary>
        private static void DragPast(GameApp app, CameraRig cam, Vector2 step, List<Command> issued, System.Func<float> coord, float limit, float unit)
        {
            Pos hero = app.Services.Board.World.Hero.Pos;
            Vector2 at = GuiOfCellPoint(cam, hero.X + 0.5f, hero.Y + 0.5f);
            Assert.AreEqual(hero, cam.CellAt(at), "premise: the press is over the hero's cell");
            Step(app, Press(app, at), 0f, issued);
            for (int i = 1; i <= 40; i++) Step(app, Hold(app, at + step * i), 0.01f, issued);
            Assert.IsTrue(app.Services.Router.Dragging, "premise: a drag-look");
            Assert.AreEqual(limit, coord(), 1e-3f, "stopped at the limit (step " + step + ")");
            Step(app, Hold(app, at + step * 41), 0.01f, issued);
            Assert.AreEqual(limit, coord(), 1e-3f, "dragging further does not move it");
            Vector2 back = at + step * 41 - step.normalized * 64f;
            Step(app, Hold(app, back), 0.01f, issued);
            float sign = Mathf.Sign(limit - coord());
            Assert.AreEqual(2f, Mathf.Abs(limit - coord()), 1e-3f, "64 px back moves it back 2 cells at zoom 2");
            Assert.AreEqual(64f / unit, Mathf.Abs(limit - coord()), 1e-3f);
            Assert.AreNotEqual(0f, sign);
            Step(app, Release(app, back), 0.01f, issued);
        }

        // ------------------------------------------------------------------ review 068 R-6 / W-5 / W-1: UI and blocking gates

        private static Vector2 CentreOf(GameApp app, string name)
        {
            UiItem it = app.Services.Ui.Find(name);
            Assert.IsNotNull(it, "premise: " + name + " is shown");
            return it.Rect.center;
        }

        /// <summary>Review 068 R-6 (F-024 "휠(보드 위)", F-027 8 "로그 창 위 휠(로그)"): a wheel over the HUD log or the party panel (no hover
        /// cell, a UI hit) does not zoom and saves nothing; the same wheel over a board cell zooms.</summary>
        [Test]
        public void R6_TheWheelOverTheHudDoesNotZoom()
        {
            GameApp app = Boot();
            GameSession s = Start(app, Open);
            CameraRig cam = app.Services.Camera;
            var issued = new List<Command>();
            foreach (string name in new[] { UiNames.HudLog, UiNames.HudParty })
            {
                Vector2 p = CentreOf(app, name);
                Assert.IsTrue(app.Services.Ui.HitTest(p), "premise: " + name + " takes the mouse");
                Step(app, Keys(KeySet.Empty, KeySet.Empty, KeySet.Empty, 1f, p, null), 0f, issued);
                Assert.AreEqual(2, cam.Zoom, "no zoom over " + name);
                Assert.AreEqual(0, cam.ZoomOffset);
                Assert.IsFalse(cam.ZoomTransitioning);
                Assert.AreEqual(0, app.Services.Host.Profile.Settings.ZoomOffset, "nothing saved");
            }
            Vector2 board = GuiOfCellPoint(cam, 9.5f, 4.5f);
            Step(app, Keys(KeySet.Empty, KeySet.Empty, KeySet.Empty, 1f, board, HoverAt(app, board)), 0f, issued);
            Assert.AreEqual(3, cam.Zoom, "the same wheel over the board zooms");
            Assert.AreEqual(0, issued.Count);
            AssertRulesUnchanged(s, Open(AppRig.Db(app)), issued);
        }

        /// <summary>Review 068 W-5 (a): a left press over the HUD log (a UI hit, no cell) arms no drag — moving 40 px moves no camera and
        /// the release sends nothing.</summary>
        [Test]
        public void W5_APressOverTheHudArmsNoDrag()
        {
            GameApp app = Boot();
            GameSession s = Start(app, Open);
            CameraRig cam = app.Services.Camera;
            var issued = new List<Command>();
            Vector2 p = CentreOf(app, UiNames.HudLog);
            Assert.IsTrue(app.Services.Ui.HitTest(p), "premise: the log takes the mouse");
            Vector2 before = cam.PixelPosition;
            var press = new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, p, null, true, true, false, null, null, false, 0f, true);
            Step(app, press, 0f, issued);
            var hold = new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, p + new Vector2(40f, 0f), null, false, true, false, null, null, false, 0f, false);
            Step(app, hold, 0.01f, issued);
            Assert.IsFalse(app.Services.Router.Dragging, "no drag-look");
            Assert.AreEqual(before, cam.PixelPosition, "the camera did not move");
            var up = new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, p + new Vector2(40f, 0f), null, false, false, true, null, null, false, 0f, false);
            Step(app, up, 0.01f, issued);
            Assert.IsFalse(cam.Looking);
            Assert.AreEqual(0, issued.Count);
            AssertRulesUnchanged(s, Open(AppRig.Db(app)), issued);
        }

        /// <summary>Review 068 W-5 (b): a modal window opened mid-drag (I while the button is held) ends the drag-look — the camera stops
        /// following the hand — and the drag's release is no outside click: the bag stays open.</summary>
        [Test]
        public void W5_AModalOpenedMidDragEndsIt()
        {
            GameApp app = Boot();
            GameSession s = Start(app, Open);
            CameraRig cam = app.Services.Camera;
            var issued = new List<Command>();
            Vector2 from = GuiOfCellPoint(cam, 9.5f, 4.5f);
            Step(app, Press(app, from), 0f, issued);
            Step(app, Hold(app, from + new Vector2(40f, 0f)), 0.01f, issued);
            Assert.IsTrue(app.Services.Router.Dragging, "premise: dragging");
            KeySet i = KeySet.Empty.Union(InputFrame.Key(GameKey.I).Pressed);
            Step(app, new InputFrame(i, i, KeySet.Empty, from + new Vector2(40f, 0f), null, false, true, false, null, null, false, 0f, true), 0.01f, issued);
            IWindow bag = app.Services.Windows.Get(WindowId.Bag);
            Assert.IsTrue(bag.IsOpen, "premise: I opened the bag mid-drag");
            Vector2 at = cam.PixelPosition;
            Vector2 far = new Vector2(W - 6f, H - 6f);
            Step(app, new InputFrame(KeySet.Empty, KeySet.Empty, i, far, null, false, true, false, null, null, false, 0f, false), 0.01f, issued);
            Assert.IsFalse(app.Services.Router.Dragging, "the modal ended the drag-look");
            Assert.AreEqual(at, cam.PixelPosition, "the camera no longer follows the hand");
            Step(app, new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, far, null, false, false, true, null, null, false, 0f, false), 0.01f, issued);
            Assert.IsTrue(bag.IsOpen, "the drag's release is no outside click");
            Assert.AreEqual(0, issued.Count);
            AssertRulesUnchanged(s, Open(AppRig.Db(app)), issued);
        }

        /// <summary>Review 068 W-1 (IC-21d 3a/3b): a drag-look held into a blocked frame (fader alpha ≥ 0.5) ends — the camera does not move
        /// under the block — and its release after the block is no click.</summary>
        [Test]
        public void W1_ABlockEndsTheDragLook()
        {
            GameApp app = Boot();
            GameSession s = Start(app, Open);
            CameraRig cam = app.Services.Camera;
            var issued = new List<Command>();
            Vector2 from = GuiOfCellPoint(cam, 9.25f, 4.5f);
            Step(app, Press(app, from), 0f, issued);
            Step(app, Hold(app, from + new Vector2(40f, 0f)), 0.01f, issued);
            Assert.IsTrue(app.Services.Router.Dragging, "premise: dragging");
            Vector2 at = cam.PixelPosition;
            app.Services.Fader.SetBlack();
            Assert.IsTrue(app.Services.Router.UiBlocked, "premise: blocked");
            Step(app, Hold(app, from + new Vector2(120f, 0f)), 0.01f, issued);
            Assert.IsFalse(app.Services.Router.Dragging, "the block ended the drag-look");
            Assert.AreEqual(at, cam.PixelPosition, "no camera move under the block");
            app.Services.Fader.Clear();
            Step(app, Hold(app, from + new Vector2(160f, 0f)), 0.01f, issued);
            Assert.AreEqual(at, cam.PixelPosition, "it does not resume after the block");
            Step(app, Release(app, from + new Vector2(160f, 0f)), 0.01f, issued);
            Assert.AreEqual(0, issued.Count, "its release is no click");
            AssertRulesUnchanged(s, Open(AppRig.Db(app)), issued);
        }

        // ------------------------------------------------------------------ P-65 AC-03 / AC-04

        /// <summary>P-65 AC-03: at step 3 and after a drag-look, the cell under a GUI point matches what the Unity camera draws there, and a
        /// click on a cell sends the command to that cell (Travel); also right after a zoom step, mid-transition.</summary>
        [Test]
        public void P65_AC03_ClicksMapToTheDrawnCellAfterZoomAndDrag()
        {
            GameApp app = Boot();
            GameSession s = Start(app, Open);
            CameraRig cam = app.Services.Camera;
            var issued = new List<Command>();
            Step(app, InputFrame.Wheel(1f, s.World.Hero.Pos), 0f, issued);
            for (int i = 0; i < 20; i++) Step(app, InputFrame.None, 0.02f, issued);
            Assert.AreEqual(3, cam.Zoom, "premise: step 3");
            Assert.AreEqual(3f, cam.Scale, 1e-6f);

            DragBy(app, GuiOfCellPoint(cam, 9.5f, 4.5f), new Vector2(-70f, -40f), issued);
            Assert.IsTrue(cam.Looking, "premise: drag-look state");
            Assert.AreEqual(0, issued.Count, "premise: the drag sent nothing");

            var target = new Pos(12, 6);
            Vector2 gui = GuiOfCamera(cam.Camera, new Vector2(12.5f, -6.5f));
            Assert.AreEqual(target, cam.CellAt(gui), "the rig maps the point the camera draws (12.5, −6.5) at back to (12,6)");
            Step(app, Press(app, gui), 0f, issued);
            Step(app, Release(app, gui), 0f, issued);
            Assert.AreEqual(1, issued.Count, "one command");
            Assert.AreEqual(CommandKind.Travel, issued[0].Kind);
            Assert.AreEqual(target, issued[0].Cell, "to the clicked cell");
            Drive(app, issued);
            Assert.AreEqual(target, s.World.Hero.Pos, "the hero walked to the clicked cell");

            // mid-transition (zoom out 3 → 2, 0.06 s in): the click still maps to the drawn cell
            Step(app, InputFrame.Wheel(-1f, s.World.Hero.Pos), 0f, issued);
            Step(app, InputFrame.None, 0.06f, issued);
            Assert.IsTrue(cam.ZoomTransitioning, "premise: mid-transition");
            var second = new Pos(9, 2);
            Vector2 gui2 = GuiOfCamera(cam.Camera, new Vector2(9.5f, -2.5f));
            Assert.AreEqual(second, cam.CellAt(gui2), "mid-transition mapping");
            Step(app, Press(app, gui2), 0f, issued);
            Step(app, Release(app, gui2), 0f, issued);
            Assert.AreEqual(2, issued.Count);
            Assert.AreEqual(second, issued[1].Cell, "to the clicked cell");
            Drive(app, issued);
            AssertRulesUnchanged(s, Open(AppRig.Db(app)), issued);
        }

        /// <summary>P-65 AC-04: after a drag-look, Wait → 0.10 s later the camera has covered 45–46% of the way back (1 − e^(−0.6) = 0.451)
        /// and within 1.0 s at least 99%.</summary>
        [Test]
        public void P65_AC04_TheReturnAfterADragLook()
        {
            GameApp app = Boot();
            GameSession s = Start(app, Open);
            CameraRig cam = app.Services.Camera;
            var issued = new List<Command>();
            Vector2 from = GuiOfCellPoint(cam, 9.5f, 4.5f);
            Step(app, Press(app, from), 0f, issued);
            for (int i = 1; i <= 4; i++) Step(app, Hold(app, from + new Vector2(-40f * i, -20f * i)), 0.01f, issued);
            Step(app, Release(app, from + new Vector2(-160f, -80f)), 0.01f, issued);
            Assert.IsTrue(cam.Looking, "premise: looking away");

            Step(app, InputFrame.Key(GameKey.Space), 0f, issued);
            Assert.AreEqual(CommandKind.Wait, issued[issued.Count - 1].Kind, "premise: Wait");
            float d0 = (cam.Target - cam.Position).magnitude;
            Assert.Greater(d0, 2f, "premise: the way back is several cells");
            for (int i = 0; i < 10; i++) Step(app, InputFrame.None, 0.01f, issued);
            float back = 1f - (cam.Target - cam.Position).magnitude / d0;
            Assert.GreaterOrEqual(back, 0.45f, "0.10 s: 45–46% of the way back");
            Assert.LessOrEqual(back, 0.46f, "0.10 s: 45–46% of the way back");
            for (int i = 0; i < 90; i++) Step(app, InputFrame.None, 0.01f, issued);
            float later = 1f - (cam.Target - cam.Position).magnitude / d0;
            Assert.GreaterOrEqual(later, 0.99f, "within 1.0 s: at least 99%");
            Drive(app, issued);
            AssertRulesUnchanged(s, Open(AppRig.Db(app)), issued);
        }

        // ------------------------------------------------------------------ P-57 AC-02, zoom step 3 (review 057 N-3)

        /// <summary>F-028 AC-21 base with B at (1,8): Room*(9,9), hero sparknut (1,1), A (4,1), B (1,8), both asleep, Next 100.</summary>
        private static ScenarioBuilder Ac21B18(ContentDb db, out PutSpec a, out PutSpec b)
        {
            var sb = new ScenarioBuilder(db);
            sb.RoomKnown(9, 9);
            sb.Hero("sparknut", 1, 1, 1);
            a = sb.Put("clodpup", 1, Side.Wild, 4, 1).Ai(WildAiState.Sleeping).Next(100);
            b = sb.Put("clodpup", 1, Side.Wild, 1, 8).Ai(WildAiState.Sleeping).Next(100);
            return sb;
        }

        /// <summary>P-57 AC-02 (the zoom-step-3 half, review 057 N-3): 1280×720 with Settings.ZoomOffset +1 (step 3), B at (1,8) (distance
        /// 7, visible) — its cell's bottom edge is 180 up below the safe-area centre, outside → a danger-tag click makes B the attack
        /// target and the camera target B's picture; Space (Wait) → the target is the hero again.</summary>
        [Test]
        public void P57_AC02_ZoomStep3_TheDangerTagLooksAtAnOutsideTarget()
        {
            GameApp app = Boot();
            GameSession s = AppRig.Attach(app, Ac21B18(AppRig.Db(app), out PutSpec a, out PutSpec b));
            CameraRig cam = app.Services.Camera;
            var issued = new List<Command>();
            Step(app, InputFrame.None, 0.5f, issued);
            Step(app, InputFrame.Wheel(1f, s.World.Hero.Pos), 0f, issued);
            Step(app, InputFrame.None, 0.5f, issued);
            Assert.AreEqual(3, cam.Zoom, "premise: step 3 (auto 2 + offset 1)");
            Assert.AreEqual(1, app.Services.Host.Profile.Settings.ZoomOffset, "premise: Settings.ZoomOffset +1");
            Assert.AreEqual(a.Id, app.Services.Router.Target.Id, "premise: the attack target is A");
            Assert.IsTrue(s.World.IsPartyVisible(new Pos(1, 8)), "premise: B (1,8) visible");
            Assert.IsFalse(cam.CellInSafeArea(new Pos(1, 8)), "premise: B's cell is outside the safe area at step 3");
            Assert.IsFalse(cam.Looking);

            Assert.IsTrue(app.Services.Ui.Click(UiNames.HudTagDanger), "the danger tag takes the click");
            Assert.AreEqual(b.Id, app.Services.Router.Target.Id, "on that frame: the attack target is B");
            Assert.IsTrue(cam.Looking, "the camera looks at B");
            Vector2 bPic = app.Services.Board.SpriteCenter(b.Id);
            Assert.AreEqual(cam.CentreFor(bPic).x, cam.Target.x, 1e-4f, "camera target = B's picture");
            Assert.AreEqual(cam.CentreFor(bPic).y, cam.Target.y, 1e-4f);
            Assert.AreEqual(0, issued.Count, "no command");

            Step(app, InputFrame.Key(GameKey.Space), 0f, issued);
            Assert.AreEqual(CommandKind.Wait, issued[0].Kind, "Space → Wait");
            Assert.IsFalse(cam.Looking, "back to the hero");
            Vector2 heroPic = app.Services.Board.SpriteCenter(s.World.Hero.Id);
            Assert.AreEqual(cam.CentreFor(heroPic).x, cam.Target.x, 1e-4f, "the target is the hero again");
            Assert.AreEqual(cam.CentreFor(heroPic).y, cam.Target.y, 1e-4f);
            Drive(app, issued);
            AssertRulesUnchanged(s, Ac21B18(AppRig.Db(app), out _, out _), issued);
        }
    }
}
