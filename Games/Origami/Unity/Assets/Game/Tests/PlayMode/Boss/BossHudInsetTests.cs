using System.Collections;
using System.Linq;
using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Game;
using Origami.Core.Screens;
using Origami.Runtime.Boss;
using Origami.Runtime.Gameplay;
using Origami.Runtime.UI;
using Origami.Tests.PlayMode.Workshop;
using Origami.Tests.PlayMode.WorldTests;
using UnityEngine;
using UnityEngine.TestTools;

namespace Origami.Tests.PlayMode.Boss
{
    /// <summary>
    /// ORIGAMI-054 fix (review W-1, DECISIONS "보스 1단계 요구 그림자 … 보스 HUD 작은 그림(인셋)"): the window is outside the boss
    /// fold view, so the boss HUD shows the current demand as an inset of the window plate — the same
    /// <c>ModelCatalog.ReferenceState</c> outline as the plate (<see cref="BossView.RasterPlate"/>), phase 1 only (hidden under the
    /// S9/S10 cards and in phase 2), at the bottom right where it covers neither the paper nor the side buttons at 1280 × 720 and
    /// smaller landscape screens (<see cref="GuiLayout"/> GUI units).
    /// </summary>
    public class BossHudInsetTests
    {
        private WorkshopRig _rig;

        [TearDown]
        public void TearDown()
        {
            _rig?.Destroy();
            _rig = null;
        }

        private BossView View => _rig.App.Workshop.Boss;

        /// <summary>The 12 scripted days → table → E (boss mode, S9 open).</summary>
        private void StartBoss()
        {
            _rig = new WorkshopRig();
            BossScript.ToBossEve(_rig);
            BossScript.ToTable(_rig);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Boss, _rig.Mode);
            Assert.AreEqual(Overlay.Story, _rig.Flow.Overlay, "S9");
        }

        private static int RimPixels(Color32[] px)
        {
            Color32 plate = BossView.PlateColor;
            return px.Count(p => p.r != plate.r || p.g != plate.g || p.b != plate.b);
        }

        private void AssertInsetShows(string id)
        {
            Assert.AreEqual(id, _rig.Gui.BossInsetModelId);
            Assert.AreEqual(View.ShadowModelId, _rig.Gui.BossInsetModelId, "the same demand as the window plate");
            var tex = _rig.Gui.BossInsetTexture;
            Assert.IsNotNull(tex);
            var expected = BossView.RasterPlate(id, OrigamiGui.BossInsetTextureWidth, OrigamiGui.BossInsetTextureHeight, OrigamiGui.BossInsetMarginPx, OrigamiGui.BossInsetRimPx);
            CollectionAssert.AreEqual(expected, tex.GetPixels32(), "the window plate's reference outline of " + id);
            Assert.Greater(RimPixels(expected), 200, "a visible moonlit outline");
        }

        [Test]
        public void Phase1_InsetShowsTheCurrentDemand_FollowsIt_HiddenUnderCards_AndInPhase2()
        {
            StartBoss();
            Assert.IsNull(_rig.Gui.BossInsetModelId, "not under the S9 card");
            _rig.CloseStories();
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.AreEqual(BossPhase.Demands, _rig.Snap.Boss.Phase);
            AssertInsetShows(ModelIds.Plane);
            var plane = _rig.Gui.BossInsetTexture.GetPixels32();

            // A hit moves to the next demand: the inset follows (the picture is rebuilt for house).
            _rig.Ref(ModelIds.Plane);
            Assert.AreEqual(ModelIds.House, _rig.Snap.Boss.CurrentDemandId);
            _rig.CloseStories();
            AssertInsetShows(ModelIds.House);
            CollectionAssert.AreNotEqual(plane, _rig.Gui.BossInsetTexture.GetPixels32(), "another outline");

            // Phase 2: the window plate and the inset both go.
            for (int i = 0; i < 3; i++) _rig.Ref(_rig.Snap.Boss.CurrentDemandId);
            Assert.AreEqual(BossPhase.Dragon, _rig.Snap.Boss.Phase);
            Assert.IsNull(_rig.Gui.BossInsetModelId, "S10 card");
            _rig.CloseStories();
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.IsTrue(_rig.Gui.HudShowsBossSheets, "still the boss HUD");
            Assert.IsFalse(View.ShadowVisible);
            Assert.IsNull(_rig.Gui.BossInsetModelId, "phase 2: hidden");
            Assert.IsNull(_rig.Gui.BossInsetTexture);
        }

        [Test]
        public void NotShownOutsideTheBossNight()
        {
            _rig = new WorkshopRig();
            _rig.Idle(0.1f);
            Assert.IsNull(_rig.Gui.BossInsetModelId, "walking");
            _rig.SitAndSettle();
            Assert.AreEqual(WorkshopMode.Seated, _rig.Mode);
            Assert.IsNull(_rig.Gui.BossInsetModelId, "seated (not the boss)");
        }

