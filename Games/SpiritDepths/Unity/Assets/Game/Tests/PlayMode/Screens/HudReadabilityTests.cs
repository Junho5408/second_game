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
            UiStyles.FillLight, UiStyles.FillLightDim, UiStyles.FillExp, UiStyles.FillHp, UiStyles.FillHpLow, UiStyles.FillDanger,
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
            Assert.AreEqual(2, (shadow.padding.left - shadow.padding.right) - (text.padding.left - text.padding.right), "1 px right (centred)");
            Assert.AreEqual(2, (shadow.padding.top - shadow.padding.bottom) - (text.padding.top - text.padding.bottom), "1 px down (centred)");
        }

        [Test]
        public void T028_TheLightGaugeTextIsDrawnWithItsShadowOverTheFill()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 4);
            b.Hero("sparknut", 1, 2, 2);
            GameSession s = AppRig.Attach(app, b);
            if (!AppRig.ScreensInstalled(app)) Assert.Ignore("screens not installed");
            UiItem light = app.Services.Ui.Find(UiNames.HudLight);
            Assert.IsNotNull(light);
            IReadOnlyList<UiItem> items = app.Services.Ui.Items;
            int fill = -1, shadow = -1, text = -1;
            for (int i = 0; i < items.Count; i++)
            {
                UiItem it = items[i];
                if (it.Rect != light.Rect && !(it.Kind == UiItemKind.Panel && it.Style == UiStyles.FillLight)) continue;
                if (it.Kind == UiItemKind.Panel && it.Style == UiStyles.FillLight && fill < 0) fill = i;
                if (it.Kind == UiItemKind.Label && it.Style == UiStyles.BarTextShadow && shadow < 0) shadow = i;
                if (it.Kind == UiItemKind.Label && it.Style == UiStyles.BarText && text < 0) text = i;
            }
            Assert.GreaterOrEqual(fill, 0, "light fill");
            Assert.Greater(shadow, fill, "the shadow is drawn over the fill");
            Assert.Greater(text, shadow, "the text is drawn over its shadow");
            Assert.AreEqual(HudTexts.LightText(s.World), items[text].Text);
            Assert.AreEqual(items[text].Text, items[shadow].Text);
            Assert.AreEqual(light.Rect, items[text].Rect);
            Assert.AreEqual(light.Rect, items[shadow].Rect, "same rectangle — the style moves the shadow, so it never leaves the screen");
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

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1024, 720)]
        [TestCase(1280, 800)]
        [TestCase(1024, 768)]
        public void T028_BottomBarButtonLabelsFitOnOneLine(int w, int h)
        {
            _skin = new UiSkin();
            GUIStyle style = _skin.Get(UiItemKind.Button, UiStyles.BarButton, null, UiRoot.FontSizeFor(w, h));
            Assert.IsFalse(style.wordWrap, "a bar button never wraps");
            Assert.AreEqual(TextAnchor.MiddleCenter, style.alignment);
            IReadOnlyDictionary<string, Rect> hud = UiLayout.Hud(w, h);
            var labels = new Dictionary<string, string>
            {
                { UiNames.HudBtnWait, HudLayer.WaitText }, { UiNames.HudBtnRest, HudLayer.RestText }, { UiNames.HudBtnSearch, HudLayer.SearchText },
                { UiNames.HudBtnBag, HudLayer.BagText }, { UiNames.HudBtnMenu, HudLayer.MenuText },
            };
            Assert.AreEqual(UiLayout.HudButtons.Count, labels.Count);
            foreach (string name in UiLayout.HudButtons)
            {
                Rect r = hud[name];
                string label = labels[name];
                float room = r.width - style.padding.horizontal;
                float need = MaxTextWidth(label, style.fontSize);
                Assert.LessOrEqual(need, room, "'" + label + "' (" + need + " px) does not fit " + name + " (" + room + " px inside) at " + w + "x" + h);
                Assert.LessOrEqual(1.5f * style.fontSize + style.padding.vertical, r.height, name + " is too low for one line at " + w + "x" + h);
            }
        }

        [Test]
        public void T028_TheHudButtonsUseTheOneLineBarStyle()
        {
            GameApp app = AppRig.Boot();
            var b = new ScenarioBuilder(AppRig.Db(app));
            b.RoomKnown(8, 4);
            b.Hero("sparknut", 1, 2, 2);
            AppRig.Attach(app, b);
            if (!AppRig.ScreensInstalled(app)) Assert.Ignore("screens not installed");
            foreach (string name in UiLayout.HudButtons)
            {
                UiItem it = app.Services.Ui.Find(name);
                Assert.IsNotNull(it, name);
                Assert.AreEqual(UiStyles.BarButton, it.Style, name);
            }
            Assert.AreEqual(HudLayer.WaitText, app.Services.Ui.Find(UiNames.HudBtnWait).Text);
        }
    }
}
