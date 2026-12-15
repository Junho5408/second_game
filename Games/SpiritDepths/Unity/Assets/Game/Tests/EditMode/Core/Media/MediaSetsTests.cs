using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Tests.Support;

namespace SpiritDepths.Tests.Media
{
    /// <summary>
    /// SPIRITDEPTHS-064 (IC-20a/IC-20b, DS-33): the presentation sets other than the creature clips — "fx", "region_&lt;palette&gt;",
    /// "ui_chrome", "title" — their ids (<see cref="SpriteKeys"/>), the all-or-none rule, the shape rules of present sprites and the
    /// region pair rule (no palette-swapped pieces, P-45 AC-01 / P-44 AC-04). Art is generated here (shapes from the DS-33 table).
    /// </summary>
    public class MediaSetsTests
    {
        private static ContentDb Db => TestContent.Db;

        /// <summary>One generated sprite: size, frames, fps (0 = none) and a pixel pattern number.</summary>
        private sealed class Spec
        {
            public int W, H, Frames = 1, Fps, Pattern;
        }

        /// <summary>DS-31 required pictures (the shapes of <see cref="MediaValidatorTests.RequiredSprites"/>).</summary>
        private static Dictionary<string, Spec> Required()
        {
            var d = new Dictionary<string, Spec>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, int[]> kv in MediaValidatorTests.RequiredSprites(Db))
            {
                // the kiln DS-31 tiles get the other pattern: complete region sets also compare the tiles they keep (P-45, review F-8)
                int pattern = kv.Key.StartsWith("tile_kiln_", StringComparison.Ordinal) ? 1 : 0;
                d[kv.Key] = new Spec { W = kv.Value[0], H = kv.Value[0], Frames = kv.Value[1], Pattern = pattern };
            }
            return d;
        }

        /// <summary>The DS-33 shape of a set id (title layers 480×60, the logo 220×56) with a pattern per region palette.</summary>
        private static Spec Shaped(string id)
        {
            Assert.IsTrue(MediaValidator.TrySetShape(id, out int w, out int h, out int frames, out _, out int fps), "a DS-33 shape for " + id);
            if (w == 0)
            {
                w = id == "title_logo" ? 220 : PixelArtLibrary.TitleLayerW;
                h = id == "title_logo" ? 56 : 60;
            }
            int pattern = id.StartsWith("tile_kiln_", StringComparison.Ordinal) || id == "water_kiln" ? 1 : 0;
            return new Spec { W = w, H = h, Frames = frames, Fps = fps, Pattern = pattern };
        }

        private static MediaSet SetNamed(string name)
        {
            foreach (MediaSet s in MediaValidator.Sets(Db))
            {
                if (s.Name == name) return s;
            }
            Assert.Fail("no set " + name);
            return null;
        }

        /// <summary>Required pictures + every id of the named sets in their DS-33 shapes.</summary>
        private static Dictionary<string, Spec> With(params string[] sets)
        {
            Dictionary<string, Spec> d = Required();
            foreach (string name in sets)
            {
                foreach (string id in SetNamed(name).Ids) d[id] = Shaped(id);
            }
            return d;
        }

        /// <summary>Pattern 0: checker of 'k' and '1'; pattern 1: columns of 'k' every third pixel (x % 3 == 1), rows of '1' / '2' — three
        /// letters, so never a palette swap of the two-letter pattern 0. Pattern 2: pattern 0 with 'k' and '1' swapped (an isomorphic copy).
        /// 079: the 'k' columns start at x = 1 so a 16-wide tile's right column (x = 15) alternates '1' / '2' — no P-40 baked edge.</summary>
        private static char Pixel(int pattern, int x, int y, int frame)
        {
            switch (pattern)
            {
                case 1: return x % 3 == 1 ? 'k' : y % 2 == 0 ? '1' : '2';
                case 2: return (x + y + frame) % 2 == 0 ? '1' : 'k';
                default: return (x + y + frame) % 2 == 0 ? 'k' : '1';
            }
        }

