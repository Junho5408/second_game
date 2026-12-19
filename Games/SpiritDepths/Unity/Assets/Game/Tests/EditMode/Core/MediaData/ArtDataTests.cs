using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Json;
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

        /// <summary>DS-33 "ui_chrome" (DATA_STRUCTURE table, 37 ids) — spec literals, not <c>SpriteKeys.UiChromeIds</c>.</summary>
        private static readonly IReadOnlyList<string> SpecUiChrome = Array.AsReadOnly(new[]
        {
            "ui_frame_window", "ui_frame_button", "ui_frame_button_down", "ui_frame_button_off", "ui_frame_slot", "ui_frame_tag",
            "ui_frame_toast", "ui_frame_bar",
            "ui_tool_wait", "ui_tool_rest", "ui_tool_search", "ui_tool_bag", "ui_tool_menu",
            "ui_icon_light", "ui_icon_mode_follow", "ui_icon_mode_fight", "ui_icon_mode_hold", "ui_icon_focus", "ui_icon_region_moss",
            "ui_icon_region_kiln", "ui_icon_boss", "ui_icon_danger", "ui_icon_resume", "ui_mouse_left", "icon_knot_sturdy",
            "icon_knot_nimble", "icon_knot_resonance", "ui_icon_title_new", "ui_icon_title_continue", "ui_icon_title_delete",
            "ui_icon_title_records", "ui_icon_title_settings",
            "ui_busy", "cursor_point", "cursor_aim", "cursor_attack", "cursor_grab",
        });

        /// <summary>DS-33 "title" (6 ids): the four background layers, the logo and the light seed — spec literals.</summary>
        private static readonly IReadOnlyList<string> SpecTitle = Array.AsReadOnly(new[]
        {
            "title_layer_0", "title_layer_1", "title_layer_2", "title_layer_3", "title_logo", "title_seed",
        });

        /// <summary>
        /// DS-33 / AD-76 (087 from review 070 W-2, as 073/077/079 did for their sets): the shipped art has the whole "ui_chrome" set
        /// (37 ids: 8 chrome pieces, 5 tools, 19 icons, the 4-frame busy seed, 4 cursors) and the whole "title" set (6 ids). The set rule
        /// alone accepts an all-absent set (the Runtime then silently draws the code fallbacks), so losing ui.json's chrome ids or the
        /// optional title.json fails here.
        /// </summary>
        [Test]
        public void DS33_TheUiChromeAndTitleSetsAreComplete()
        {
            MediaSet chrome = null, title = null;
            foreach (MediaSet set in MediaValidator.Sets(Db))
            {
                if (set.Name == "ui_chrome") chrome = set;
                if (set.Name == "title") title = set;
            }
            Assert.IsNotNull(chrome, "the DS-33 ui_chrome set");
            Assert.IsNotNull(title, "the DS-33 title set");
            Assert.AreEqual(37, chrome.Ids.Count, "DS-33: 37 ui_chrome ids");
            Assert.AreEqual(6, title.Ids.Count, "DS-33: 6 title ids");
            CollectionAssert.AreEquivalent(SpecUiChrome, chrome.Ids, "the ui_chrome ids of the DS-33 table");
            CollectionAssert.AreEquivalent(SpecTitle, title.Ids, "the title ids of the DS-33 table");
            IReadOnlyList<string> missingChrome = MediaValidator.MissingInSet(Art, chrome);
            Assert.IsEmpty(missingChrome, "missing ui_chrome sprites: " + string.Join(", ", missingChrome));
            IReadOnlyList<string> missingTitle = MediaValidator.MissingInSet(Art, title);
            Assert.IsEmpty(missingTitle, "missing title sprites: " + string.Join(", ", missingTitle));
            Assert.AreEqual(4, ArtFrames("ui_busy"), "P-61 / DS-33: ui_busy has 4 frames");
        }

        /// <summary>The completeness check above fails without the ui_chrome ids or without title.json (the AD-76 hole it closes).</summary>
        [Test]
        public void DS33_DroppingTheUiChromeOrTitleSetFailsTheCompletenessCheck()
        {
            MediaSet chrome = null, title = null;
            foreach (MediaSet set in MediaValidator.Sets(Db))
            {
                if (set.Name == "ui_chrome") chrome = set;
                if (set.Name == "title") title = set;
            }
            Assert.IsNotNull(chrome);
            Assert.IsNotNull(title);
            var dropChrome = new HashSet<string>(SpecUiChrome, StringComparer.Ordinal);
            string NoChrome(string name)
            {
                string text = TestContent.ReadArt(name);
                return text != null ? WithoutSprites(text, dropChrome) : null;
            }
            PixelArtLibrary withoutChrome = LoadArt(NoChrome);
            Assert.AreEqual(37, MediaValidator.MissingInSet(withoutChrome, chrome).Count, "no ui_chrome ids → all 37 missing");
            Assert.IsEmpty(MediaValidator.MissingInSet(withoutChrome, title), "the title set is untouched");
            string NoTitle(string name) => name == "title" ? null : TestContent.ReadArt(name);
            PixelArtLibrary withoutTitle = LoadArt(NoTitle);
            Assert.AreEqual(6, MediaValidator.MissingInSet(withoutTitle, title).Count, "no title.json → all 6 missing");
        }

        private static int ArtFrames(string id) => Art.TryGet(id, out PixelSprite s) ? s.Frames.Count : 0;

        /// <summary>The two chrome pieces whose art fill the Runtime makes translucent (P-51; <c>UiChrome.ArtFillAlpha</c>).</summary>
        private static readonly string[] FlatFillPieces = { "ui_frame_slot", "ui_frame_toast" };

        /// <summary>
        /// P-51 / DS-33 (092 from review 087 W-1): the Runtime (<c>UiChrome.ArtFillAlpha</c>) restores the P-51 fill alpha on the
        /// slot and toast art by recolouring every pixel equal to the centre pixel, with no ring or position limit. That is right
        /// only while the art keeps one rule: the fill is a single flat opaque colour that fills rings 2 and up and is never used on
        /// the border (rings 0–1). The shipped ui_frame_slot and ui_frame_toast keep it (<see cref="FlatFillProblems"/> is empty).
        /// </summary>
        [Test]
        public void P51_TheSlotAndToastFillIsOneFlatColourOffTheBorder()
        {
            foreach (string id in FlatFillPieces)
            {
                List<string> problems = FlatFillProblems(Art, id);
                Assert.IsEmpty(problems, string.Join("\n", problems));
            }
        }

        /// <summary>
        /// The flat-fill check itself (092): with the shipped ui.json and one fixture piece swapped in, a border drawn in the fill colour
        /// (ring 1 and ring 0), a dithered fill, a highlight at the centre and a transparent centre are each reported; a different but
        /// flat fill colour is no problem (the check is the rule, not the shipped colours).
        /// </summary>
        [Test]
        public void P51_ABorderInTheFillColourOrADitheredFillFailsTheFlatFillCheck()
        {
            // ui.json palette: k #1B1426 outline, H #2F2940 inner line, R #15121D slot fill, D #B5A47E toast line,
            // G #1F1B2A toast fill, O #221E30, K #FFF4C8.
            string borderInFill = SpriteJson("ui_frame_slot", 10, 10, new[]
            {
                ".kkkkkkkk.", "kHHHRHHHHk", "kHRRRRRRHk", "kHRRRRRRHk", "kHRRRRRRHk",
                "kHRRRRRRHk", "kHRRRRRRHk", "kHRRRRRRHk", "kHHHHHHHHk", ".kkkkkkkR.",
            });
            CollectionAssert.AreEqual(new[]
            {
                "ui_frame_slot: the fill colour #15121D at ring 1 (4, 1) — a border pixel in the fill colour turns translucent",
                "ui_frame_slot: the fill colour #15121D at ring 0 (8, 9) — a border pixel in the fill colour turns translucent",
            }, FlatFillProblems(WithUiPiece("ui_frame_slot", borderInFill), "ui_frame_slot"));

            string dithered = SpriteJson("ui_frame_toast", 8, 8, new[]
            {
                ".kkkkkk.", "kDDDDDDk", "kDGOGODk", "kDOGOGDk", "kDGOGODk", "kDOGOGDk", "kDDDDDDk", ".kkkkkk.",
            });
            var expectDither = new List<string>();
            // { x, y, ring }: the 8 O pixels, row by row; (4, 3) and (3, 4) are in the inner 2×2 (ring 3).
            foreach (int[] p in new[]
                     {
                         new[] { 3, 2, 2 }, new[] { 5, 2, 2 }, new[] { 2, 3, 2 }, new[] { 4, 3, 3 },
                         new[] { 3, 4, 3 }, new[] { 5, 4, 2 }, new[] { 2, 5, 2 }, new[] { 4, 5, 2 },
                     })
            {
                expectDither.Add("ui_frame_toast: ring " + I(p[2]) + " (" + I(p[0]) + ", " + I(p[1]) + ") is #221E30, not the fill #1F1B2A — the fill must be one flat colour");
            }
            CollectionAssert.AreEqual(expectDither, FlatFillProblems(WithUiPiece("ui_frame_toast", dithered), "ui_frame_toast"));

            string highlight = SpriteJson("ui_frame_toast", 8, 8, new[]
            {
                ".kkkkkk.", "kDDDDDDk", "kDGGGGDk", "kDGGGGDk", "kDGGKGDk", "kDGGGGDk", "kDDDDDDk", ".kkkkkk.",
            });
            List<string> lit = FlatFillProblems(WithUiPiece("ui_frame_toast", highlight), "ui_frame_toast");
            Assert.AreEqual(15, lit.Count, "a centre highlight: the other 15 fill pixels are reported — " + string.Join("\n", lit));
            Assert.AreEqual("ui_frame_toast: ring 2 (2, 2) is #1F1B2A, not the fill #FFF4C8 — the fill must be one flat colour", lit[0]);
            Assert.AreEqual("ui_frame_toast: ring 3 (3, 3) is #1F1B2A, not the fill #FFF4C8 — the fill must be one flat colour", lit[5]);

            string hollow = SpriteJson("ui_frame_toast", 8, 8, new[]
            {
                ".kkkkkk.", "kDDDDDDk", "kD....Dk", "kD....Dk", "kD....Dk", "kD....Dk", "kDDDDDDk", ".kkkkkk.",
            });
            CollectionAssert.AreEqual(new[] { "ui_frame_toast: the centre (4, 4) is transparent — no P-51 fill" },
                FlatFillProblems(WithUiPiece("ui_frame_toast", hollow), "ui_frame_toast"));

            string otherFlat = SpriteJson("ui_frame_slot", 10, 10, new[]
            {
                ".kkkkkkkk.", "kHHHHHHHHk", "kHOOOOOOHk", "kHOOOOOOHk", "kHOOOOOOHk",
                "kHOOOOOOHk", "kHOOOOOOHk", "kHOOOOOOHk", "kHHHHHHHHk", ".kkkkkkkk.",
            });
            List<string> none = FlatFillProblems(WithUiPiece("ui_frame_slot", otherFlat), "ui_frame_slot");
            Assert.IsEmpty(none, "premise: another flat fill colour keeps the rule — " + string.Join("\n", none));
        }

        /// <summary>The art library with the shipped ui.json whose sprite <paramref name="id"/> is replaced by <paramref name="sprite"/>.</summary>
        private static PixelArtLibrary WithUiPiece(string id, string sprite)
        {
            var drop = new HashSet<string>(StringComparer.Ordinal) { id };
            PixelArtLibrary art = LoadArt(name => name == "ui" ? ReplacingSprites(ReadArt("ui"), drop, sprite) : TestContent.ReadArt(name));
            Assert.IsTrue(art.TryGet(id, out _), "premise: the fixture " + id + " is read");
            return art;
        }

        /// <summary>
        /// Every way frame 0 of <paramref name="id"/> (the frame <c>UiChrome</c> draws) breaks the P-51 flat-fill rule (empty = keeps
        /// it). The fill is the centre pixel (<c>px[(n/2)·n + n/2]</c>, as <c>UiChrome.ArtFillAlpha</c> picks it) and must be opaque;
        /// ring r of a pixel is its distance to the nearest edge (<c>min(x, y, w−1−x, h−1−y)</c>). Every ring ≥ 2 pixel must equal the
        /// fill exactly (RGBA), and no ring 0–1 pixel may. Pixels are listed row by row, top first.
        /// </summary>
        private static List<string> FlatFillProblems(PixelArtLibrary art, string id)
        {
            var problems = new List<string>();
            if (!art.TryGet(id, out PixelSprite s))
            {
                problems.Add(id + ": missing");
                return problems;
            }
            int w = s.Width, h = s.Height;
            if (w != h)
            {
                problems.Add(id + " is " + I(w) + "x" + I(h) + ", expected square");
                return problems;
            }
            uint[] px = art.Render(s, 0);
            int cx = w / 2, cy = h / 2;
            uint fill = px[cy * w + cx];
            if ((fill & 0xFFu) == 0u)
            {
                problems.Add(id + ": the centre (" + I(cx) + ", " + I(cy) + ") is transparent — no P-51 fill");
                return problems;
            }
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int ring = Math.Min(Math.Min(x, y), Math.Min(w - 1 - x, h - 1 - y));
                    uint c = px[y * w + x];
                    string at = " (" + I(x) + ", " + I(y) + ")";
                    if (ring >= 2 && c != fill)
                        problems.Add(id + ": ring " + I(ring) + at + " is " + Hex(c) + ", not the fill " + Hex(fill) + " — the fill must be one flat colour");
                    else if (ring < 2 && c == fill)
                        problems.Add(id + ": the fill colour " + Hex(fill) + " at ring " + I(ring) + at + " — a border pixel in the fill colour turns translucent");
                }
            }
            return problems;
        }

        /// <summary>
        /// P-43 AC-04 / 069 review W-1 (079): the shipped art has both whole DS-33 region sets, modelled on
        /// <see cref="P17_AC01_TheCreatureClipSetIsComplete"/> — the set rule (AD-76) alone accepts an all-absent set, so this pins that 069
        /// filled them (dropping a region set fails here, see <see cref="P43_AC04_DroppingARegionSetFailsTheCompletenessCheck"/>).
        /// Checks (<see cref="RegionSetProblems"/>): MissingInSet is empty for every region_* set, the per-kind counts of DS-31/DS-33, every
        /// eave 16×6 and no transparent pixel in an eave's rows 0-2 (P-43 AC-02: the eave hides the feet — 069 review R-1).
        /// </summary>
        [Test]
        public void P43_AC04_TheRegionSetsAreComplete()
        {
            List<string> problems = RegionSetProblems(Art);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>
        /// The completeness check itself (079): the shipped tiles.json without every id of the "region_kiln" set still passes
        /// <see cref="MediaValidator.Validate"/> (all-absent is a valid set), but <see cref="RegionSetProblems"/> reports the kiln set.
        /// </summary>
        [Test]
        public void P43_AC04_DroppingARegionSetFailsTheCompletenessCheck()
        {
            MediaSet kiln = null;
            foreach (MediaSet set in MediaValidator.Sets(Db))
            {
                if (set.Name == "region_kiln") kiln = set;
            }
            Assert.IsNotNull(kiln, "the DS-33 region_kiln set");
            var drop = new HashSet<string>(kiln.Ids, StringComparer.Ordinal);
            PixelArtLibrary without = LoadArt(name => name == "tiles" ? WithoutSprites(ReadArt("tiles"), drop) : TestContent.ReadArt(name));
            Assert.IsFalse(without.TryGet("tile_kiln_top_0", out _), "premise: the kiln pieces are gone");
            Assert.IsTrue(without.TryGet("tile_kiln_wall", out _), "premise: the DS-31 kiln tiles stay");
            IReadOnlyList<string> errors = MediaValidator.Validate(without, Audio, Db);
            Assert.IsEmpty(errors, "premise: an all-absent set passes the set rule — " + string.Join("\n", errors));
            List<string> problems = RegionSetProblems(without);
            Assert.IsNotEmpty(problems);
            StringAssert.StartsWith("region_kiln: missing ", problems[0]);
            foreach (string p in problems)
            {
                bool moss = p.StartsWith("region_moss", StringComparison.Ordinal) || p.StartsWith("moss:", StringComparison.Ordinal) ||
                            p.StartsWith("tile_moss_", StringComparison.Ordinal);
                Assert.IsFalse(moss, "the moss set is whole: " + p);
            }
        }

        /// <summary>
        /// The completeness check itself, per-kind counts (079 review W-2): one extra kiln top piece (tile_kiln_top_16 — no MissingInSet
        /// change, the set ids stay present) is reported as a top count of 18 against 17 and a kiln total of 75 against 74, and nothing else.
        /// </summary>
        [Test]
        public void P43_AC04_AnExtraPieceFailsTheKindCount()
        {
            string extra = SpriteJson("tile_kiln_top_16", 16, 16, Repeat("3333333333333333", 16));
            PixelArtLibrary art = LoadArt(name => name == "tiles" ? ReplacingSprites(ReadArt("tiles"), new HashSet<string>(), extra) : TestContent.ReadArt(name));
            Assert.IsTrue(art.TryGet("tile_kiln_top_16", out _), "premise: the extra piece is read");
            CollectionAssert.AreEqual(new[]
            {
                "kiln: 18 top tiles, expected 17",
                "kiln: 75 tile_kiln_* sprites, expected 74 (13 DS-31 + 61 DS-33)",
            }, RegionSetProblems(art));
        }

        /// <summary>
        /// The completeness check itself, eaves (079 review W-2, P-43 AC-02): a kiln eave of the wrong size (16×5) and a kiln eave whose
        /// frame 1 has a transparent pixel in row 2 are each reported by <see cref="RegionSetProblems"/>; a transparent pixel in row 3
        /// (below the feet rows 0-2, frame 0 of the same eave) is no problem.
        /// </summary>
        [Test]
        public void P43_AC04_AWrongEaveFailsTheCompletenessCheck()
        {
            string[] opaque = Repeat("3333333333333333", 6);
            string[] row3 = Repeat("3333333333333333", 6);
            row3[3] = "333333.333333333";                  // row 3, column 6: allowed
            string[] row2 = Repeat("3333333333333333", 6);
            row2[2] = "333333333333333.";                  // row 2, column 15: inside the feet rows
            string small = SpriteJson("tile_kiln_eave_left", 16, 5, Repeat("3333333333333333", 5));
            string holed = SpriteJson("tile_kiln_eave_mid", 16, 6, row3, row2);

            var drop = new HashSet<string>(StringComparer.Ordinal) { "tile_kiln_eave_left", "tile_kiln_eave_mid" };
            PixelArtLibrary art = LoadArt(name => name == "tiles" ? ReplacingSprites(ReadArt("tiles"), drop, small, holed) : TestContent.ReadArt(name));
            Assert.IsTrue(art.TryGet("tile_kiln_eave_left", out PixelSprite left) && left.Height == 5, "premise: the small eave is read");
            CollectionAssert.AreEqual(new[]
            {
                "tile_kiln_eave_left is 16x5, expected 16x6",
                "tile_kiln_eave_mid frame 1: transparent pixel at row 2, column 15 (rows 0-2 must be opaque)",
            }, RegionSetProblems(art));

            PixelArtLibrary clean = LoadArt(name => name == "tiles"
                ? ReplacingSprites(ReadArt("tiles"), drop, SpriteJson("tile_kiln_eave_left", 16, 6, opaque), SpriteJson("tile_kiln_eave_mid", 16, 6, row3))
                : TestContent.ReadArt(name));
            List<string> none = RegionSetProblems(clean);
            Assert.IsEmpty(none, "premise: the replacement itself is clean — " + string.Join("\n", none));
        }

        private static string[] Repeat(string row, int n)
        {
            var rows = new string[n];
            for (int i = 0; i < n; i++) rows[i] = row;
            return rows;
        }

        /// <summary>One sprite object of an art file (letters of the shipped tiles.json palette).</summary>
        private static string SpriteJson(string id, int w, int h, params string[][] frames)
        {
            var parts = new List<string>();
            foreach (string[] f in frames) parts.Add("[\"" + string.Join("\",\"", f) + "\"]");
            return "{\"id\": \"" + id + "\", \"w\": " + I(w) + ", \"h\": " + I(h) + ", \"frames\": [" + string.Join(",", parts) + "]}";
        }

        /// <summary>DS-31 + DS-33 pieces of one region palette by kind (the DS-33 "묶음" rows, DS-31 tiles one per name), literal counts.</summary>
        private static readonly KeyValuePair<string, int>[] RegionKinds =
        {
            new KeyValuePair<string, int>("floor variant", 3),        // floor_0, floor_1 (DS-31) + floor_2
            new KeyValuePair<string, int>("floor decoration", 4),     // floor_deco_0..3
            new KeyValuePair<string, int>("spring stone", 1),
            new KeyValuePair<string, int>("face", 5),                 // P-43 AC-04
            new KeyValuePair<string, int>("top", 17),                 // P-43 AC-04: top_0..15 + top_0_alt
            new KeyValuePair<string, int>("eave", 4),                 // P-43 AC-04 (16×6)
            new KeyValuePair<string, int>("door piece", 7),           // P-43 AC-04: front / side × closed, half, open + lintel
            new KeyValuePair<string, int>("wall decoration", 2),
            new KeyValuePair<string, int>("tall grass", 2),           // grass_tall (DS-31) + grass_tall_1
            new KeyValuePair<string, int>("short grass", 2),          // grass_short (DS-31) + grass_short_1
            new KeyValuePair<string, int>("front leaves", 2),         // grass_front_0, grass_front_1
            new KeyValuePair<string, int>("shore", 16),               // shore_0..15
            new KeyValuePair<string, int>("DS-31 tile", 9),           // wall, door_closed, door_open, water, stairs_up/down, spring, spring_dry, ash
        };

        /// <summary>The kind of a region tile name (the id without <c>tile_&lt;palette&gt;_</c>); null = not a region tile.</summary>
        private static string RegionKind(string name)
        {
            if (name.StartsWith("floor_deco_", StringComparison.Ordinal)) return "floor decoration";
            if (name.StartsWith("floor_", StringComparison.Ordinal)) return "floor variant";
            if (name == "spring_stone") return "spring stone";
            if (name.StartsWith("face_", StringComparison.Ordinal)) return "face";
            if (name.StartsWith("top_", StringComparison.Ordinal)) return "top";
            if (name.StartsWith("eave_", StringComparison.Ordinal)) return "eave";
            if (name.StartsWith("door_front_", StringComparison.Ordinal) || name.StartsWith("door_side_", StringComparison.Ordinal) ||
                name == "door_lintel") return "door piece";
            if (name.StartsWith("wall_deco_", StringComparison.Ordinal)) return "wall decoration";
            if (name.StartsWith("grass_tall", StringComparison.Ordinal)) return "tall grass";
            if (name.StartsWith("grass_short", StringComparison.Ordinal)) return "short grass";
            if (name.StartsWith("grass_front_", StringComparison.Ordinal)) return "front leaves";
            if (name.StartsWith("shore_", StringComparison.Ordinal)) return "shore";
            switch (name)
            {
                case "wall":
                case "door_closed":
                case "door_open":
                case "water":
                case "stairs_up":
                case "stairs_down":
                case "spring":
                case "spring_dry":
                case "ash": return "DS-31 tile";
            }
            return null;
        }

        /// <summary>
        /// Every way <paramref name="art"/> falls short of whole region sets (empty = complete): the content has the two region
        /// palettes (moss, kiln) and so the sets "region_moss" and "region_kiln" of 63 ids; MissingInSet is empty for each; per palette
        /// the present tile_&lt;palette&gt;_* sprites have the literal per-kind counts of <see cref="RegionKinds"/> (74 in all) plus one
        /// 32×32 water sheet and one 192×108 illustration; every eave is 16×6 with no transparent pixel in rows 0-2 (any frame).
        /// </summary>
        private static List<string> RegionSetProblems(PixelArtLibrary art)
        {
            var problems = new List<string>();
            var regionSets = new List<MediaSet>();
            foreach (MediaSet set in MediaValidator.Sets(Db))
            {
                if (set.Name.StartsWith(MediaValidator.RegionSetPrefix, StringComparison.Ordinal)) regionSets.Add(set);
            }
            var names = new List<string>();
            foreach (MediaSet set in regionSets) names.Add(set.Name);
            if (string.Join(",", names) != "region_moss,region_kiln") problems.Add("region sets are [" + string.Join(", ", names) + "], expected [region_moss, region_kiln]");
            foreach (MediaSet set in regionSets)
            {
                if (set.Ids.Count != 63) problems.Add(set.Name + ": " + I(set.Ids.Count) + " ids, expected 63 (61 pieces, water sheet, illustration)");
                IReadOnlyList<string> missing = MediaValidator.MissingInSet(art, set);
                if (missing.Count > 0) problems.Add(set.Name + ": missing " + I(missing.Count) + " — " + string.Join(", ", missing));
            }
            var regionOf = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (RegionDef r in Db.Regions)
            {
                if (r.PaletteId != null && !regionOf.ContainsKey(r.PaletteId)) regionOf.Add(r.PaletteId, r.Id);
            }
            foreach (KeyValuePair<string, string> pr in regionOf)
            {
                string palette = pr.Key, prefix = "tile_" + palette + "_";
                var count = new Dictionary<string, int>(StringComparer.Ordinal);
                int total = 0;
                foreach (string id in art.Ids)
                {
                    if (!id.StartsWith(prefix, StringComparison.Ordinal)) continue;
                    total++;
                    string name = id.Substring(prefix.Length), kind = RegionKind(name);
                    if (kind == null)
                    {
                        problems.Add(palette + ": " + id + " is no DS-31/DS-33 region tile");
                        continue;
                    }
                    count.TryGetValue(kind, out int n);
                    count[kind] = n + 1;
                    if (kind == "eave") EaveProblems(art, id, problems);
                }
                foreach (KeyValuePair<string, int> k in RegionKinds)
                {
                    count.TryGetValue(k.Key, out int n);
                    if (n != k.Value) problems.Add(palette + ": " + I(n) + " " + k.Key + " tiles, expected " + I(k.Value));
                }
                if (total != 74) problems.Add(palette + ": " + I(total) + " tile_" + palette + "_* sprites, expected 74 (13 DS-31 + 61 DS-33)");
                if (!art.TryGet(SpriteKeys.WaterSheet(palette), out PixelSprite water) || water.Width != 32 || water.Height != 32)
                    problems.Add(palette + ": no 32x32 water sheet " + SpriteKeys.WaterSheet(palette));
                if (!art.TryGet(SpriteKeys.RegionIllust(pr.Value), out PixelSprite illust) || illust.Width != 192 || illust.Height != 108)
                    problems.Add(palette + ": no 192x108 illustration " + SpriteKeys.RegionIllust(pr.Value));
            }
            return problems;
        }

        /// <summary>P-43: an eave is 16×6 and its rows 0-2 (the creature's feet rows it covers) have no transparent pixel in any frame.</summary>
        private static void EaveProblems(PixelArtLibrary art, string id, List<string> problems)
        {
            art.TryGet(id, out PixelSprite s);
            if (s.Width != 16 || s.Height != 6)
            {
                problems.Add(id + " is " + I(s.Width) + "x" + I(s.Height) + ", expected 16x6");
                return;
            }
            for (int f = 0; f < s.Frames.Count; f++)
            {
                uint[] px = art.Render(s, f);
                for (int i = 0; i < 3 * 16; i++)
                {
                    if ((px[i] & 0xFFu) != 0u) continue;
                    problems.Add(id + " frame " + I(f) + ": transparent pixel at row " + I(i / 16) + ", column " + I(i % 16) + " (rows 0-2 must be opaque)");
                    break;
                }
            }
        }

        /// <summary>
        /// An art file's text without the sprites whose id is in <paramref name="drop"/>, then the sprite objects <paramref name="add"/>
        /// (JSON text) appended in order; the other members unchanged.
        /// </summary>
        private static string ReplacingSprites(string json, HashSet<string> drop, params string[] add)
        {
            JsonValue root = JsonReader.Parse(WithoutSprites(json, drop));
            var members = new List<KeyValuePair<string, JsonValue>>();
            foreach (KeyValuePair<string, JsonValue> m in root.Members)
            {
                if (m.Key != "sprites")
                {
                    members.Add(m);
                    continue;
                }
                var sprites = new List<JsonValue>(m.Value.Items);
                foreach (string a in add) sprites.Add(JsonReader.Parse(a));
                members.Add(new KeyValuePair<string, JsonValue>(m.Key, JsonValue.MakeArray(sprites)));
            }
            return JsonWriter.Write(JsonValue.MakeObject(members));
        }

        /// <summary>An art file's text without the sprites whose id is in <paramref name="drop"/> (the other members unchanged).</summary>
        private static string WithoutSprites(string json, HashSet<string> drop)
        {
            JsonValue root = JsonReader.Parse(json);
            var members = new List<KeyValuePair<string, JsonValue>>();
            foreach (KeyValuePair<string, JsonValue> m in root.Members)
            {
                if (m.Key != "sprites")
                {
                    members.Add(m);
                    continue;
                }
                var kept = new List<JsonValue>();
                foreach (JsonValue s in m.Value.Items)
                {
                    if (!drop.Contains(s["id"].AsString)) kept.Add(s);
                }
                members.Add(new KeyValuePair<string, JsonValue>(m.Key, JsonValue.MakeArray(kept)));
            }
            return JsonWriter.Write(JsonValue.MakeObject(members));
        }

        /// <summary>
        /// P-40 AC-01 (079): no shipped floor, grass, water, stairs, spring, dry spring, ash or door tile of either region
        /// (<see cref="MediaValidator.BakedEdgeTileNames"/>) has a baked edge — checked here with <see cref="Autotile.HasBakedEdge"/>
        /// directly, every frame, both edges; the validator rule reports the same through <see cref="DS31_MediaValidatorReportsNoErrors"/>.
        /// </summary>
        [Test]
        public void P40_AC01_ShippedWalkableTilesHaveNoBakedEdge()
        {
            int checkedTiles = 0;
            foreach (string palette in new[] { "moss", "kiln" })
            {
                foreach (string name in MediaValidator.BakedEdgeTileNames)
                {
                    PixelSprite s = Sprite(SpriteKeys.Tile(palette, name));
                    for (int f = 0; f < s.Frames.Count; f++)
                    {
                        uint[] px = Art.Render(s, f);
                        Assert.IsFalse(Autotile.HasBakedEdge(px, s.Width, s.Height, true), s.Id + " frame " + I(f) + ": baked right column");
                        Assert.IsFalse(Autotile.HasBakedEdge(px, s.Width, s.Height, false), s.Id + " frame " + I(f) + ": baked bottom row");
                    }
                    checkedTiles++;
                }
            }
            Assert.AreEqual(52, checkedTiles, "26 P-40 tiles × 2 regions");
        }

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