        [Test]
        public void RasterPlate_EdgeCases()
        {
            Assert.AreEqual(0, BossView.RasterPlate(ModelIds.Plane, 0, 10, 1f, 1f).Length);
            Assert.AreEqual(0, BossView.RasterPlate(ModelIds.Plane, 10, -1, 1f, 1f).Length);
            var unknown = BossView.RasterPlate("no-such-model", 20, 16, 2f, 2f);
            Assert.AreEqual(320, unknown.Length);
            Assert.AreEqual(0, RimPixels(unknown), "unknown model → the bare plate");
            Assert.AreEqual(0, RimPixels(BossView.RasterPlate(null, 20, 16, 2f, 2f)));
        }

        /// <summary>Landscape screens from the 1280 × 720 reference down (and two larger ones).</summary>
        private static readonly Vector2Int[] Screens =
        {
            new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(1366, 768), new Vector2Int(1280, 800),
            new Vector2Int(1024, 768), new Vector2Int(960, 720), new Vector2Int(800, 600), new Vector2Int(640, 480),
            new Vector2Int(1024, 600), new Vector2Int(854, 480),
        };

        [Test]
        public void Layout_CoversNeitherThePaperNorTheSideButtons_AtTheReferenceAndSmallerScreens()
        {
            StartBoss();
            _rig.CloseStories();
            _rig.Key(GameKeys.TakeSheet);
            _rig.Idle(0.7f);
            Assert.IsTrue(_rig.App.CameraRig.InSeatedView, "the boss fold view");
            Assert.IsNotNull(_rig.Gui.BossInsetModelId);
            int buttons = _rig.Gui.SideButtons.Count;
            Assert.GreaterOrEqual(buttons, 6, "boss buttons with a sheet");
            Assert.IsTrue(_rig.App.Table.TryGetPaperWorldBounds(out var bounds), "a sheet on the table");

            var cam = _rig.Camera;
            float aspect = cam.aspect;
            try
            {
                foreach (var screen in Screens)
                {
                    string at = screen.x + "x" + screen.y;
                    var space = GuiLayout.Space(screen.x, screen.y);
                    var inset = OrigamiGui.BossInsetRect(space);
                    Assert.GreaterOrEqual(inset.xMin, 0f, at);
                    Assert.GreaterOrEqual(inset.yMin, 0f, at);
                    Assert.LessOrEqual(inset.xMax, space.x - GuiLayout.Margin + 1e-3f, at);
                    Assert.LessOrEqual(inset.yMax, space.y - GuiLayout.Margin + 1e-3f, at);

                    // Side buttons: the boss column (and even the 8 seated buttons under a 2-row corner box) end above it.
                    for (int rows = 1; rows <= 2; rows++)
                        for (int i = 0; i < Mathf.Max(buttons, 8); i++)
                            Assert.IsFalse(GuiLayout.SideButton(space, true, rows, i).Overlaps(inset), at + " button " + i + " rows " + rows);
                    Assert.IsFalse(GuiLayout.MoneyRect(space, false).Overlaps(inset), at + " money");
                    Assert.IsFalse(GuiLayout.MoneyRect(space, true).Overlaps(inset), at + " money (book open)");
                    Assert.IsFalse(GuiLayout.BookArea(space, false).Overlaps(inset), at + " book");

                    // The paper (its drawn AABB, projected with this screen's aspect) stays clear of the inset.
                    cam.aspect = screen.x / (float)screen.y;
                    var paper = ProjectedRect(cam, bounds, space);
                    Assert.IsFalse(paper.Overlaps(inset), at + ": paper " + paper + " vs inset " + inset);
                }
            }
            finally
            {
                cam.aspect = aspect;
            }
        }

        /// <summary>The GUI-unit rect (y down) around the 8 projected corners of <paramref name="b"/>.</summary>
        private static Rect ProjectedRect(Camera cam, Bounds b, Vector2 space)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                var vp = cam.WorldToViewportPoint(c);
                Assert.Greater(vp.z, 0f, "in front of the camera");
                float x = vp.x * space.x, y = (1f - vp.y) * space.y;
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y);
                maxY = Mathf.Max(maxY, y);
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        [UnityTest]
        public IEnumerator OnGui_DrawsTheInsetInPhase1()
        {
            StartBoss();
            _rig.CloseStories();
            Assert.IsNotNull(_rig.Gui.BossInsetModelId);
            int start = _rig.Gui.DrawCount;
            for (int i = 0; i < 60 && _rig.Gui.DrawCount <= start; i++) yield return null;
            if (_rig.Gui.DrawCount <= start)
                Assert.Inconclusive("OnGUI was not called in this environment (batch mode without repaint)");
            Assert.Greater(_rig.Gui.BossInsetDrawCount, 0, "OnGUI drew the inset");
        }
    }
}
