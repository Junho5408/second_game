using System.Collections.Generic;
using NUnit.Framework;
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

        /// <summary>
        /// P-51 AC-03 (CPU compose, AD-78): the window piece drawn 9-slice at U = 2 into a 280×200 px frame (the bag window's size at U 2
        /// is not needed — any size larger than both borders): the inside is #1F1B2A opaque, the top-left light seed's centre #FFF4C8 at
        /// up (2, 2) — the corner keeps its size (border × U), so the seed centre is the 2×2 px block at (4..5, 4..5). The four bevel
        /// colours run from the outside in.
        /// </summary>
        [Test]
        public void P51_AC03_WindowChromeComposesToTheFillAndTheSeedCentre()
        {
            const int u = 2, w = 280, h = 200;
            Color32[] px = NineSlice.Compose(UiChrome.Pixels(ChromePiece.Window), 16, 5, u, w, h);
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
