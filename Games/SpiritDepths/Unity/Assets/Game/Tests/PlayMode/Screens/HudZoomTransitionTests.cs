using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// SPIRITDEPTHS-085 (068 completion report item 5): HUD items sized like a board picture follow the board's <b>drawn</b> scale
    /// during the 0.15 s zoom transition (P-65 AC-01: 2 → 3 over 0.15 s OutQuad, 2 + OutQuad(0.5) = 2.75 at 0.075 s) instead of
    /// jumping to the new integer step — the pickup flight's start size (P-56 "보드 크기(16 ap × Z)") and the hovered member's outline
    /// (P-54 AC-03, the 16×16 picture + 1 ap on each side = 18 ap). 1280×720 (automatic step 2, U 2); the zoom is the 확대 key '='
    /// (F-024 default, a zoom key works with the mouse over the HUD). Every test ends with the rules check.
    /// </summary>
    public class HudZoomTransitionTests
    {
        private const int W = 1280, H = 720;

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static GameApp Boot()
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(W, H);
            return app;
        }

        private static UiItem Find(GameApp app, string name) => app.Services.Ui.Find(name);

        /// <summary>A frame with the mouse at <paramref name="p"/> and, when given, the key <paramref name="k"/> tapped.</summary>
        private static InputFrame Mouse(Vector2 p, GameKey k = GameKey.None)
        {
            KeySet keys = k == GameKey.None ? KeySet.Empty : KeySet.Empty.With(k);
            return new InputFrame(keys, keys, keys, p, null, false, false, false, null, null, false, 0f, k != GameKey.None);
        }

        private static void AssertTransitionAt275(CameraRig cam)
        {
            Assert.AreEqual(3, cam.Zoom, "premise: the step is already 3");
            Assert.IsTrue(cam.ZoomTransitioning, "premise: the transition runs");
            Assert.AreEqual(2.75f, cam.Scale, 1e-3f, "premise: 0.075 s — drawn at 2 + OutQuad(0.5) = 2.75");
        }

        /// <summary>
        /// P-56 / item 5: '=' (2 → 3), 0.075 s later G on a dew → the flight starts at the board picture's size, 16 ap × 2.75 = 44 px
        /// (not 16 × 3 = 48), and 0.25 s into the flight its size is Linear(44 → 16 up × 2 = 32, 0.5) = 38 px.
        /// </summary>
        [Test]
        public void Item5_ThePickupFlightStartsAtTheDrawnScale()
        {
            GameApp app = Boot();
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 2, 1);
                b.Item(2, 1, "dew_heal");
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            app.ProcessFrame(InputFrame.None, 0.5f);
            CameraRig cam = app.Services.Camera;
            Assert.AreEqual(2, cam.Zoom, "premise: automatic step 2");
            Assert.AreEqual(GameKey.Equals, app.Services.Keys.Get(KeyAction.ZoomIn, 0), "premise: 확대 = '='");

            app.ProcessFrame(InputFrame.Key(GameKey.Equals), 0f);
            app.ProcessFrame(InputFrame.None, 0.075f);
            AssertTransitionAt275(cam);
            int commands = AppRig.Commands(app);
            app.ProcessFrame(InputFrame.Key(GameKey.G), 0f);
            Assert.AreEqual(commands + 1, AppRig.Commands(app), "premise: G picked up");
            string name = UiNames.HudFlightPrefix + "0";
            UiItem start = Find(app, name);
            Assert.IsNotNull(start, "the flight starts on the pickup frame");
            Assert.AreEqual(2.75f, cam.Scale, 1e-3f, "premise: no time passed");
            Assert.AreEqual(44f, start.Rect.width, 0.01f, "16 ap × 2.75");
            Assert.AreEqual(44f, start.Rect.height, 0.01f, "16 ap × 2.75");

            app.ProcessFrame(InputFrame.None, 0.25f);
            UiItem mid = Find(app, name);
            Assert.IsNotNull(mid, "0.25 s: still flying");
            Assert.AreEqual(38f, mid.Rect.width, 0.05f, "Linear(44 → 32, 0.5) = 38");

            for (int i = 0; i < 400 && (app.IsPlaying || app.Services.Router.Buffer.HasValue); i++) app.ProcessFrame(InputFrame.None, 0.05f);
            GameSession bare = Scenario(AppRig.Db(app)).Build();
            bare.Submit(Command.PickUp());
            Assert.AreEqual(bare.Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }

        /// <summary>
        /// P-54 AC-03 / item 5: the mouse 0.25 s on the ally's card → its outline is 18 ap × 2 = 36 px; '=' with the mouse still there →
        /// on that frame the board is still drawn at 2, so 36 (not 18 × 3 = 54); 0.075 s later 18 × 2.75 = 49.5; at 0.15 s 18 × 3 = 54.
        /// The outline stays centred on the ally's picture as drawn (with its P-49 3 ap lift, 093).
        /// </summary>
        [Test]
        public void Item5_TheHoverOutlineFollowsTheDrawnScale()
        {
            GameApp app = Boot();
            PutSpec ally = null;
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 1, 1);
                ally = b.Put("clodpup", 1, Side.Ally, 3, 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            app.ProcessFrame(InputFrame.None, 0.5f);
            CameraRig cam = app.Services.Camera;
            BoardView board = app.Services.Board;
            Assert.AreEqual(2, cam.Zoom, "premise: automatic step 2");
            Sprite body = board.CreatureSprite(ally.Id);
            if (body != null) Assert.AreEqual(16f, body.rect.width, "premise: the clodpup picture is 16 ap wide (CONTENT §14)");

            Vector2 card = UiLayout.Hud(W, H)[UiNames.HudMember(1)].center;
            app.ProcessFrame(Mouse(card), 0f);
            app.ProcessFrame(Mouse(card), 0.25f);
            UiItem outline = Find(app, UiNames.HudOutline);
            Assert.IsNotNull(outline, "premise: 0.25 s on the card → the outline");
            Assert.AreEqual(36f, outline.Rect.width, 0.01f, "step 2: 18 ap × 2");

            app.ProcessFrame(Mouse(card, GameKey.Equals), 0f);
            Assert.AreEqual(3, cam.Zoom, "premise: '=' zooms in with the mouse over the HUD");
            Assert.AreEqual(2f, cam.Scale, 1e-4f, "premise: still drawn at 2 on the key frame");
            outline = Find(app, UiNames.HudOutline);
            Assert.IsNotNull(outline);
            Assert.AreEqual(36f, outline.Rect.width, 0.01f, "the key frame: 18 ap × 2 (the board did not change yet)");

            app.ProcessFrame(Mouse(card), 0.075f);
            AssertTransitionAt275(cam);
            outline = Find(app, UiNames.HudOutline);
            Assert.IsNotNull(outline);
            Assert.AreEqual(49.5f, outline.Rect.width, 0.01f, "0.075 s: 18 ap × 2.75");
            Assert.AreEqual(49.5f, outline.Rect.height, 0.01f, "0.075 s: 18 ap × 2.75");
            // 093 (review 090 W-1): the picture as drawn — the rest centre plus the P-49 3 ap lift of a standing creature.
            Vector2? at = board.WorldToGui(board.SpriteCenter(ally.Id) + new Vector2(0f, 3f / 16f));
            Assert.IsTrue(at.HasValue, "premise: the board has a camera");
            Assert.AreEqual(at.Value.x, outline.Rect.center.x, 0.01f, "centred on the lifted picture");
            Assert.AreEqual(at.Value.y, outline.Rect.center.y, 0.01f, "centred on the lifted picture");

            app.ProcessFrame(Mouse(card), 0.075f);
            Assert.IsFalse(cam.ZoomTransitioning, "premise: 0.15 s — done");
            outline = Find(app, UiNames.HudOutline);
            Assert.IsNotNull(outline);
            Assert.AreEqual(54f, outline.Rect.width, 0.01f, "step 3: 18 ap × 3");
            Assert.AreEqual(0, AppRig.Commands(app), "no command");
            Assert.AreEqual(Scenario(AppRig.Db(app)).Build().Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }
    }
}
