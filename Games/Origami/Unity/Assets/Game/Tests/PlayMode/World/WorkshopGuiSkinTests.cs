using NUnit.Framework;
using Origami.Core.Catalog;
using Origami.Core.Game;
using Origami.Core.Screens;
using Origami.Runtime.Gameplay;
using Origami.Runtime.UI;
using Origami.Tests.PlayMode.Workshop;
using UnityEngine;

namespace Origami.Tests.PlayMode.WorldTests
{
    /// <summary>
    /// ORIGAMI-029 screen layer (C-194): the code-built skin (walnut #2E170A 92 %, brass #EFDDA1 1 px border, off-white #E9E7E1
    /// text, gold titles), the juice (money pop / coin spin, settlement fade to black, morning fade-in — never from the CI shot
    /// hook), the walk-hint text in <see cref="WorkshopTexts"/> (review 027 W-1) and the cursor-lock guard (review 027 W-3).
    /// </summary>
    public class WorkshopGuiSkinTests
    {
        private WorkshopRig _rig;

        [TearDown]
        public void TearDown()
        {
            _rig?.Destroy();
            _rig = null;
        }

        private static void AssertColor(Color expected, Color actual, string what, float eps = 1.5f / 255f)
        {
            Assert.AreEqual(expected.r, actual.r, eps, what + " r");
            Assert.AreEqual(expected.g, actual.g, eps, what + " g");
            Assert.AreEqual(expected.b, actual.b, eps, what + " b");
            Assert.AreEqual(expected.a, actual.a, eps, what + " a");
        }

        [Test]
        public void Skin_WalnutPanels_BrassBorder_OffWhiteText_GoldTitle()
        {
            var skin = WorkshopSkin.Get();
            Assert.IsNotNull(skin);
            Assert.AreSame(skin, WorkshopSkin.Get(), "one shared skin");
            var tex = WorkshopSkin.PanelTexture;
            Assert.AreSame(tex, skin.box.normal.background, "panels = walnut texture");
            AssertColor(new Color(0x2E / 255f, 0x17 / 255f, 0x0A / 255f, 0.92f), tex.GetPixel(1, 1), "walnut 92 %");
            AssertColor(new Color(0xEF / 255f, 0xDD / 255f, 0xA1 / 255f, 1f), tex.GetPixel(0, 0), "brass border");
            AssertColor(new Color(0xEF / 255f, 0xDD / 255f, 0xA1 / 255f, 1f), tex.GetPixel(3, 2), "brass border (right)");
            Assert.AreEqual(1, skin.box.border.left, "1 px border (9-slice)");
            AssertColor(new Color(0xE9 / 255f, 0xE7 / 255f, 0xE1 / 255f, 1f), skin.label.normal.textColor, "text #E9E7E1");
            AssertColor(new Color(0xE9 / 255f, 0xE7 / 255f, 0xE1 / 255f, 1f), skin.button.normal.textColor, "button text");
            Assert.AreSame(tex, skin.button.normal.background, "walnut buttons");
            AssertColor(new Color(0xF9 / 255f, 0xCA / 255f, 0x20 / 255f, 1f), WorkshopSkin.Title.normal.textColor, "gold title");
            AssertColor(new Color(0xE9 / 255f, 0xE2 / 255f, 0xD0 / 255f, 1f), WorkshopSkin.PaperPanel, "paper panel #E9E2D0");
            // Korean OS font when the machine has one (A-5); otherwise the default font (null) is kept.
            var font = KoreanFont.Get(WorkshopSkin.FontSize);
            if (font != null) Assert.AreSame(font, skin.font, "Korean OS font");
        }

        [Test]
        public void HudCoin_IsGold_WithATransparentOutside()
        {
            var coin = OrigamiGui.CoinTexture();
            try
            {
                AssertColor(new Color(0xF9 / 255f, 0xCA / 255f, 0x20 / 255f, 1f), coin.GetPixel(32, 20), "gold face", 2f / 255f);
                Assert.AreEqual(0f, coin.GetPixel(0, 0).a, 1e-3f, "round");
            }
            finally
            {
                Object.Destroy(coin);
            }
        }

        [Test]
        public void W1_LookHint_LivesInWorkshopTexts()
        {
            _rig = new WorkshopRig();
            _rig.Idle(0.04f);
            Assert.AreEqual("마우스: 둘러보기", WorkshopTexts.LookHint);
            Assert.IsTrue(_rig.Shows(WorkshopTexts.LookHint));
        }

