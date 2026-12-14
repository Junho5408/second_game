using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Media;

namespace SpiritDepths.Tests.Media
{
    /// <summary>DS-30 pixel-art format (IC-17): parsing, rendering, recolor and every format error (inline fixtures — P13 data comes later).</summary>
    public class PixelArtLibraryTests
    {
        // 4×3, two frames, '1' and '2' are recolor keys.
        internal const string Sample =
            "{\"version\": 1, \"palette\": {\".\": null, \"k\": \"#1B1426\", \"w\": \"#F4F1E8\", \"1\": \"#D8453A\", \"2\": \"#8E2A24\"}," +
            " \"recolor\": [\"1\", \"2\"]," +
            " \"sprites\": [" +
            "  {\"id\": \"creature_test\", \"w\": 4, \"h\": 3, \"frames\": [[\".kk.\", \"k12k\", \".ww.\"], [\"....\", \".kk.\", \"k12k\"]]}," +
            "  {\"id\": \"glyph_dot\", \"w\": 2, \"h\": 2, \"frames\": [[\"k.\", \".k\"]]}" +
            " ]}";

        private static string Art(string paletteAndRecolor, string sprites) =>
            "{\"version\": 1, \"palette\": " + paletteAndRecolor + ", \"sprites\": [" + sprites + "]}";

        private const string Palette = "{\".\": null, \"k\": \"#000000\", \"w\": \"#FFFFFF\"}";

        private static MediaException Fails(params string[] files) => Assert.Throws<MediaException>(() => PixelArtLibrary.Parse(files));

        [Test]
        public void DS30_ParsesSpritesFramesAndPalette()
        {
            PixelArtLibrary lib = PixelArtLibrary.Parse(Sample);
            Assert.AreEqual(2, lib.Sprites.Count);
            Assert.IsTrue(lib.TryGet("creature_test", out PixelSprite s));
            Assert.AreEqual("creature_test", s.Id);
            Assert.AreEqual(4, s.Width);
            Assert.AreEqual(3, s.Height);
            Assert.AreEqual(2, s.Frames.Count);
            Assert.AreEqual(12, s.Frames[0].Length);
            Assert.AreEqual(-1, s.Frames[0][0], "'.' is transparent (−1)");
            CollectionAssert.AreEqual(new[] { 'k', 'w', '1', '2' }, s.PaletteKeys);
            Assert.AreEqual(0x1B1426FFu, s.Palette[0]);
            Assert.AreEqual(0, s.Frames[0][1], "row-major, top row first: 'k' = palette index 0");
            Assert.AreEqual(2, s.Frames[0][5], "'1' = palette index 2");
            CollectionAssert.AreEqual(new[] { '1', '2' }, s.RecolorKeys);
            Assert.IsFalse(lib.TryGet("nope", out PixelSprite none));
            Assert.IsNull(none);
        }

        [Test]
        public void DS30_RenderGivesRgbaTopRowFirstWithTransparency()
        {
            PixelArtLibrary lib = PixelArtLibrary.Parse(Sample);
            lib.TryGet("creature_test", out PixelSprite s);
            uint[] px = lib.Render(s, 0);
            Assert.AreEqual(12, px.Length);
            Assert.AreEqual(0u, px[0], "transparent = 0x00000000");
            Assert.AreEqual(0x1B1426FFu, px[1]);
            Assert.AreEqual(0xD8453AFFu, px[5]);
            Assert.AreEqual(0xF4F1E8FFu, px[9]);
            uint[] second = lib.Render(s, 1);
            Assert.AreEqual(0u, second[1], "frame 2 differs");
        }

        [Test]
        public void DS30_RecolorReplacesOnlyRecolorKeys()
        {
            PixelArtLibrary lib = PixelArtLibrary.Parse(Sample);
            lib.TryGet("creature_test", out PixelSprite s);
            var recolor = new Dictionary<char, uint> { { '1', 0x112233FFu }, { 'k', 0xFFFFFFFFu } };
            uint[] px = lib.Render(s, 0, recolor);
            Assert.AreEqual(0x112233FFu, px[5], "'1' recolored");
            Assert.AreEqual(0x8E2A24FFu, px[6], "'2' not in the map → palette colour");
            Assert.AreEqual(0x1B1426FFu, px[1], "'k' is not a recolor key → unchanged");
        }