        private static string Json(Dictionary<string, Spec> sprites)
        {
            var sb = new StringBuilder();
            sb.Append("{\"version\": 1, \"palette\": {\".\": null, \"k\": \"#000000\", \"1\": \"#FF0000\", \"2\": \"#800000\"}, \"recolor\": [\"1\", \"2\"], \"sprites\": [");
            bool first = true;
            foreach (KeyValuePair<string, Spec> kv in sprites)
            {
                if (!first) sb.Append(',');
                first = false;
                Spec s = kv.Value;
                sb.Append("{\"id\": \"").Append(kv.Key).Append("\", \"w\": ").Append(s.W).Append(", \"h\": ").Append(s.H);
                if (s.Fps > 0) sb.Append(", \"fps\": ").Append(s.Fps);
                sb.Append(", \"frames\": [");
                for (int f = 0; f < s.Frames; f++)
                {
                    if (f > 0) sb.Append(',');
                    sb.Append('[');
                    for (int y = 0; y < s.H; y++)
                    {
                        if (y > 0) sb.Append(',');
                        sb.Append('"');
                        for (int x = 0; x < s.W; x++) sb.Append(Pixel(s.Pattern, x, y, f));
                        sb.Append('"');
                    }
                    sb.Append(']');
                }
                sb.Append("]}");
            }
            return sb.Append("]}").ToString();
        }

        private static PixelArtLibrary Art(Dictionary<string, Spec> sprites) => PixelArtLibrary.Parse(Json(sprites));

        private static IReadOnlyList<string> Validate(Dictionary<string, Spec> sprites)
        {
            AudioLibrary audio = AudioLibrary.Parse(MediaValidatorTests.SfxJson(MediaValidatorTests.SfxIds), MediaValidatorTests.MusicJson(new[] { "bgm_moss", "bgm_kiln", "bgm_boss" }));
            return MediaValidator.Validate(Art(sprites), audio, Db);
        }

        private static string Joined(IReadOnlyList<string> errors) => string.Join("\n", errors);

        // ------------------------------------------------------------------ ids (IC-20a)

        [Test]
        public void IC20a_TheSetIdListsHaveTheDs33Counts()
        {
            Assert.AreEqual(61, SpriteKeys.TileNames3D.Count, "region pieces");
            Assert.AreEqual(14, SpriteKeys.FxIds.Count, "fx");
            Assert.AreEqual(37, SpriteKeys.UiChromeIds.Count, "ui_chrome");
            Assert.AreEqual(6, SpriteKeys.TitleIds.Count, "title");
            CollectionAssert.AllItemsAreUnique(SpriteKeys.TileNames3D);
            CollectionAssert.AllItemsAreUnique(SpriteKeys.FxIds);
            CollectionAssert.AllItemsAreUnique(SpriteKeys.UiChromeIds);
            CollectionAssert.Contains(SpriteKeys.TileNames3D, "top_15");
            CollectionAssert.Contains(SpriteKeys.TileNames3D, "top_0_alt");
            CollectionAssert.Contains(SpriteKeys.TileNames3D, "shore_15");
            CollectionAssert.Contains(SpriteKeys.TileNames3D, "grass_front_1");
            CollectionAssert.DoesNotContain(SpriteKeys.TileNames3D, "floor_0", "the DS-31 tiles are not part of the set");
            Assert.AreEqual("fx_orb_fire", SpriteKeys.FxOrb("fire"));
            Assert.AreEqual("water_kiln", SpriteKeys.WaterSheet("kiln"));
            Assert.AreEqual("illust_moss", SpriteKeys.RegionIllust("moss"));
            Assert.AreEqual("ui_busy", SpriteKeys.Busy);
            Assert.AreEqual("cursor_grab", SpriteKeys.CursorGrab);
            foreach (string e in SpriteKeys.OrbElements) CollectionAssert.Contains(SpriteKeys.FxIds, SpriteKeys.FxOrb(e));
            Assert.Throws<ArgumentNullException>(() => SpriteKeys.FxOrb(null));
            Assert.Throws<ArgumentNullException>(() => SpriteKeys.WaterSheet(null));
            Assert.Throws<ArgumentNullException>(() => SpriteKeys.RegionIllust(null));
        }

