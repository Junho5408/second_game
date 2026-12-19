using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Media;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Runtime.UI;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Systems
{
    /// <summary>
    /// SPIRITDEPTHS-067 kit pieces, pure functions: the P-51 chrome pieces and the CPU 9-slice (AD-78), the P-52 pixel font glyphs and
    /// the pixel number cache, the P-60 log wrapping (<see cref="LogLayout"/>), and the P-52 text sizes per style.
    /// </summary>
    public class PixelKitTests
    {
        private PixelTextCache _cache;
        private UiSkin _skin;

        [TearDown]
        public void TearDown()
        {
            if (_cache != null) _cache.Release();
            _cache = null;
            if (_skin != null) _skin.Release();
            _skin = null;
        }

        private static string Hex(Color32 c) => c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2") + c.a.ToString("X2");

        // ------------------------------------------------------------------ P-51 chrome

        /// <summary>P-51 piece sizes and 9-slice borders (up): window 16(5), buttons 8(3), slot 10(3), tag 12(3), toast 8(3), bar 6(2).</summary>
        [TestCase(ChromePiece.Window, 16, 5)]
        [TestCase(ChromePiece.Button, 8, 3)]
        [TestCase(ChromePiece.ButtonDown, 8, 3)]
        [TestCase(ChromePiece.ButtonOff, 8, 3)]
        [TestCase(ChromePiece.Slot, 10, 3)]
        [TestCase(ChromePiece.Tag, 12, 3)]
        [TestCase(ChromePiece.Toast, 8, 3)]
        [TestCase(ChromePiece.Bar, 6, 2)]
        public void P51_PieceSizesAndBorders(ChromePiece piece, int size, int border)
        {
            Assert.AreEqual(size, UiChrome.Size(piece));
            Assert.AreEqual(border, UiChrome.Border(piece));
            Assert.AreEqual(size * size, UiChrome.Pixels(piece).Length);
        }

        /// <summary>The top-first pixels of the background the skin draws for (Panel, <paramref name="style"/>) at font size 16 (U 2).</summary>
        private static Color32[] DrawnBackground(UiSkin skin, int style, out int n, out int border)
        {
            GUIStyle st = skin.Get(UiItemKind.Panel, style, null, 16);
            Texture2D bg = st.normal.background;
            n = bg.width;
            border = st.border.left;
            return UiChrome.FlipRows(bg.GetPixels32(), n);
        }

        /// <summary>
        /// P-51 AC-03 (CPU compose, AD-78; review 067 F-13 — the texture the skin really draws, not the colour table): the window style's
        /// background (the piece ×U) drawn 9-slice with the style's border into a 280×200 px frame at U = 2: the inside is #1F1B2A opaque,
        /// the top-left light seed's centre #FFF4C8 at up (2, 2) — the corner keeps its size (border × U), so the seed centre is the 2×2 px
        /// block at (4..5, 4..5). The four bevel colours run from the outside in.
        /// </summary>
        [Test]
        public void P51_AC03_WindowChromeComposesToTheFillAndTheSeedCentre()
        {
            const int u = 2, w = 280, h = 200;
            _skin = new UiSkin();
            Color32[] drawn = DrawnBackground(_skin, UiStyles.Modal, out int n, out int border);
            Assert.AreEqual(16 * u, n, "the window piece ×U");
            Assert.AreEqual(5 * u, border, "9-slice border 5 up");
            Color32[] px = NineSlice.Compose(drawn, n, border, 1, w, h);
            Assert.AreEqual(w * h, px.Length);
            Assert.AreEqual("1F1B2AFF", Hex(px[(h / 2) * w + w / 2]), "window fill");
            Assert.AreEqual("1F1B2AFF", Hex(px[(5 * u) * w + 5 * u]), "the fill starts right after the 5 up border");
            for (int dy = 0; dy < u; dy++)
            {
                for (int dx = 0; dx < u; dx++) Assert.AreEqual("FFF4C8FF", Hex(px[(2 * u + dy) * w + 2 * u + dx]), "seed centre");
            }
            Assert.AreEqual("FFD98AFF", Hex(px[(2 * u) * w + 1 * u]), "seed arm");
            Assert.AreEqual("463B2CFF", Hex(px[0]), "outer ring: the darkest bevel");
            Assert.AreEqual("2F2940FF", Hex(px[(4 * u) * w + w / 2]), "1 up inner line #2F2940");
            // the bottom-right corner keeps its seed too (corners are not stretched)
            Assert.AreEqual("FFF4C8FF", Hex(px[(h - 1 - 2 * u) * w + w - 1 - 2 * u]), "bottom-right seed centre");
            // the same pixels as the piece table composed at U (the fallback path, no art)
            Color32[] table = NineSlice.Compose(UiChrome.Pixels(ChromePiece.Window), 16, 5, u, w, h);
            for (int i = 0; i < px.Length; i += 97) Assert.AreEqual(Hex(table[i]), Hex(px[i]), "pixel " + i);
        }

        // 16×16 window art: outer 5 rings 'a', inside 'b' — distinct from the fallback colours
        private static string WindowArt()
        {
            var rows = new List<string>();
            for (int y = 0; y < 16; y++)
            {
                var sb = new System.Text.StringBuilder();
                for (int x = 0; x < 16; x++) sb.Append(x < 5 || y < 5 || x > 10 || y > 10 ? 'a' : 'b');
                rows.Add("\"" + sb + "\"");
            }
            return "{\"version\": 1, \"palette\": {\".\": null, \"a\": \"#102030\", \"b\": \"#405060\"}, \"sprites\": [" +
                   "{\"id\": \"ui_frame_window\", \"w\": 16, \"h\": 16, \"frames\": [[" + string.Join(", ", rows) + "]]}]}";
        }

        /// <summary>
        /// Review 067 F-13 (IC-21h <c>UiChrome.Piece(chromeId)</c>, 070's path): with DS-33 art for "ui_frame_window" the skin draws the art
        /// (×U) and <c>UiChrome.Piece</c> returns it; without art both give the code fallback; borders by id; an unknown id → null.
        /// </summary>
        [Test]
        public void F13_ChromeIsDrawnFromTheArtWhenPresent()
        {
            Assert.AreEqual(5, UiChrome.Border("ui_frame_window"));
            Assert.AreEqual(2, UiChrome.Border("ui_frame_bar"));
            Assert.AreEqual(0, UiChrome.Border("nope"));
            Assert.IsNull(UiChrome.Piece("nope"));
            Texture2D fallback = UiChrome.Piece("ui_frame_window");
            Assert.AreEqual(16, fallback.width);
            CollectionAssert.AreEqual(UiChrome.Pixels(ChromePiece.Window), UiChrome.FlipRows(fallback.GetPixels32(), 16), "no art → the fallback");
            Object.DestroyImmediate(fallback);

            var bank = new SpriteBank(PixelArtLibrary.Parse(WindowArt()));
            try
            {
                Assert.IsTrue(bank.Has("ui_frame_window"), "premise: the injected art has the window piece");
                Texture2D art = UiChrome.Piece("ui_frame_window", bank);
                Color32[] top = UiChrome.FlipRows(art.GetPixels32(), 16);
                Assert.AreEqual("102030FF", Hex(top[0]), "the art's ring");
                Assert.AreEqual("405060FF", Hex(top[8 * 16 + 8]), "the art's inside");
                Object.DestroyImmediate(art);

                _skin = new UiSkin { Art = bank };
                Color32[] drawn = DrawnBackground(_skin, UiStyles.Modal, out int n, out int border);
                Assert.AreEqual(32, n);
                Color32[] px = NineSlice.Compose(drawn, n, border, 1, 280, 200);
                Assert.AreEqual("405060FF", Hex(px[100 * 280 + 140]), "the skin draws the art's inside");
                Assert.AreEqual("102030FF", Hex(px[0]), "and its ring");
                _skin.Art = null;
                drawn = DrawnBackground(_skin, UiStyles.Modal, out n, out border);
                px = NineSlice.Compose(drawn, n, border, 1, 280, 200);
                Assert.AreEqual("1F1B2AFF", Hex(px[100 * 280 + 140]), "art removed → the fallback again");
            }
            finally
            {
                bank.Destroy();
            }
        }

        /// <summary>NineSlice.Compose of a 1×U upscale equals the plain upscale (no stretching when the target is the piece size × U).</summary>
        [Test]
        public void P51_NineSliceAtThePieceSizeIsTheUpscale()
        {
            Color32[] piece = UiChrome.Pixels(ChromePiece.Button);
            Color32[] up = NineSlice.Upscale(piece, 8, 3);
            Color32[] composed = NineSlice.Compose(piece, 8, 3, 3, 24, 24);
            for (int i = 0; i < up.Length; i++) Assert.AreEqual(Hex(up[i]), Hex(composed[i]), "pixel " + i);
        }

        /// <summary>P-51 colours: button fill #3A3350, top / bottom edges #6E6290 / #221E30, toast fill #1F1B2A α0.95 with #B5A47E border,
        /// slot #000000 α0.35, hover ring #FFE9A8 α0.6 over the piece, tag tint multiplies (white piece × tint).</summary>
        [Test]
        public void P51_ButtonToastSlotHoverAndTagColours()
        {
            Color32[] b = UiChrome.Pixels(ChromePiece.Button);
            Assert.AreEqual("3A3350FF", Hex(b[4 * 8 + 4]), "button fill");
            Assert.AreEqual("6E6290FF", Hex(b[1 * 8 + 2]), "top edge");
            Assert.AreEqual("221E30FF", Hex(b[6 * 8 + 5]), "bottom edge");
            Color32[] t = UiChrome.Pixels(ChromePiece.Toast);
            Assert.AreEqual("1F1B2AF2", Hex(t[4 * 8 + 4]), "toast fill α0.95");
            Assert.AreEqual("B5A47EFF", Hex(t[0]), "toast border");
            Color32[] s = UiChrome.Pixels(ChromePiece.Slot);
            Assert.AreEqual(Mathf.RoundToInt(0.35f * 255), s[5 * 10 + 5].a, "slot fill α0.35");
            Assert.AreEqual(0, s[5 * 10 + 5].r);
            Color32[] hover = UiChrome.Pixels(ChromePiece.Button, true);
            Assert.AreEqual(Hex(UiChrome.Over(b[0], new Color32(0xFF, 0xE9, 0xA8, 153))), Hex(hover[0]), "hover ring #FFE9A8 α0.6");
            Assert.AreEqual(Hex(b[4 * 8 + 4]), Hex(hover[4 * 8 + 4]), "the inside is untouched");
            Color32[] tag = UiChrome.Pixels(ChromePiece.Tag, false, UiPalette.TagDanger);
            Assert.AreEqual(Hex(new Color32((byte)(0xD6 * 0x8E / 255), (byte)(0xD6 * 0x3B / 255), (byte)(0xD6 * 0x6E / 255), 255)), Hex(tag[6 * 12 + 6]),
                "danger tag = piece × #8E3B6E");
        }

        /// <summary>
        /// P-51 fill alpha on the art path (087, review 070 R-4 route a): with the shipped bank (070's ui.json) the Slot piece's fill
        /// is #000000 α0.35 (a 89) and the Toast piece's fill keeps its RGB #1F1B2A at α0.95 (a 242) — as on the code fallback — while
        /// the outlines, the inner line / border and the window's light seed stay opaque. Checked on <c>UiChrome.DrawnPixels</c>, on the
        /// pieces composed 9-slice at U 2, and on the textures the skin really draws (the Slot and Toast styles).
        /// </summary>
        [Test]
        public void P51_TheShippedSlotAndToastArtKeepTheFillAlpha()
        {
            SpriteBank bank = SpriteBank.FromResources();
            try
            {
                Assert.IsTrue(bank.Has("ui_frame_slot") && bank.Has("ui_frame_toast") && bank.Has("ui_frame_window"), "premise: 070's art is shipped");

                Color32[] slot = UiChrome.DrawnPixels("ui_frame_slot", bank, out int ns);
                Assert.AreEqual(10, ns);
                Assert.AreEqual("00000059", Hex(slot[5 * 10 + 5]), "slot fill #000000 α0.35 (centre)");
                Assert.AreEqual("00000059", Hex(slot[2 * 10 + 2]), "slot fill #000000 α0.35 (its corner, next to the inner line)");
                Assert.AreEqual("2F2940FF", Hex(slot[1 * 10 + 1]), "inner line #2F2940 stays opaque");
                Assert.AreEqual(255, slot[0 * 10 + 5].a, "outline stays opaque");

                Color32[] toast = UiChrome.DrawnPixels("ui_frame_toast", bank, out int nt);
                Assert.AreEqual(8, nt);
                Assert.AreEqual("1F1B2AF2", Hex(toast[4 * 8 + 4]), "toast fill #1F1B2A α0.95 (centre)");
                Assert.AreEqual("1F1B2AF2", Hex(toast[2 * 8 + 2]), "toast fill (its corner)");
                Assert.AreEqual("B5A47EFF", Hex(toast[1 * 8 + 1]), "border #B5A47E stays opaque");
                Assert.AreEqual(255, toast[0 * 8 + 4].a, "outline stays opaque");

                Color32[] window = UiChrome.DrawnPixels("ui_frame_window", bank, out int nw);
                Assert.AreEqual(16, nw);
                Assert.AreEqual("1F1B2AFF", Hex(window[8 * 16 + 8]), "the window fill stays opaque (P-51 AC-03)");
                Assert.AreEqual("FFF4C8FF", Hex(window[2 * 16 + 2]), "the light seed centre stays opaque");

                // composed 9-slice at U 2: a 48×48 px slot (the starter pick) and a 120×40 px toast
                Color32[] slotPx = NineSlice.Compose(slot, 10, 3, 2, 48, 48);
                Assert.AreEqual("00000059", Hex(slotPx[24 * 48 + 24]), "composed slot centre");
                Assert.AreEqual(255, slotPx[0 * 48 + 24].a, "composed slot outline");
                Color32[] toastPx = NineSlice.Compose(toast, 8, 3, 2, 120, 40);
                Assert.AreEqual("1F1B2AF2", Hex(toastPx[20 * 120 + 60]), "composed toast centre");
                Assert.AreEqual("B5A47EFF", Hex(toastPx[2 * 120 + 60]), "composed toast border (up 1)");

                // what the skin draws with that art (its textures are composed once per piece and look)
                _skin = new UiSkin { Art = bank };
                Color32[] drawn = DrawnBackground(_skin, UiStyles.Slot, out int n, out int border);
                Assert.AreEqual(10 * 2, n);
                Color32[] px = NineSlice.Compose(drawn, n, border, 1, 48, 48);
                Assert.AreEqual("00000059", Hex(px[24 * 48 + 24]), "the skin's slot fill");
                Assert.AreEqual("2F2940FF", Hex(px[2 * 48 + 24]), "the skin's slot inner line");
                drawn = DrawnBackground(_skin, UiStyles.Toast, out n, out border);
                Assert.AreEqual(8 * 2, n);
                px = NineSlice.Compose(drawn, n, border, 1, 120, 40);
                Assert.AreEqual("1F1B2AF2", Hex(px[20 * 120 + 60]), "the skin's toast fill");
                Assert.AreEqual("B5A47EFF", Hex(px[2 * 120 + 60]), "the skin's toast border");
            }
            finally
            {
                bank.Destroy();
            }
        }

        /// <summary>The top-first pixels of the skin's bar-frame background for <paramref name="style"/> composed 9-slice into a 64×4 up
        /// bar at U 2 (128×8 px).</summary>
        private static Color32[] DrawnBar(UiSkin skin, int style, out int w, out int h)
        {
            GUIStyle st = skin.Get(UiItemKind.Bar, style, null, 16);
            Texture2D bg = st.normal.background;
            Color32[] piece = UiChrome.FlipRows(bg.GetPixels32(), bg.width);
            w = 128;
            h = 8;
            return NineSlice.Compose(piece, bg.width, st.border.left, 1, w, h);
        }

        /// <summary>
        /// 070 R-1 follow-up (P-28 / F-024 danger frame, 087): with the shipped bar art the BarFrameDanger look is clearly red on ring 0
        /// and the normal look is not — on the composed 64×4 up bar at U 2 the danger ring's red channel exceeds its green by at least
        /// 0x40 (top edge and left edge, away from the corners), the normal ring's by less.
        /// </summary>
        [Test]
        public void P28_TheShippedBarFrameDangerRingIsClearlyRed()
        {
            SpriteBank bank = SpriteBank.FromResources();
            try
            {
                Assert.IsTrue(bank.Has("ui_frame_bar"), "premise: 070's bar frame is shipped");
                _skin = new UiSkin { Art = bank };
                Color32[] normal = DrawnBar(_skin, UiStyles.BarFrame, out int w, out int h);
                Color32[] danger = DrawnBar(_skin, UiStyles.BarFrameDanger, out _, out _);
                foreach (int i in new[] { 0 * w + w / 2, (h / 2) * w + 0 })
                {
                    Color32 d = danger[i], nl = normal[i];
                    Assert.AreEqual(255, d.a, "danger ring opaque, pixel " + i);
                    Assert.AreEqual(255, nl.a, "normal ring opaque, pixel " + i);
                    Assert.GreaterOrEqual(d.r - d.g, 0x40, "danger ring R − G ≥ 0x40 (" + Hex(d) + "), pixel " + i);
                    Assert.Less(nl.r - nl.g, 0x40, "normal ring R − G < 0x40 (" + Hex(nl) + "), pixel " + i);
                }
            }
            finally
            {
                bank.Destroy();
            }
        }

        /// <summary>P-51 / P-52 palette values of the spec tables.</summary>
        [Test]
        public void P51_P52_PaletteValues()
        {
            Assert.AreEqual("1F1B2AFF", Hex(UiPalette.WindowFill));
            Assert.AreEqual("FFF4C8FF", Hex(UiPalette.SeedCentre));
            Assert.AreEqual("FFE9A8FF", Hex(UiPalette.TitleText));
            Assert.AreEqual("F4F1E8FF", Hex(UiPalette.BodyText));
            Assert.AreEqual("A9A3B8FF", Hex(UiPalette.DimText));
            Assert.AreEqual("FF9A3CFF", Hex(UiPalette.WarnText));
            Assert.AreEqual("FF6B5AFF", Hex(UiPalette.DangerText));
            Assert.AreEqual("8E3B6EFF", Hex(UiPalette.TagDanger));
            Assert.AreEqual("B0552AFF", Hex(UiPalette.TagAttack));
            Assert.AreEqual("2F7A6AFF", Hex(UiPalette.TagLoot));
            Assert.AreEqual("5A5290FF", Hex(UiPalette.TagStairs));
            Assert.AreEqual("6E7A3EFF", Hex(UiPalette.TagResume));
            Assert.AreEqual(128, ((Color32)UiPalette.Scrim).a, "scrim α0.5");
        }

        // ------------------------------------------------------------------ P-52 pixel font and numbers

        /// <summary>P-52: the HUD number characters exist in the 3×5 font (not the '?' fallback).</summary>
        [Test]
        public void P52_TheFontHasTheHudCharacters()
        {
            bool[] unknown = PixelFont.Glyph('?');
            foreach (char c in "0123456789/:.%()!LV")
            {
                Assert.IsTrue(PixelFont.Has(c), c.ToString());
                bool[] g = PixelFont.Glyph(c);
                Assert.AreEqual(PixelFont.Width * PixelFont.Height, g.Length);
                bool same = true;
                for (int i = 0; i < g.Length; i++) same &= g[i] == unknown[i];
                if (c != '?') Assert.IsFalse(same, c + " has its own glyph");
            }
            Assert.IsTrue(PixelFont.Has(' '));
        }

        /// <summary>P-52: one glyph cell = 1 up (2 for big numbers), 1 up spacing, a 1 up drop shadow #000000 α0.8 right and below.</summary>
        [Test]
        public void P52_PixelNumbersHaveTheSizeSpacingAndShadow()
        {
            Assert.AreEqual(new Vector2Int(20, 6), PixelTextCache.SizeUp("24/24"), "5 glyphs × 4 − 1 + shadow, 5 + shadow");
            Assert.AreEqual(new Vector2Int(7, 11), PixelTextCache.SizeUp("3", 2), "2 up cells: 3 × 2 + shadow, 5 × 2 + shadow");
            Color32[] px = PixelTextCache.Render("1", new Color32(0xF4, 0xF1, 0xE8, 0xFF), 1, out int w, out int h);
            Assert.AreEqual(4, w);
            Assert.AreEqual(6, h);
            bool[] g = PixelFont.Glyph('1');
            for (int y = 0; y < PixelFont.Height; y++)
            {
                for (int x = 0; x < PixelFont.Width; x++)
                {
                    Color32 c = px[(h - 1 - y) * w + x];   // Render is bottom row first
                    if (g[y * PixelFont.Width + x]) Assert.AreEqual("F4F1E8FF", Hex(c), "lit " + x + "," + y);
                    else if (x > 0 && y > 0 && g[(y - 1) * PixelFont.Width + x - 1]) Assert.AreEqual("000000CC", Hex(c), "shadow " + x + "," + y);
                }
            }
        }

        /// <summary>P-52 cache: the same text and colour → the same sprite (no new texture); another colour → another; Owns tells them
        /// apart; at most MaxEntries sprites are kept; Release empties it.</summary>
        [Test]
        public void P52_PixelTextCacheReusesAndBounds()
        {
            _cache = new PixelTextCache();
            Sprite a = _cache.Get("12", new Color32(255, 255, 255, 255));
            Assert.IsNotNull(a);
            Assert.AreSame(a, _cache.Get("12", new Color32(255, 255, 255, 255)));
            Assert.AreEqual(1, _cache.Made);
            Sprite b = _cache.Get("12", new Color32(255, 0, 0, 255));
            Assert.AreNotSame(a, b);
            Assert.IsTrue(_cache.Owns(a));
            Assert.IsFalse(_cache.Owns(null));
            Assert.AreEqual(FilterMode.Point, a.texture.filterMode);
            Assert.AreEqual(5f + 3f, a.rect.width, "2 glyphs + spacing + shadow");
            Assert.IsNull(_cache.Get(null, new Color32(255, 255, 255, 255)));
            for (int i = 0; i < PixelTextCache.MaxEntries + 20; i++) _cache.Get(i.ToString(), new Color32(255, 255, 255, 255));
            Assert.LessOrEqual(_cache.Count, PixelTextCache.MaxEntries);
            _cache.Release();
            Assert.AreEqual(0, _cache.Count);
        }

        /// <summary>Review 067 F-1: the cache evicts the least recently used sprite — a hit and a <see cref="PixelTextCache.Touch"/>
        /// both renew an entry, so a sprite used (or shown) all along survives any number of newer strings; an unused one is evicted.</summary>
        [Test]
        public void F1_PixelTextCacheEvictsTheLeastRecentlyUsed()
        {
            _cache = new PixelTextCache();
            var white = new Color32(255, 255, 255, 255);
            Sprite hit = _cache.Get("LV1", white);
            Sprite shown = _cache.Get("24/24", white);
            Sprite unused = _cache.Get("7", white);
            var items = new List<UiItem> { null, new UiItem { Kind = UiItemKind.Icon, Sprite = shown }, new UiItem { Kind = UiItemKind.Label } };
            for (int i = 0; i < PixelTextCache.MaxEntries * 2; i++)
            {
                _cache.Get("t" + i, white);
                Assert.AreSame(hit, _cache.Get("LV1", white), "a hit renews the entry");
                _cache.Touch(items);
            }
            Assert.IsTrue(_cache.Owns(hit));
            Assert.IsTrue(_cache.Owns(shown), "a touched (shown) sprite is kept");
            Assert.IsFalse(_cache.Owns(unused), "the least recently used one was evicted");
            Assert.AreEqual(PixelTextCache.MaxEntries * 2 + 3, _cache.Made, "LV1 and 24/24 were never made again");
            Assert.LessOrEqual(_cache.Count, PixelTextCache.MaxEntries);
            _cache.Touch(null);
        }

        /// <summary>P-52 AC-02: the per-style font sizes at U = 2 — body 16, small 14, title 20, banner 32; at U = 1 small 8 (the floor).</summary>
        [Test]
        public void P52_AC02_StyleFontSizes()
        {
            _skin = new UiSkin();
            Assert.AreEqual(16, _skin.Get(UiItemKind.Label, UiStyles.Body, null, 16).fontSize, "body");
            Assert.AreEqual(14, _skin.Get(UiItemKind.Label, UiStyles.Small, null, 16).fontSize, "small");
            Assert.AreEqual(20, _skin.Get(UiItemKind.Label, UiStyles.Title, null, 16).fontSize, "title");
            Assert.AreEqual(32, _skin.Get(UiItemKind.Label, UiStyles.Banner, null, 16).fontSize, "banner");
            Assert.AreEqual(8, _skin.Get(UiItemKind.Label, UiStyles.Small, null, 8).fontSize, "U 1: small text at 8 (reading floor)");
            Assert.AreEqual(8, _skin.Get(UiItemKind.Label, UiStyles.Body, null, 8).fontSize);
            Assert.AreEqual(10, _skin.Get(UiItemKind.Label, UiStyles.Title, null, 8).fontSize);
        }

        // ------------------------------------------------------------------ P-60 log wrapping

        private static int Chars(string s) => s.Length;   // 1 "pixel" per character

        /// <summary>P-60: wrap at spaces; a chunk without spaces wider than the width is cut between characters.</summary>
        [Test]
        public void P60_WrapBreaksAtSpacesAndCutsLongChunks()
        {
            CollectionAssert.AreEqual(new[] { "aaa bbb" }, LogLayout.Wrap("aaa bbb", Chars, 10));
            CollectionAssert.AreEqual(new[] { "aaa bbb", "ccc" }, LogLayout.Wrap("aaa bbb ccc", Chars, 8));
            CollectionAssert.AreEqual(new[] { "abcd", "efgh", "ij" }, LogLayout.Wrap("abcdefghij", Chars, 4));
            CollectionAssert.AreEqual(new[] { "x", "abcd", "ef y" }, LogLayout.Wrap("x abcdef y", Chars, 4));
            CollectionAssert.AreEqual(new[] { string.Empty }, LogLayout.Wrap(null, Chars, 4));
        }

        /// <summary>
        /// P-60 AC-04 (the rule, n = 5): (a) six one-line entries → the newest five; (b) + a two-line entry → that entry's two lines at the
        /// bottom (both newest, alpha 1.0) and the three one-line entries before it; (c) + another two-line entry → two two-line entries and
        /// one one-line entry (5 lines). A newest entry longer than n lines shows its last n lines; no entries → nothing.
        /// </summary>
        [Test]
        public void P60_AC04_TheNewestWholeEntriesThatFit()
        {
            var e = new List<string> { "one 1", "one 2", "one 3", "one 4", "one 5", "one 6" };
            List<LogRow> rows = LogLayout.Visible(e, 5, Chars, 10);
            Assert.AreEqual(5, rows.Count);
            Assert.AreEqual("one 2", rows[0].Text, "(a) the oldest is gone");
            Assert.AreEqual("one 6", rows[4].Text);
            Assert.IsTrue(rows[4].Newest);
            Assert.IsFalse(rows[3].Newest);

            e.Add("long entry wraps");   // "long entry" + "wraps" at width 10
            rows = LogLayout.Visible(e, 5, Chars, 10);
            Assert.AreEqual(5, rows.Count);
            Assert.AreEqual("one 4", rows[0].Text, "(b) three one-line entries above");
            Assert.AreEqual("one 6", rows[2].Text);
            Assert.AreEqual("long entry", rows[3].Text, "split at the space");
            Assert.AreEqual("wraps", rows[4].Text);
            Assert.IsTrue(rows[3].Newest && rows[4].Newest, "both lines of the newest entry at alpha 1.0");
            Assert.AreEqual(rows[3].Entry, rows[4].Entry);

            e.Add("next long entry");   // "next long" + "entry"
            rows = LogLayout.Visible(e, 5, Chars, 10);
            Assert.AreEqual(5, rows.Count);
            Assert.AreEqual("one 6", rows[0].Text, "(c) one one-line entry");
            Assert.AreEqual("long entry", rows[1].Text);
            Assert.AreEqual("next long", rows[3].Text);
            Assert.AreEqual("entry", rows[4].Text);

            List<LogRow> big = LogLayout.Visible(new List<string> { "a b c d e f g" }, 3, Chars, 1);
            Assert.AreEqual(3, big.Count, "the newest entry longer than n: its last n lines");
            Assert.AreEqual("g", big[2].Text);
            Assert.AreEqual("e", big[0].Text);
            Assert.AreEqual(0, LogLayout.Visible(new List<string>(), 5, Chars, 10).Count);
        }
    }
}
