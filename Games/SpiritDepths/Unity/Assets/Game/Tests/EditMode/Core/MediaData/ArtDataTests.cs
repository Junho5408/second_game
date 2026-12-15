using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Media;
using SpiritDepths.Tests.Support;
using static SpiritDepths.Tests.MediaData.MediaDataFiles;

namespace SpiritDepths.Tests.MediaData
{
    /// <summary>
    /// The real pixel-art files (P13, DS-30/DS-31, CONTENT §14) against the real content: every content id has its picture,
    /// sizes/frames/recolour keys, and spot checks of the art rules (outline, element colour as body colour, no leak of the
    /// real kind of unidentified items).
    /// </summary>
    public class ArtDataTests
    {
        private static ContentDb Db => TestContent.Db;

        [Test]
        public void DS30_ArtFilesAreUtf8WithoutBomAndParse()
        {
            foreach (string name in ArtFiles)
            {
                string text = ReadArt(name);
                Assert.AreEqual('{', text[0], name + ".json must start with '{' (no BOM)");
                Assert.DoesNotThrow(() => ArtFile(name), name + ".json");
            }
            Assert.DoesNotThrow(() => Assert.IsNotNull(Art), "ids must be unique across the four files");
        }

        /// <summary>
        /// IC-20a/IC-20b (064): the optional art files ("fx", "title") are read when present and skipped when absent. A partial "fx"
        /// file (given by an in-memory reader over the shipped files) is one "partial set" error; without the file there is none.
        /// </summary>
        [Test]
        public void IC20b_OptionalFxFile_PartialIsAnError_AbsentIsNone()
        {
            CollectionAssert.AreEqual(new[] { "fx", "title" }, OptionalArtFiles);
            const string partialFx =
                "{\"version\": 1, \"palette\": {\".\": null, \"k\": \"#000000\"}, \"sprites\": [" +
                "{\"id\": \"emo_alert\", \"w\": 8, \"h\": 8, \"frames\": [[\"kkkkkkkk\",\"k......k\",\"k......k\",\"k......k\",\"k......k\",\"k......k\",\"k......k\",\"kkkkkkkk\"]]}]}";
            string WithFx(string name) => name == "fx" ? partialFx : Array.IndexOf(OptionalArtFiles, name) >= 0 ? null : TestContent.ReadArt(name);
            string WithoutOptional(string name) => Array.IndexOf(OptionalArtFiles, name) >= 0 ? null : TestContent.ReadArt(name);

            PixelArtLibrary withFx = LoadArt(WithFx);
            Assert.IsTrue(withFx.TryGet("emo_alert", out _), "the optional file was read");
            IReadOnlyList<string> errors = MediaValidator.Validate(withFx, Audio, Db);
            Assert.AreEqual(1, errors.Count, string.Join("\n", errors));
            StringAssert.StartsWith("fx: partial set, missing ", errors[0]);

            PixelArtLibrary without = LoadArt(WithoutOptional);
            Assert.IsFalse(without.TryGet("emo_alert", out _));
            Assert.IsEmpty(MediaValidator.Validate(without, Audio, Db), "no optional file: no error");
        }

        /// <summary>DS-30 for the optional files that exist (none before 065/070).</summary>
        [Test]
        public void DS30_OptionalArtFilesThatExistAreUtf8WithoutBomAndParse()
        {
            foreach (string name in OptionalArtFiles)
            {
                string text = TestContent.ReadArt(name);
                if (text == null) continue;
                Assert.AreEqual('{', text[0], name + ".json must start with '{' (no BOM)");
                Assert.DoesNotThrow(() => ArtFile(name), name + ".json");
            }
            Assert.Pass("optional files checked when present");
        }

