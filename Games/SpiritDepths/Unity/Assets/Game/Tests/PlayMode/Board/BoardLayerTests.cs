using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Json;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Testing;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Gameplay;
using SpiritDepths.Runtime.Systems;
using SpiritDepths.Tests.PlayMode.Systems;
using UnityEngine;

namespace SpiritDepths.Tests.PlayMode.Board
{
    /// <summary>
    /// SPIRITDEPTHS-066 (WP5) board layers: P-39 layer stack and 3×3 repaint, P-40 no baked grid / optional grid, P-41 wall contact
    /// shadows, P-42 soft fog, P-43 raised walls / eaves / doors, P-44 water, P-46 variants, the floor3 / floor7 scenes and the
    /// IC-21l structural frame budget. Pixel checks go through <see cref="BoardView.ComposeRegion(RectInt, int)"/> (AD-78) up to a
    /// layer, so the P-48 light above the fog does not tint them. Tests with region pieces state their premise and use clip-less art
    /// (<see cref="ShippedArt.ClipLess"/>) — the fallbacks are checked whatever 069 ships; <see cref="Flat"/> also drops the DS-31 region
    /// tiles, so every cell is its flat placeholder colour and the overlays can be measured exactly.
    /// </summary>
    public class BoardLayerTests
    {
        [TearDown]
        public void TearDown() => GameApp.Shutdown();

        /// <summary>The flat placeholder floor colour (<c>BoardView.PlaceholderTile</c>, no border — P-40).</summary>
        private static readonly Color32 FlatFloor = new Color32(0x5E, 0x54, 0x46, 255);

        /// <summary>Clip-less art without any region tile (<c>tile_moss_*</c>, <c>tile_kiln_*</c>): every terrain cell is a flat placeholder.</summary>
        private static PixelArtLibrary Flat(ContentDb db) => ShippedArt.ClipLess(db, s =>
        {
            string id = s["id"].AsString;
            return id.StartsWith("tile_moss_", StringComparison.Ordinal) || id.StartsWith("tile_kiln_", StringComparison.Ordinal) ? null : s;
        });

        /// <summary>A cell's 16×16 ap composed up to a layer (bottom row first).</summary>
        private static Color32[] CellPx(FxRig rig, Pos p, int throughOrder) =>
            rig.Board.ComposeRegion(new RectInt(p.X * 16, -(p.Y + 1) * 16, 16, 16), throughOrder);

        /// <summary>Pixel (x, row from the cell's top) of <see cref="CellPx"/>.</summary>
        private static Color32 At(Color32[] cell, int x, int rowFromTop) => cell[(15 - rowFromTop) * 16 + x];