        [Test]
        public void IC20b_SetsFollowTheDs33Table()
        {
            IReadOnlyList<MediaSet> sets = MediaValidator.Sets(Db);
            var names = new List<string>();
            foreach (MediaSet s in sets) names.Add(s.Name);
            CollectionAssert.AreEqual(new[] { "creature_clips", "fx", "region_moss", "region_kiln", "ui_chrome", "title" }, names);
            Assert.AreEqual(14, SetNamed("fx").Ids.Count);
            Assert.AreEqual(63, SetNamed("region_moss").Ids.Count, "61 pieces + water + illustration");
            Assert.AreEqual(63, SetNamed("region_kiln").Ids.Count);
            Assert.AreEqual(37, SetNamed("ui_chrome").Ids.Count);
            Assert.AreEqual(6, SetNamed("title").Ids.Count);
            MediaSet moss = SetNamed("region_moss");
            Assert.AreEqual("tile_moss_floor_2", moss.Ids[0]);
            Assert.AreEqual("water_moss", moss.Ids[61]);
            Assert.AreEqual("illust_moss", moss.Ids[62]);
            var all = new List<string>();
            foreach (MediaSet s in sets) all.AddRange(s.Ids);
            CollectionAssert.AllItemsAreUnique(all, "no id is in two sets");
            foreach (string id in MediaValidator.RequiredSpriteIds(Db)) CollectionAssert.DoesNotContain(all, id, "a DS-31 required id is not a set id");
        }

        // ------------------------------------------------------------------ all-or-none (AD-76)

        [Test]
        public void IC20b_EverySetCompleteOrEmptyIsValid()
        {
            Assert.IsEmpty(Validate(Required()), "no new set");
            IReadOnlyList<string> errors = Validate(With("fx", "region_moss", "region_kiln", "ui_chrome", "title"));
            Assert.IsEmpty(errors, Joined(errors));
            errors = Validate(With("region_moss"));
            Assert.IsEmpty(errors, "one region alone: " + Joined(errors));
        }

        [TestCase("fx", 3)]
        [TestCase("region_moss", 40)]
        [TestCase("region_kiln", 62)]
        [TestCase("ui_chrome", 36)]
        [TestCase("title", 5)]
        public void IC20b_APartialSetIsOneError(string set, int drop)
        {
            Dictionary<string, Spec> sprites = With(set);
            string gone = SetNamed(set).Ids[drop];
            sprites.Remove(gone);
            IReadOnlyList<string> errors = Validate(sprites);
            Assert.AreEqual(1, errors.Count, Joined(errors));
            Assert.AreEqual(set + ": partial set, missing " + gone, errors[0]);
        }

        // ------------------------------------------------------------------ shapes (IC-20b 2)

        [TestCase("emo_z", 8, 8, 1, 0, "is 8x8, expected 5x5")]
        [TestCase("emo_alert", 8, 7, 1, 0, "is 8x7, expected 8x8")]
        [TestCase("fx_orb_fire", 4, 4, 1, 0, "has 1 frames, expected 2")]
        [TestCase("fx_status_icebound_boss", 16, 16, 1, 0, "expected 32x32")]
        [TestCase("fx_sparkle", 3, 3, 2, 0, "has 2 frames, expected 3")]
        [TestCase("fx_spike", 5, 3, 2, 0, "is 5x3, expected 3x5")]
        [TestCase("illust_spring_restored", 64, 32, 1, 0, "expected 64x64")]
        public void IC20b_FxShapesAreChecked(string id, int w, int h, int frames, int fps, string what) => ShapeError("fx", id, w, h, frames, fps, what);

        [TestCase("tile_moss_eave_left", 16, 16, 1, 0, "is 16x16, expected 16x6")]
        [TestCase("tile_moss_door_lintel", 16, 6, 1, 0, "expected 16x4")]
        [TestCase("tile_moss_grass_front_0", 16, 8, 1, 0, "has 1 frames, expected 2")]
        [TestCase("tile_moss_top_7", 16, 8, 1, 0, "expected 16x16")]
        [TestCase("tile_moss_shore_3", 16, 16, 2, 0, "has 2 frames, expected 1")]
        [TestCase("water_moss", 16, 16, 1, 0, "expected 32x32")]
        [TestCase("illust_moss", 64, 64, 1, 0, "expected 192x108")]
        public void IC20b_RegionShapesAreChecked(string id, int w, int h, int frames, int fps, string what) => ShapeError("region_moss", id, w, h, frames, fps, what);