        [Test]
        public void DS31_MediaValidatorReportsNoErrors()
        {
            IReadOnlyList<string> errors = MediaValidator.Validate(Art, Audio, Db);
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        /// <summary>
        /// DS-31 + DS-33 (AD-76, 062 from 063): every sprite is a DS-31 required id or an id of a DS-33 presentation set
        /// (<see cref="MediaValidator.Sets"/> — e.g. the creature clips, which are optional per id); every required id is there.
        /// </summary>
        [Test]
        public void DS31_NoSpriteOutsideTheRequiredList()
        {
            var ids = new List<string>(Art.Ids);
            List<string> extra = Stray(ids);
            Assert.IsEmpty(extra, "unexpected sprites: " + string.Join(", ", extra));
            var have = new HashSet<string>(ids, StringComparer.Ordinal);
            foreach (string id in MediaValidator.RequiredSpriteIds(Db)) Assert.IsTrue(have.Contains(id), "required sprite missing: " + id);
            Assert.AreEqual(ids.Count, have.Count, "sprite ids are unique");
        }

        /// <summary>
        /// P-17 AC-01 / 063 AC-1 (073 from review 063): the shipped art has the whole DS-33 "creature_clips" set — run, attack, cast
        /// and faint for each of the 17 creature pictures (16 species + creature_bellcrab_p2) = 68 ids. The set rule (AD-76) alone
        /// accepts an empty set; this test pins that 063 filled it.
        /// </summary>
        [Test]
        public void P17_AC01_TheCreatureClipSetIsComplete()
        {
            MediaSet clips = null;
            foreach (MediaSet set in MediaValidator.Sets(Db))
            {
                if (set.Name == MediaValidator.CreatureClipsSet) clips = set;
            }
            Assert.IsNotNull(clips, "the DS-33 creature_clips set");
            Assert.AreEqual(68, clips.Ids.Count, "17 pictures × 4 clips (run, attack, cast, faint)");
            IReadOnlyList<string> missing = MediaValidator.MissingInSet(Art, clips);
            Assert.IsEmpty(missing, "missing clips: " + string.Join(", ", missing));
        }

        /// <summary>
        /// P-29 … P-31 / DS-33 (077 from review 065 W-4): the shipped art has the whole DS-33 "fx" set — the 14 effect sprites of 065
        /// (emo_z, emo_alert, emo_lost, 5 orbs, the two icebound overlays, sparkle, heart, spike, the spring illustration). The set
        /// rule (AD-76) alone accepts an all-absent set; this test pins that 065 filled it, so losing fx.json or its ids fails here.
        /// </summary>
        [Test]
        public void P29_P31_TheFxSetIsComplete()
        {
            MediaSet fx = null;
            foreach (MediaSet set in MediaValidator.Sets(Db))
            {
                if (set.Name == "fx") fx = set;
            }
            Assert.IsNotNull(fx, "the DS-33 fx set");
            Assert.AreEqual(14, fx.Ids.Count, "DS-33: 14 effect sprites");
            IReadOnlyList<string> missing = MediaValidator.MissingInSet(Art, fx);
            Assert.IsEmpty(missing, "missing fx sprites: " + string.Join(", ", missing));
            Assert.AreEqual(3, ArtFrames(SpriteKeys.FxSparkle), "fx_sparkle: 3 frames (cross, dimmer cross, dot)");
            Assert.AreEqual(2, ArtFrames(SpriteKeys.FxSpike), "fx_spike: 2 frames (frame 1 at the peak)");
        }

        private static int ArtFrames(string id) => Art.TryGet(id, out PixelSprite s) ? s.Frames.Count : 0;

        /// <summary>The stray-id check itself: a sprite id outside DS-31 and every DS-33 set is reported; set ids are not.</summary>
        [Test]
        public void DS31_TheStrayCheckReportsAnIdOutsideTheListsAndSets()
        {
            var ids = new List<string>(MediaValidator.RequiredSpriteIds(Db));
            foreach (MediaSet set in MediaValidator.Sets(Db)) ids.AddRange(set.Ids);
            Assert.IsEmpty(Stray(ids), "required + set ids are all allowed");
            ids.Add("creature_stray_extra");
            CollectionAssert.AreEqual(new[] { "creature_stray_extra" }, Stray(ids));
        }

        /// <summary>The ids that are neither DS-31 required nor in a DS-33 set, in the given order.</summary>
        private static List<string> Stray(IEnumerable<string> ids)
        {
            var allowed = new HashSet<string>(MediaValidator.RequiredSpriteIds(Db), StringComparer.Ordinal);
            foreach (MediaSet set in MediaValidator.Sets(Db))
            {
                foreach (string id in set.Ids) allowed.Add(id);
            }
            var extra = new List<string>();
            foreach (string id in ids)
            {
                if (!allowed.Contains(id)) extra.Add(id);
            }
            return extra;
        }

        [Test]
        public void DS31_EverySpeciesHasTwoFramePicture_BossesAre32()
        {
            Assert.AreEqual(16, Db.SpeciesList.Count);
            foreach (SpeciesDef sp in Db.SpeciesList)
            {
                PixelSprite s = Sprite(SpriteKeys.Creature(sp.Id));
                int size = sp.BossPhases.Count > 0 ? 32 : 16;
                Assert.AreEqual(size, s.Width, sp.Id);
                Assert.AreEqual(size, s.Height, sp.Id);
                Assert.AreEqual(2, s.Frames.Count, sp.Id);
                Assert.IsTrue(ArtFile("creatures").TryGet(s.Id, out _), sp.Id + " lives in creatures.json");
            }
            PixelSprite p2 = Sprite("creature_bellcrab_p2");
            Assert.AreEqual(32, p2.Width);
            Assert.AreEqual(32, p2.Height);
            Assert.AreEqual(2, p2.Frames.Count);
            Assert.AreEqual(16, Sprite("creature_sparknut").Width);
            Assert.AreEqual(32, Sprite("creature_moundmother").Width);
            Assert.IsFalse(Art.TryGet("creature_moundmother_p2", out _), "moundmother keeps its element in phase 2 (no _p2)");
        }

        [Test]
        public void DS30_CreaturesAreOutlinedAndAnimated()
        {
            foreach (PixelSprite s in ArtFile("creatures").Sprites)
            {
                for (int f = 0; f < s.Frames.Count; f++)
                {
                    uint[] px = Art.Render(s, f);
                    for (int y = 0; y < s.Height; y++)
                    {
                        for (int x = 0; x < s.Width; x++)
                        {
                            uint c = px[y * s.Width + x];
                            if ((c & 0xFF) == 0 || c == Outline) continue;
                            bool edge = Open(px, s.Width, s.Height, x - 1, y) || Open(px, s.Width, s.Height, x + 1, y) ||
                                        Open(px, s.Width, s.Height, x, y - 1) || Open(px, s.Width, s.Height, x, y + 1);
                            Assert.IsFalse(edge, s.Id + " frame " + I(f) + ": pixel (" + I(x) + "," + I(y) + ") " + Hex(c) + " is not outlined");
                        }
                    }
                }
                CollectionAssert.AreNotEqual(s.Frames[0], s.Frames[1], s.Id + ": the two frames must differ (idle animation)");
                Assert.Greater(Transparent(Art.Render(s, 0)), 0, s.Id + " has a transparent background");
            }
        }

        /// <summary>
        /// CONTENT §14 "속성 색을 몸 주색으로": in every frame of every creature picture the most frequent non-outline colour is the
        /// element colour — the idle picture and (073, from review 063) each of its P-17 clips (run, attack, cast, faint; the set is
        /// complete, <see cref="P17_AC01_TheCreatureClipSetIsComplete"/>). Phase 2 of the bell crab and its clips are fire.
        /// </summary>
        [Test]
        public void CONTENT14_BodyColourIsTheElementColour()
        {
            foreach (SpeciesDef sp in Db.SpeciesList)
            {
                string element = sp.BossPhases.Count > 0 ? sp.BossPhases[0].ElementId : sp.ElementId;
                AssertPictureColours(SpriteKeys.Creature(sp.Id), element);
            }
            // phase 2 of the bell crab turns fire (CONTENT §2.2, §10.2)
            SpeciesDef crab = Db.Species("bellcrab");
            Assert.AreEqual("electric", crab.BossPhases[0].ElementId);
            Assert.AreEqual("fire", crab.BossPhases[1].ElementId);
            AssertPictureColours(SpriteKeys.CreaturePhase2("bellcrab"), "fire");
            CollectionAssert.AreNotEqual(Sprite("creature_bellcrab").Frames[0], Sprite("creature_bellcrab_p2").Frames[0]);
        }

        /// <summary>The idle picture <paramref name="baseKey"/> and each of its clips (all must exist) keep the element colour.</summary>
        private static void AssertPictureColours(string baseKey, string elementId)
        {
            foreach (string clip in SpriteKeys.ClipNames) AssertMainColour(SpriteKeys.CreatureClip(baseKey, clip), elementId);
        }

        [Test]
        public void DS31_EveryRegionHasAllTiles_OpaqueAndDistinct()
        {
            var palettes = new List<string>();
            foreach (RegionDef r in Db.Regions) palettes.Add(r.PaletteId);
            CollectionAssert.AreEqual(new[] { "moss", "kiln" }, palettes);
            foreach (string pal in palettes)
            {
                foreach (string n in SpriteKeys.TileNames)
                {
                    PixelSprite s = Sprite(SpriteKeys.Tile(pal, n));
                    Assert.AreEqual(16, s.Width, s.Id);
                    Assert.AreEqual(16, s.Height, s.Id);
                    Assert.IsTrue(ArtFile("tiles").TryGet(s.Id, out _), s.Id + " lives in tiles.json");
                    // BoardView paints terrain as one opaque texture: a transparent tile pixel would show as black.
                    Assert.AreEqual(0, Transparent(Art.Render(s, 0)), s.Id + " must be fully opaque");
                }
                // decoration variants differ
                CollectionAssert.AreNotEqual(Sprite(SpriteKeys.Tile(pal, "floor_0")).Frames[0], Sprite(SpriteKeys.Tile(pal, "floor_1")).Frames[0], pal);
            }
            // the two regions are painted differently (CONTENT §7.2: green-grey vs brown-red floors)
            uint moss = MainColour(Art.Render(Sprite("tile_moss_floor_0"), 0));
            uint kiln = MainColour(Art.Render(Sprite("tile_kiln_floor_0"), 0));
            Assert.AreNotEqual(moss, kiln);
            Assert.Greater((int)((moss >> 16) & 0xFF), (int)(moss >> 24), "moss floor is greenish");
            Assert.Greater((int)(kiln >> 24), (int)((kiln >> 16) & 0xFF), "kiln floor is reddish brown");
        }

        [Test]
        public void DS31_TrapTilesAreOverlays()
        {
            Assert.AreEqual(4, Db.TrapList.Count);
            foreach (TrapDef t in Db.TrapList)
            {
                PixelSprite s = Sprite(SpriteKeys.Trap(t.Id));
                Assert.AreEqual(16, s.Width, s.Id);
                uint[] px = Art.Render(s, 0);
                Assert.Greater(Transparent(px), 0, s.Id + " is drawn over the floor (transparent background)");
                Assert.Less(Transparent(px), 256, s.Id + " is not empty");
            }
            Assert.IsTrue(Art.TryGet("tile_trap_spike", out _));
            Assert.IsTrue(Art.TryGet("tile_trap_warp", out _));
        }

        [Test]
        public void DS31_IdentifiedItemsHavePictures_UnidentifiedOnlyTemplates()
        {
            int identified = 0;
            foreach (ItemDef i in Db.ItemList)
            {
                bool has = Art.TryGet(SpriteKeys.Item(i.Id), out PixelSprite s);
                if (i.Unidentified)
                {
                    // CONTENT §14: no picture that depends on the real kind.
                    Assert.IsFalse(has, i.Id + " must not have its own picture");
                    continue;
                }
                identified++;
                Assert.IsTrue(has, i.Id);
                Assert.AreEqual(16, s.Width, i.Id);
                Assert.IsTrue(ArtFile("items").TryGet(s.Id, out _), s.Id + " lives in items.json");
            }
            Assert.AreEqual(7, identified);
            Assert.AreEqual(20, Db.ItemList.Count);
        }

        [Test]
        public void DS30_DewTemplateRecolorsOnlyKeys1And2()
        {
            PixelSprite dew = Sprite(SpriteKeys.DewTemplate);
            CollectionAssert.AreEqual(new[] { '1', '2' }, dew.RecolorKeys);
            int k1 = KeyIndex(dew, '1'), k2 = KeyIndex(dew, '2');
            int n1 = 0, n2 = 0;
            foreach (int idx in dew.Frames[0])
            {
                if (idx == k1) n1++;
                if (idx == k2) n2++;
            }
            Assert.Greater(n1, 20, "liquid colour area");
            Assert.Greater(n2, 3, "darker liquid area");

            Assert.AreEqual(8, Db.Names.DewColors.Count);
            uint[] before = Art.Render(dew, 0);
            foreach (NamePoolEntry c in Db.Names.DewColors)
            {
                uint colour = PixelArtLibrary.ParseColor(c.ColorHex);
                var recolor = new Dictionary<char, uint> { { '1', colour }, { '2', PixelArtLibrary.Shade(colour, 60) } };
                uint[] after = Art.Render(dew, 0, recolor);
                for (int p = 0; p < after.Length; p++)
                {
                    int idx = dew.Frames[0][p];
                    if (idx == k1) Assert.AreEqual(colour, after[p], c.Id);
                    else if (idx == k2) Assert.AreEqual(PixelArtLibrary.Shade(colour, 60), after[p], c.Id);
                    else Assert.AreEqual(before[p], after[p], c.Id + ": only keys 1 and 2 change");
                }
            }

            // no other item picture uses the recolour keys (an assigned colour can never tint them)
            foreach (PixelSprite s in ArtFile("items").Sprites)
            {
                if (s.Id == SpriteKeys.DewTemplate) continue;
                foreach (int idx in s.Frames[0]) Assert.IsTrue(idx != k1 && idx != k2, s.Id + " uses a recolour key");
            }
        }

        [Test]
        public void DS31_CharmTemplateAndGlyphs()
        {
            PixelSprite paper = Sprite(SpriteKeys.CharmTemplate);
            Assert.AreEqual(16, paper.Width);
            uint[] px = Art.Render(paper, 0);
            // SpriteBank.GetComposite centres the 8×8 glyph: (16 − 8) / 2 = 4 → cells 4..11 must be paper.
            for (int y = 4; y < 12; y++)
            {
                for (int x = 4; x < 12; x++) Assert.AreNotEqual(0u, px[y * 16 + x] & 0xFF, "charm centre (" + I(x) + "," + I(y) + ")");
            }
            Assert.AreEqual(8, Db.Names.CharmGlyphs.Count);
            var seen = new List<uint[]>();
            foreach (NamePoolEntry g in Db.Names.CharmGlyphs)
            {
                PixelSprite s = Sprite(SpriteKeys.Glyph(g.Id));
                Assert.AreEqual(8, s.Width, s.Id);
                Assert.AreEqual(8, s.Height, s.Id);
                uint[] gp = Art.Render(s, 0);
                Assert.Greater(Transparent(gp), 0, s.Id + " transparent background");
                Assert.Less(Transparent(gp), 64, s.Id + " not empty");
                foreach (uint[] other in seen) CollectionAssert.AreNotEqual(other, gp, s.Id + " differs from the other glyphs");
                seen.Add(gp);
            }
        }

        [Test]
        public void DS31_ElementIconsShowTheElementColour()
        {
            Assert.AreEqual(6, Db.ElementList.Count);
            foreach (ElementDef e in Db.ElementList)
            {
                PixelSprite s = Sprite(SpriteKeys.ElementIcon(e.Id));
                Assert.AreEqual(8, s.Width, s.Id);
                Assert.AreEqual(8, s.Height, s.Id);
                Assert.IsTrue(ArtFile("ui").TryGet(s.Id, out _), s.Id + " lives in ui.json");
                Assert.IsTrue(Contains(Art.Render(s, 0), PixelArtLibrary.ParseColor(e.ColorHex)), s.Id + " uses " + e.ColorHex);
            }
        }

        [Test]
        public void DS31_StatusIconsShowTheIconColour()
        {
            Assert.AreEqual(11, Db.StatusList.Count);
            var seen = new List<uint[]>();
            foreach (StatusDef st in Db.StatusList)
            {
                PixelSprite s = Sprite(SpriteKeys.StatusIcon(st.Id));
                Assert.AreEqual(8, s.Width, s.Id);
                Assert.AreEqual(8, s.Height, s.Id);
                uint[] px = Art.Render(s, 0);
                Assert.Greater(CountOf(px, PixelArtLibrary.ParseColor(st.IconColorHex)), 11, s.Id + " badge colour = iconColor " + st.IconColorHex);
                foreach (uint[] other in seen) CollectionAssert.AreNotEqual(other, px, s.Id + " differs from the other status icons");
                seen.Add(px);
            }
        }

        [Test]
        public void DS31_UiCursorAndMarkers()
        {
            CollectionAssert.AreEqual(new[] { "cursor", "target", "target_bad", "alert", "focus", "stairs_hint" }, SpriteKeys.UiNames);
            foreach (string n in SpriteKeys.UiNames)
            {
                PixelSprite s = Sprite(SpriteKeys.Ui(n));
                Assert.AreEqual(16, s.Width, s.Id);
                Assert.AreEqual(16, s.Height, s.Id);
                Assert.Greater(Transparent(Art.Render(s, 0)), 0, s.Id + " is an overlay");
            }
            // the cursor frame leaves the cell centre visible
            uint[] cursor = Art.Render(Sprite("ui_cursor"), 0);
            Assert.AreEqual(0u, cursor[7 * 16 + 7] & 0xFF);
            Assert.AreEqual(0u, cursor[8 * 16 + 8] & 0xFF);
        }

        [Test]
        public void DS30_PaletteSpotChecks()
        {
            PixelSprite sparknut = Sprite("creature_sparknut");
            Assert.AreEqual(PixelArtLibrary.ParseColor("#1B1426"), sparknut.Palette[KeyIndex(sparknut, 'k')], "outline key k");
            Assert.AreEqual(PixelArtLibrary.ParseColor("#F26B3A"), sparknut.Palette[KeyIndex(sparknut, 'o')], "fire key o");
            Assert.AreEqual(-1, KeyIndex(sparknut, '.'), "'.' is transparent, not a colour");
            Assert.AreEqual(0, sparknut.RecolorKeys.Count);
            Assert.AreEqual(0, Sprite("tile_moss_wall").RecolorKeys.Count);
            Assert.AreEqual(0, Sprite("icon_element_fire").RecolorKeys.Count);
        }

        [Test]
        public void DS30_ItemAndUiPicturesAreOutlined_GlyphsAreBareInk()
        {
            // Item pictures and UI icons sit on the board/panels, so each one shows the dark outline colour somewhere.
            // Charm glyphs are overlays on the paper template: ink only, no outline, a single colour.
            foreach (string f in new[] { "items", "ui" })
            {
                foreach (PixelSprite s in ArtFile(f).Sprites)
                {
                    uint[] px = Art.Render(s, 0);
                    if (s.Id.StartsWith("glyph_", StringComparison.Ordinal))
                    {
                        Assert.AreEqual(0, CountOf(px, Outline), s.Id + " is bare ink (no outline)");
                        var inks = new HashSet<uint>();
                        foreach (uint c in px)
                        {
                            if ((c & 0xFF) != 0) inks.Add(c);
                        }
                        Assert.AreEqual(1, inks.Count, s.Id + " uses one ink colour");
                        continue;
                    }
                    Assert.Greater(CountOf(px, Outline), 3, s.Id + " shows the outline colour #1B1426");
                }
            }
        }

        private static int KeyIndex(PixelSprite s, char key)
        {
            for (int i = 0; i < s.PaletteKeys.Count; i++)
            {
                if (s.PaletteKeys[i] == key) return i;
            }
            return -1;
        }

        private static int CountOf(uint[] px, uint colour)
        {
            int n = 0;
            foreach (uint c in px)
            {
                if (c == colour) n++;
            }
            return n;
        }

        private static void AssertMainColour(string spriteId, string elementId)
        {
            Assert.IsTrue(Db.TryGetElement(elementId, out ElementDef e), elementId);
            PixelSprite s = Sprite(spriteId);
            uint expected = PixelArtLibrary.ParseColor(e.ColorHex);
            for (int f = 0; f < s.Frames.Count; f++)
            {
                uint main = MainColour(Art.Render(s, f));
                Assert.AreEqual(expected, main, spriteId + " frame " + I(f) + ": body colour " + Hex(main) + ", expected " + e.ColorHex);
            }
        }

        private static bool Open(uint[] px, int w, int h, int x, int y) =>
            x < 0 || y < 0 || x >= w || y >= h || (px[y * w + x] & 0xFF) == 0;
    }
}