        [Test]
        public void DS30_RenderRejectsBadArguments()
        {
            PixelArtLibrary lib = PixelArtLibrary.Parse(Sample);
            lib.TryGet("creature_test", out PixelSprite s);
            Assert.Throws<ArgumentNullException>(() => lib.Render(null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => lib.Render(s, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => lib.Render(s, -1));
        }

        [Test]
        public void DS30_SeveralFilesMergeAndNamedFilesReportTheirName()
        {
            string other = Art(Palette, "{\"id\": \"ui_cursor\", \"w\": 1, \"h\": 1, \"frames\": [[\"w\"]]}");
            PixelArtLibrary lib = PixelArtLibrary.Parse(Sample, other);
            Assert.AreEqual(3, lib.Sprites.Count);
            Assert.IsTrue(lib.TryGet("ui_cursor", out PixelSprite c));
            Assert.AreEqual(0xFFFFFFFFu, lib.Render(c, 0)[0]);

            string bad = Art(Palette, "{\"id\": \"ui_x\", \"w\": 2, \"h\": 1, \"frames\": [[\"w\"]]}");
            MediaException e = Assert.Throws<MediaException>(() => PixelArtLibrary.ParseNamed(new[]
            {
                new KeyValuePair<string, string>("tiles.json", bad),
            }));
            Assert.AreEqual("tiles.json", e.File);
            StringAssert.StartsWith("tiles.json", e.Message);
        }

        [Test]
        public void DS30_EmptyInputGivesEmptyLibrary()
        {
            Assert.AreEqual(0, PixelArtLibrary.Parse().Sprites.Count);
            Assert.Throws<ArgumentNullException>(() => PixelArtLibrary.Parse((string[])null));
        }

        [Test]
        public void DS30_InvalidJsonIsAMediaException()
        {
            MediaException e = Fails("{\"version\": 1,");
            Assert.AreEqual("file[0]", e.File);
            Assert.IsNull(e.SpriteId);
        }

        [Test]
        public void DS30_NullFileIsAMediaException()
        {
            Fails(new string[] { null });
        }

        [TestCase("{\"palette\": {\".\": null}, \"sprites\": []}", TestName = "DS30_Error_VersionMissing")]
        [TestCase("{\"version\": 2, \"palette\": {\".\": null}, \"sprites\": []}", TestName = "DS30_Error_VersionNot1")]
        [TestCase("{\"palette\": {\".\": null}, \"version\": 1, \"sprites\": []}", TestName = "DS30_Error_VersionNotFirst")]
        [TestCase("{\"version\": 1, \"palette\": {\".\": null}, \"sprites\": [], \"extra\": 1}", TestName = "DS30_Error_UnknownRootKey")]
        [TestCase("{\"version\": 1, \"sprites\": []}", TestName = "DS30_Error_PaletteMissing")]
        [TestCase("{\"version\": 1, \"palette\": {\"k\": \"#000000\"}, \"sprites\": []}", TestName = "DS30_Error_DotMissing")]
        [TestCase("{\"version\": 1, \"palette\": {\".\": \"#000000\"}, \"sprites\": []}", TestName = "DS30_Error_DotNotTransparent")]
        [TestCase("{\"version\": 1, \"palette\": {\".\": null, \"kk\": \"#000000\"}, \"sprites\": []}", TestName = "DS30_Error_PaletteKeyTwoChars")]
        [TestCase("{\"version\": 1, \"palette\": {\".\": null, \"k\": \"#00000\"}, \"sprites\": []}", TestName = "DS30_Error_ColourShort")]
        [TestCase("{\"version\": 1, \"palette\": {\".\": null, \"k\": \"#GG0000\"}, \"sprites\": []}", TestName = "DS30_Error_ColourNotHex")]
        [TestCase("{\"version\": 1, \"palette\": {\".\": null, \"k\": null}, \"sprites\": []}", TestName = "DS30_Error_OnlyDotIsTransparent")]
        [TestCase("{\"version\": 1, \"palette\": {\".\": null}, \"recolor\": [\"z\"], \"sprites\": []}", TestName = "DS30_Error_RecolorNotInPalette")]
        [TestCase("{\"version\": 1, \"palette\": {\".\": null}, \"recolor\": [\".\"], \"sprites\": []}", TestName = "DS30_Error_RecolorDot")]
        [TestCase("{\"version\": 1, \"palette\": {\".\": null}}", TestName = "DS30_Error_SpritesMissing")]
        public void DS30_RootErrors(string json)
        {
            MediaException e = Fails(json);
            Assert.AreEqual("file[0]", e.File);
        }

        [TestCase("{\"id\": \"a\", \"w\": 1, \"h\": 1, \"frames\": [[\"k\"]], \"x\": 1}", -1, TestName = "DS30_Error_UnknownSpriteKey")]
        [TestCase("{\"id\": \"a\", \"w\": 0, \"h\": 1, \"frames\": [[\"k\"]]}", -1, TestName = "DS30_Error_WidthZero")]
        [TestCase("{\"id\": \"a\", \"w\": 1, \"h\": 65, \"frames\": [[\"k\"]]}", -1, TestName = "DS30_Error_HeightTooLarge")]
        [TestCase("{\"id\": \"a\", \"w\": 1, \"h\": 1, \"frames\": []}", -1, TestName = "DS30_Error_NoFrames")]
        [TestCase("{\"id\": \"a\", \"w\": 1, \"h\": 1, \"frames\": [[\"k\"],[\"k\"],[\"k\"],[\"k\"],[\"k\"]]}", -1, TestName = "DS30_Error_FiveFrames")]
        [TestCase("{\"id\": \"a\", \"w\": 2, \"h\": 2, \"frames\": [[\"kk\"]]}", -1, TestName = "DS30_Error_RowCount")]
        [TestCase("{\"id\": \"a\", \"w\": 2, \"h\": 2, \"frames\": [[\"kk\", \"k\"]]}", 1, TestName = "DS30_Error_RowLength")]
        [TestCase("{\"id\": \"a\", \"w\": 2, \"h\": 2, \"frames\": [[\"kk\", \"kq\"]]}", 1, TestName = "DS30_Error_CharNotInPalette")]
        [TestCase("{\"id\": \"a\", \"w\": 1, \"h\": 1, \"frames\": [[1]]}", 0, TestName = "DS30_Error_RowNotString")]
        public void DS30_SpriteErrorsNameTheSpriteAndRow(string sprite, int row)
        {
            MediaException e = Fails(Art(Palette, sprite));
            Assert.AreEqual("a", e.SpriteId, "every error after the id is read names the sprite (review L6)");
            StringAssert.Contains("(a)", e.Message);
            Assert.AreEqual(row, e.Row);
        }

        [Test]
        public void DS30_Error_IdFormat()
        {
            MediaException e = Fails(Art(Palette, "{\"id\": \"Bad\", \"w\": 1, \"h\": 1, \"frames\": [[\"k\"]]}"));
            Assert.IsNull(e.SpriteId, "an invalid id is not used as the sprite name");
            Assert.AreEqual(-1, e.Row);
            StringAssert.Contains("Bad", e.Message);
        }

        [Test]
        public void DS30_DuplicateIdAcrossFilesIsAnError()
        {
            string a = Art(Palette, "{\"id\": \"ui_x\", \"w\": 1, \"h\": 1, \"frames\": [[\"k\"]]}");
            MediaException e = Fails(a, a);
            Assert.AreEqual("file[1]", e.File);
            Assert.AreEqual("ui_x", e.SpriteId);
        }

        [Test]
        public void IC17_ColourHelpers()
        {
            Assert.AreEqual(0xD8453AFFu, PixelArtLibrary.ParseColor("#D8453A"));
            Assert.AreEqual(0x0A141EFFu, PixelArtLibrary.ParseColor("#0a141e"));
            Assert.Throws<FormatException>(() => PixelArtLibrary.ParseColor("D8453A"));
            Assert.Throws<ArgumentNullException>(() => PixelArtLibrary.ParseColor(null));
            // ×0.6 (DS-30 "2 = 그 색을 어둡게"): 0xD8=216 → 129, 0x45=69 → 41, 0x3A=58 → 34; alpha kept.
            Assert.AreEqual(0x812922FFu, PixelArtLibrary.Shade(0xD8453AFFu, 60));
            Assert.AreEqual(0u, PixelArtLibrary.Shade(0u, 60));
        }

        [Test]
        public void IC17_SpriteKeys()
        {
            Assert.AreEqual("creature_sparknut", SpriteKeys.Creature("sparknut"));
            Assert.AreEqual("creature_bellcrab_p2", SpriteKeys.CreaturePhase2("bellcrab"));
            Assert.AreEqual("tile_moss_wall", SpriteKeys.Tile("moss", "wall"));
            Assert.AreEqual("tile_trap_spike", SpriteKeys.Trap("trap_spike"));
            Assert.AreEqual("item_glow_fruit", SpriteKeys.Item("glow_fruit"));
            Assert.AreEqual("item_dew_template", SpriteKeys.DewTemplate);
            Assert.AreEqual("item_charm_template", SpriteKeys.CharmTemplate);
            Assert.AreEqual("icon_element_fire", SpriteKeys.ElementIcon("fire"));
            Assert.AreEqual("icon_status_burn", SpriteKeys.StatusIcon("burn"));
            Assert.AreEqual("glyph_spiral", SpriteKeys.Glyph("spiral"));
            Assert.AreEqual("ui_cursor", SpriteKeys.Ui("cursor"));
        }
            // ------------------------------------------------------------------ IC-20a (060): fps, seq, FrameAt, size classes, ids, clips

        /// <summary>One sprite of <paramref name="w"/>×<paramref name="h"/> 'k' pixels with <paramref name="frames"/> frames.</summary>
        private static string Sprite(string id, int w, int h, int frames = 1, string extra = "")
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("{\"id\": \"").Append(id).Append("\", \"w\": ").Append(w).Append(", \"h\": ").Append(h).Append(extra).Append(", \"frames\": [");
            string row = "\"" + new string('k', w) + "\"";
            for (int f = 0; f < frames; f++)
            {
                if (f > 0) sb.Append(',');
                sb.Append('[');
                for (int y = 0; y < h; y++) sb.Append(y > 0 ? "," : "").Append(row);
                sb.Append(']');
            }
            return sb.Append("]}").ToString();
        }

        private static PixelSprite One(string id, int w, int h, int frames = 1, string extra = "")
        {
            PixelArtLibrary lib = PixelArtLibrary.Parse(Art(Palette, Sprite(id, w, h, frames, extra)));
            Assert.IsTrue(lib.TryGet(id, out PixelSprite s));
            return s;
        }

        [Test]
        public void IC20a_FpsAndSeqAreOptional()
        {
            PixelSprite plain = One("creature_a", 2, 2, 2);
            Assert.AreEqual(0, plain.Fps, "absent fps = 0 (the user's default)");
            Assert.IsNull(plain.Sequence);
            PixelSprite s = One("creature_a", 2, 2, 3, ", \"fps\": 12, \"seq\": [0, 1, 2, 1]");
            Assert.AreEqual(12, s.Fps);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 1 }, s.Sequence);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 1 }, s.Steps);
        }

        [Test]
        public void IC20a_TwoFrameDefaultIdleIsZeroZeroZeroOneAtTwoFps()
        {
            // P-06 / review 057 R-20: no seq, 2 frames → [0, 0, 0, 1] at 2 fps — one cycle 2.0 s, frame 1 shown for 0.5 s.
            PixelSprite s = One("creature_a", 2, 2, 2);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 1 }, s.Steps);
            Assert.AreEqual(2.0, s.CycleSeconds, 1e-9);
            Assert.AreEqual(0, s.FrameAt(0));
            Assert.AreEqual(0, s.FrameAt(1.49));
            Assert.AreEqual(1, s.FrameAt(1.5));
            Assert.AreEqual(1, s.FrameAt(1.99));
            Assert.AreEqual(0, s.FrameAt(2.0), "wraps");
            Assert.AreEqual(1, s.FrameAt(3.6));
            Assert.AreEqual(1, s.FrameAt(0.0, 1.5), "phase shifts the cycle");
            Assert.AreEqual(0, s.FrameAt(-0.3), "negative time → frame 0");
            Assert.AreEqual(0, s.FrameAt(double.NaN));
        }

        [Test]
        public void IC20a_OtherFrameCountsWalkInOrderAndSeqOverridesIt()
        {
            PixelSprite three = One("creature_a", 2, 2, 3);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, three.Steps);
            Assert.AreEqual(1.5, three.CycleSeconds, 1e-9);
            Assert.AreEqual(0, three.FrameAt(0.4));
            Assert.AreEqual(1, three.FrameAt(0.5));
            Assert.AreEqual(2, three.FrameAt(1.0));
            Assert.AreEqual(0, three.FrameAt(1.5));

            PixelSprite seq = One("creature_a", 2, 2, 3, ", \"fps\": 4, \"seq\": [0, 1, 2, 1, 0]");
            Assert.AreEqual(1.25, seq.CycleSeconds, 1e-9);
            Assert.AreEqual(0, seq.FrameAt(0.0));
            Assert.AreEqual(1, seq.FrameAt(0.25));
            Assert.AreEqual(2, seq.FrameAt(0.5));
            Assert.AreEqual(1, seq.FrameAt(0.75));
            Assert.AreEqual(0, seq.FrameAt(1.0));
            Assert.AreEqual(0, seq.FrameAt(1.25), "wraps after 5 steps");
            Assert.AreEqual(1, seq.FrameAt(1.25 + 0.25));

            PixelSprite one = One("tile_x", 2, 2, 1);
            Assert.AreEqual(0, one.FrameAt(7.3));
            Assert.AreEqual(0.5, one.CycleSeconds, 1e-9);
        }

        [TestCase(", \"fps\": 0", TestName = "IC20a_Error_FpsZero")]
        [TestCase(", \"fps\": 31", TestName = "IC20a_Error_FpsAbove30")]
        [TestCase(", \"fps\": 2.5", TestName = "IC20a_Error_FpsNotInteger")]
        [TestCase(", \"seq\": []", TestName = "IC20a_Error_SeqEmpty")]
        [TestCase(", \"seq\": [0, 1, 0, 1, 0, 1, 0, 1, 0]", TestName = "IC20a_Error_SeqNineSteps")]
        [TestCase(", \"seq\": [0, 2]", TestName = "IC20a_Error_SeqFrameMissing")]
        [TestCase(", \"seq\": [0, -1]", TestName = "IC20a_Error_SeqNegative")]
        [TestCase(", \"seq\": [0, \"1\"]", TestName = "IC20a_Error_SeqNotNumber")]
        [TestCase(", \"seq\": 1", TestName = "IC20a_Error_SeqNotArray")]
        public void IC20a_AnimationFieldErrors(string extra)
        {
            MediaException e = Fails(Art(Palette, Sprite("creature_a", 2, 2, 2, extra)));
            Assert.AreEqual("creature_a", e.SpriteId);
        }

        [Test]
        public void IC20a_SizeClassesComeFromTheIdPrefix()
        {
            Assert.AreEqual(SizeClass.Illustration, PixelArtLibrary.ClassOf("illust_moss"));
            Assert.AreEqual(SizeClass.TitleLayer, PixelArtLibrary.ClassOf("title_layer_far"));
            Assert.AreEqual(SizeClass.TitleLogo, PixelArtLibrary.ClassOf("title_logo"));
            Assert.AreEqual(SizeClass.Default, PixelArtLibrary.ClassOf("title_logo_2"));
            Assert.AreEqual(SizeClass.Default, PixelArtLibrary.ClassOf("creature_sparknut"));
            Assert.AreEqual(SizeClass.Default, PixelArtLibrary.ClassOf("illust"));
            Assert.AreEqual(SizeClass.Default, PixelArtLibrary.ClassOf(null));
        }

        [TestCase("creature_a", 64, 64, true, TestName = "IC20a_Size_Default64Fits")]
        [TestCase("creature_a", 65, 16, false, TestName = "IC20a_Size_Default65Fails")]
        [TestCase("illust_moss", 192, 108, true, TestName = "IC20a_Size_Illustration192x108Fits")]
        [TestCase("illust_moss", 193, 108, false, TestName = "IC20a_Size_IllustrationTooWide")]
        [TestCase("illust_moss", 192, 109, false, TestName = "IC20a_Size_IllustrationTooHigh")]
        [TestCase("title_layer_far", 480, 60, true, TestName = "IC20a_Size_TitleLayer480x60Fits")]
        [TestCase("title_layer_far", 480, 90, true, TestName = "IC20a_Size_TitleLayer480x90Fits")]
        [TestCase("title_layer_far", 480, 360, true, TestName = "IC20a_Size_TitleLayer480x360Fits")]
        [TestCase("title_layer_far", 480, 70, false, TestName = "IC20a_Size_TitleLayerHeightNotADivisorOf360")]
        [TestCase("title_layer_far", 480, 45, false, TestName = "IC20a_Size_TitleLayerTooLow")]
        [TestCase("title_layer_far", 479, 60, false, TestName = "IC20a_Size_TitleLayerNot480Wide")]
        [TestCase("title_logo", 240, 64, true, TestName = "IC20a_Size_TitleLogo240x64Fits")]
        [TestCase("title_logo", 241, 64, false, TestName = "IC20a_Size_TitleLogoTooWide")]
        [TestCase("title_logo", 240, 65, false, TestName = "IC20a_Size_TitleLogoTooHigh")]
        public void IC20a_SizeLimitsFollowTheClass(string id, int w, int h, bool ok)
        {
            string json = Art(Palette, Sprite(id, w, h));
            if (ok)
            {
                PixelArtLibrary lib = PixelArtLibrary.Parse(json);
                Assert.IsTrue(lib.TryGet(id, out PixelSprite s));
                Assert.AreEqual(w, s.Width);
                Assert.AreEqual(h, s.Height);
                Assert.IsNull(PixelArtLibrary.SizeProblem(id, w, h));
            }
            else
            {
                MediaException e = Fails(json);
                Assert.AreEqual(id, e.SpriteId);
                Assert.IsNotNull(PixelArtLibrary.SizeProblem(id, w, h));
            }
        }

        [Test]
        public void IC20a_IdsAreInDefinitionOrderAcrossFiles()
        {
            PixelArtLibrary lib = PixelArtLibrary.Parse(
                Art(Palette, Sprite("tile_b", 1, 1) + "," + Sprite("tile_a", 1, 1)),
                Art(Palette, Sprite("creature_z", 1, 1)));
            CollectionAssert.AreEqual(new[] { "tile_b", "tile_a", "creature_z" }, new List<string>(lib.Ids));
            CollectionAssert.IsEmpty(new List<string>(PixelArtLibrary.Parse().Ids));
        }

        [Test]
        public void IC20a_CreatureClipKeys()
        {
            CollectionAssert.AreEqual(new[] { "idle", "run", "attack", "cast", "faint" }, SpriteKeys.ClipNames);
            Assert.AreEqual("creature_sparknut", SpriteKeys.CreatureClip("creature_sparknut", "idle"));
            Assert.AreEqual("creature_sparknut_run", SpriteKeys.CreatureClip("creature_sparknut", "run"));
            Assert.AreEqual("creature_bellcrab_p2_faint", SpriteKeys.CreatureClip("creature_bellcrab_p2", "faint"));
        }
    }
}
