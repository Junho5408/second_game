using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SpiritDepths.Core.Media;
using SpiritDepths.Runtime.Systems;
using UnityEngine;
using UnityEngine.TestTools;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>Pixel art → sprites (ARCHITECTURE §9) with inline DS-30 art (P13 data is not needed).</summary>
    public class SpriteBankTests
    {
        // 2×3, two frames; top row "k.", '1' recolourable.
        private const string Art =
            "{\"version\": 1, \"palette\": {\".\": null, \"k\": \"#102030\", \"1\": \"#FF0000\"}, \"recolor\": [\"1\"], \"sprites\": [" +
            "{\"id\": \"creature_test\", \"w\": 2, \"h\": 3, \"frames\": [[\"k.\", \"11\", \"kk\"], [\"..\", \"k.\", \"11\"]]}," +
            "{\"id\": \"item_charm_template\", \"w\": 4, \"h\": 4, \"frames\": [[\"kkkk\", \"k..k\", \"k..k\", \"kkkk\"]]}," +
            "{\"id\": \"glyph_dot\", \"w\": 2, \"h\": 2, \"frames\": [[\"11\", \"11\"]]}]}";

        private SpriteBank _bank;

        [TearDown]
        public void TearDown()
        {
            _bank?.Destroy();
            _bank = null;
        }

        private static Color32 C(Color c) => c;

        [Test]
        public void P12_SpriteFromPixelArtIsPointFilteredAndUpright()
        {
            _bank = new SpriteBank(PixelArtLibrary.Parse(Art));
            Sprite s = _bank.Get("creature_test");
            Assert.IsNotNull(s);
            Texture2D t = s.texture;
            Assert.AreEqual(2, t.width);
            Assert.AreEqual(3, t.height);
            Assert.AreEqual(FilterMode.Point, t.filterMode);
            // Texture rows are bottom first: the art's top row ("k.") is texture row 2.
            Color32 topLeft = C(t.GetPixel(0, 2));
            Assert.AreEqual(0x10, topLeft.r);
            Assert.AreEqual(0x20, topLeft.g);
            Assert.AreEqual(0x30, topLeft.b);
            Assert.AreEqual(255, topLeft.a);
            Assert.AreEqual(0, C(t.GetPixel(1, 2)).a, "'.' is transparent");
            Assert.AreSame(s, _bank.Get("creature_test"), "cached");
            Assert.AreNotSame(s, _bank.Get("creature_test", 1), "frame 2");
            Assert.AreSame(s, _bank.Get("creature_test", 2), "frames wrap around");
            Assert.AreEqual(2, _bank.FrameCount("creature_test"));
        }

        [Test]
        public void P12_RecolorAndComposite()
        {
            _bank = new SpriteBank(PixelArtLibrary.Parse(Art));
            var blue = new Dictionary<char, uint> { { '1', 0x0000FFFFu } };
            Sprite r = _bank.GetRecolored("creature_test", 0, blue, "blue");
            Color32 px = C(r.texture.GetPixel(0, 1));   // middle row "11"
            Assert.AreEqual(0, px.r);
            Assert.AreEqual(255, px.b);
            Assert.AreSame(r, _bank.GetRecolored("creature_test", 0, blue, "blue"));

            Sprite charm = _bank.GetComposite("item_charm_template", "glyph_dot");
            Assert.IsNotNull(charm);
            Assert.AreEqual(255, C(charm.texture.GetPixel(1, 1)).r, "glyph drawn in the middle");
            Assert.AreEqual(0x10, C(charm.texture.GetPixel(0, 0)).r, "paper border kept");
        }

        [Test]
        public void P12_MissingPictureGivesNullOneWarningAndAPlaceholder()
        {
            _bank = new SpriteBank(PixelArtLibrary.Parse(Art));
            LogAssert.Expect(LogType.Warning, new Regex(@"\[SpriteBank\] picture 'creature_nope' missing"));
            Assert.IsNull(_bank.Get("creature_nope"));
            Assert.IsNull(_bank.Get("tile_moss_wall"), "second missing id: no second warning");
            LogAssert.NoUnexpectedReceived();   // review L5
            CollectionAssert.Contains(_bank.MissingKeys, "creature_nope");
            CollectionAssert.Contains(_bank.MissingKeys, "tile_moss_wall");
            Sprite p = _bank.Placeholder(16, new Color32(0xF2, 0x6B, 0x3A, 0xFF), 'S');
            Assert.IsNotNull(p);
            Assert.AreEqual(16, p.texture.width);
            Assert.AreSame(p, _bank.Placeholder(16, new Color32(0xF2, 0x6B, 0x3A, 0xFF), 'S'));
            Assert.IsNotNull(_bank.GlyphSprite('7'));
        }

        [Test]
        public void P12_EmptyBankNeverThrows()
        {
            _bank = new SpriteBank(null);
            Assert.AreEqual(0, _bank.Library.Sprites.Count);
            LogAssert.Expect(LogType.Warning, new Regex(@"\[SpriteBank\]"));
            Assert.IsNull(_bank.Get("creature_sparknut"));
            Assert.IsNull(_bank.GetComposite("item_charm_template", "glyph_dot"));
            Assert.IsNull(_bank.RenderPixels(null, 0, out _, out _));
            Assert.AreEqual(0, _bank.FrameCount("x"));
        }

        [UnityTest]
        public IEnumerator P12_DestroyReleasesTextures()
        {
            _bank = new SpriteBank(PixelArtLibrary.Parse(Art));
            Sprite s = _bank.Get("creature_test");
            Texture2D t = s.texture;
            Assert.Greater(_bank.TextureCount, 0);
            _bank.Destroy();
            yield return null;
            Assert.IsTrue(t == null, "texture destroyed");
            Assert.IsTrue(s == null, "sprite destroyed");
            Assert.AreEqual(0, _bank.TextureCount);
        }
    }
}
