using System.Collections;
using NUnit.Framework;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;
using UnityEngine.TestTools;

namespace SpiritDepths.Tests.PlayMode.Screens
{
    /// <summary>
    /// The code-built skin (AD-32): styles and textures are made on the first Get and cached; Release destroys the textures. The
    /// skin is built without GUI.skin, so Get runs outside OnGUI here (batch-mode editors never call OnGUI). How it looks is
    /// checked on the CI player capture (title.png, game.png).
    /// </summary>
    public class UiSkinTests
    {
        private UiSkin _skin;

        [TearDown]
        public void TearDown()
        {
            _skin?.Release();
            _skin = null;
            GameApp.Shutdown();
        }

        [UnityTest]
        public IEnumerator AD32_GetCachesStylesAndReleaseDestroysTheTextures()
        {
            _skin = new UiSkin();
            Assert.AreEqual(0, _skin.TextureCount, "nothing is made before the first Get");
            GUIStyle card = _skin.Get(UiItemKind.Panel, UiStyles.Card, null, 16);
            Assert.IsNotNull(card);
            Assert.AreSame(card, _skin.Get(UiItemKind.Panel, UiStyles.Card, null, 16), "cached per (kind, style, size)");
            Assert.AreNotSame(card, _skin.Get(UiItemKind.Panel, UiStyles.Card, null, 24), "another font size → another style");
            Assert.AreEqual(16, card.fontSize);
            Assert.IsNotNull(card.normal.background, "generated panel texture");
            Assert.IsNull(_skin.Get(UiItemKind.Icon, 0, null, 16), "icons need no style");
            Assert.IsNotNull(_skin.Get(UiItemKind.Button, UiStyles.Card, null, 16), "a style of another kind → that kind's default");
            Assert.IsNotNull(_skin.Get(UiItemKind.Label, 99, null, 16), "unknown number → default");
            Assert.IsNotNull(_skin.Get(UiItemKind.Bar, UiStyles.BarFrameDanger, null, 16));
            // 067 (P-52, spec change): fixed up sizes instead of the 2.2× multiplier — the title logo is the 16 up banner (32 px at U 2).
            Assert.AreEqual(UiZoom.FontPx(UiFont.Banner, 2), _skin.Get(UiItemKind.Label, UiStyles.Heading, null, 16).fontSize, "per-style up size only");
            Assert.AreEqual(32, _skin.Get(UiItemKind.Label, UiStyles.Heading, null, 16).fontSize);

            Texture2D tex = card.normal.background;
            int made = _skin.TextureCount;
            Assert.Greater(made, 0);
            Assert.Greater(_skin.StyleCount, 0);
            _skin.Release();
            Assert.AreEqual(0, _skin.TextureCount);
            Assert.AreEqual(0, _skin.StyleCount);
            Assert.AreEqual(1, _skin.Releases);
            yield return null;   // Object.Destroy runs at the end of the frame
            Assert.IsTrue(tex == null, "the released texture is destroyed");

            Assert.IsNotNull(_skin.Get(UiItemKind.Panel, UiStyles.Card, null, 16), "Get after Release builds again");
            Assert.Greater(_skin.TextureCount, 0);
        }

        [Test]
        public void AD32_TexturesAreSharedBetweenStyles()
        {
            _skin = new UiSkin();
            _skin.Get(UiItemKind.Panel, UiStyles.Default, null, 16);
            int after = _skin.TextureCount;
            _skin.Get(UiItemKind.Panel, UiStyles.Info, null, 16);
            _skin.Get(UiItemKind.Panel, UiStyles.Default, null, 20);
            Assert.AreEqual(after, _skin.TextureCount, "same panel texture for the same look");
            // 067 (P-51): the panels share the window chrome piece upscaled ×U ("window@2" at U 2: 16 and 20 px body text → U 2).
            Texture2D t = _skin.TextureNamed("window@2");
            Assert.IsNotNull(t);
            Assert.AreEqual(FilterMode.Point, t.filterMode);
        }

        [UnityTest]
        public IEnumerator AD32_ScreensInstallPutsTheSkinAndUiRootReleasesIt()
        {
            GameApp app = AppRig.Boot();
            var skin = app.Services.Ui.Skin as UiSkin;
            Assert.IsNotNull(skin, "ScreensInstall: s.Ui.Skin = new UiSkin()");
            skin.Get(UiItemKind.Button, UiStyles.Primary, null, app.Services.Ui.FontSize);
            Assert.Greater(skin.TextureCount, 0);
            GameApp.Shutdown();
            yield return null;   // UiRoot.OnDestroy → Skin.Release
            Assert.AreEqual(1, skin.Releases);
            Assert.AreEqual(0, skin.TextureCount);
        }
    }
}