        [TestCase("ui_frame_window", 8, 8, 1, 0, "expected 16x16")]
        [TestCase("ui_frame_slot", 8, 8, 1, 0, "expected 10x10")]
        [TestCase("ui_frame_tag", 8, 8, 1, 0, "expected 12x12")]
        [TestCase("ui_frame_bar", 8, 8, 1, 0, "expected 6x6")]
        [TestCase("ui_tool_bag", 8, 8, 1, 0, "expected 16x16")]
        [TestCase("ui_icon_boss", 16, 16, 1, 0, "expected 8x8")]
        [TestCase("icon_knot_nimble", 16, 16, 1, 0, "expected 8x8")]
        [TestCase("ui_busy", 8, 8, 2, 0, "has 2 frames, expected 4")]
        [TestCase("cursor_aim", 12, 12, 1, 0, "expected 11x11")]
        [TestCase("cursor_point", 11, 11, 1, 0, "expected 12x12")]
        public void IC20b_UiChromeShapesAreChecked(string id, int w, int h, int frames, int fps, string what) => ShapeError("ui_chrome", id, w, h, frames, fps, what);

        [TestCase("title_seed", 16, 16, 4, 6, "fps 6, expected 8")]
        [TestCase("title_seed", 16, 16, 2, 8, "has 2 frames, expected 4")]
        public void IC20b_TitleShapesAreChecked(string id, int w, int h, int frames, int fps, string what) => ShapeError("title", id, w, h, frames, fps, what);

        private static void ShapeError(string set, string id, int w, int h, int frames, int fps, string what)
        {
            Dictionary<string, Spec> sprites = With(set);
            Assert.IsTrue(sprites.ContainsKey(id), "premise: " + id + " is in " + set);
            sprites[id] = new Spec { W = w, H = h, Frames = frames, Fps = fps };
            IReadOnlyList<string> errors = Validate(sprites);
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.Contains(id, errors[0]);
            StringAssert.Contains(what, errors[0]);
        }

        [Test]
        public void IC20b_ShapesOfAPresentSpriteAreCheckedInAPartialSet()
        {
            Dictionary<string, Spec> sprites = Required();
            sprites["emo_alert"] = new Spec { W = 5, H = 5 };
            IReadOnlyList<string> errors = Validate(sprites);
            Assert.AreEqual(2, errors.Count, Joined(errors));
            StringAssert.Contains("fx: partial set", Joined(errors));
            StringAssert.Contains("emo_alert is 5x5, expected 8x8", Joined(errors));
        }

        [Test]
        public void IC20b_TitleLayersUseTheSizeClass()
        {
            Assert.IsTrue(MediaValidator.TrySetShape("title_layer_2", out int w, out int h, out _, out _, out _));
            Assert.AreEqual(0, w, "the size class decides (480 × a divisor of 360)");
            Assert.AreEqual(0, h);
            Assert.IsFalse(MediaValidator.TrySetShape("tile_moss_floor_0", out _, out _, out _, out _, out _), "a DS-31 tile is no set piece");
            Assert.IsFalse(MediaValidator.TrySetShape("creature_sparknut_run", out _, out _, out _, out _, out _), "clips have their own table");
            Assert.IsFalse(MediaValidator.TrySetShape(null, out _, out _, out _, out _, out _));
        }

        // ------------------------------------------------------------------ region pairs (IC-20b 3)

