using NUnit.Framework;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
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
    /// The board camera (P-07, IC-21g — SPIRITDEPTHS-058 rewrite of the SPIRITDEPTHS-028 tests): an exponential follow (k 18, 6 after
    /// a teleport) of the hero's <b>sprite</b> centre that keeps it at the centre of the P-60 board safe area
    /// (<see cref="UiZoom.BoardSafeArea"/>), no edge clamp, pixel-rounded positions. T028 is rewritten as "hero cell centre = safe-area
    /// centre (P-07 AC-02)" and "the boss bar does not move the target (P-60 AC-05)"; P-60 allows the log and party panels to overlap
    /// the safe area, so the old "hero never under a HUD panel" assertion is gone (067 asserts the HUD layout, P-60 AC-01). Screen
    /// rectangles are computed from the camera transform and orthographic size (the real resolution cannot change in batch mode).
    /// </summary>
    public class CameraRigTests
    {
        private GameObject _go;

        [TearDown]
        public void TearDown()
        {
            if (_go != null) UnityEngine.Object.Destroy(_go);
            _go = null;
            GameApp.Shutdown();
        }

        private CameraRig NewRig(int w = 1280, int h = 720)
        {
            _go = new GameObject("CameraRigTests camera");
            var rig = new CameraRig(_go.AddComponent<Camera>());
            rig.SetScreen(w, h);
            return rig;
        }

        /// <summary>The GUI point (top-left origin) where a world point is drawn for the camera's pose at a w×h screen.</summary>
        private static Vector2 GuiOf(Camera cam, Vector2 world, int w, int h)
        {
            float unit = h / (2f * cam.orthographicSize);
            Vector3 c = cam.transform.position;
            return new Vector2((world.x - c.x) * unit + w / 2f, (c.y - world.y) * unit + h / 2f);
        }

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1280, 800)]
        [TestCase(1024, 768)]
        public void T028_SafeAreaIsTheP60RectangleInsideTheScreen(int w, int h)
        {
            Rect safe = UiZoom.BoardSafeArea(w, h);
            Assert.AreEqual(safe, UiLayout.BoardSafeArea(w, h), "UiLayout.BoardSafeArea is UiZoom's now (IC-21a)");
            Assert.IsTrue(safe.xMin >= 0f && safe.yMin >= 0f && safe.xMax <= w && safe.yMax <= h, safe + " at " + w + "x" + h);
            int u = UiZoom.U(w, h);
            Vector2Int v = UiZoom.Virtual(w, h);
            Assert.AreEqual(new Rect(0, 28 * u, (v.x - 34) * u, (v.y - 60) * u), safe, "(0, 28, W − 34, H − 60) up");
            CameraRig rig = NewRig(w, h);
            Assert.AreEqual(safe, rig.SafeArea);
            Assert.AreEqual(CameraRig.ZoomFor(h), rig.Zoom);
            Assert.AreEqual(h / (2f * BoardView.CellPixels * rig.Zoom), rig.Camera.orthographicSize, 1e-4f, "integer zoom unchanged");
        }

        [Test]
        public void P07_AC02_SafeAreaCentreAt1280x720IsVirtual303_178()
        {
            Rect safe = UiZoom.BoardSafeArea(1280, 720);
            Assert.AreEqual(303f * 2f, safe.center.x, 1e-3f);
            Assert.AreEqual(178f * 2f, safe.center.y, 1e-3f);
        }

        /// <summary>P-07 AC-02 / T028 rewrite: after the follow settled the hero cell's centre is the safe-area centre (within one
        /// screen cell) wherever it stands — map edges and corners included (no clamp), at the five sizes.</summary>
        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1280, 800)]
        [TestCase(1024, 768)]
        public void P07_AC02_HeroCellCentreIsTheSafeAreaCentreEvenAtTheMapEdge(int w, int h)
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(w, h);
            int[][] cells = { new[] { 1, 14 }, new[] { 1, 1 }, new[] { 38, 28 }, new[] { 38, 1 }, new[] { 1, 28 }, new[] { 20, 14 } };
            foreach (int[] c in cells)
            {
                var b = new ScenarioBuilder(AppRig.Db(app));
                b.RoomKnown(38, 28);
                b.Hero("sparknut", 1, c[0], c[1]);
                GameSession s = AppRig.Attach(app, b);
                for (int i = 0; i < 60; i++) app.ProcessFrame(InputFrame.None, 1f / 60f);
                Rect safe = UiZoom.BoardSafeArea(w, h);
                Vector2 at = GuiOf(app.CameraRig.Camera, BoardView.CellCenter(s.World.Hero.Pos), w, h);
                float cell = BoardView.CellPixels * app.CameraRig.Zoom;
                Assert.AreEqual(safe.center.x, at.x, cell, "x of hero (" + c[0] + "," + c[1] + ") at " + w + "x" + h);
                Assert.AreEqual(safe.center.y, at.y, cell, "y of hero (" + c[0] + "," + c[1] + ") at " + w + "x" + h);
                Assert.AreEqual(app.CameraRig.Target, app.CameraRig.Position, "settled");
            }
        }

        /// <summary>P-60 AC-05 / T028 rewrite: an awake boss shows the boss bar; the camera target and the safe area do not change.</summary>
        [Test]
        public void P60_AC05_TheBossBarDoesNotMoveTheTarget()
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(1280, 720);
            Vector2 Target(WildAiState ai)
            {
                var b = new ScenarioBuilder(AppRig.Db(app));
                b.RoomKnown(11, 7).Floor(5);
                b.Hero("hearthtail", 8, 5, 4);
                b.Put("moundmother", 1, Side.Wild, 5, 2).Hp(91).Ai(ai).Next(100);
                AppRig.Attach(app, b);
                app.ProcessFrame(InputFrame.None, 0.5f);
                return app.CameraRig.Target;
            }
            Vector2 asleep = Target(WildAiState.Sleeping);
            Assert.IsNull(app.Services.Ui.Find(BossBarLayer.Name), "no bar while the boss sleeps");
            Rect safe = app.CameraRig.SafeArea;
            Vector2 awake = Target(WildAiState.Hunting);
            if (app.Services.Windows.IsRegistered(WindowId.Cursor)) Assert.IsNotNull(app.Services.Ui.Find(BossBarLayer.Name), "the boss bar is shown");
            Assert.AreEqual(asleep, awake, "same target");
            Assert.AreEqual(safe, app.CameraRig.SafeArea, "same safe area");
        }

        /// <summary>P-07 AC-01: a one-cell target jump east → ≥ 80 % after 0.10 s (k 18: 83.5 %), ≥ 99 % after 0.30 s, never past it.</summary>
        [Test]
        public void P07_AC01_ExponentialFollowWithoutOvershoot()
        {
            CameraRig rig = NewRig();
            var from = new Vector2(10.5f, -10.5f);
            rig.Follow(from);   // the first target snaps
            Assert.AreEqual(rig.Target, rig.Position);
            Vector2 start = rig.Position;
            rig.Follow(from + new Vector2(1f, 0f));
            float distance = rig.Target.x - start.x;
            Assert.AreEqual(1f, distance, 1e-4f);
            float t = 0f;
            float at10 = -1f, at30 = -1f;
            for (int i = 1; i <= 18; i++)
            {
                rig.Tick(1f / 60f);
                t += 1f / 60f;
                float done = (rig.Position.x - start.x) / distance;
                Assert.LessOrEqual(done, 1f + 1e-5f, "never past the target (frame " + i + ")");
                if (i == 6) at10 = done;
                if (i == 18) at30 = done;
            }
            Assert.GreaterOrEqual(at10, 0.80f, "0.10 s: " + at10);
            Assert.GreaterOrEqual(at30, 0.99f, "0.30 s: " + at30);
        }

        /// <summary>P-07 AC-03: the written camera position is a whole number of screen pixels on every frame.</summary>
        [Test]
        public void P07_AC03_CameraPositionIsWholeScreenPixels()
        {
            CameraRig rig = NewRig(1280, 720);
            rig.Follow(new Vector2(3.5f, -3.5f));
            float unit = BoardView.CellPixels * rig.Zoom;
            rig.Follow(new Vector2(4.3f, -2.9f));
            for (int i = 0; i < 40; i++)
            {
                rig.Tick(1f / 60f);
                Vector3 p = rig.Camera.transform.position;
                Assert.AreEqual(Mathf.Round(p.x * unit), p.x * unit, 1e-3f, "x pixels, frame " + i);
                Assert.AreEqual(Mathf.Round(p.y * unit), p.y * unit, 1e-3f, "y pixels, frame " + i);
            }
        }

        /// <summary>P-07 AC-04: a 10-cell jump (teleport) uses k 6 → 45–50 % after 0.10 s.</summary>
        [Test]
        public void P07_AC04_TeleportFollowsSlower()
        {
            CameraRig rig = NewRig();
            rig.Follow(new Vector2(5.5f, -5.5f));
            Vector2 start = rig.Position;
            rig.Follow(new Vector2(15.5f, -5.5f));
            Assert.AreEqual(CameraRig.TeleportK, rig.CurrentK, 1e-6f);
            for (int i = 0; i < 6; i++) rig.Tick(1f / 60f);
            float done = (rig.Position.x - start.x) / 10f;
            Assert.GreaterOrEqual(done, 0.45f, done.ToString());
            Assert.LessOrEqual(done, 0.50f, done.ToString());
        }

        /// <summary>P-07 AC-05: the target follows the hero's sprite — 0.05 s into the move clip its x is the start cell centre + 0.5.</summary>
        [Test]
        public void P07_AC05_TargetIsTheMovingSprite()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(9, 3);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = AppRig.Attach(app, b);
            float startX = BoardView.CellCenter(new Pos(2, 2)).x;
            float y = BoardView.CellCenter(new Pos(2, 2)).y;
            app.ProcessFrame(InputFrame.Key(GameKey.D), 0f);
            app.ProcessFrame(InputFrame.None, 0.05f);
            Assert.IsTrue(app.IsPlaying);
            Vector2 sprite = app.Services.Board.SpriteCenter(s.World.Hero.Id);
            Assert.AreEqual(startX + 0.5f, sprite.x, 1e-3f, "sprite half way");
            Vector2 expected = app.CameraRig.CentreFor(new Vector2(startX + 0.5f, y));
            Assert.AreEqual(expected.x, app.CameraRig.Target.x, 1e-3f, "target x = start centre + 0.5 cell");
        }

        [Test]
        public void T028_NoCameraOrNoScreenDoesNothing()
        {
            var none = new CameraRig(null);
            Assert.DoesNotThrow(() =>
            {
                none.SetScreen(1280, 720);
                none.Follow(Vector2.zero);
                none.Tick(0.1f);
            });
            CameraRig rig = NewRig(1280, 720);
            rig.Follow(new Vector2(3.5f, -3.5f));
            Vector3 before = rig.Camera.transform.position;
            rig.SetScreen(0, 0);   // ignored
            rig.Tick(0.1f);
            Assert.AreEqual(before, rig.Camera.transform.position);
            Assert.AreEqual(UiZoom.BoardSafeArea(1280, 720), rig.SafeArea);
        }

        /// <summary>P-07 edge case: a new screen size snaps to the target at once.</summary>
        [Test]
        public void P07_ScreenSizeChangeSnaps()
        {
            CameraRig rig = NewRig(1280, 720);
            rig.Follow(new Vector2(3.5f, -3.5f));
            rig.Follow(new Vector2(4.5f, -3.5f));
            rig.Tick(1f / 60f);
            Assert.AreNotEqual(rig.Target, rig.Position);
            rig.SetScreen(1920, 1080);
            rig.Follow(new Vector2(4.5f, -3.5f));
            Assert.AreEqual(rig.Target, rig.Position, "snapped");
        }
    }
}
