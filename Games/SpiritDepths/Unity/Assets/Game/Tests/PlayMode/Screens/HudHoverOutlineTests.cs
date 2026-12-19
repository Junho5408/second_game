using System.Collections.Generic;
using NUnit.Framework;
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
    /// SPIRITDEPTHS-093 (review 090 W-1): the P-54 hover outline ("그 파티원에게 … 테두리", the picture's own 1 ap silhouette in a
    /// (picture + 2) ap box) is centred on the picture <b>as drawn</b> — the rest centre plus the P-49 lift (a standing creature 3 ap,
    /// a floating species 2 ap more plus the 1 ap bob = 5~6 ap), the same centre the P-57 marker frames — not on the unlifted cell
    /// centre (3 ap × 2 = 6 px too low at 1280×720, 10~12 px for a floater). 1280×720: drawn board scale 2. The expected lifts are the
    /// P-49 literals; every frame the centre is also checked against the drawn picture's own position. Ends with the rules check.
    /// Like the P-57 marker, the outline follows Pos + the drawn P-49 lift only — not the hop, lunge, bump, effect, morph or jitter
    /// offsets a playing clip adds to the picture (Orchestrator ruling on review 093 F-2); this test hovers a creature at rest.
    /// Review 093 F-1: the lift is the one the picture was drawn with this frame (BoardView.LiftOf = the cached LiftNow), so the
    /// floater's bob-flip frames stay on the picture.
    /// </summary>
    public class HudHoverOutlineTests
    {
        private const int W = 1280, H = 720;
        private const float Px = 1f;   // AC: within 1 screen px

        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        private static InputFrame Mouse(Vector2 p) =>
            new InputFrame(KeySet.Empty, KeySet.Empty, KeySet.Empty, p, null, false, false, false, null, null, false, 0f, false);

        /// <summary>
        /// P-54 AC-03 / 093: hovering the ally's card 0.25 s and then 1.5 s more (over one 1.2 s P-49 bob) — every frame the outline is
        /// 18 ap × 2 = 36 px and its centre is WorldToGui(rest centre + lift / 16) for a P-49 lift (clodpup 3 ap; stormjelly 5 or 6 ap,
        /// both seen) and WorldToGui of the drawn picture's position, each within 1 px.
        /// </summary>
        [TestCase("clodpup", new[] { 3 })]
        [TestCase("stormjelly", new[] { 5, 6 })]
        public void P54_TheHoverOutlineIsCentredOnTheLiftedPicture(string species, int[] liftsAp)
        {
            GameApp app = AppRig.Boot();
            app.Services.Ui.ScreenSize = new Vector2Int(W, H);
            PutSpec ally = null;
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(6, 3);
                b.Hero("sparknut", 1, 1, 1);
                ally = b.Put(species, 1, Side.Ally, 3, 1);
                return b;
            }
            GameSession s = AppRig.Attach(app, Scenario(AppRig.Db(app)));
            app.ProcessFrame(InputFrame.None, 0.5f);
            BoardView board = app.Services.Board;
            Assert.AreEqual(2, app.Services.Camera.Zoom, "premise: 1280×720 → drawn board scale 2");
            Assert.IsFalse(app.Services.Camera.ZoomTransitioning, "premise: no zoom transition");
            Sprite body = board.CreatureSprite(ally.Id);
            Assert.IsNotNull(body, "premise: the ally has a board picture");
            Assert.AreEqual(16f, body.rect.width, "premise: a 16 ap picture");
            Assert.AreEqual(16f, body.rect.height, "premise: a 16 ap picture");

            Vector2 card = UiLayout.Hud(W, H)[UiNames.HudMember(1)].center;
            app.ProcessFrame(Mouse(card), 0f);
            app.ProcessFrame(Mouse(card), 0.25f);
            var seen = new HashSet<int>();
            for (int f = 0; f <= 30; f++)
            {
                if (f > 0) app.ProcessFrame(Mouse(card), 0.05f);
                UiItem outline = app.Services.Ui.Find(UiNames.HudOutline);
                Assert.IsNotNull(outline, "frame " + f + ": the outline is shown while the mouse stays on the card");
                Assert.AreEqual(36f, outline.Rect.width, 0.01f, "frame " + f + ": (16 + 2) ap × 2");
                Assert.AreEqual(36f, outline.Rect.height, 0.01f, "frame " + f + ": (16 + 2) ap × 2");
                Vector2 c = outline.Rect.center;

                Vector2 rest = board.SpriteCenter(ally.Id);
                int matched = 0;
                for (int i = 0; i < liftsAp.Length; i++)
                {
                    Vector2? e = board.WorldToGui(rest + new Vector2(0f, liftsAp[i] / 16f));
                    Assert.IsTrue(e.HasValue, "premise: the board has a camera");
                    if (Mathf.Abs(e.Value.x - c.x) <= Px && Mathf.Abs(e.Value.y - c.y) <= Px) matched = liftsAp[i];
                }
                Assert.AreNotEqual(0, matched,
                    "frame " + f + ": the outline centre " + c + " is the rest centre lifted by a P-49 lift (" + string.Join("/", liftsAp) + " ap)");
                seen.Add(matched);

                Vector3? drawn = board.CreaturePosition(ally.Id);
                Assert.IsTrue(drawn.HasValue, "premise: the ally is drawn");
                Vector2? d = board.WorldToGui(drawn.Value);
                Assert.IsTrue(d.HasValue, "premise: the board has a camera");
                Assert.AreEqual(d.Value.x, c.x, Px, "frame " + f + ": centred on the drawn picture (x)");
                Assert.AreEqual(d.Value.y, c.y, Px, "frame " + f + ": centred on the drawn picture (y)");
            }
            Assert.AreEqual(liftsAp.Length, seen.Count, "every P-49 lift of the species was seen (a floater bobs 5 ↔ 6 ap within 1.2 s)");
            Assert.AreEqual(0, AppRig.Commands(app), "no command");
            Assert.AreEqual(Scenario(AppRig.Db(app)).Build().Fingerprint(), s.Fingerprint(), "the presentation did not change the rules");
        }
    }
}