        [Test]
        public void Juice_Settlement_FadesToBlack_ThenTheMorningFadesIn()
        {
            _rig = new WorkshopRig();
            _rig.Idle(0.04f);
            Assert.AreEqual(0f, _rig.Gui.SleepFadeAlpha, "no fade while walking");
            _rig.Place(-1.5, 1.5);
            _rig.Key(GameKeys.Interact);
            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.Settlement, _rig.Flow.Overlay);
            float first = _rig.Gui.SleepFadeAlpha;
            Assert.That(first, Is.InRange(0.55f, 0.7f), "starts at the normal backdrop");
            _rig.Idle(OrigamiGui.NightFadeSeconds + 0.04f);
            Assert.AreEqual(1f, _rig.Gui.SleepFadeAlpha, 1e-4f, "black behind the settlement");
            _rig.Key(GameKeys.Enter);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.AreEqual(2, _rig.Snap.Day);
            Assert.Greater(_rig.Gui.SleepFadeAlpha, 0.95f, "the morning starts black");
            _rig.Idle(OrigamiGui.WakeFadeSeconds * 0.5f);
            float mid = _rig.Gui.SleepFadeAlpha;
            Assert.That(mid, Is.InRange(0.05f, 0.95f), "fading in");
            _rig.Idle(OrigamiGui.WakeFadeSeconds * 0.5f + 0.04f);
            Assert.AreEqual(0f, _rig.Gui.SleepFadeAlpha, 1e-5f, "clear after " + OrigamiGui.WakeFadeSeconds + " s");
        }

        [Test]
        public void Juice_TheShotHookSleepsWithoutAnyFade()
        {
            _rig = new WorkshopRig();
            _rig.Idle(0.04f);
            _rig.App.DebugApplyState(false, false, 3);
            for (int i = 0; i < 3; i++)
            {
                _rig.Idle(0.02f);
                Assert.AreEqual(0f, _rig.Gui.SleepFadeAlpha, "frame " + i + ": a shot is never darkened");
            }
            Assert.AreEqual(3, _rig.Snap.Day);
        }

        [Test]
        public void Juice_MoneyPops_WhenItChanges_AndTheCoinSpinsWhenItGrows()
        {
            _rig = new WorkshopRig();
            _rig.Idle(0.04f);
            Assert.AreEqual(-1f, _rig.Gui.MoneyPopProgress, "idle");
            _rig.Sit();
            _rig.Key(GameKeys.TakeSheet);   // tutorial sheet: free, no change
            _rig.Idle(0.02f);
            Assert.AreEqual(-1f, _rig.Gui.MoneyPopProgress);
            Assert.IsTrue(_rig.Flow.Discard().Accepted);
            _rig.Key(GameKeys.TakeSheet);   // 2 coins
            Assert.AreEqual(18, _rig.Snap.Money);
            Assert.GreaterOrEqual(_rig.Gui.MoneyPopProgress, 0f, "pop on the frame the money changed");
            Assert.IsFalse(_rig.Gui.CoinSpinning, "spending does not spin the coin");
            _rig.Idle(OrigamiGui.MoneyPopSeconds + 0.04f);
            Assert.AreEqual(-1f, _rig.Gui.MoneyPopProgress, "short: done after " + OrigamiGui.MoneyPopSeconds + " s");

            // A sale: the pop waits under the settlement overlay and plays when the HUD is back.
            Assert.IsTrue(_rig.Flow.Discard().Accepted, "clear the bought sheet before the sale");
            _rig.Ref(ModelIds.Plane);   // 18 → 16 (sheet), sold tonight for 13 → 29
            Assert.AreEqual(16, _rig.Snap.Money);
            _rig.Night();
            Assert.AreEqual(29, _rig.Snap.Money);
            Assert.AreEqual(Overlay.None, _rig.Flow.Overlay);
            Assert.GreaterOrEqual(_rig.Gui.MoneyPopProgress, 0f, "pop after the night's sales");
            Assert.IsTrue(_rig.Gui.CoinSpinning, "the coin spins when the money grew");
        }

        [Test]
        public void W3_CursorGuard_ReappliesTheLock_WhenItDriftsBehindOurBack()
        {
            Assert.IsTrue(OrigamiGui.CursorDrifted(true, CursorLockMode.None));
            Assert.IsTrue(OrigamiGui.CursorDrifted(true, CursorLockMode.Confined));
            Assert.IsFalse(OrigamiGui.CursorDrifted(true, CursorLockMode.Locked));
            Assert.IsTrue(OrigamiGui.CursorDrifted(false, CursorLockMode.Locked));
            Assert.IsFalse(OrigamiGui.CursorDrifted(false, CursorLockMode.None));
            Assert.IsFalse(OrigamiGui.CursorDrifted(false, CursorLockMode.Confined));

            _rig = new WorkshopRig();
            _rig.Idle(0.04f);
            Assert.IsTrue(_rig.App.CursorLocked, "walking: locked");
            int before = _rig.Gui.CursorReapplyCount;
            Cursor.lockState = CursorLockMode.None;   // e.g. the editor released it
            _rig.Idle(0.02f);
            Assert.Greater(_rig.Gui.CursorReapplyCount, before, "re-applied although the app's wanted lock did not change");
        }
    }
}
