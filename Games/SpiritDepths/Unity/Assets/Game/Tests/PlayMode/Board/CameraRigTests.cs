using System.Collections.Generic;
using NUnit.Framework;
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
    /// The board camera and the HUD (SPIRITDEPTHS-028): wherever the hero stands — map corners (0,0)·(w−1,h−1) included — its
    /// cell is on screen and under no top-level HUD panel, at the five layout sizes of F-024 AC-02. The hero's screen rectangle
    /// is computed from the camera transform and orthographic size for the given screen size (the real resolution cannot change
    /// in batch mode, AD-25), in the GUI pixels of <see cref="UiLayout.Hud"/> (top-left origin).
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

        /// <summary>Map sizes: a real floor (40×30), a bigger one, a small room (centred), one cell, a map exactly one view high.</summary>
        private static readonly int[][] Maps = { new[] { 40, 30 }, new[] { 60, 40 }, new[] { 10, 6 }, new[] { 1, 1 }, new[] { 40, 23 } };

        private CameraRig NewRig()
        {
            _go = new GameObject("CameraRigTests camera");
            return new CameraRig(_go.AddComponent<Camera>());
        }

        /// <summary>The focus cell's rectangle (GUI pixels) for the camera's current pose at a w×h screen.</summary>
        private static Rect CellOnScreen(Camera cam, Vector2 focus, int w, int h)
        {
            float unit = h / (2f * cam.orthographicSize);
            Vector3 c = cam.transform.position;
            float x = (focus.x - 0.5f - c.x) * unit + w / 2f;
            float y = (c.y - (focus.y + 0.5f)) * unit + h / 2f;
            return new Rect(x, y, unit, unit);
        }

        /// <summary>Top-level HUD rectangles (ParentOf == null): party, light, experience, floor, time, boss slot, bar, log.</summary>
        private static List<KeyValuePair<string, Rect>> Panels(int w, int h)
        {
            var list = new List<KeyValuePair<string, Rect>>();
            foreach (KeyValuePair<string, Rect> e in UiLayout.Hud(w, h))
            {
                if (UiLayout.ParentOf(e.Key) == null) list.Add(e);
            }
            return list;
        }

        /// <summary>null when the cell is on the w×h screen and under no panel, else what is wrong (messages are built only then —
        /// the sweep below checks thousands of poses).</summary>
        private static string Problem(Rect cell, List<KeyValuePair<string, Rect>> panels, int w, int h)
        {
            const float eps = 0.01f;
            if (cell.xMin < -eps || cell.yMin < -eps || cell.xMax > w + eps || cell.yMax > h + eps)
                return "hero cell " + cell + " is off the " + w + "x" + h + " screen";
            for (int i = 0; i < panels.Count; i++)
            {
                if (cell.Overlaps(panels[i].Value))
                    return "hero cell " + cell + " is under " + panels[i].Key + " " + panels[i].Value + " at " + w + "x" + h;
            }
            return null;
        }

        private static void AssertVisibleAndFree(Rect cell, List<KeyValuePair<string, Rect>> panels, int w, int h, string what)
        {
            string problem = Problem(cell, panels, w, h);
            if (problem != null) Assert.Fail(what + ": " + problem);
        }

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1280, 800)]
        [TestCase(1024, 768)]
        public void T028_SafeAreaIsInsideTheScreenFreeOfTheHudAndHoldsTheCentre(int w, int h)
        {
            Rect safe = UiLayout.BoardSafeArea(w, h);
            Assert.IsTrue(safe.xMin >= 0f && safe.yMin >= 0f && safe.xMax <= w && safe.yMax <= h, safe + " at " + w + "x" + h);
            foreach (KeyValuePair<string, Rect> p in Panels(w, h))
                Assert.IsFalse(safe.Overlaps(p.Value), "safe area " + safe + " overlaps " + p.Key + " " + p.Value + " at " + w + "x" + h);
            int cell = BoardView.CellPixels * CameraRig.ZoomFor(h);
            // A centred hero (not at a map edge) is left where it is: the centre cell lies inside the area.
            var centre = new Rect(w / 2f - cell / 2f, h / 2f - cell / 2f, cell, cell);
            Assert.IsTrue(centre.xMin >= safe.xMin && centre.xMax <= safe.xMax && centre.yMin >= safe.yMin && centre.yMax <= safe.yMax,
                "centre cell " + centre + " outside the safe area " + safe + " at " + w + "x" + h);
        }

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1280, 800)]
        [TestCase(1024, 768)]
        public void T028_EveryHeroCellStaysOnScreenAndOutOfTheHud(int w, int h)
        {
            CameraRig rig = NewRig();
            List<KeyValuePair<string, Rect>> panels = Panels(w, h);
            Vector2[] steps = { Vector2.zero, new Vector2(0.5f, 0f), new Vector2(0f, 0.5f), new Vector2(-0.5f, -0.5f) };   // mid-move poses
            foreach (int[] m in Maps)
            {
                for (int cy = 0; cy < m[1]; cy++)
                {
                    for (int cx = 0; cx < m[0]; cx++)
                    {
                        foreach (Vector2 step in steps)
                        {
                            Vector2 focus = (Vector2)BoardView.CellCenter(new Pos(cx, cy)) + step;
                            rig.Follow(focus, m[0], m[1], w, h);
                            string problem = Problem(CellOnScreen(rig.Camera, focus, w, h), panels, w, h);
                            if (problem != null) Assert.Fail("map " + m[0] + "x" + m[1] + " cell (" + cx + "," + cy + ") + " + step + ": " + problem);
                        }
                    }
                }
            }
        }

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1280, 800)]
        [TestCase(1024, 768)]
        public void T028_AwayFromTheEdgesTheCameraStillCentresTheHero(int w, int h)
        {
            CameraRig rig = NewRig();
            var focus = new Vector2(30.5f, -20.5f);   // middle of a 60×40 map
            rig.Follow(focus, 60, 40, w, h);
            float unit = BoardView.CellPixels * rig.Zoom;
            Assert.AreEqual(focus.x, rig.Camera.transform.position.x, 0.5f / unit + 1e-4f);
            Assert.AreEqual(focus.y, rig.Camera.transform.position.y, 0.5f / unit + 1e-4f);
            Assert.AreEqual(h / (2f * unit), rig.Camera.orthographicSize, 1e-4f, "integer zoom unchanged");
            Assert.AreEqual(UiLayout.BoardSafeArea(w, h), rig.SafeArea);

            // The far corner of the same map: visible and clear of the HUD.
            var corner = new Vector2(59.5f, -39.5f);
            rig.Follow(corner, 60, 40, w, h);
            AssertVisibleAndFree(CellOnScreen(rig.Camera, corner, w, h), Panels(w, h), w, h, "corner (59,39)");
        }

        [Test]
        public void T028_NoCameraOrNoScreenDoesNothing()
        {
            var none = new CameraRig(null);
            Assert.DoesNotThrow(() => none.Follow(Vector2.zero, 40, 30, 1280, 720));
            CameraRig rig = NewRig();
            Vector3 before = rig.Camera.transform.position;
            rig.Follow(new Vector2(3.5f, -3.5f), 40, 30, 0, 0);
            Assert.AreEqual(before, rig.Camera.transform.position);
        }

        /// <summary>Through the app (GameApp.FollowCamera at the end of ProcessFrame) with the real HUD items: hero in the four
        /// corners of a 40×30 floor (room 38×28 inside its wall ring) at the five sizes.</summary>
        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1280, 800)]
        [TestCase(1024, 768)]
        public void T028_InTheAppTheHeroInAMapCornerIsNotUnderTheHud(int w, int h)
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(w, h);
            int[][] corners = { new[] { 1, 1 }, new[] { 38, 28 }, new[] { 38, 1 }, new[] { 1, 28 } };
            foreach (int[] c in corners)
            {
                var b = new ScenarioBuilder(AppRig.Db(app));
                b.RoomKnown(38, 28);
                b.Hero("sparknut", 1, c[0], c[1]);
                GameSession s = AppRig.Attach(app, b);
                app.Services.Player.FinishAll();
                app.ProcessFrame(InputFrame.Empty, 0f);
                Assert.AreEqual(40, app.Services.Board.MapWidth);
                Assert.AreEqual(30, app.Services.Board.MapHeight);
                Vector2 focus = app.Services.Board.FocusPoint();
                Assert.AreEqual(BoardView.CellCenter(s.World.Hero.Pos).x, focus.x, 1e-4f);
                Assert.AreEqual(BoardView.CellCenter(s.World.Hero.Pos).y, focus.y, 1e-4f);

                var panels = new List<KeyValuePair<string, Rect>>(Panels(w, h));
                // The HUD items actually shown (when the screens are installed) — top-level named HUD items, P15 ones included.
                foreach (UiItem it in app.Services.Ui.Items)
                {
                    if (it == null || !it.Visible || it.Name == null || !it.Name.StartsWith("hud-", System.StringComparison.Ordinal)) continue;
                    if (UiLayout.ParentOf(it.Name) == null) panels.Add(new KeyValuePair<string, Rect>(it.Name + " (item)", it.Rect));
                }
                if (AppRig.ScreensInstalled(app)) Assert.IsNotNull(app.Services.Ui.Find("hud-party"), "the HUD is shown on the game screen");
                AssertVisibleAndFree(CellOnScreen(app.CameraRig.Camera, focus, w, h), panels, w, h, "hero at (" + c[0] + "," + c[1] + ")");
            }
        }
    }
}