        /// <summary>The cell picture top row first as RGBA (for <see cref="Autotile.HasBakedEdge"/>).</summary>
        private static uint[] TopFirst(Color32[] cell)
        {
            var px = new uint[256];
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++) px[y * 16 + x] = SpriteBank.Pack(At(cell, x, y));
            }
            return px;
        }

        private static void Near(Color32 expected, Color32 actual, int tolerance, string what)
        {
            Assert.LessOrEqual(Math.Abs(expected.r - actual.r), tolerance, what + " (r) expected " + expected + " was " + actual);
            Assert.LessOrEqual(Math.Abs(expected.g - actual.g), tolerance, what + " (g) expected " + expected + " was " + actual);
            Assert.LessOrEqual(Math.Abs(expected.b - actual.b), tolerance, what + " (b) expected " + expected + " was " + actual);
        }

        private static Color32 Times(Color32 c, float k) =>
            new Color32((byte)Mathf.RoundToInt(c.r * k), (byte)Mathf.RoundToInt(c.g * k), (byte)Mathf.RoundToInt(c.b * k), 255);

        /// <summary>The fog's alpha over an opaque pixel: composed with the fog (black or the map colour) against without it.</summary>
        private static float FogOver(FxRig rig, int apX, int apY)
        {
            Color32 under = rig.Board.ComposeRegion(new RectInt(apX, apY, 1, 1), BoardLayers.Effect)[0];
            Color32 over = rig.Board.ComposeRegion(new RectInt(apX, apY, 1, 1), BoardLayers.Fog)[0];
            Assert.Greater((int)under.r, 40, "premise: a bright pixel under the fog");
            return 1f - over.r / (float)under.r;
        }

        private static int CentreApX(Pos p) => p.X * 16 + 8;

        private static int CentreApY(Pos p) => -(p.Y + 1) * 16 + 8;

        private static string Piece(string palette, string name) => SpriteKeys.Tile(palette, name);

        // ------------------------------------------------------------------ P-39

        /// <summary>P-39 AC-01: one TileChanged in the room (the hero tramples tall grass at (4,3)) repaints exactly 9 terrain cells.</summary>
        [Test]
        public void P39_AC01_OneTileChangeRepaintsNineCells()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Grass((4, 3));
                b.Hero("sparknut", 5, 5, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Settle();
            int before = rig.Board.CellsPainted;
            rig.Press(GameKey.A);
            Assert.AreEqual(1, FxRig.Count<TileChangedEvent>(rig.Session.LastResult), "premise: one TileChanged (the trample)");
            rig.Settle();
            Assert.AreEqual(9, rig.Board.CellsPainted - before, "the cell and its 8 neighbours");
            StringAssert.StartsWith(Piece("moss", "grass_short"), rig.Board.TilePieceAt(new Pos(4, 3), BoardLayers.Terrain), "repainted as short grass");
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-39 AC-02: the layer order values grow strictly in the §1.4 order 1–11, and the board's layer renderers use them.</summary>
        [Test]
        public void P39_AC02_LayerOrderIsStrict()
        {
            int[] order =
            {
                BoardLayers.Water, BoardLayers.Terrain, BoardLayers.Decal, BoardLayers.Item, BoardLayers.CreatureShadow, BoardLayers.Creature,
                BoardLayers.Front, BoardLayers.Effect, BoardLayers.Fog, BoardLayers.AboveFog, BoardLayers.Cursor,
            };
            for (int i = 1; i < order.Length; i++) Assert.Greater(order[i], order[i - 1], "layer " + (i + 1) + " after layer " + i);
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Water((6, 3));
                b.Hero("sparknut", 5, 3, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            rig.Frame(0.02f);
            var byName = new Dictionary<string, int>();
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (!byName.ContainsKey(r.gameObject.name)) byName[r.gameObject.name] = r.sortingOrder;
            }
            Assert.AreEqual(BoardLayers.Water, byName["Water"], "1. the water layer");
            Assert.AreEqual(BoardLayers.Terrain, byName["Terrain"], "2. the base terrain");
            Assert.AreEqual(BoardLayers.Decal, byName["Shore"], "3. the shore / decal layer");
            Assert.AreEqual(BoardLayers.CreatureShadow, byName["CreatureShadow"], "5. creature shadows");
            Assert.AreEqual(BoardLayers.Front, byName["Front"], "7. the front cover");
            Assert.AreEqual(BoardLayers.Fog, byName["Fog"], "9. the fog");
            Assert.AreEqual(BoardLayers.AboveFog, byName["HeroHalo"], "10. the light above the fog");
        }

        // ------------------------------------------------------------------ P-40

        /// <summary>
        /// P-40 AC-02 (shipped tiles): with the grid off no floor or grass cell of the room, drawn from the shipped tiles, shows a baked
        /// edge — its right column and bottom row are not one colour that is the darkest of the cell. The test checks the drawn result
        /// only: it holds whether the shipped pieces have no baked edge (069) or the board strips one (P-40, <c>Autotile.WithoutBakedEdges</c>).
        /// </summary>
        [Test]
        public void P40_AC02_NoBakedGridWithTheShippedTiles()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Grass((6, 3), (7, 3));
                b.Hero("sparknut", 5, 2, 4);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            Assert.IsFalse(rig.Board.ShowGrid, "premise: the grid is off (the default)");
            int checkedCells = 0;
            for (int y = 2; y <= 4; y++)
            {
                for (int x = 2; x <= 8; x++)
                {
                    var p = new Pos(x, y);
                    if (p == rig.Session.World.Hero.Pos) continue;
                    uint[] px = TopFirst(CellPx(rig, p, BoardLayers.Terrain));
                    Assert.IsFalse(Autotile.HasBakedEdge(px, 16, 16, true), p + ": no baked right column");
                    Assert.IsFalse(Autotile.HasBakedEdge(px, 16, 16, false), p + ": no baked bottom row");
                    checkedCells++;
                }
            }
            Assert.Greater(checkedCells, 15);
        }

        /// <summary>P-40 AC-02 (placeholder): without region tiles the floor cell's edge pixels are drawn like its inside — no border.</summary>
        [Test]
        public void P40_AC02_ThePlaceholderHasNoBorder()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 4);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, art: Flat);
            Assert.IsFalse(rig.App.Services.Sprites.Has(Piece("moss", "floor_0")), "premise: no floor tile (the placeholder)");
            Color32[] cell = CellPx(rig, new Pos(4, 3), BoardLayers.Terrain);
            Color32 inside = At(cell, 7, 7);
            Assert.AreEqual(FlatFloor, inside, "premise: the flat placeholder");
            for (int i = 0; i < 16; i++)
            {
                Assert.AreEqual(inside, At(cell, 15, i), "right column " + i);
                Assert.AreEqual(inside, At(cell, i, 15), "bottom row " + i);
                Assert.AreEqual(inside, At(cell, 0, i), "left column " + i);
                Assert.AreEqual(inside, At(cell, i, 0), "top row " + i);
            }
        }

        /// <summary>
        /// P-40 AC-03: grid "희미" → the top-left pixel of (2,2) is 15 % (±1/255) darker than without the grid; the centre pixel of (2,3) is
        /// the same. The switch repaints on the next frame (no step needed — the settings screen sets it between steps).
        /// </summary>
        [Test]
        public void P40_AC03_TheFaintGrid()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 6, 4);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, art: Flat);
            Pos a = new Pos(2, 2), c = new Pos(2, 3);
            Color32 corner = At(CellPx(rig, a, BoardLayers.Terrain), 0, 0), centre = At(CellPx(rig, c, BoardLayers.Terrain), 8, 8);
            Assert.AreEqual(FlatFloor, corner, "premise: no shadow at (2,2)'s corner");
            rig.Board.ShowGrid = true;
            rig.Frame(0f);
            Near(Times(corner, 0.85f), At(CellPx(rig, a, BoardLayers.Terrain), 0, 0), 1, "(2,2) top-left × 0.85");
            Assert.AreEqual(centre, At(CellPx(rig, c, BoardLayers.Terrain), 8, 8), "(2,3) centre unchanged");
            Near(Times(corner, 0.85f), At(CellPx(rig, a, BoardLayers.Terrain), 8, 15), 1,
                "the border of (2,2) and (2,3) is (2,2)'s bottom line (checkerboard: every border once)");
            Assert.AreEqual(FlatFloor, At(CellPx(rig, c, BoardLayers.Terrain), 0, 0), "(2,3) draws no line of its own");
            Assert.AreEqual(FlatFloor, At(CellPx(rig, c, BoardLayers.Terrain), 0, 8), "(2,3) draws no line of its own");
            rig.Board.ShowGrid = false;
            rig.Frame(0f);
            Assert.AreEqual(corner, At(CellPx(rig, a, BoardLayers.Terrain), 0, 0), "off again");
        }

        // ------------------------------------------------------------------ P-41

        /// <summary>P-41 AC-01: a floor cell under a wall — top row × 0.55, 4th row × 0.92, 5th row unchanged (±2/255).</summary>
        [Test]
        public void P41_AC01_TheShadowUnderAWall()
        {
            FxRig rig = FxRig.Start(Room95, art: Flat);
            Color32[] cell = CellPx(rig, new Pos(4, 1), BoardLayers.Terrain);
            Near(Times(FlatFloor, 0.55f), At(cell, 8, 0), 2, "row 1 × 0.55");
            Near(Times(FlatFloor, 0.70f), At(cell, 8, 1), 2, "row 2 × 0.70");
            Near(Times(FlatFloor, 0.82f), At(cell, 8, 2), 2, "row 3 × 0.82");
            Near(Times(FlatFloor, 0.92f), At(cell, 8, 3), 2, "row 4 × 0.92");
            Assert.AreEqual(FlatFloor, At(cell, 8, 4), "row 5 unchanged");
        }

        /// <summary>P-41 AC-02: a cell with only its left neighbour a wall — left column × 0.70, second × 0.88, third unchanged.</summary>
        [Test]
        public void P41_AC02_TheShadowBesideAWall()
        {
            FxRig rig = FxRig.Start(Room95, art: Flat);
            Color32[] cell = CellPx(rig, new Pos(1, 3), BoardLayers.Terrain);
            Near(Times(FlatFloor, 0.70f), At(cell, 0, 8), 2, "column 1 × 0.70");
            Near(Times(FlatFloor, 0.88f), At(cell, 1, 8), 2, "column 2 × 0.88");
            Assert.AreEqual(FlatFloor, At(cell, 2, 8), "column 3 unchanged");
            Assert.AreEqual(FlatFloor, At(cell, 15, 8), "no wall on the right");
            Assert.AreEqual(FlatFloor, At(cell, 8, 0), "no wall above");
        }

        /// <summary>P-41 AC-03: a cell with floor all around has no shadow; the upper corner rule darkens 2×2 when only the diagonal is a wall.</summary>
        [Test]
        public void P41_AC03_NoShadowInTheOpen()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Wall((6, 2));
                b.Hero("sparknut", 5, 2, 4);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, art: Flat);
            Color32[] open = CellPx(rig, new Pos(4, 4), BoardLayers.Terrain);
            for (int i = 0; i < open.Length; i++) Assert.AreEqual(FlatFloor, open[i], "no shadow at pixel " + i);
            Color32[] corner = CellPx(rig, new Pos(7, 3), BoardLayers.Terrain);   // only its upper-left diagonal (6,2) is a wall
            Near(Times(FlatFloor, 0.75f), At(corner, 0, 0), 2, "upper-left 2×2 at 0.25");
            Near(Times(FlatFloor, 0.75f), At(corner, 1, 1), 2, "upper-left 2×2 at 0.25");
            Assert.AreEqual(FlatFloor, At(corner, 2, 0), "only 2×2");
        }

        private static ScenarioBuilder Room95(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 5);
            b.Hero("sparknut", 5, 6, 4);
            return b;
        }

        // ------------------------------------------------------------------ P-42

        /// <summary>A 20×3 room the hero sees from (2,2) up to x = 10 (sight² 72); x ≥ 11 is unknown (Room) or remembered (RoomKnown).</summary>
        private static Func<ContentDb, ScenarioBuilder> Corridor(bool known, bool map = false) => db =>
        {
            var b = new ScenarioBuilder(db);
            if (known) b.RoomKnown(20, 3);
            else b.Room(20, 3);
            if (map) b.Bag("charm_map", 1);
            b.Hero("sparknut", 5, 2, 2);
            return b;
        };

        /// <summary>
        /// P-42 AC-01: the fog alpha at the centre pixel of a remembered cell is 0.55 (±0.02), of an unknown cell 1.0, of a visible cell 0
        /// (composed with the fog against without it; the unknown cell is black as well — its base is never drawn).
        /// </summary>
        [Test]
        public void P42_AC01_FogAlphaByState()
        {
            FxRig rig = FxRig.Start(Corridor(true), art: Flat);
            Pos seen = new Pos(4, 2), remembered = new Pos(14, 2);
            Assert.AreEqual(CellShade.Visible, rig.Board.ShadeAt(seen), "premise");
            Assert.AreEqual(CellShade.Remembered, rig.Board.ShadeAt(remembered), "premise");
            Assert.AreEqual(0f, FogOver(rig, CentreApX(seen), CentreApY(seen)), 0.01f, "visible: 0");
            Assert.AreEqual(0.55f, FogOver(rig, CentreApX(remembered), CentreApY(remembered)), 0.02f, "remembered: 0.55");
            Assert.AreEqual(0.55f, rig.Board.FogAlphaAt(remembered), 1e-4f);
            GameApp.Shutdown();
            rig = FxRig.Start(Corridor(false), art: Flat);
            Pos unknown = new Pos(14, 2);
            Assert.AreEqual(CellShade.Unknown, rig.Board.ShadeAt(unknown), "premise");
            Assert.AreEqual(1f, rig.Board.FogAlphaAt(unknown), 1e-4f, "unknown: 1.0");
            Color32 drawn = rig.Board.ComposeRegion(new RectInt(CentreApX(unknown), CentreApY(unknown), 1, 1), BoardLayers.Fog)[0];
            Assert.AreEqual(new Color32(0, 0, 0, 255), drawn, "unknown: black");
            Assert.AreEqual(1f, rig.Board.FogAlphaAt(new Pos(-3, 2)), "outside the map: unknown");
        }

        /// <summary>
        /// P-42 AC-02: at the border of a visible cell (10,2) and an unknown cell (11,2), the fog alpha within 4 ap on the visible side is
        /// above 0 and below 0.5 (a gradient, not a 16 ap step) — and it rises towards the unknown cell.
        /// </summary>
        [Test]
        public void P42_AC02_TheBorderIsSoft()
        {
            FxRig rig = FxRig.Start(Corridor(false), art: Flat);
            Pos seen = new Pos(10, 2), dark = new Pos(11, 2);
            Assert.AreEqual(CellShade.Visible, rig.Board.ShadeAt(seen), "premise: (10,2) visible");
            Assert.AreEqual(CellShade.Unknown, rig.Board.ShadeAt(dark), "premise: (11,2) unknown");
            int row = CentreApY(seen);
            float last = 0f;
            for (int x = 12; x < 16; x++)
            {
                float a = FogOver(rig, seen.X * 16 + x, row);
                Assert.Greater(a, 0f, "ap " + x + " of the visible cell: some fog");
                Assert.Less(a, 0.5f, "ap " + x + " of the visible cell: less than half");
                Assert.Greater(a, last, "rising towards the unknown cell");
                last = a;
            }
            Assert.AreEqual(0f, FogOver(rig, seen.X * 16 + 4, row), 0.01f, "the cell's inside is clear");
            Assert.AreEqual(2 * 22 + 2, rig.Board.FogTexture.width, "(2W + 2) dots across (W = 22)");
            Assert.AreEqual(2 * 5 + 2, rig.Board.FogTexture.height, "(2H + 2) dots down (H = 5)");
        }

        /// <summary>P-42 AC-03: a cell going visible → remembered has the fog alpha 0.275 (±0.03) 0.075 s after the change, 0.55 at 0.15 s.</summary>
        [Test]
        public void P42_AC03_FogChangesOver0_15s()
        {
            FxRig rig = FxRig.Start(Corridor(true), art: Flat);
            Pos p = new Pos(10, 2);
            Assert.AreEqual(CellShade.Visible, rig.Board.ShadeAt(p), "premise: visible from (2,2)");
            rig.Press(GameKey.A);
            for (int i = 0; i < 400 && rig.Board.ShadeAt(p) == CellShade.Visible; i++) rig.Frame(0.005f);
            Assert.AreEqual(CellShade.Remembered, rig.Board.ShadeAt(p), "premise: out of sight from (1,2)");
            Assert.AreEqual(0f, rig.Board.FogAlphaAt(p), 1e-4f, "the change starts from the visible value (fresh frame)");
            rig.Frame(0.075f);
            Assert.AreEqual(0.275f, rig.Board.FogAlphaAt(p), 0.03f, "0.075 s");
            Assert.AreEqual(0.275f, FogOver(rig, CentreApX(p), CentreApY(p)), 0.03f, "drawn: 0.075 s");
            rig.Frame(0.075f);
            Assert.AreEqual(0.55f, rig.Board.FogAlphaAt(p), 1e-4f, "0.15 s");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// P-42 AC-04: a cell first known from the map charm has the map fog (#1A2A55, 0.60 — drawn blue-ish); once seen and out of sight
        /// again it is remembered (black, 0.55).
        /// </summary>
        [Test]
        public void P42_AC04_TheMapCharmFog()
        {
            FxRig rig = FxRig.Start(Corridor(false, true), art: Flat);
            Pos p = new Pos(15, 2);
            Assert.AreEqual(CellShade.Unknown, rig.Board.ShadeAt(p), "premise: unknown");
            rig.Submit(Command.UseItem(0));
            Assert.IsNotNull(FxRig.First<MapRevealedEvent>(rig.Session.LastResult), "premise: the map");
            rig.Settle();
            rig.Frame(0.15f + 0.01f);   // the fog change after the step's sync
            Assert.AreEqual(CellShade.Remembered, rig.Board.ShadeAt(p));
            Assert.AreEqual(new Color32(0x1A, 0x2A, 0x55, 255), rig.Board.FogColourAt(p), "the map colour #1A2A55");
            Assert.AreEqual(0.60f, rig.Board.FogAlphaAt(p), 1e-4f, "the map fog 0.60");
            Color32 drawn = rig.Board.ComposeRegion(new RectInt(CentreApX(p), CentreApY(p), 1, 1), BoardLayers.Fog)[0];
            Assert.Greater((int)drawn.b, (int)drawn.r, "drawn towards #1A2A55");
            for (int i = 0; i < 5; i++)
            {
                rig.Press(GameKey.D);
                rig.Settle();
            }
            Assert.AreEqual(CellShade.Visible, rig.Board.ShadeAt(p), "premise: seen from (7,2)");
            for (int i = 0; i < 5; i++)
            {
                rig.Press(GameKey.A);
                rig.Settle();
            }
            rig.Frame(0.15f + 0.01f);
            Assert.AreEqual(CellShade.Remembered, rig.Board.ShadeAt(p), "premise: out of sight again");
            Assert.AreEqual(new Color32(0, 0, 0, 255), rig.Board.FogColourAt(p), "the memory colour");
            Assert.AreEqual(0.55f, rig.Board.FogAlphaAt(p), 1e-4f, "remembered 0.55");
            drawn = rig.Board.ComposeRegion(new RectInt(CentreApX(p), CentreApY(p), 1, 1), BoardLayers.Fog)[0];
            Assert.Greater((int)drawn.r, (int)drawn.b, "drawn as the dimmed floor");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// Review 066 W-4 (P-36 / P-42): an item and tall grass leaves on cells going from visible to remembered keep a white tint — under
        /// the fog they are drawn as is (the fog alone darkens them): through the effects layer the item is pixel for pixel what it was
        /// in sight, and both are drawn as their own texels.
        /// </summary>
        [Test]
        public void P42_RememberedItemsAndLeavesAreNotDimmed()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(20, 3);
                b.Grass((10, 1));
                b.Item(10, 2, "dew_heal");
                b.Hero("sparknut", 5, 2, 2);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: true);
            rig.Frame(0.02f);
            Pos itemCell = new Pos(10, 2), leafCell = new Pos(10, 1);
            Assert.AreEqual(CellShade.Visible, rig.Board.ShadeAt(itemCell), "premise: the item is in sight");
            Assert.AreEqual(CellShade.Visible, rig.Board.ShadeAt(leafCell), "premise: the grass is in sight");
            SpriteRenderer item = DrawnAt(rig, "Item", itemCell);
            rig.Board.Particles.Clear();
            Color32[] seen = rig.Board.ComposeRegion(SpriteRect(item), BoardLayers.Effect);
            rig.Press(GameKey.A);
            for (int i = 0; i < 400 && rig.Board.ShadeAt(itemCell) == CellShade.Visible; i++) rig.Frame(0.005f);
            rig.Settle();
            Assert.AreEqual(CellShade.Remembered, rig.Board.ShadeAt(itemCell), "premise: the item is out of sight from (1,2)");
            Assert.AreEqual(CellShade.Remembered, rig.Board.ShadeAt(leafCell), "premise: the grass is out of sight");
            item = DrawnAt(rig, "Item", itemCell);
            SpriteRenderer leaves = DrawnAt(rig, "FrontLeaves", leafCell);
            Assert.AreEqual(Color.white, item.color, "the remembered item is not tinted");
            Assert.AreEqual(Color.white, leaves.color, "the remembered leaves are not tinted");
            rig.Board.Particles.Clear();
            Color32[] remembered = rig.Board.ComposeRegion(SpriteRect(item), BoardLayers.Effect);
            for (int i = 0; i < seen.Length; i++) Assert.AreEqual(seen[i], remembered[i], "the item pixel " + i + " as in sight");
            Assert.Greater(DrawnAsTexels(rig, item, "the item"), 0, "premise: opaque item pixels");
            Assert.Greater(DrawnAsTexels(rig, leaves, "the leaves"), 0, "premise: opaque leaf pixels");
            rig.AssertRulesUnchanged();
        }

        /// <summary>The enabled renderer of that name whose picture is in the cell.</summary>
        private static SpriteRenderer DrawnAt(FxRig rig, string name, Pos cell)
        {
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.gameObject.name != name || !r.enabled || r.sprite == null) continue;
                Vector3 at = r.transform.localPosition;
                if (Mathf.FloorToInt(at.x) == cell.X && -Mathf.FloorToInt(at.y) - 1 == cell.Y) return r;
            }
            Assert.Fail("no " + name + " drawn in " + cell);
            return null;
        }

        /// <summary>The ap rectangle a renderer's sprite covers (unscaled, ap-aligned).</summary>
        private static RectInt SpriteRect(SpriteRenderer r)
        {
            Sprite s = r.sprite;
            Vector3 at = r.transform.localPosition;
            int left = Mathf.RoundToInt((at.x - s.pivot.x / s.pixelsPerUnit) * 16f), bottom = Mathf.RoundToInt((at.y - s.pivot.y / s.pixelsPerUnit) * 16f);
            return new RectInt(left, bottom, Mathf.RoundToInt(s.rect.width), Mathf.RoundToInt(s.rect.height));
        }

        /// <summary>Every opaque texel of the renderer's sprite is the composed pixel through the effects layer (white tint, on top there).</summary>
        private static int DrawnAsTexels(FxRig rig, SpriteRenderer r, string what)
        {
            uint[] tex = SpriteBank.PixelsOf(r.sprite, out int w, out int h);
            Assert.IsNotNull(tex, "premise: readable " + what);
            Assert.IsFalse(r.flipX, "premise: not flipped");
            Color32[] drawn = rig.Board.ComposeRegion(SpriteRect(r), BoardLayers.Effect);
            int n = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color32 t = SpriteBank.Unpack(tex[(h - 1 - y) * w + x]);
                    if (t.a != 255) continue;
                    Assert.AreEqual(t, drawn[y * w + x], what + " pixel (" + x + ", " + y + " up) drawn as its texel");
                    n++;
                }
            }
            return n;
        }

        /// <summary>
        /// Review 066 W-1: the board hidden (no world) while a fog change runs — later frames write no fog and do not throw.
        /// </summary>
        [Test]
        public void P42_AHiddenBoardRunsNoFogChange()
        {
            FxRig rig = FxRig.Start(Corridor(true), art: Flat);
            Pos p = new Pos(10, 2);
            rig.Press(GameKey.A);
            for (int i = 0; i < 400 && rig.Board.ShadeAt(p) == CellShade.Visible; i++) rig.Frame(0.005f);
            Assert.AreEqual(CellShade.Remembered, rig.Board.ShadeAt(p), "premise: a fog change starts");
            int dots = rig.Board.FogDotsWritten;
            rig.Board.SyncFromWorld(null);
            Assert.DoesNotThrow(() => rig.Board.Tick(0.05f), "a hidden board ticks without a floor");
            Assert.AreEqual(dots, rig.Board.FogDotsWritten, "no fog dot written while hidden");
            rig.Board.SyncFromWorld(rig.Session.World);
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>P-42 벽 면 규칙: a face wall takes the darker fog of itself and the known cell below (seen only from behind → dark).</summary>
        [Test]
        public void P42_TheFaceWallTakesTheDarkerFog()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Wall((1, 3), (2, 3), (3, 3), (4, 3), (5, 3), (6, 3), (7, 3), (8, 3), (9, 3));
                b.Hero("sparknut", 5, 5, 2);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: true);
            Pos face = new Pos(5, 3), below = new Pos(5, 4);
            Assert.AreEqual(CellShade.Visible, rig.Board.ShadeAt(face), "premise: the wall is seen (from above — its top side)");
            Assert.AreEqual(CellShade.Remembered, rig.Board.ShadeAt(below), "premise: the floor below it is only remembered");
            StringAssert.Contains("_face_", rig.Board.TilePieceAt(face, BoardLayers.Terrain), "premise: a face piece");
            Assert.AreEqual(0.55f, rig.Board.FogAlphaAt(face), 1e-4f, "its face takes the remembered fog of the floor below");
            Assert.AreEqual(0f, rig.Board.FogAlphaAt(new Pos(5, 2)), 1e-4f, "the hero's cell is clear");
        }

        /// <summary>
        /// Ruling E-4 (review 066): an unknown cell below a known wall reads as a wall until it is known (P-42 face rule, P-43 pieces), so
        /// the wall row shows the same top piece and fog above unexplored floor (5,4) as above an unexplored wall (3,4) — no map shape
        /// leaks. Once the map charm makes them known, (5,3) is a face with the darker map fog (0.60) and (3,3) stays a top.
        /// </summary>
        [Test]
        public void P42_P43_E4_AnUnknownCellBelowAWallReadsAsAWall()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.Room(9, 5);
                b.Wall((1, 3), (2, 3), (3, 3), (4, 3), (5, 3), (6, 3), (7, 3), (8, 3), (9, 3), (3, 4));
                b.Bag("charm_map", 1);
                b.Hero("sparknut", 5, 5, 2);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: true);
            TileGrid g = rig.Session.World.Floor.Grid;
            Pos overFloor = new Pos(5, 3), overWall = new Pos(3, 3);
            Assert.AreEqual(CellShade.Visible, rig.Board.ShadeAt(overFloor), "premise: seen");
            Assert.AreEqual(CellShade.Visible, rig.Board.ShadeAt(overWall), "premise: seen");
            Assert.AreEqual(CellShade.Unknown, rig.Board.ShadeAt(new Pos(5, 4)), "premise: unexplored");
            Assert.AreEqual(CellShade.Unknown, rig.Board.ShadeAt(new Pos(3, 4)), "premise: unexplored");
            Assert.AreEqual(Tile.Floor, g[new Pos(5, 4)], "premise: floor below (5,3)");
            Assert.AreEqual(Tile.Wall, g[new Pos(3, 4)], "premise: a wall below (3,3)");
            Assert.AreEqual(Piece("moss", "top_1"), rig.Board.TilePieceAt(overFloor, BoardLayers.Terrain), "above unexplored floor: a top (open north only)");
            Assert.AreEqual(Piece("moss", "top_1"), rig.Board.TilePieceAt(overWall, BoardLayers.Terrain), "above an unexplored wall: the same top");
            Assert.AreEqual(0f, rig.Board.FogAlphaAt(overFloor), 1e-4f, "no dark face above unexplored floor");
            Assert.AreEqual(0f, rig.Board.FogAlphaAt(overWall), 1e-4f);
            rig.Submit(Command.UseItem(0));
            Assert.IsNotNull(FxRig.First<MapRevealedEvent>(rig.Session.LastResult), "premise: the map");
            rig.Settle();
            rig.Frame(0.15f + 0.01f);
            Assert.AreEqual(CellShade.Remembered, rig.Board.ShadeAt(new Pos(5, 4)), "premise: known from the map");
            StringAssert.Contains("_face_", rig.Board.TilePieceAt(overFloor, BoardLayers.Terrain), "known floor below: a face");
            Assert.AreEqual(0.60f, rig.Board.FogAlphaAt(overFloor), 1e-4f, "the face takes the map fog of the floor below");
            StringAssert.StartsWith(Piece("moss", "top_"), rig.Board.TilePieceAt(overWall, BoardLayers.Terrain), "a known wall below: still a top");
            Assert.AreEqual(0f, rig.Board.FogAlphaAt(overWall), 1e-4f);
            rig.AssertRulesUnchanged();
        }

        // ------------------------------------------------------------------ P-43

        private static string ExpectedWall(World w, Pos p, string palette)
        {
            TileGrid g = w.Floor.Grid;
            bool Wall(Pos q) => !g.InBounds(q) || g[q] == Tile.Wall || g[q] == Tile.SecretDoor;
            bool Top(Pos q) => Wall(q) && Wall(new Pos(q.X, q.Y + 1));
            bool Face(Pos q) => Wall(q) && !Wall(new Pos(q.X, q.Y + 1));
            uint hash = Autotile.CellHash(w.Run.Seed, w.Floor.Number, p.X, p.Y);
            if (!Wall(new Pos(p.X, p.Y + 1)))
                return Piece(palette, Autotile.WallPiece(false, Face(new Pos(p.X - 1, p.Y)), Face(new Pos(p.X + 1, p.Y)), 0, Autotile.Alt(hash)));
            int mask = (Top(new Pos(p.X, p.Y - 1)) ? 0 : 1) | (Top(new Pos(p.X + 1, p.Y)) ? 0 : 2) | (Top(new Pos(p.X, p.Y + 1)) ? 0 : 4) |
                       (Top(new Pos(p.X - 1, p.Y)) ? 0 : 8);
            return Piece(palette, mask == 0 && Autotile.Alt(hash) ? "top_0_alt" : "top_" + mask);
        }

        private static IEnumerable<Func<ContentDb, ScenarioBuilder>> WallMaps()
        {
            yield return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 1, 1);
                return b;
            };
            yield return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(11, 7);
                b.Wall((3, 2), (4, 2), (3, 3), (4, 3), (7, 3), (7, 5), (8, 5), (9, 5), (9, 4), (2, 6));
                b.SecretDoor((5, 3));
                b.Hero("sparknut", 5, 1, 1);
                return b;
            };
            yield return db =>
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(7, 6);
                b.Floor(7);
                b.Wall((2, 2), (2, 3), (2, 4), (3, 4), (4, 4), (5, 2), (5, 3));
                b.Hero("sparknut", 5, 6, 1);
                return b;
            };
        }

        /// <summary>
        /// P-43 AC-01: on several test maps (a plain room, wall blocks with a hidden secret door, a kiln floor), a wall cell with floor below
        /// is a face piece, one with a wall below a top piece, and the top piece number is the 4-bit mask of its non-top sides.
        /// </summary>
        [Test]
        public void P43_AC01_FacesAndTops()
        {
            int faces = 0, tops = 0;
            var masks = new HashSet<string>();
            foreach (Func<ContentDb, ScenarioBuilder> map in WallMaps())
            {
                FxRig rig = FxRig.Start(map, clipLessArt: true);
                World w = rig.Session.World;
                string palette = w.Floor.Number >= 6 ? "kiln" : "moss";
                TileGrid g = w.Floor.Grid;
                for (int y = 0; y < g.Height; y++)
                {
                    for (int x = 0; x < g.Width; x++)
                    {
                        var p = new Pos(x, y);
                        if (g[p] != Tile.Wall && g[p] != Tile.SecretDoor) continue;
                        Assert.AreNotEqual(CellShade.Unknown, rig.Board.ShadeAt(p), "premise: known " + p);
                        string expected = ExpectedWall(w, p, palette), drawn = rig.Board.TilePieceAt(p, BoardLayers.Terrain);
                        Assert.AreEqual(expected, drawn, "wall piece at " + p);
                        if (expected.Contains("_face_")) faces++;
                        else
                        {
                            tops++;
                            masks.Add(expected);
                        }
                    }
                }
                GameApp.Shutdown();
            }
            Assert.Greater(faces, 10, "faces on the maps");
            Assert.Greater(tops, 10, "tops on the maps");
            Assert.Greater(masks.Count, 4, "several top masks");
        }

        /// <summary>
        /// P-43 AC-02: a standing (not floating) 16 ap creature on the floor cell right above the south wall — the composed board shows the
        /// eave colour at every opaque pixel of its picture rows 0–2 and the creature's own colour at the opaque pixels of row 3 (the P-49
        /// lift puts row r 3 + r ap above the cell's bottom; the eave is the cell's bottom 6 ap). Clip-less art: the eave fallback.
        /// </summary>
        [Test]
        public void P43_AC02_TheEaveHidesTheFeet()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Hero("sparknut", 5, 2, 2);
                b.Put("sparknut", 5, Side.Ally, 4, 5);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: true);
            Assert.IsFalse(rig.App.Services.Sprites.Has(Piece("moss", "eave_single")), "premise: the eave fallback");
            int ally = -1;
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side == Side.Ally) ally = c.Id;
            }
            var cell = new Pos(4, 5);
            Assert.AreEqual(Piece("moss", "eave_mid"), rig.Board.TilePieceAt(cell, BoardLayers.Front), "an eave above the south wall");
            Assert.AreEqual(3f, rig.Board.LiftOf(ally), 1e-4f, "premise: a standing creature (3 ap lift)");
            rig.Frame(0f);
            Sprite sprite = rig.Board.CreatureSprite(ally);
            uint[] tex = SpriteBank.PixelsOf(sprite, out int w, out int h);
            Assert.AreEqual(16, w, "premise: a 16 ap picture");
            Assert.AreEqual(16, h);
            bool flip = rig.Board.IsFlipped(ally) == true;
            Color32[] drawn = CellPx(rig, cell, BoardLayers.Front);
            Texture2D front = rig.Board.FrontTexture;
            Color32[] frontPx = front.GetPixels32();
            int hidden = 0, shown = 0;
            for (int r = 0; r <= 3; r++)
            {
                for (int c = 0; c < 16; c++)
                {
                    Color32 texel = SpriteBank.Unpack(tex[(15 - r) * 16 + (flip ? 15 - c : c)]);
                    if (texel.a != 255) continue;
                    Color32 at = drawn[(3 + r) * 16 + c];
                    if (r < 3)
                    {
                        Color32 eave = frontPx[((rig.Session.World.Floor.Grid.Height - 1 - cell.Y) * 16 + 3 + r) * front.width + cell.X * 16 + c];
                        Assert.AreEqual(255, eave.a, "the eave is opaque at row " + r);
                        Assert.AreEqual(eave, at, "row " + r + ", column " + c + ": the eave colour");
                        hidden++;
                    }
                    else
                    {
                        Assert.AreEqual(texel, at, "row 3, column " + c + ": the creature's own colour");
                        shown++;
                    }
                }
            }
            Assert.Greater(hidden, 0, "premise: opaque feet in rows 0–2");
            Assert.Greater(shown, 0, "premise: opaque pixels in row 3");
        }

        /// <summary>P-43 AC-03: a door with walls left and right is a front door, with walls above and below a side door.</summary>
        [Test]
        public void P43_AC03_DoorOrientation()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Wall((5, 1), (5, 2), (5, 4), (5, 5));
                b.Door((5, 3), (2, 0));
                b.Hero("sparknut", 5, 2, 2);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: true);
            Assert.AreEqual(Piece("moss", "door_side_closed"), rig.Board.TilePieceAt(new Pos(5, 3), BoardLayers.Terrain), "walls above and below");
            Assert.AreEqual(Piece("moss", "door_front_closed"), rig.Board.TilePieceAt(new Pos(2, 0), BoardLayers.Terrain), "walls left and right");
            Assert.IsNull(rig.Board.TilePieceAt(new Pos(2, 0), BoardLayers.Front), "no lintel before 069's art (the fallback door is the whole tile)");
        }

        /// <summary>
        /// Review 066 R-3: a secret door revealed at (5,3) changes the top piece two rows up — (5,1)'s south side reads (5,2)'s south
        /// neighbour — so (5,1) is repainted too (top_10 → top_14), not only the 3×3 around the door.
        /// </summary>
        [Test]
        public void P43_ARevealedSecretDoorRepaintsTheTopTwoRowsUp()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Wall((5, 1), (5, 2), (5, 4), (5, 5));
                b.SecretDoor((5, 3));
                b.Bag("charm_map", 1);
                b.Hero("sparknut", 5, 2, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: true);
            World w = rig.Session.World;
            var top = new Pos(5, 1);
            Assert.AreEqual(Piece("moss", "top_10"), rig.Board.TilePieceAt(top, BoardLayers.Terrain), "premise: open east and west only");
            rig.Submit(Command.UseItem(0));
            Assert.IsNotNull(FxRig.First<TileChangedEvent>(rig.Session.LastResult, e => e.Cell == new Pos(5, 3) && e.NewTile == Tile.Door),
                "premise: the map charm reveals the secret door");
            rig.Settle();
            Assert.AreEqual(Tile.Door, w.Floor.Grid[new Pos(5, 3)]);
            Assert.AreEqual(ExpectedWall(w, top, "moss"), rig.Board.TilePieceAt(top, BoardLayers.Terrain), "repainted from the new shape");
            Assert.AreEqual(Piece("moss", "top_14"), rig.Board.TilePieceAt(top, BoardLayers.Terrain), "(5,2) is a face now: open south too");
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// P-43 AC-05 / P-45 AC-02 set-up (the eye check is the shot's) and the 066 floor check: the "floor3" and "floor7" scenes through the
        /// tour's own steps — floor 3 moss, floor 7 kiln, raised wall pieces, no grid, and every cell's fog matches its state (P-42 table
        /// with the face rule).
        /// </summary>
        [TestCase("floor3", 3, "moss")]
        [TestCase("floor7", 7, "kiln")]
        public void P43_AC05_P45_AC02_TheFloorScenes(string name, int floor, string palette)
        {
            GameApp app = AppRig.Boot();
            ShotPose pose = null;
            foreach (ShotPose p in app.Services.ShotPoses)
            {
                if (p.Name == name) pose = p;
            }
            Assert.IsNotNull(pose, "the scene is registered");
            Assert.IsFalse(pose.HoldsClips);
            ShotTour.PreparePose(app, pose);
            World w = app.Services.Host.Session.World;
            BoardView board = app.Services.Board;
            Assert.AreEqual(floor, w.Floor.Number);
            Assert.IsFalse(board.ShowGrid, "no grid (the default)");
            TileGrid g = w.Floor.Grid;
            int faces = 0, known = 0;
            for (int y = 0; y < g.Height; y++)
            {
                for (int x = 0; x < g.Width; x++)
                {
                    var p = new Pos(x, y);
                    float expected = Fog(board, g, p);
                    Assert.AreEqual(expected, board.FogAlphaAt(p), 1e-4f, "fog at " + p);
                    if (board.ShadeAt(p) == CellShade.Unknown) continue;
                    known++;
                    string piece = board.TilePieceAt(p, BoardLayers.Terrain);
                    if (g[p] == Tile.Wall)
                    {
                        StringAssert.StartsWith("tile_" + palette + "_", piece, "the region's pieces at " + p);
                        if (piece.Contains("_face_")) faces++;
                    }
                }
            }
            Assert.Greater(known, 20, "the start room is known");
            Assert.Greater(faces, 0, "raised walls: some faces");
        }

        /// <summary>The P-42 table (visible 0, remembered 0.55, unknown 1.0) with the face rule; ruling E-4: an unknown cell below reads as
        /// a wall, so a wall is a face only above a known non-wall cell.</summary>
        private static float Fog(BoardView board, TileGrid g, Pos p)
        {
            float Of(Pos q)
            {
                switch (board.ShadeAt(q))
                {
                    case CellShade.Visible: return 0f;
                    case CellShade.Remembered: return 0.55f;
                    default: return 1f;
                }
            }
            float a = Of(p);
            bool Wall(Pos q) => !g.InBounds(q) || board.ShadeAt(q) == CellShade.Unknown || g[q] == Tile.Wall || g[q] == Tile.SecretDoor;
            var below = new Pos(p.X, p.Y + 1);
            if (a < 1f && Wall(p) && !Wall(below)) a = Math.Max(a, Of(below));
            return a;
        }

        // ------------------------------------------------------------------ P-44

        /// <summary>P-44 AC-01: the water picture moves −4 ap across and +2 ap down in 1.0 s (whole ap), and its renderer with it.</summary>
        [Test]
        public void P44_AC01_TheWaterFlows()
        {
            FxRig rig = FxRig.Start(Pond, clipLessArt: true);
            Assert.IsTrue(rig.Board.WaterShown, "a floor with water draws the water layer");
            Transform water = null;
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.gameObject.name == "Water") water = r.transform;
            }
            Assert.IsNotNull(water);
            Vector2Int o0 = rig.Board.WaterOffsetAp;
            Vector3 p0 = water.localPosition;
            for (int i = 0; i < 10; i++) rig.Frame(0.1f);
            Vector2Int o1 = rig.Board.WaterOffsetAp;
            Assert.AreEqual(-4, o1.x - o0.x, "−4 ap across");
            Assert.AreEqual(2, o1.y - o0.y, "+2 ap (down the map)");
            int dx = Mathf.RoundToInt((water.localPosition.x - p0.x) * 16f), dy = Mathf.RoundToInt((p0.y - water.localPosition.y) * 16f);
            Assert.AreEqual(((-4 % 32) + 32) % 32, ((dx % 32) + 32) % 32, "drawn −4 ap across (the 32 ap sheet repeats)");
            Assert.AreEqual(((2 % 32) + 32) % 32, ((dy % 32) + 32) % 32, "drawn 2 ap down");
        }

        /// <summary>P-44 AC-02: every pixel of a water cell is transparent in the base terrain picture; the shore is its own layer.</summary>
        [Test]
        public void P44_AC02_WaterIsTransparentInTheBase()
        {
            FxRig rig = FxRig.Start(Pond, clipLessArt: true);
            Texture2D tex = rig.Board.TerrainTexture;
            Color32[] all = tex.GetPixels32();
            int h = rig.Session.World.Floor.Grid.Height;
            foreach (Pos p in new[] { new Pos(4, 3), new Pos(5, 3), new Pos(4, 1) })
            {
                Assert.AreEqual(Tile.Water, rig.Session.World.Floor.Grid[p], "premise");
                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 16; x++)
                        Assert.AreEqual(0, all[((h - 1 - p.Y) * 16 + y) * tex.width + p.X * 16 + x].a, p + " pixel (" + x + ", " + y + ")");
                }
            }
            Assert.AreEqual(Piece("moss", "shore_13"), rig.Board.TilePieceAt(new Pos(4, 3), BoardLayers.Terrain), "land N, S, W → shore 13");
            Color32[] shore = rig.Board.ShoreTexture.GetPixels32();
            int opaque = 0;
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    if (shore[((h - 1 - 3) * 16 + y) * tex.width + 4 * 16 + x].a > 0) opaque++;
                }
            }
            Assert.Greater(opaque, 0, "the shore of (4,3) is drawn on the shore layer");
            Assert.Less(opaque, 256, "and the water shows through it");
            Color32 middle = At(CellPx(rig, new Pos(4, 3), BoardLayers.Terrain), 8, 8);
            Assert.AreEqual(255, middle.a, "the water layer under it fills the cell");
        }

        /// <summary>P-44 AC-03: a creature walking into a water cell makes one ripple, gone 0.50 s later.</summary>
        [Test]
        public void P44_AC03_ARipple()
        {
            FxRig rig = FxRig.Start(Pond, clipLessArt: true);
            Assert.AreEqual(0, rig.Board.RippleCount);
            rig.Press(GameKey.D);
            Assert.AreEqual(rig.Session.World.Hero.Pos, new Pos(4, 3), "premise: into the water");
            Assert.AreEqual(1, rig.Board.RippleCount, "one ripple");
            rig.Frame(0.25f);
            Assert.AreEqual(1, rig.Board.RippleCount, "still at 0.25 s");
            rig.Frame(0.26f);
            Assert.AreEqual(0, rig.Board.RippleCount, "gone after 0.50 s");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// Review 066 R-2: the scrolling water layer (one 32 ap sheet larger than the map) never shows outside the map — points 10 ap
        /// outside each side (beyond the fog's unknown band) compose to opaque black through the fog while the water flows for 9 s,
        /// though the water picture itself reaches each of them at some time.
        /// </summary>
        [Test]
        public void P44_NoWaterOutsideTheMap()
        {
            FxRig rig = FxRig.Start(Pond, clipLessArt: true);
            Assert.IsTrue(rig.Board.WaterShown, "premise: the water layer");
            TileGrid g = rig.Session.World.Floor.Grid;
            int w = g.Width * 16, h = g.Height * 16;
            var points = new[]
            {
                new Vector2Int(-10, -h / 2), new Vector2Int(w / 2, 10), new Vector2Int(w + 9, -h / 2), new Vector2Int(w / 2, -h - 10),
            };
            string[] sides = { "left", "top", "right", "bottom" };
            var waterThere = new bool[points.Length];
            var black = new Color32(0, 0, 0, 255);
            for (int step = 0; step <= 36; step++)
            {
                rig.Board.Particles.Clear();
                for (int i = 0; i < points.Length; i++)
                {
                    var at = new RectInt(points[i].x, points[i].y, 1, 1);
                    Assert.AreEqual(black, rig.Board.ComposeRegion(at, BoardLayers.Fog)[0], sides[i] + " of the map at " + step * 0.25f + " s: black");
                    if (rig.Board.ComposeRegion(at, BoardLayers.Water)[0].a > 0) waterThere[i] = true;
                }
                rig.Frame(0.25f);
            }
            for (int i = 0; i < points.Length; i++) Assert.IsTrue(waterThere[i], "premise: the water picture reaches the " + sides[i] + " point");
        }

        private static ScenarioBuilder Pond(ContentDb db)
        {
            var b = new ScenarioBuilder(db);
            b.RoomKnown(9, 5);
            b.Water((4, 3), (5, 3), (4, 1));
            b.Hero("sparknut", 5, 3, 3);
            return b;
        }

        // ------------------------------------------------------------------ P-46

        /// <summary>P-46 AC-01: a 40×40 floor map — variants 40±5 % / 40±5 % / 15±4 %, decorations 5±2 %; the drawn piece is the variant's.</summary>
        [Test]
        public void P46_AC01_FloorVariantShares()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(40, 40);
                b.Hero("sparknut", 5, 20, 20);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: true);
            var n = new int[4];
            int total = 0;
            for (int y = 1; y <= 40; y++)
            {
                for (int x = 1; x <= 40; x++)
                {
                    var p = new Pos(x, y);
                    int v = rig.Board.FloorVariant(p);
                    n[v]++;
                    total++;
                    Assert.AreEqual(Piece("moss", v == 1 ? "floor_1" : v == 2 ? "floor_2" : "floor_0"), rig.Board.TilePieceAt(p, BoardLayers.Terrain), p.ToString());
                }
            }
            Assert.AreEqual(1600, total);
            Assert.That(n[0] * 100.0 / total, Is.InRange(35.0, 45.0), "variant 0");
            Assert.That(n[1] * 100.0 / total, Is.InRange(35.0, 45.0), "variant 1");
            Assert.That(n[2] * 100.0 / total, Is.InRange(11.0, 19.0), "variant 2");
            Assert.That(n[3] * 100.0 / total, Is.InRange(3.0, 7.0), "decorated");
        }

        /// <summary>
        /// P-46 AC-02: the same run and floor saved and continued draws the same base terrain picture, pixel for pixel (variants come from
        /// the cell hash of the run seed, floor and cell — not from a presentation stream).
        /// </summary>
        [Test]
        public void P46_AC02_SaveAndContinueDrawTheSamePixels()
        {
            GameApp app = AppRig.Boot();
            ContentDb db = AppRig.Db(app);
            var store = new MemorySaveStore();
            GameSession run = ScenarioBuilder.FromNewRun(db, 41, "sparknut", 2).Build();
            var host = GameHost.Attach(run, store);
            app.AttachHost(host);
            app.Services.Player.FinishAll();
            for (int i = 0; i < 5; i++) app.ProcessFrame(InputFrame.None, 0.05f);
            Color32[] before = app.Services.Board.TerrainTexture.GetPixels32();
            host.SaveNow();
            var again = new GameHost(db, store);
            LoadResult loaded = again.ContinueRun();
            Assert.IsNotNull(again.Session, "premise: continued (" + loaded + ")");
            app.AttachHost(again);
            app.Services.Player.FinishAll();
            for (int i = 0; i < 5; i++) app.ProcessFrame(InputFrame.None, 0.05f);
            Assert.AreNotSame(run.World.Floor, again.Session.World.Floor, "premise: a new floor object (the board prepared it again)");
            Color32[] after = app.Services.Board.TerrainTexture.GetPixels32();
            Assert.AreEqual(before.Length, after.Length);
            for (int i = 0; i < before.Length; i++) Assert.AreEqual(before[i], after[i], "pixel " + i);
        }

        /// <summary>P-46 AC-03: the floor cells of the 8 around a spring are spring stones; two cells away is a plain floor piece.</summary>
        [Test]
        public void P46_AC03_SpringStones()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Spring((4, 3));
                b.Wall((3, 2));
                b.Hero("sparknut", 5, 7, 1);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: true);
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var p = new Pos(4 + dx, 3 + dy);
                    Tile t = rig.Session.World.Floor.Grid[p];
                    if (t != Tile.Floor) continue;
                    Assert.AreEqual(Piece("moss", "spring_stone"), rig.Board.TilePieceAt(p, BoardLayers.Terrain), p.ToString());
                }
            }
            StringAssert.StartsWith(Piece("moss", "floor_"), rig.Board.TilePieceAt(new Pos(6, 3), BoardLayers.Terrain), "two cells away");
            Assert.AreEqual(Piece("moss", "face_single"), rig.Board.TilePieceAt(new Pos(3, 2), BoardLayers.Terrain), "a wall beside the spring stays a wall");
        }

        /// <summary>
        /// P-46 AC-04: a 40×40 tall grass map — each grass variant 50±5 %, and every cell's drawn front leaves are its grass variant's
        /// (review 066 R-8: distinct one-colour art injected for grass_front_0 ("red"), grass_front_1 ("blue") and grass_tall_1
        /// ("purple"), the colours read from the parsed palette — 069 R-2 — and each FrontLeaves renderer's picture is checked against the
        /// base picture drawn in its cell).
        /// </summary>
        [Test]
        public void P46_AC04_GrassVariantsAndTheirLeaves()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(40, 40);
                var cells = new List<(int x, int y)>();
                for (int y = 1; y <= 40; y++)
                {
                    for (int x = 1; x <= 40; x++) cells.Add((x, y));
                }
                b.Grass(cells.ToArray());
                b.Hero("sparknut", 5, 20, 20);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, art: LeafArt);
            SpriteBank bank = rig.App.Services.Sprites;
            Assert.IsTrue(bank.Has(Piece("moss", "grass_front_0")), "premise: injected leaves 0");
            Assert.IsTrue(bank.Has(Piece("moss", "grass_front_1")), "premise: injected leaves 1");
            Assert.IsTrue(bank.Has(Piece("moss", "grass_tall_1")), "premise: injected grass 1");
            // 069 R-2: the colours come from the parsed tiles.json palette (whatever its z / c / Q are), not from literals.
            Color32 red = SolidColour(bank, Piece("moss", "grass_front_0")), blue = SolidColour(bank, Piece("moss", "grass_front_1")),
                    purple = SolidColour(bank, Piece("moss", "grass_tall_1"));
            Assert.AreNotEqual(red, blue, "premise: the two leaf pictures differ in colour");
            Assert.IsFalse(DrawsColour(bank, Piece("moss", "grass_tall"), purple), "premise: grass_tall draws no pixel of grass_tall_1's colour");
            World world = rig.Session.World;
            TileGrid grid = world.Floor.Grid;
            Texture2D terrain = rig.Board.TerrainTexture;
            Color32[] basePx = terrain.GetPixels32();
            var variantOf = new Dictionary<Pos, int>();
            int alt = 0, total = 0;
            for (int y = 1; y <= 40; y++)
            {
                for (int x = 1; x <= 40; x++)
                {
                    var p = new Pos(x, y);
                    if (grid[p] != Tile.TallGrass) continue;
                    string piece = rig.Board.TilePieceAt(p, BoardLayers.Terrain);
                    int v = piece == Piece("moss", "grass_tall_1") ? 1 : 0;
                    if (v == 0) Assert.AreEqual(Piece("moss", "grass_tall"), piece, p.ToString());
                    Color32 drawnBase = basePx[((grid.Height - 1 - p.Y) * 16 + 7) * terrain.width + p.X * 16 + 8];   // the middle, clear of wall shadows
                    if (v == 1) Assert.AreEqual(purple, drawnBase, p + ": the base drawn is grass_tall_1");
                    else Assert.AreNotEqual(purple, drawnBase, p + ": the base drawn is grass_tall");
                    variantOf[p] = v;
                    alt += v;
                    total++;
                }
            }
            Assert.Greater(total, 1590);
            Assert.That(alt * 100.0 / total, Is.InRange(45.0, 55.0), "variant 1");
            Assert.That((total - alt) * 100.0 / total, Is.InRange(45.0, 55.0), "variant 0");
            int leaves = 0;
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.gameObject.name != "FrontLeaves" || !r.enabled) continue;
                Vector3 at = r.transform.localPosition;
                var cell = new Pos(Mathf.FloorToInt(at.x), -Mathf.FloorToInt(at.y) - 1);
                Assert.IsTrue(variantOf.TryGetValue(cell, out int v), "leaves on a tall grass cell " + cell);
                uint[] px = SpriteBank.PixelsOf(r.sprite, out int lw, out int lh);
                Assert.AreEqual(16, lw, "premise: 16 ap wide leaves");
                Assert.AreEqual(8, lh, "the bottom 8 ap");
                Assert.AreEqual(v == 1 ? blue : red, SpriteBank.Unpack(px[4 * lw + 8]), cell + ": the leaves of grass variant " + v);
                leaves++;
            }
            Assert.AreEqual(total, leaves, "one leaf picture per tall grass cell");
        }

        /// <summary>The one colour of an injected <see cref="Solid"/> sprite, read from the parsed palette (every pixel checked).</summary>
        private static Color32 SolidColour(SpriteBank bank, string key)
        {
            uint[] px = bank.RenderPixels(key, 0, out int w, out int h);
            Assert.IsNotNull(px, "premise: " + key + " is loaded");
            Assert.Greater(w * h, 0, key);
            for (int i = 1; i < px.Length; i++) Assert.AreEqual(px[0], px[i], "premise: " + key + " is one colour");
            Color32 c = SpriteBank.Unpack(px[0]);
            Assert.AreEqual(255, (int)c.a, "premise: " + key + " is opaque");
            return c;
        }

        /// <summary>True when frame 0 of <paramref name="key"/> has a pixel of colour <paramref name="c"/>.</summary>
        private static bool DrawsColour(SpriteBank bank, string key, Color32 c)
        {
            uint[] px = bank.RenderPixels(key, 0, out _, out _);
            Assert.IsNotNull(px, "premise: " + key + " is loaded");
            uint want = SpriteBank.Pack(c);
            foreach (uint p in px)
            {
                if (p == want) return true;
            }
            return false;
        }

        /// <summary>
        /// Clip-less art with one-colour P-46 grass art (replacing three pictures no grass map draws), painted with the tiles.json root
        /// palette keys z / c / Q; the test reads their colours back from the parsed palette (<see cref="SolidColour"/>), so it does not
        /// depend on what those keys are (069 R-2).
        /// </summary>
        private static PixelArtLibrary LeafArt(ContentDb db) => ShippedArt.ClipLess(db, s =>
        {
            switch (s["id"].AsString)
            {
                case "tile_moss_ash": return Solid(Piece("moss", "grass_front_0"), 16, 8, 'z', 2);
                case "tile_moss_spring_dry": return Solid(Piece("moss", "grass_front_1"), 16, 8, 'c', 2);
                case "tile_moss_water": return Solid(Piece("moss", "grass_tall_1"), 16, 16, 'Q', 1);
                default: return s;
            }
        });

        /// <summary>A one-colour sprite object of the tiles.json format (<paramref name="key"/> = a palette key of that file).</summary>
        private static JsonValue Solid(string id, int w, int h, char key, int frames)
        {
            var frame = new System.Text.StringBuilder("[");
            for (int y = 0; y < h; y++) frame.Append(y > 0 ? ", " : "").Append('"').Append(key, w).Append('"');
            frame.Append(']');
            var all = new System.Text.StringBuilder();
            for (int f = 0; f < frames; f++) all.Append(f > 0 ? ", " : "").Append(frame);
            return JsonReader.Parse("{\"id\": \"" + id + "\", \"w\": " + w + ", \"h\": " + h + ", \"frames\": [" + all + "]}");
        }

        // ------------------------------------------------------------------ E-3 front cover per row

        /// <summary>
        /// Ruling E-3 (review 066 R-9): the front leaves of row y are drawn with row y — a creature in the row below, whose lifted head
        /// (picture rows 0–2) and HP bar reach into the tall grass cell above, is drawn over those leaves: its head shows its own
        /// colours and its bar its fill colour through the effects layer. (The leaves still hide the feet of a creature in their own
        /// cell: P37_AC01.)
        /// </summary>
        [Test]
        public void E3_TheLeavesOfTheRowAboveCoverNoHeadAndNoBar()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Grass((4, 2));
                b.Hero("sparknut", 5, 7, 4);
                b.Put("sparknut", 5, Side.Wild, 4, 3).Hp(3).Ai(WildAiState.Sleeping).Next(100);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario, clipLessArt: true);
            rig.Frame(0.02f);
            int id = -1;
            foreach (Creature c in rig.Session.World.Creatures)
            {
                if (c.Side == Side.Wild) id = c.Id;
            }
            Assert.IsTrue(rig.Board.IsCreatureShown(id), "premise: drawn");
            Assert.AreEqual(3f, rig.Board.LiftOf(id), 1e-4f, "premise: a standing creature (3 ap lift)");
            HpBarView bar = rig.Board.HpBar(id);
            Assert.IsTrue(bar.Shown, "premise: its HP bar is shown");
            Sprite sprite = rig.Board.CreatureSprite(id);
            uint[] tex = SpriteBank.PixelsOf(sprite, out int w, out int h);
            Assert.AreEqual(16, w, "premise: a 16 ap picture");
            Assert.AreEqual(16, h);
            bool flip = rig.Board.IsFlipped(id) == true;
            SpriteRenderer leaves = null, fill = null;
            foreach (SpriteRenderer r in rig.Board.Root.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (r.gameObject.name == "FrontLeaves" && r.enabled && Mathf.Abs(r.transform.localPosition.x - 4.5f) < 0.2f) leaves = r;
                if (r.gameObject.name == "HpFill" && r.enabled) fill = r;
            }
            Assert.IsNotNull(leaves, "premise: the leaves of (4,2)");
            Assert.IsNotNull(fill, "premise: the bar's fill");
            uint[] leafPx = SpriteBank.PixelsOf(leaves.sprite, out int lw, out int lh);
            rig.Board.Particles.Clear();
            // The picture spans ap y −61..−45 (cell (4,3) bottom −64 + 3); its top rows 0–2 are ap y −46..−48, (4,2)'s bottom 3 ap.
            Color32[] drawn = rig.Board.ComposeRegion(new RectInt(4 * 16, -48, 16, 3), BoardLayers.Effect);
            int head = 0, contested = 0;
            for (int j = 0; j < 3; j++)
            {
                for (int c = 0; c < 16; c++)
                {
                    Color32 texel = SpriteBank.Unpack(tex[(2 - j) * 16 + (flip ? 15 - c : c)]);
                    if (texel.a != 255) continue;
                    Assert.AreEqual(texel, drawn[j * 16 + c], "head row " + (2 - j) + ", column " + c + ": the creature's own colour");
                    head++;
                    if (SpriteBank.Unpack(leafPx[(lh - 1 - j) * lw + c]).a == 255) contested++;
                }
            }
            Assert.Greater(head, 0, "premise: an opaque head in rows 0–2");
            Assert.Greater(contested, 0, "premise: the leaves are opaque where the head is");
            Vector3 at = rig.Board.Root.InverseTransformPoint(fill.transform.position);
            int bx = Mathf.FloorToInt(at.x * 16f), by = Mathf.FloorToInt(at.y * 16f);
            Assert.That(by, Is.InRange(-48, -41), "premise: the bar lies over (4,2)'s leaves (its bottom 8 ap)");
            Color32 barPx = rig.Board.ComposeRegion(new RectInt(bx, by, 1, 1), BoardLayers.Effect)[0];
            Assert.AreEqual(bar.Fill, barPx, "the bar is drawn over the leaves of the row above");
            Assert.Greater(fill.sortingOrder, leaves.sortingOrder, "the bar is above the cover of the row above");
        }

        // ------------------------------------------------------------------ IC-21l frame budget

        /// <summary>
        /// IC-21l ③④ (the frame budget's structure; the time is only logged): after a warm-up, walking back and forth for 300+ frames
        /// creates no texture (<c>SpriteBank.TextureCount</c> steady), keeps one fog texture for the floor, and rewrites no fog dot
        /// while no cell's state changes; the whole board is never repainted by a move.
        /// </summary>
        [Test]
        public void IC21l_TheSteadyStateMakesNoTextures()
        {
            ScenarioBuilder Scenario(ContentDb db)
            {
                var b = new ScenarioBuilder(db);
                b.RoomKnown(9, 5);
                b.Water((3, 3), (3, 4));   // the walk enters it: ripples
                b.Hero("sparknut", 5, 4, 3);
                return b;
            }
            FxRig rig = FxRig.Start(Scenario);
            SpriteBank sprites = rig.App.Services.Sprites;
            void Walk(int frames)
            {
                GameKey[] keys = { GameKey.D, GameKey.A, GameKey.A, GameKey.D };
                for (int i = 0, k = 0; i < frames; k++)
                {
                    rig.Press(keys[k % keys.Length], 1f / 60f);
                    i++;
                    for (int j = 0; j < 9; j++, i++) rig.Frame(1f / 60f);
                }
            }
            Walk(120);   // warm-up: the pictures of every pose, ring sizes and halo are made once
            int textures = sprites.TextureCount, painted = rig.Board.CellsPainted, dots = rig.Board.FogDotsWritten;
            Texture2D fog = rig.Board.FogTexture, terrain = rig.Board.TerrainTexture;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Walk(300);
            watch.Stop();
            TestContext.WriteLine("066 IC-21l: 300 frames of walking, mean ProcessFrame " + (watch.Elapsed.TotalMilliseconds / 300.0).ToString("0.000") + " ms");
            Assert.AreEqual(textures, sprites.TextureCount, "no texture made per frame");
            Assert.AreSame(fog, rig.Board.FogTexture, "one fog texture for the floor");
            Assert.AreSame(terrain, rig.Board.TerrainTexture, "one terrain texture for the floor");
            Assert.AreEqual(dots, rig.Board.FogDotsWritten, "no fog dot rewritten while every cell stays visible");
            Assert.AreEqual(painted, rig.Board.CellsPainted, "no repaint while no cell changes");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }

        /// <summary>
        /// IC-21l ④ with a change (review 066 W-6): a step that changes the fog of n cells writes 4 dots per changing cell per frame of
        /// its 0.15 s change — 4 × n in a frame, never the whole board's 4 × W × H — and nothing once the change is over.
        /// </summary>
        [Test]
        public void IC21l_OnlyChangingCellsRewriteTheirFogDots()
        {
            FxRig rig = FxRig.Start(Corridor(true), art: Flat);
            rig.Frame(0.2f);
            TileGrid g = rig.Session.World.Floor.Grid;
            int cells = g.Width * g.Height;
            var before = new float[cells];
            for (int i = 0; i < cells; i++) before[i] = rig.Board.FogAlphaAt(g.PosOf(i));
            int last = rig.Board.FogDotsWritten, total = 0, peak = 0;
            var perFrame = new List<int>();
            rig.Press(GameKey.D, 0.01f);
            perFrame.Add(rig.Board.FogDotsWritten - last);
            last = rig.Board.FogDotsWritten;
            for (int f = 0; f < 150; f++)
            {
                rig.Frame(0.01f);
                perFrame.Add(rig.Board.FogDotsWritten - last);
                last = rig.Board.FogDotsWritten;
            }
            Assert.AreEqual(new Pos(3, 2), rig.Session.World.Hero.Pos, "premise: the hero moved");
            int n = 0;
            for (int i = 0; i < cells; i++)
            {
                if (Math.Abs(before[i] - rig.Board.FogAlphaAt(g.PosOf(i))) > 1e-4f) n++;
            }
            Assert.Greater(n, 0, "premise: some cells came into sight");
            Assert.Less(n, cells, "premise: not every cell");
            foreach (int d in perFrame)
            {
                Assert.AreEqual(0, d % 4, "whole cells (2×2 dots)");
                Assert.LessOrEqual(d, 4 * n, "only the changing cells' dots (4 × " + n + "), never 4 × W × H = " + 4 * cells);
                total += d;
                peak = Math.Max(peak, d);
            }
            Assert.AreEqual(4 * n, peak, "every changing cell in the frames of its change");
            Assert.LessOrEqual(total, 4 * n * (15 + 2), "within the 0.15 s change (+ its fresh frame)");
            for (int f = perFrame.Count - 20; f < perFrame.Count; f++) Assert.AreEqual(0, perFrame[f], "nothing once the change is over");
            rig.Settle();
            rig.AssertRulesUnchanged();
        }
    }
}
