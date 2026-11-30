using NUnit.Framework;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Game;
using Origami.Core.Screens;
using Origami.Runtime.Boss;
using Origami.Runtime.Gameplay;
using Origami.Tests.PlayMode.Workshop;
using Origami.Tests.PlayMode.WorldTests;

namespace Origami.Tests.PlayMode.Boss
{
    /// <summary>
    /// QA ORIGAMI-054: DECISIONS A3-18 in the integrated app — the pause menu opens during the boss night (Esc with no card), the
    /// night is frozen under it (no lamp, scrap or demand change, the demand inset hidden like under the story cards), and Esc
    /// continues the same night in the fold view with the inset back.
    /// </summary>
    public class BossQaTests
    {
        private WorkshopRig _rig;

        [TearDown]
        public void TearDown()
        {
            _rig?.Destroy();
            _rig = null;
        }

        private BossView View => _rig.App.Workshop.Boss;

        [Test]
        public void A3_18_EscPausesTheBossNight_ContinueResumesTheSameNight()
        {
            _rig = new WorkshopRig();
            BossScript.ToBossEve(_rig);
            BossScript.ToTable(_rig);
            _rig.Key(GameKeys.Interact);
            Assert.AreEqual(WorkshopMode.Boss, _rig.Mode);
            _rig.CloseStories();
            _rig.Idle(0.7f);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.AreEqual(ModelIds.Plane, _rig.Gui.BossInsetModelId, "phase 1 inset before the pause");

            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(Overlay.PauseMenu, _rig.Flow.Overlay, "A3-18: Esc opens the pause menu in the boss night");
            Assert.AreEqual(WorkshopMode.Boss, _rig.Mode);
            Assert.IsFalse(_rig.App.CursorLocked, "cursor free under the menu");
            Assert.IsNull(_rig.Gui.BossInsetModelId, "no inset under the pause menu");
            _rig.Idle(1.2f);
            Assert.AreEqual(12, _rig.Snap.Boss.Hp);
            Assert.AreEqual(3, _rig.Snap.Boss.Lamps);
            Assert.AreEqual(12, View.ScrapCount);
            Assert.AreEqual(3, View.LampsLit);
            Assert.AreEqual(BossPhase.Demands, _rig.Snap.Boss.Phase);

            _rig.Key(GameKeys.Escape);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay, "Esc = continue");
            Assert.AreEqual(WorkshopMode.Boss, _rig.Mode, "the same boss night");
            _rig.Idle(0.1f);
            Assert.IsTrue(_rig.App.CameraRig.InSeatedView, "still the fold view (no stand-up blend)");
            Assert.AreEqual(ModelIds.Plane, _rig.Gui.BossInsetModelId, "inset back");
            Assert.IsTrue(View.ShadowVisible);

            _rig.Ref(ModelIds.Plane);
            Assert.AreEqual(9, _rig.Snap.Boss.Hp, "the night goes on after the pause");
        }
    }
}