        [Test]
        public void P45_AC01_APaletteSwappedPieceIsReported()
        {
            Dictionary<string, Spec> sprites = With("region_moss", "region_kiln");
            Assert.IsEmpty(Validate(sprites), "distinct pieces: no error");
            sprites["tile_kiln_face_mid"] = new Spec { W = 16, H = 16, Pattern = 2 };   // moss face_mid with k ↔ 1
            IReadOnlyList<string> errors = Validate(sprites);
            Assert.AreEqual(1, errors.Count, Joined(errors));
            Assert.AreEqual("region_moss/region_kiln: tile_moss_face_mid and tile_kiln_face_mid differ only by a palette swap (P-45)", errors[0]);
            sprites["tile_kiln_face_mid"] = new Spec { W = 16, H = 16, Pattern = 0 };   // the same picture
            Assert.AreEqual(1, Validate(sprites).Count, "equal pictures are isomorphic too");
        }

        /// <summary>P-45 AC-01 (review 064 F-8): with both region sets complete and every set piece distinct, a DS-31 tile the regions
        /// keep (floor_0) that is a recolour of the other region's is one error; the replaced tiles (wall, doors, water) are not compared.</summary>
        [Test]
        public void P45_AC01_ARecolouredKeptTileIsReported()
        {
            Dictionary<string, Spec> sprites = With("region_moss", "region_kiln");
            Assert.IsEmpty(Validate(sprites), "premise: distinct pieces and tiles");
            sprites["tile_kiln_wall"] = new Spec { W = 16, H = 16, Frames = sprites["tile_moss_wall"].Frames, Pattern = 2 };
            Assert.IsEmpty(Validate(sprites), "a replaced tile (wall) is not compared");
            sprites["tile_kiln_floor_0"] = new Spec { W = 16, H = 16, Frames = sprites["tile_moss_floor_0"].Frames, Pattern = 2 };
            IReadOnlyList<string> errors = Validate(sprites);
            Assert.AreEqual(1, errors.Count, Joined(errors));
            Assert.AreEqual("region_moss/region_kiln: tile_moss_floor_0 and tile_kiln_floor_0 differ only by a palette swap (P-45)", errors[0]);
        }

        [Test]
        public void P44_AC04_PaletteSwappedWaterIsReported_OnlyWhenBothSetsAreComplete()
        {
            Dictionary<string, Spec> sprites = With("region_moss", "region_kiln");
            sprites["water_kiln"] = new Spec { W = 32, H = 32, Pattern = 2 };
            IReadOnlyList<string> errors = Validate(sprites);
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.Contains("water_moss and water_kiln", errors[0]);
            sprites.Remove("tile_kiln_shore_2");
            errors = Validate(sprites);
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.StartsWith("region_kiln: partial set", errors[0], "a partial set is not compared");
        }

        [Test]
        public void IC20b_IsomorphicNeedsABijection()
        {
            var sprites = new Dictionary<string, Spec>(StringComparer.Ordinal)
            {
                ["a"] = new Spec { W = 4, H = 4, Pattern = 0 },
                ["b"] = new Spec { W = 4, H = 4, Pattern = 2 },
                ["c"] = new Spec { W = 4, H = 4, Pattern = 1 },
                ["d"] = new Spec { W = 4, H = 2, Pattern = 0 },
                ["e"] = new Spec { W = 4, H = 4, Frames = 2, Pattern = 0 },
            };
            PixelArtLibrary art = Art(sprites);
            PixelSprite Get(string id)
            {
                Assert.IsTrue(art.TryGet(id, out PixelSprite s));
                return s;
            }
            Assert.IsTrue(MediaValidator.Isomorphic(Get("a"), Get("a")));
            Assert.IsTrue(MediaValidator.Isomorphic(Get("a"), Get("b")), "k ↔ 1");
            Assert.IsFalse(MediaValidator.Isomorphic(Get("a"), Get("c")), "a different layout");
            Assert.IsFalse(MediaValidator.Isomorphic(Get("c"), Get("a")), "and the other way (3 letters onto 2 is no bijection)");
            Assert.IsFalse(MediaValidator.Isomorphic(Get("a"), Get("d")), "another size");
            Assert.IsFalse(MediaValidator.Isomorphic(Get("a"), Get("e")), "another frame count");
            Assert.IsFalse(MediaValidator.Isomorphic(null, Get("a")));
        }
    }
}
