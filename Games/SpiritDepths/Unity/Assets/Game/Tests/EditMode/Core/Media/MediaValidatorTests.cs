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
        private static Dictionary<string, int[]> RequiredSprites(ContentDb db)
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
                sb.Append("{\"id\": \"").Append(kv.Key).Append("\", \"w\": ").Append(size).Append(", \"h\": ").Append(size).Append(", \"frames\": [");
                for (int f = 0; f < kv.Value[1]; f++)
                {
                    if (f > 0) sb.Append(',');
                    sb.Append('[');
                    for (int y = 0; y < size; y++)
                    {
                        if (y > 0) sb.Append(',');
                        sb.Append('"').Append(y == 0 ? "1" + row.Substring(1) : row).Append('"');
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

        private static IEnumerable<string> Repeat(string s, int n)
        {
            for (int i = 0; i < n; i++) yield return s;
        }
    }
}
