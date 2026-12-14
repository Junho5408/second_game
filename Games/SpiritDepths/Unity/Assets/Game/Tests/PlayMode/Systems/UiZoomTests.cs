using NUnit.Framework;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// IC-21h <see cref="UiZoom"/> (SPIRITDEPTHS-058): the integer UI zoom of P-50 — the thirteen screen sizes of the P-50 table
    /// (P-50 AC-01), the P-60 board safe area and the P-52 text sizes. Pure functions of the screen size.
    /// </summary>
    public class UiZoomTests
    {
        [TestCase(1280, 720, 2, 640, 360, 80, 0)]
        [TestCase(1920, 1080, 3, 640, 360, 80, 0)]
        [TestCase(1024, 720, 2, 512, 360, 16, 0)]
        [TestCase(2560, 1440, 4, 640, 360, 80, 0)]
        [TestCase(800, 600, 1, 800, 600, 160, 120)]
        [TestCase(1280, 700, 2, 640, 350, 80, -5)]
        [TestCase(1366, 697, 2, 683, 348, 101, -6)]
        [TestCase(1280, 688, 2, 640, 344, 80, -8)]
        [TestCase(1280, 687, 1, 1280, 687, 400, 163)]
        [TestCase(1600, 900, 2, 800, 450, 160, 45)]
        [TestCase(1920, 1017, 2, 960, 508, 240, 74)]
        [TestCase(960, 540, 1, 960, 540, 240, 90)]
        [TestCase(900, 1080, 1, 900, 1080, 210, 360)]
        public void P50_AC01_TheThirteenSizesOfTheTable(int w, int h, int u, int vw, int vh, int ox, int oy)
        {
            Assert.AreEqual(u, UiZoom.U(w, h), "U");
            Assert.AreEqual(new Vector2Int(vw, vh), UiZoom.Virtual(w, h), "virtual screen");
            Assert.AreEqual(new Vector2Int(ox, oy), UiZoom.FrameOrigin(w, h), "frame origin");
            RectInt frame = UiZoom.Frame(w, h);
            Assert.AreEqual(ox * u, frame.x);
            Assert.AreEqual(oy * u, frame.y);
            Assert.AreEqual(480 * u, frame.width);
            Assert.AreEqual(360 * u, frame.height);
        }

        /// <summary>P-50: sizes below 480 × 344 (unsupported) still use U = 1 and do not throw; 0 × 0 too.</summary>
        [TestCase(400, 300)]
        [TestCase(0, 0)]
        [TestCase(479, 343)]
        public void P50_UnsupportedSizesUseOne(int w, int h)
        {
            Assert.AreEqual(1, UiZoom.U(w, h));
            Assert.AreEqual(new Vector2Int(w, h), UiZoom.Virtual(w, h));
            Rect safe = UiZoom.BoardSafeArea(w, h);
            Assert.GreaterOrEqual(safe.width, 0f);
            Assert.GreaterOrEqual(safe.height, 0f);
        }

        /// <summary>P-60: the safe area is (0, 28, Vw − 34, Vh − 60) up in screen pixels.</summary>
        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(1366, 697)]
        [TestCase(800, 600)]
        public void P60_SafeAreaIsTheVirtualRectangleTimesU(int w, int h)
        {
            int u = UiZoom.U(w, h);
            Vector2Int v = UiZoom.Virtual(w, h);
            Assert.AreEqual(new Rect(0f, 28f * u, (v.x - 34) * u, (v.y - 60) * u), UiZoom.BoardSafeArea(w, h));
        }

        /// <summary>IC-21h / review 057 R-22r: the old <c>UiLayout.BoardSafeArea</c> only forwards to UiZoom until 067 removes it
        /// (kept here, not in GP/Board, so 067 can delete both together).</summary>
        [TestCase(1280, 720)]
        [TestCase(1024, 768)]
        public void IC21h_UiLayoutSafeAreaForwardsToUiZoom(int w, int h) =>
            Assert.AreEqual(UiZoom.BoardSafeArea(w, h), SpiritDepths.Runtime.UI.UiLayout.BoardSafeArea(w, h));

        /// <summary>P-52: Body 8, Small 7 (8 at U 1), Title 10, Banner 16 up × U.</summary>
        [Test]
        public void P52_FontSizesAreWholeUpTimesU()
        {
            Assert.AreEqual(16, UiZoom.FontPx(UiFont.Body, 2));
            Assert.AreEqual(14, UiZoom.FontPx(UiFont.Small, 2));
            Assert.AreEqual(8, UiZoom.FontPx(UiFont.Small, 1));
            Assert.AreEqual(30, UiZoom.FontPx(UiFont.Title, 3));
            Assert.AreEqual(64, UiZoom.FontPx(UiFont.Banner, 4));
            Assert.AreEqual(8, UiZoom.FontPx(UiFont.Body, 0), "u < 1 counts as 1");
        }
    }
}
