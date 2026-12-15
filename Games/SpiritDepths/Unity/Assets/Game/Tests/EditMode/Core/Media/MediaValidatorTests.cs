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
    /// DS-31 / DS-32 required lists (IC-17 <see cref="MediaValidator"/>). The complete art and audio set is generated here from
    /// the real content (P13 data does not exist yet); each test removes or breaks one entry.
    /// </summary>
    public class MediaValidatorTests
    {
        private static readonly string[] TileNames =
        {
            "floor_0", "floor_1", "wall", "door_closed", "door_open", "grass_tall", "grass_short", "water",
            "stairs_up", "stairs_down", "spring", "spring_dry", "ash",
        };

        private static readonly string[] UiNames = { "cursor", "target", "target_bad", "alert", "focus", "stairs_hint" };

        internal static readonly string[] SfxIds =
        {
            "sfx_move", "sfx_hit", "sfx_hit_strong", "sfx_miss", "sfx_reject", "sfx_level_up", "sfx_evolve",
            "sfx_recruit_ok", "sfx_recruit_fail", "sfx_item", "sfx_stairs",
        };

        /// <summary>id → (size, frames, recolor-capable). Built from the content like P13 will.</summary>
        internal static Dictionary<string, int[]> RequiredSprites(ContentDb db)
        {
            var d = new Dictionary<string, int[]>(StringComparer.Ordinal);
            foreach (SpeciesDef s in db.SpeciesList)
            {
                bool boss = s.BossPhases.Count > 0;
                d[SpriteKeys.Creature(s.Id)] = new[] { boss ? 32 : 16, 2 };
                if (boss && s.BossPhases.Count > 1 && s.BossPhases[1].ElementId != s.BossPhases[0].ElementId)
                    d[SpriteKeys.CreaturePhase2(s.Id)] = new[] { 32, 2 };
            }
            foreach (RegionDef r in db.Regions)
            {
                foreach (string n in TileNames) d[SpriteKeys.Tile(r.PaletteId, n)] = new[] { 16, 1 };
            }
            foreach (TrapDef t in db.TrapList) d[SpriteKeys.Trap(t.Id)] = new[] { 16, 1 };
            foreach (ItemDef i in db.ItemList)
            {
                if (!i.Unidentified) d[SpriteKeys.Item(i.Id)] = new[] { 16, 1 };
            }
            d[SpriteKeys.DewTemplate] = new[] { 16, 1 };
            d[SpriteKeys.CharmTemplate] = new[] { 16, 1 };
            foreach (NamePoolEntry g in db.Names.CharmGlyphs) d[SpriteKeys.Glyph(g.Id)] = new[] { 8, 1 };
            foreach (ElementDef e in db.ElementList) d[SpriteKeys.ElementIcon(e.Id)] = new[] { 8, 1 };
            foreach (StatusDef st in db.StatusList) d[SpriteKeys.StatusIcon(st.Id)] = new[] { 8, 1 };
            foreach (string u in UiNames) d[SpriteKeys.Ui(u)] = new[] { 16, 1 };
            return d;
        }

        internal static string ArtJson(Dictionary<string, int[]> sprites)
        {
            var sb = new StringBuilder();
            sb.Append("{\"version\": 1, \"palette\": {\".\": null, \"k\": \"#000000\", \"1\": \"#FF0000\", \"2\": \"#800000\"}, \"recolor\": [\"1\", \"2\"], \"sprites\": [");
            bool first = true;
            foreach (KeyValuePair<string, int[]> kv in sprites)
            {
                if (!first) sb.Append(',');
                first = false;
                int size = kv.Value[0];
                string row = new string('k', size);
                sb.Append("{\"id\": \"").Append(kv.Key).Append("\", \"w\": ").Append(size).Append(", \"h\": ").Append(size);
                if (kv.Value.Length > 2 && kv.Value[2] > 0) sb.Append(", \"fps\": ").Append(kv.Value[2]);   // optional third value: fps (IC-20a)
                sb.Append(", \"frames\": [");
                for (int f = 0; f < kv.Value[1]; f++)
                {
                    if (f > 0) sb.Append(',');
                    sb.Append('[');
                    for (int y = 0; y < size; y++)
                    {
                        if (y > 0) sb.Append(',');
                        // '1' top left and bottom right: the right column and the bottom row are not one colour, so no generated
                        // tile has a P-40 baked edge (079)
                        string line = y == 0 ? "1" + row.Substring(1) : row;
                        if (y == size - 1) line = line.Substring(0, size - 1) + "1";
                        sb.Append('"').Append(line).Append('"');
                    }
                    sb.Append(']');
                }
                sb.Append("]}");
            }
            sb.Append("]}");
            return sb.ToString();
        }

        internal static string SfxJson(IEnumerable<string> ids)
        {
            var sb = new StringBuilder("{\"version\": 1, \"sounds\": [");
            bool first = true;
            foreach (string id in ids)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"id\": \"").Append(id).Append("\", \"volume\": 0.5, \"layers\": [{\"wave\": \"sine\", \"freq\": [440, 440], \"start\": 0, \"length\": 0.05, \"attack\": 0, \"release\": 0.01, \"gain\": 0.5}]}");
            }
            return sb.Append("]}").ToString();
        }

        internal static string MusicJson(IEnumerable<string> ids)
        {
            var sb = new StringBuilder("{\"version\": 1, \"tracks\": [");
            bool first = true;
            foreach (string id in ids)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"id\": \"").Append(id).Append("\", \"bpm\": 120, \"beatsPerBar\": 4, \"bars\": 1, \"volume\": 0.3, \"voices\": [{\"wave\": \"triangle\", \"gain\": 0.5, \"notes\": \"C4/2 R/2\"}]}");
            }
            return sb.Append("]}").ToString();
        }

        private static List<string> MusicIds(ContentDb db)
        {
            var ids = new List<string>();
            foreach (RegionDef r in db.Regions)
            {
                if (!ids.Contains(r.MusicId)) ids.Add(r.MusicId);
            }
            if (!ids.Contains(db.BossMusicId)) ids.Add(db.BossMusicId);
            return ids;
        }

        private static IReadOnlyList<string> Validate(Dictionary<string, int[]> sprites, IEnumerable<string> sfx, IEnumerable<string> music)
        {
            ContentDb db = TestContent.Db;
            PixelArtLibrary art = PixelArtLibrary.Parse(ArtJson(sprites));
            AudioLibrary audio = AudioLibrary.Parse(SfxJson(sfx), MusicJson(music));
            return MediaValidator.Validate(art, audio, db);
        }

        private static string Joined(IReadOnlyList<string> errors) => string.Join("\n", errors);

        [Test]
        public void DS31_CompleteSetHasNoErrors()
        {
            ContentDb db = TestContent.Db;
            Dictionary<string, int[]> sprites = RequiredSprites(db);
            Assert.IsTrue(sprites.ContainsKey("creature_bellcrab_p2"), "bellcrab changes element in phase 2 (DS-31)");
            Assert.IsFalse(sprites.ContainsKey("creature_moundmother_p2"));
            IReadOnlyList<string> errors = Validate(sprites, SfxIds, MusicIds(db));
            Assert.AreEqual(0, errors.Count, Joined(errors));
        }

        [TestCase("creature_sparknut")]
        [TestCase("creature_bellcrab_p2")]
        [TestCase("tile_kiln_spring_dry")]
        [TestCase("tile_trap_warp")]
        [TestCase("item_revival_lamp")]
        [TestCase("item_charm_template")]
        [TestCase("icon_status_burn")]
        [TestCase("icon_element_plain")]
        [TestCase("ui_stairs_hint")]
        public void DS31_MissingSpriteIsReported(string id)
        {
            Dictionary<string, int[]> sprites = RequiredSprites(TestContent.Db);
            Assert.IsTrue(sprites.Remove(id), "fixture contains " + id);
            IReadOnlyList<string> errors = Validate(sprites, SfxIds, MusicIds(TestContent.Db));
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.Contains(id, errors[0]);
        }

        [Test]
        public void DS31_MissingGlyphIsReported()
        {
            Dictionary<string, int[]> sprites = RequiredSprites(TestContent.Db);
            string glyph = SpriteKeys.Glyph(TestContent.Db.Names.CharmGlyphs[0].Id);
            sprites.Remove(glyph);
            IReadOnlyList<string> errors = Validate(sprites, SfxIds, MusicIds(TestContent.Db));
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.Contains(glyph, errors[0]);
        }

        [Test]
        public void DS31_WrongSizeAndFrameCountAreReported()
        {
            Dictionary<string, int[]> sprites = RequiredSprites(TestContent.Db);
            sprites["creature_bellcrab"] = new[] { 16, 2 };   // boss must be 32×32
            sprites["creature_clodpup"] = new[] { 16, 1 };    // creatures need 2 frames
            sprites["icon_status_burn"] = new[] { 16, 1 };    // icons are 8×8
            IReadOnlyList<string> errors = Validate(sprites, SfxIds, MusicIds(TestContent.Db));
            Assert.AreEqual(3, errors.Count, Joined(errors));
            StringAssert.Contains("creature_bellcrab", Joined(errors));
            StringAssert.Contains("creature_clodpup", Joined(errors));
            StringAssert.Contains("icon_status_burn", Joined(errors));
        }

        [Test]
        public void DS31_DewTemplateNeedsRecolorKeys()
        {
            ContentDb db = TestContent.Db;
            Dictionary<string, int[]> sprites = RequiredSprites(db);
            sprites.Remove(SpriteKeys.DewTemplate);
            string dew = "{\"version\": 1, \"palette\": {\".\": null, \"k\": \"#000000\"}, \"sprites\": [{\"id\": \"item_dew_template\", \"w\": 16, \"h\": 16, \"frames\": [[" +
                         string.Join(",", Repeat("\"" + new string('k', 16) + "\"", 16)) + "]]}]}";
            PixelArtLibrary art = PixelArtLibrary.Parse(ArtJson(sprites), dew);
            IReadOnlyList<string> errors = MediaValidator.Validate(art, AudioLibrary.Parse(SfxJson(SfxIds), MusicJson(MusicIds(db))), db);
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.Contains("item_dew_template", errors[0]);
        }

        [Test]
        public void DS32_MissingSoundsAndMusicAreReported()
        {
            ContentDb db = TestContent.Db;
            var sfx = new List<string>(SfxIds);
            sfx.Remove("sfx_hit_strong");
            List<string> music = MusicIds(db);
            music.Remove("bgm_boss");
            IReadOnlyList<string> errors = Validate(RequiredSprites(db), sfx, music);
            Assert.AreEqual(2, errors.Count, Joined(errors));
            StringAssert.Contains("sfx_hit_strong", Joined(errors));
            StringAssert.Contains("bgm_boss", Joined(errors));
        }

        [Test]
        public void IC17_NullLibrariesAreReportedNotThrown()
        {
            IReadOnlyList<string> errors = MediaValidator.Validate(null, null, TestContent.Db);
            Assert.AreEqual(2, errors.Count, Joined(errors));
            Assert.Throws<ArgumentNullException>(() => MediaValidator.Validate(null, null, null));
        }

        [Test]
        public void DS31_RequiredSpriteIdsComeFromContent()
        {
            IReadOnlyList<string> ids = MediaValidator.RequiredSpriteIds(TestContent.Db);
            CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.AreEquivalent(RequiredSprites(TestContent.Db).Keys, ids);
        }

        // ------------------------------------------------------------------ IC-20b (060)

        /// <summary>Every creature clip of the "creature_clips" set in its DS-33 shape (size of the base picture, frames, fps).</summary>
        private static Dictionary<string, int[]> WithAllClips(ContentDb db)
        {
            Dictionary<string, int[]> sprites = RequiredSprites(db);
            foreach (string id in MediaValidator.Sets(db)[0].Ids)
            {
                string clip = id.Substring(id.LastIndexOf('_') + 1);
                string baseId = id.Substring(0, id.LastIndexOf('_'));
                bool boss = sprites[baseId][0] == 32;
                MediaValidator.ClipShape(clip, boss, out int frames, out _, out int fps, out _);
                sprites[id] = new[] { boss ? 32 : 16, frames, fps };
            }
            return sprites;
        }

        [Test]
        public void IC20b_CreatureClipSetCoversEveryCreaturePicture()
        {
            ContentDb db = TestContent.Db;
            IReadOnlyList<MediaSet> sets = MediaValidator.Sets(db);
            Assert.AreEqual(6, sets.Count, "060 defines the creature clip set; 064 adds fx, two regions, ui_chrome and title (MediaSetsTests)");
            Assert.AreEqual("creature_clips", sets[0].Name);
            var pictures = new List<string>();
            foreach (string id in MediaValidator.RequiredSpriteIds(db))
            {
                if (id.StartsWith("creature_", StringComparison.Ordinal)) pictures.Add(id);
            }
            Assert.AreEqual(pictures.Count * 4, sets[0].Ids.Count, "run, attack, cast, faint per picture");
            CollectionAssert.AllItemsAreUnique(sets[0].Ids);
            CollectionAssert.Contains(sets[0].Ids, "creature_sparknut_run");
            CollectionAssert.Contains(sets[0].Ids, "creature_bellcrab_p2_faint");
            CollectionAssert.DoesNotContain(sets[0].Ids, "creature_sparknut", "idle = the base picture, not part of the set");
            Assert.Throws<ArgumentNullException>(() => MediaValidator.Sets(null));
        }

        [Test]
        public void IC20b_OldArtWithoutClipsIsValid_AFullClipSetToo()
        {
            ContentDb db = TestContent.Db;
            Assert.AreEqual(0, Validate(RequiredSprites(db), SfxIds, MusicIds(db)).Count, "pre-060 art (no clip set) still validates");
            IReadOnlyList<string> errors = Validate(WithAllClips(db), SfxIds, MusicIds(db));
            Assert.AreEqual(0, errors.Count, Joined(errors));
        }

        [Test]
        public void IC20b_PartialClipSetIsOneErrorNamingTheFirstFiveMissing()
        {
            ContentDb db = TestContent.Db;
            Dictionary<string, int[]> sprites = WithAllClips(db);
            sprites.Remove("creature_sparknut_cast");
            IReadOnlyList<string> errors = Validate(sprites, SfxIds, MusicIds(db));
            Assert.AreEqual(1, errors.Count, Joined(errors));
            Assert.AreEqual("creature_clips: partial set, missing creature_sparknut_cast", errors[0]);

            Dictionary<string, int[]> one = RequiredSprites(db);
            one["creature_sparknut_run"] = new[] { 16, 2, 12 };
            errors = Validate(one, SfxIds, MusicIds(db));
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.StartsWith("creature_clips: partial set, missing ", errors[0]);
            Assert.AreEqual(5, errors[0].Substring(errors[0].IndexOf("missing ", StringComparison.Ordinal)).Split(',').Length, "first 5 ids: " + errors[0]);
            Assert.IsTrue(errors[0].EndsWith("…", StringComparison.Ordinal), "ends with …: " + errors[0]);
            Assert.IsFalse(errors[0].Contains("creature_sparknut_run"), "the given clip is not listed: " + errors[0]);
        }

        [Test]
        public void IC20b_MissingInSetListsAbsentIdsInSetOrder()
        {
            ContentDb db = TestContent.Db;
            MediaSet set = MediaValidator.Sets(db)[0];
            Dictionary<string, int[]> sprites = WithAllClips(db);
            sprites.Remove(set.Ids[7]);
            sprites.Remove(set.Ids[2]);
            PixelArtLibrary art = PixelArtLibrary.Parse(ArtJson(sprites));
            CollectionAssert.AreEqual(new[] { set.Ids[2], set.Ids[7] }, MediaValidator.MissingInSet(art, set));
            Assert.AreEqual(set.Ids.Count, MediaValidator.MissingInSet(PixelArtLibrary.Parse(ArtJson(RequiredSprites(db))), set).Count);
            Assert.Throws<ArgumentNullException>(() => MediaValidator.MissingInSet(art, null));
        }

        [TestCase("creature_sparknut_attack", 16, 2, 15, "frames", TestName = "IC20b_Clip_AttackNeedsThreeFrames")]
        [TestCase("creature_sparknut_attack", 16, 3, 12, "fps", TestName = "IC20b_Clip_AttackFpsIs15")]
        [TestCase("creature_sparknut_run", 16, 2, 20, "fps", TestName = "IC20b_Clip_RunFpsAbove16")]
        [TestCase("creature_sparknut_run", 16, 1, 12, "frames", TestName = "IC20b_Clip_RunOneFrame")]
        [TestCase("creature_sparknut_cast", 16, 3, 10, "frames", TestName = "IC20b_Clip_CastTwoFrames")]
        [TestCase("creature_sparknut_faint", 32, 3, 10, "expected its base", TestName = "IC20b_Clip_SizeOfTheBasePicture")]
        [TestCase("creature_bellcrab_run", 32, 4, 8, "frames", TestName = "IC20b_Clip_BossRunTwoFrames")]
        [TestCase("creature_bellcrab_faint", 32, 3, 8, "frames", TestName = "IC20b_Clip_BossFaintFourFrames")]
        [TestCase("creature_bellcrab_p2_cast", 32, 2, 10, "fps", TestName = "IC20b_Clip_BossCastFps8")]
        public void IC20b_ClipShapesAreChecked(string id, int size, int frames, int fps, string what)
        {
            ContentDb db = TestContent.Db;
            Dictionary<string, int[]> sprites = WithAllClips(db);
            Assert.IsTrue(sprites.ContainsKey(id));
            sprites[id] = new[] { size, frames, fps };
            IReadOnlyList<string> errors = Validate(sprites, SfxIds, MusicIds(db));
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.Contains(id, errors[0]);
            StringAssert.Contains(what, errors[0]);
        }

        [Test]
        public void IC20b_ClipWithoutFpsUsesTheTableAndIsValid()
        {
            ContentDb db = TestContent.Db;
            Dictionary<string, int[]> sprites = WithAllClips(db);
            sprites["creature_sparknut_attack"] = new[] { 16, 3 };
            Assert.AreEqual(0, Validate(sprites, SfxIds, MusicIds(db)).Count);
        }

        [Test]
        public void IC20b_ShapesOfAPresentClipAreCheckedEvenInAPartialSet()
        {
            ContentDb db = TestContent.Db;
            Dictionary<string, int[]> sprites = RequiredSprites(db);
            sprites["creature_sparknut_attack"] = new[] { 16, 2, 15 };
            IReadOnlyList<string> errors = Validate(sprites, SfxIds, MusicIds(db));
            Assert.AreEqual(2, errors.Count, Joined(errors));
            StringAssert.Contains("partial set", Joined(errors));
            StringAssert.Contains("creature_sparknut_attack has 2 frames", Joined(errors));
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void IC20b_CreaturePicturesHaveTwoToFourFrames(int frames)
        {
            ContentDb db = TestContent.Db;
            Dictionary<string, int[]> sprites = RequiredSprites(db);
            sprites["creature_clodpup"] = new[] { 16, frames };
            sprites["creature_bellcrab"] = new[] { 32, frames };
            Assert.AreEqual(0, Validate(sprites, SfxIds, MusicIds(db)).Count);
            Assert.AreEqual(2, MediaValidator.CreatureFramesMin);
            Assert.AreEqual(4, MediaValidator.CreatureFramesMax);
        }

        private static IReadOnlyList<string> ValidateWithIdle(string id, int size, string extra)
        {
            ContentDb db = TestContent.Db;
            Dictionary<string, int[]> sprites = RequiredSprites(db);
            sprites.Remove(id);
            string rows = string.Join(",", Repeat("\"" + new string('k', size) + "\"", size));
            string idle = "{\"version\": 1, \"palette\": {\".\": null, \"k\": \"#000000\"}, \"sprites\": [{\"id\": \"" + id + "\", \"w\": " + size + ", \"h\": " + size + extra +
                          ", \"frames\": [[" + rows + "], [" + rows + "]]}]}";
            PixelArtLibrary art = PixelArtLibrary.Parse(ArtJson(sprites), idle);
            return MediaValidator.Validate(art, AudioLibrary.Parse(SfxJson(SfxIds), MusicJson(MusicIds(db))), db);
        }

        [Test]
        public void IC20b_IdleSeqAndFpsRanges()
        {
            Assert.AreEqual(0, ValidateWithIdle("creature_sparknut", 16, ", \"fps\": 4, \"seq\": [0, 0, 1, 1]").Count);
            Assert.AreEqual(0, ValidateWithIdle("creature_sparknut", 16, ", \"fps\": 1, \"seq\": [0, 0, 0, 1, 0, 0, 1, 1]").Count);
            Assert.AreEqual(0, ValidateWithIdle("creature_bellcrab", 32, ", \"fps\": 2").Count);
            IReadOnlyList<string> e = ValidateWithIdle("creature_sparknut", 16, ", \"seq\": [0, 1, 0]");
            Assert.AreEqual(1, e.Count, Joined(e));
            StringAssert.Contains("seq", e[0]);
            e = ValidateWithIdle("creature_sparknut", 16, ", \"fps\": 5");
            Assert.AreEqual(1, e.Count, Joined(e));
            StringAssert.Contains("fps", e[0]);
            e = ValidateWithIdle("creature_bellcrab", 32, ", \"fps\": 3");
            Assert.AreEqual(1, e.Count, "boss idle fps 1..2: " + Joined(e));
        }

        [Test]
        public void IC20b_SoundListsAreLegacyAndTheCatalogue()
        {
            CollectionAssert.AreEqual(SfxIds, MediaValidator.LegacySounds);
            Assert.AreSame(MediaValidator.LegacySounds, MediaValidator.RequiredSounds);
            Assert.AreEqual(78, MediaValidator.SfxCatalogue.Count, "PRESENTATION §9.3");
            CollectionAssert.AllItemsAreUnique(MediaValidator.SfxCatalogue);
            Assert.AreEqual("sfx_step", MediaValidator.SfxCatalogue[0]);
            foreach (string id in new[] { "sfx_hit", "sfx_hit_strong", "sfx_hit_weak", "sfx_block", "sfx_faint", "sfx_hurt_warn", "sfx_hurt_critical", "sfx_resist", "sfx_swap" })
                CollectionAssert.Contains(MediaValidator.SfxCatalogue, id);
            CollectionAssert.DoesNotContain(MediaValidator.SfxCatalogue, "sfx_move", "replaced by sfx_step*");
        }

        [Test]
        public void IC20b_FullCatalogueWithoutLegacyIdsIsValid()
        {
            ContentDb db = TestContent.Db;
            Assert.AreEqual(0, Validate(RequiredSprites(db), MediaValidator.SfxCatalogue, MusicIds(db)).Count);
            var both = new List<string>(MediaValidator.SfxCatalogue);
            foreach (string id in SfxIds)
            {
                if (!both.Contains(id)) both.Add(id);
            }
            Assert.AreEqual(0, Validate(RequiredSprites(db), both, MusicIds(db)).Count);
            var legacyPlusSome = new List<string>(SfxIds) { "sfx_step", "sfx_faint" };
            Assert.AreEqual(0, Validate(RequiredSprites(db), legacyPlusSome, MusicIds(db)).Count, "complete legacy list → valid while 061 fills the catalogue");
        }

        [Test]
        public void IC20b_NeitherListCompleteIsReported()
        {
            ContentDb db = TestContent.Db;
            var catalogue = new List<string>(MediaValidator.SfxCatalogue);
            catalogue.Remove("sfx_faint");
            IReadOnlyList<string> errors = Validate(RequiredSprites(db), catalogue, MusicIds(db));
            Assert.AreEqual(3, errors.Count, Joined(errors));
            StringAssert.Contains("missing sound sfx_move", Joined(errors));
            StringAssert.Contains("missing sound sfx_item", Joined(errors));
            StringAssert.Contains("partial catalogue, missing sfx_faint", Joined(errors));
        }

        // Music plan: track lengths in seconds at bpm 60 × 4 beats per bar.
        private static string PlanMusic(Dictionary<string, int> seconds, string playlists)
        {
            var sb = new StringBuilder("{\"version\": 1, \"tracks\": [");
            bool first = true;
            foreach (KeyValuePair<string, int> kv in seconds)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"id\": \"").Append(kv.Key).Append("\", \"bpm\": 60, \"beatsPerBar\": 4, \"bars\": ").Append(kv.Value / 4)
                  .Append(", \"volume\": 0.3, \"voices\": [{\"wave\": \"triangle\", \"gain\": 0.5, \"notes\": \"C4/").Append(kv.Value / 4 * 4).Append("\"}]}");
            }
            sb.Append(']');
            if (playlists != null) sb.Append(", \"playlists\": [").Append(playlists).Append(']');
            return sb.Append('}').ToString();
        }

        private static Dictionary<string, int> FullPlan() => new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["bgm_title"] = 72, ["bgm_moss_a"] = 64, ["bgm_moss_b"] = 88, ["bgm_kiln_a"] = 60, ["bgm_kiln_b"] = 80,
            ["bgm_boss"] = 48, ["bgm_boss_finale"] = 56, ["bgm_victory"] = 24,
        };

        private const string PlanPlaylists =
            "{\"id\": \"bgm_moss\", \"tracks\": [\"bgm_moss_a\", \"bgm_moss_b\"]}, {\"id\": \"bgm_kiln\", \"tracks\": [\"bgm_kiln_a\", \"bgm_kiln_b\"]}";

        private static IReadOnlyList<string> ValidateMusic(string music)
        {
            ContentDb db = TestContent.Db;
            return MediaValidator.Validate(PixelArtLibrary.Parse(ArtJson(RequiredSprites(db))), AudioLibrary.Parse(SfxJson(SfxIds), music), db);
        }

        [Test]
        public void IC20b_MusicPlanAndPlaylists()
        {
            CollectionAssert.AreEqual(new[] { "bgm_title", "bgm_moss_a", "bgm_moss_b", "bgm_kiln_a", "bgm_kiln_b", "bgm_boss_finale", "bgm_victory" }, MediaValidator.MusicPlan);
            CollectionAssert.AreEqual(new[] { "bgm_moss", "bgm_kiln" }, MediaValidator.MusicPlaylists);
            IReadOnlyList<string> errors = ValidateMusic(PlanMusic(FullPlan(), PlanPlaylists));
            Assert.AreEqual(0, errors.Count, "region music ids may be playlists: " + Joined(errors));
        }

        [Test]
        public void IC20b_PartialMusicPlanIsReported()
        {
            var today = new Dictionary<string, int>(StringComparer.Ordinal) { ["bgm_moss"] = 16, ["bgm_kiln"] = 16, ["bgm_boss"] = 16, ["bgm_title"] = 72 };
            IReadOnlyList<string> errors = ValidateMusic(PlanMusic(today, null));
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.StartsWith("music.json: partial music plan, missing bgm_moss_a", errors[0]);

            Dictionary<string, int> noPlaylists = FullPlan();
            noPlaylists["bgm_moss"] = 16;
            noPlaylists["bgm_kiln"] = 16;
            errors = ValidateMusic(PlanMusic(noPlaylists, null));
            Assert.AreEqual(1, errors.Count, "a region track named like a playlist does not complete the set: " + Joined(errors));
            StringAssert.Contains("bgm_moss, bgm_kiln", errors[0]);
        }

        [TestCase("bgm_title", 56, TestName = "IC20b_Music_TitleShorterThan60")]
        [TestCase("bgm_moss_b", 92, TestName = "IC20b_Music_RegionLongerThan90")]
        [TestCase("bgm_boss_finale", 64, TestName = "IC20b_Music_FinaleLongerThan60")]
        [TestCase("bgm_victory", 32, TestName = "IC20b_Music_VictoryLongerThan30")]
        [TestCase("bgm_boss", 16, TestName = "IC20b_Music_BossShorterThan40")]
        public void IC20b_CompletePlanChecksLoopLengths(string id, int seconds)
        {
            Dictionary<string, int> plan = FullPlan();
            plan[id] = seconds;
            IReadOnlyList<string> errors = ValidateMusic(PlanMusic(plan, PlanPlaylists));
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.Contains(id, errors[0]);
            StringAssert.Contains("P-66", errors[0]);
        }

        [Test]
        public void IC20b_RegionMusicMissingAsTrackAndPlaylistIsReported()
        {
            Dictionary<string, int> plan = FullPlan();
            IReadOnlyList<string> errors = ValidateMusic(PlanMusic(plan, "{\"id\": \"bgm_moss\", \"tracks\": [\"bgm_moss_a\"]}"));
            StringAssert.Contains("missing track bgm_kiln", Joined(errors));
        }

        // ------------------------------------------------------------------ P-40 AC-01 baked edges (079)

        /// <summary>Palette of the synthetic P-40 pictures: light, mid, black (the darkest), transparent.</summary>
        private const string EdgePalette = "{\".\": null, \"l\": \"#C0C0C0\", \"m\": \"#808080\", \"k\": \"#000000\"}";

        /// <summary>
        /// A <paramref name="w"/>×<paramref name="h"/> picture of 'l' with one 'k' inside (so 'k' is the darkest colour), the right column
        /// set to <paramref name="right"/> and the bottom row to <paramref name="bottom"/> when given.
        /// </summary>
        private static string[] EdgeRows(char? right, char? bottom, int w = 16, int h = 16)
        {
            var rows = new string[h];
            for (int y = 0; y < h; y++)
            {
                char[] r = new string('l', w).ToCharArray();
                if (y == 2) r[3] = 'k';
                if (right.HasValue) r[w - 1] = right.Value;
                if (y == h - 1 && bottom.HasValue)
                {
                    for (int x = 0; x < w; x++) r[x] = bottom.Value;
                }
                rows[y] = new string(r);
            }
            return rows;
        }

        private static string EdgeJson(string id, int w, int h, params string[][] frames)
        {
            var sb = new StringBuilder("{\"version\": 1, \"palette\": " + EdgePalette + ", \"sprites\": [{\"id\": \"" + id + "\", \"w\": " + w + ", \"h\": " + h + ", \"frames\": [");
            for (int f = 0; f < frames.Length; f++)
            {
                if (f > 0) sb.Append(',');
                sb.Append("[\"").Append(string.Join("\",\"", frames[f])).Append("\"]");
            }
            return sb.Append("]}]}").ToString();
        }

        /// <summary>The complete DS-31 fixture with <paramref name="id"/> replaced (or added) as the given 16×16 frames.</summary>
        private static IReadOnlyList<string> ValidateWithTile(string id, params string[][] frames) => ValidateWithPicture(id, 16, 16, frames);

        private static IReadOnlyList<string> ValidateWithPicture(string id, int w, int h, params string[][] frames)
        {
            ContentDb db = TestContent.Db;
            Dictionary<string, int[]> sprites = RequiredSprites(db);
            sprites.Remove(id);
            PixelArtLibrary art = PixelArtLibrary.Parse(ArtJson(sprites), EdgeJson(id, w, h, frames));
            return MediaValidator.Validate(art, AudioLibrary.Parse(SfxJson(SfxIds), MusicJson(MusicIds(db))), db);
        }

        private static List<string> BakedEdgeErrors(IReadOnlyList<string> errors)
        {
            var list = new List<string>();
            foreach (string e in errors)
            {
                if (e.Contains("baked edge")) list.Add(e);
            }
            return list;
        }

        /// <summary>The RGBA pixels of a synthetic picture as <see cref="PixelArtLibrary.Render"/> gives them to the rule.</summary>
        private static uint[] Rendered(string[] rows)
        {
            // an illust_ id: its size class also takes the 192×108 picture
            PixelArtLibrary lib = PixelArtLibrary.Parse(EdgeJson("illust_probe", rows[0].Length, rows.Length, rows));
            lib.TryGet("illust_probe", out PixelSprite s);
            return lib.Render(s, 0);
        }

        /// <summary>P-40 AC-01: a floor tile whose right column is one line of its darkest colour is one error naming the tile.</summary>
        [Test]
        public void P40_AC01_ABakedRightColumnIsOneError()
        {
            IReadOnlyList<string> errors = ValidateWithTile("tile_moss_floor_0", EdgeRows('k', null));
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.Contains("tile_moss_floor_0", errors[0]);
            StringAssert.Contains("baked edge", errors[0]);
            StringAssert.Contains("right column", errors[0]);
            StringAssert.Contains("P-40", errors[0]);
        }

        /// <summary>P-40 AC-01: the bottom row counts too; a tile with both baked lines is still one error (one per tile id).</summary>
        [Test]
        public void P40_AC01_ABakedBottomRowIsOneError_BothLinesAreStillOne()
        {
            IReadOnlyList<string> errors = ValidateWithTile("tile_kiln_door_open", EdgeRows(null, 'k'));
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.Contains("tile_kiln_door_open", errors[0]);
            StringAssert.Contains("bottom row", errors[0]);
            errors = ValidateWithTile("tile_kiln_ash", EdgeRows('k', 'k'));
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.Contains("tile_kiln_ash", errors[0]);
            StringAssert.Contains("right column and bottom row", errors[0]);
        }

        /// <summary>P-40 AC-01: every frame is checked — a clean frame 0 and a baked frame 1 is one error naming frame 1.</summary>
        [Test]
        public void P40_AC01_EveryFrameIsChecked()
        {
            IReadOnlyList<string> errors = ValidateWithTile("tile_moss_water", EdgeRows(null, null), EdgeRows(null, 'k'));
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.Contains("tile_moss_water frame 1", errors[0]);
        }

        /// <summary>
        /// P-40 AC-01, one error per tile id across frames (079 review W-1): a tile whose frame 0 (baked right column) and frame 1 (baked
        /// bottom row) are both baked is exactly one error, and it names the first baked frame, frame 0.
        /// </summary>
        [Test]
        public void P40_AC01_TwoBakedFramesAreOneErrorNamingFrame0()
        {
            IReadOnlyList<string> errors = ValidateWithTile("tile_moss_water", EdgeRows('k', null), EdgeRows(null, 'k'));
            Assert.AreEqual(1, errors.Count, Joined(errors));
            StringAssert.Contains("tile_moss_water frame 0", errors[0]);
            StringAssert.Contains("right column", errors[0]);
            Assert.IsFalse(errors[0].Contains("frame 1"), "the first baked frame is named: " + errors[0]);
        }

        /// <summary>
        /// P-40 AC-01, absent baked edge: a plain picture, a uniform edge that is not the darkest colour, an edge that is not one colour
        /// and a transparent edge are no error.
        /// </summary>
        [Test]
        public void P40_AC01_NoBakedEdgeIsNoError()
        {
            string[] broken = EdgeRows('k', null);
            broken[7] = broken[7].Substring(0, 15) + "l";   // one pixel of the right column differs
            var cases = new Dictionary<string, string[]>
            {
                ["plain picture"] = EdgeRows(null, null),
                ["uniform but not the darkest colour"] = EdgeRows('m', 'm'),
                ["not one colour"] = broken,
                ["transparent edge"] = EdgeRows('.', '.'),
            };
            foreach (KeyValuePair<string, string[]> c in cases)
            {
                IReadOnlyList<string> errors = ValidateWithTile("tile_moss_floor_1", c.Value);
                Assert.AreEqual(0, errors.Count, c.Key + ": " + Joined(errors));
            }
        }

        /// <summary>
        /// P-40 AC-01: the rule is <see cref="Autotile.HasBakedEdge"/> — for a table of pictures (baked right / bottom / both, absent,
        /// not darkest, broken, transparent, darkest colour also inside) the validator reports an error exactly when HasBakedEdge is true
        /// for the right column or the bottom row of the rendered picture.
        /// </summary>
        [Test]
        public void P40_AC01_TheRuleIsAutotileHasBakedEdge()
        {
            string[] broken = EdgeRows(null, 'k');
            broken[15] = "kkkkkkkkkkkkkkkl";
            var pictures = new List<string[]>
            {
                EdgeRows('k', null), EdgeRows(null, 'k'), EdgeRows('k', 'k'), EdgeRows(null, null), EdgeRows('m', null),
                EdgeRows(null, 'm'), broken, EdgeRows('.', null), EdgeRows('l', 'l'),
            };
            int baked = 0;
            for (int i = 0; i < pictures.Count; i++)
            {
                uint[] px = Rendered(pictures[i]);
                bool expected = Autotile.HasBakedEdge(px, 16, 16, true) || Autotile.HasBakedEdge(px, 16, 16, false);
                if (expected) baked++;
                IReadOnlyList<string> errors = ValidateWithTile("tile_kiln_stairs_down", pictures[i]);
                Assert.AreEqual(expected ? 1 : 0, BakedEdgeErrors(errors).Count, "picture " + i + ": " + Joined(errors));
            }
            Assert.AreEqual(3, baked, "premise: the table has baked and clean pictures");
        }

        /// <summary>
        /// P-40 AC-01: every listed P-40 kind (floor, grass, water, stairs, spring, dry spring, ash, door — the DS-31 tiles but wall and
        /// the DS-33 pieces of those kinds) is checked in both regions. The DS-33 names are set ids, so one alone is also a partial set.
        /// </summary>
        [Test]
        public void P40_AC01_EveryListedKindIsCheckedInEveryRegion()
        {
            CollectionAssert.AreEqual(new[]
            {
                "floor_0", "floor_1", "door_closed", "door_open", "grass_tall", "grass_short", "water",
                "stairs_up", "stairs_down", "spring", "spring_dry", "ash",
                "floor_2", "floor_deco_0", "floor_deco_1", "floor_deco_2", "floor_deco_3", "spring_stone",
                "grass_tall_1", "grass_short_1",
                "door_front_closed", "door_front_half", "door_front_open", "door_side_closed", "door_side_half", "door_side_open",
            }, MediaValidator.BakedEdgeTileNames);
            foreach (string palette in new[] { "moss", "kiln" })
            {
                foreach (string name in MediaValidator.BakedEdgeTileNames)
                {
                    string id = SpriteKeys.Tile(palette, name);
                    List<string> baked = BakedEdgeErrors(ValidateWithTile(id, EdgeRows('k', null)));
                    Assert.AreEqual(1, baked.Count, id + ": " + string.Join("\n", baked));
                    StringAssert.Contains(id, baked[0]);
                }
            }
        }

        /// <summary>
        /// P-40 AC-01 covers tile ids of the P-40 kinds only: a baked edge on a wall, a trap overlay or a region illustration (a card
        /// picture's vignette, e.g. illust_moss) is no P-40 error.
        /// </summary>
        [Test]
        public void P40_AC01_WallsTrapsAndIllustrationsAreNotChecked()
        {
            Assert.AreEqual(0, ValidateWithTile("tile_moss_wall", EdgeRows('k', 'k')).Count, "wall");
            Assert.AreEqual(0, ValidateWithTile("tile_trap_spike", EdgeRows('k', 'k')).Count, "trap overlay");
            Assert.IsEmpty(BakedEdgeErrors(ValidateWithTile("tile_kiln_face_mid", EdgeRows('k', 'k'))), "wall face piece");
            string[] illust = EdgeRows('k', 'k', 192, 108);
            Assert.IsTrue(Autotile.HasBakedEdge(Rendered(illust), 192, 108, true), "premise: the illustration has a baked-looking edge");
            Assert.IsEmpty(BakedEdgeErrors(ValidateWithPicture("illust_moss", 192, 108, illust)), "illustration");
        }

        private static IEnumerable<string> Repeat(string s, int n)
        {
            for (int i = 0; i < n; i++) yield return s;
        }
    }
}
