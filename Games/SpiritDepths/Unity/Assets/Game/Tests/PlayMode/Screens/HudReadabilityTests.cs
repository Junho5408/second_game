using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.Testing;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// HUD readability after the first CI capture (SPIRITDEPTHS-028): bar texts contrast with every bar colour (WCAG 2 contrast
    /// ratio ≥ 4.5:1, computed from the skin's text colour and the generated fill/track texture pixels) and carry a 1 px shadow;
    /// the bottom-bar button labels fit on one line at the five layout sizes (conservative width estimate — the real glyph
    /// widths depend on the OS font, which batch mode may not have).
    /// </summary>
    public class HudReadabilityTests
    {
        private UiSkin _skin;

        [TearDown]
        public void TearDown()
        {
            _skin?.Release();
            _skin = null;
            GameApp.Shutdown();
        }

        private static readonly int[] FillStyles =
        {
            // 067 (P-54, spec change): the experience bar (#A88AF0, 64×2 up) carries no text any more — FillExp is not in the list.
            UiStyles.FillLight, UiStyles.FillLightDim, UiStyles.FillHp, UiStyles.FillHpLow, UiStyles.FillDanger,
        };

        /// <summary>WCAG 2 relative luminance of an sRGB colour (alpha ignored).</summary>
        private static double Luminance(Color c)
        {
            double Lin(float v) => v <= 0.03928 ? v / 12.92 : System.Math.Pow((v + 0.055) / 1.055, 2.4);
            return 0.2126 * Lin(c.r) + 0.7152 * Lin(c.g) + 0.0722 * Lin(c.b);
        }

        private static double Contrast(Color a, Color b)
        {
            double la = Luminance(a), lb = Luminance(b);
            return (System.Math.Max(la, lb) + 0.05) / (System.Math.Min(la, lb) + 0.05);
        }

        /// <summary>The fill colour of a generated texture (the centre pixel: a Solid fill, or the inside of a Bordered frame).</summary>
        private static Color FillOf(GUIStyle s)
        {
            Texture2D t = s.normal.background;
            Assert.IsNotNull(t, "generated texture");
            return t.GetPixel(t.width / 2, t.height / 2);
        }

        [TestCase(16)]
        [TestCase(13)]
        [TestCase(24)]
        public void T028_BarTextContrastsWithEveryBarColour(int fs)
        {
            _skin = new UiSkin();
            GUIStyle text = _skin.Get(UiItemKind.Label, UiStyles.BarText, null, fs);
            Color ink = text.normal.textColor;
            foreach (int style in FillStyles)
            {
                Color fill = FillOf(_skin.Get(UiItemKind.Panel, style, null, fs));
                double cr = Contrast(ink, fill);
                Assert.GreaterOrEqual(cr, 4.5, "bar text " + ink + " on fill style " + style + " " + fill + ": " + cr.ToString("0.00") + ":1");
            }
            foreach (int frame in new[] { UiStyles.BarFrame, UiStyles.BarFrameDanger })
            {
                Color track = FillOf(_skin.Get(UiItemKind.Bar, frame, null, fs));
                double cr = Contrast(ink, track);
                Assert.GreaterOrEqual(cr, 4.5, "bar text on the empty track (style " + frame + "): " + cr.ToString("0.00") + ":1");
            }

            // The shadow: darker than every fill, same size and anchor, its text moved 1 px right and 1 px down.
            GUIStyle shadow = _skin.Get(UiItemKind.Label, UiStyles.BarTextShadow, null, fs);
            foreach (int style in FillStyles)
                Assert.Less(Luminance(shadow.normal.textColor), Luminance(FillOf(_skin.Get(UiItemKind.Panel, style, null, fs))), "shadow on " + style);
            Assert.AreEqual(text.fontSize, shadow.fontSize);
            Assert.AreEqual(text.alignment, shadow.alignment);
            Assert.AreEqual(text.fontStyle, shadow.fontStyle);
            int u = System.Math.Max(1, fs / 8);   // 067 (P-52): the shadow is 1 up = U screen pixels
            Assert.AreEqual(2 * u, (shadow.padding.left - shadow.padding.right) - (text.padding.left - text.padding.right), "1 up right (centred)");
            Assert.AreEqual(2 * u, (shadow.padding.top - shadow.padding.bottom) - (text.padding.top - text.padding.bottom), "1 up down (centred)");
        }

        /// <summary>067 (P-52 AC-01 part, spec change — was "the light gauge text is drawn with its shadow"): the light value is a
        /// pixel-font number (PixelText picture with its 1 up shadow) drawn after the gauge fill, inside the light row.</summary>
        [Test]
        public void T028_P52_TheLightValueIsAPixelNumberDrawnOverTheRow()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 4);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = AppRig.Attach(app, b);
            if (!AppRig.ScreensInstalled(app)) Assert.Ignore("screens not installed");
            UiItem light = app.Services.Ui.Find(UiNames.HudLight);
            UiItem number = app.Services.Ui.Find(UiNames.HudLightNumber);
            Assert.IsNotNull(light);
            Assert.IsNotNull(number);
            Assert.AreEqual(HudTexts.LightText(s.World), light.Text, "the row keeps the value as data and tooltip");
            Assert.AreEqual(HudTexts.LightText(s.World), light.Tooltip);
            Assert.IsTrue(app.Services.PixelText.Owns(number.Sprite), "drawn with the pixel font");
            StringAssert.Contains(s.World.Light.ToString(System.Globalization.CultureInfo.InvariantCulture), number.Text);
            Assert.IsTrue(number.Rect.xMin >= light.Rect.xMin && number.Rect.yMin >= light.Rect.yMin && number.Rect.xMax <= light.Rect.xMax &&
                          number.Rect.yMax <= light.Rect.yMax, "inside the light row: " + number.Rect + " in " + light.Rect);
            IReadOnlyList<UiItem> items = app.Services.Ui.Items;
            int at = -1, row = -1;
            for (int i = 0; i < items.Count; i++)
            {
                if (ReferenceEquals(items[i], number)) at = i;
                if (ReferenceEquals(items[i], light)) row = i;
            }
            Assert.Greater(at, row, "the number is drawn over the row");
        }

        /// <summary>
        /// Conservative one-line width: Hangul and other non-ASCII characters 1 em (Korean fonts draw Hangul narrower than or at
        /// 1 em — Malgun Gothic about 0.9), ASCII 0.65 em, space 0.35 em.
        /// </summary>
        private static float MaxTextWidth(string text, int fontSize)
        {
            float em = 0f;
            foreach (char c in text) em += c == ' ' ? 0.35f : (c < 0x80 ? 0.65f : 1f);
            return em * fontSize;
        }

        /// <summary>067 (P-53, spec change — was "bar button labels fit on one line"): the toolbar buttons are 20×20 up icon buttons (no
        /// label — the name is the §16.7 tooltip) in the Tool style, 2 up apart, at the five layout sizes.</summary>
        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1280, 800)]
        [TestCase(1024, 768)]
        public void T028_P53_ToolbarButtonsAre20UpIconButtons(int w, int h)
        {
            int u = UiZoom.U(w, h);
            IReadOnlyDictionary<string, Rect> hud = UiLayout.Hud(w, h);
            Rect prev = default;
            for (int i = 0; i < UiLayout.HudButtons.Count; i++)
            {
                Rect r = hud[UiLayout.HudButtons[i]];
                Assert.AreEqual(20f * u, r.width, UiLayout.HudButtons[i]);
                Assert.AreEqual(20f * u, r.height, UiLayout.HudButtons[i]);
                if (i > 0) Assert.AreEqual(2f * u, r.x - prev.xMax, "2 up apart");
                prev = r;
            }
        }

        [Test]
        public void T028_P53_TheHudButtonsUseTheToolStyleWithTooltips()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 4);
            b.Hero("sparknut", 1, 2, 2);
            AppRig.Attach(app, b);
            if (!AppRig.ScreensInstalled(app)) Assert.Ignore("screens not installed");
            var tips = new Dictionary<string, string>
            {
                { UiNames.HudBtnWait, "기다리기 (Space) · 길게: 쉬기" }, { UiNames.HudBtnRest, "쉬기 (Z)" }, { UiNames.HudBtnSearch, "찾기 (F)" },
                { UiNames.HudBtnBag, "가방 (I)" }, { UiNames.HudBtnMenu, "메뉴 (Esc)" },
            };
            foreach (string name in UiLayout.HudButtons)
            {
                UiItem it = app.Services.Ui.Find(name);
                Assert.IsNotNull(it, name);
                Assert.AreEqual(UiStyles.Tool, it.Style, name);
                Assert.AreEqual(tips[name], it.Tooltip, name);
            }
        }
    }
}
