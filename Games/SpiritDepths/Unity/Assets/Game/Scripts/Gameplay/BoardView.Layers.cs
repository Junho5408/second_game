using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>
    /// 066 (WP5, PRESENTATION P-39 … P-46, IC-21g): the board's terrain layer stack.
    /// <list type="bullet">
    /// <item><b>Water</b> (<see cref="BoardLayers.Water"/>): one texture tiled with the region's 32×32 water sheet (069 <c>water_&lt;palette&gt;</c>,
    /// fallback: the water tile's frames 2×2) that slides (−4, +2) map ap per second (P-44) — seen through the water cells of the base.</item>
    /// <item><b>Base</b> (<see cref="BoardLayers.Terrain"/>): one texture per floor, every known cell painted bright (no memory shade any more —
    /// the fog does that): the DS-33 piece of the cell (<see cref="Autotile"/>; walls as faces / tops, oriented doors, floor and grass variants
    /// with decorations by <see cref="Autotile.CellHash"/>, spring stones, shores) or its fallback, the visible trap, then the wall contact
    /// shadows (P-41, baked) and the optional grid (P-40). Water cells are transparent. Unknown cells are black (nothing leaks through the
    /// soft fog edge).</item>
    /// <item><b>Front</b> (<see cref="BoardLayers.Front"/>): eaves (the bottom 6 ap of a cell above a wall) and door lintels (069 art only).</item>
    /// <item><b>Fog</b> (<see cref="BoardLayers.Fog"/>): a bilinear texture of 2×2 dots per cell (P-42, IC-21g "안개 텍스처").</item>
    /// </list>
    /// A cell whose tile, memory, open door or visible trap changes repaints itself and its 8 neighbours (P-39: wall joins, shores and
    /// shadows depend on them). Missing 069 pieces use the P-43 / P-44 fallbacks; baked tile edges are stripped (P-40).
    /// </summary>
    public sealed partial class BoardView
    {
        // ------------------------------------------------------------------ constants (PRESENTATION values)

        /// <summary>P-41: alpha of the 4 top rows under a wall above, of the 2 side columns beside a wall, and of the 2×2 corner.</summary>
        private static readonly float[] ShadowTopAlpha = { 0.45f, 0.30f, 0.18f, 0.08f }, ShadowSideAlpha = { 0.30f, 0.12f };

        public const float ShadowCornerAlpha = 0.25f;

        /// <summary>P-40: the faint grid — a 1 ap #000000 line of this alpha on the four edges of every known walkable cell with even x + y.</summary>
        public const float GridAlpha = 0.15f;

        /// <summary>P-42 fog alphas and the change time; a fog dot is 8×8 ap (2×2 per cell).</summary>
        public const float FogVisible = 0f, FogRemembered = 0.55f, FogMapOnly = 0.60f, FogUnknown = 1f, FogSeconds = 0.15f;

        public const int FogDotAp = 8;

        /// <summary>P-42: the colour of cells known only from the map charm (#1A2A55).</summary>
        public static readonly Color32 FogMapColour = FxColors.Hex(0x1A2A55);

        /// <summary>P-43: a face is 4 ap of top edge over 12 ap of front; eaves are the bottom 6 ap of a cell, lintels the top 4 ap.</summary>
        public const int FaceTopAp = 4, EaveAp = 6, LintelAp = 4;

        /// <summary>P-43 fallbacks (percent of the wall tile): face front 115 %, face top edge 50 %, top 45 %.</summary>
        public const int FaceFrontPercent = 115, FaceEdgePercent = 50, TopPercent = 45;

        /// <summary>P-44: the water sheet (32×32 ap) flows −4 ap right and +2 ap down (map ap) per second.</summary>
        public const int WaterSheetAp = 32, WaterFlowXAp = -4, WaterFlowYAp = 2;

        /// <summary>P-44 ripple: a 1 ap foam ring, diameter 6 → 14 ap, alpha 0.8 → 0 over 0.50 s (+3 drops for an item).</summary>
        public const float RippleSeconds = 0.50f, RippleAlpha = 0.8f;

        public const int RippleFromAp = 6, RippleToAp = 14, RippleDrops = 3;

        private static readonly Color32 MossFoam = FxColors.Hex(0xCFEAF2), KilnFoam = FxColors.Hex(0xF2C890);

        private const uint Black = 0x000000FFu;

        // ------------------------------------------------------------------ state

        private SpriteRenderer _front, _water, _fog, _shore;
        private Texture2D _frontTex, _waterTex, _fogTex, _shoreTex;
        private Sprite _frontSprite, _waterSprite, _fogSprite, _shoreSprite;
        private string _waterKey;
        private byte[] _shade = new byte[0];          // 0 unknown, 1 remembered, 2 visible (ShadeAt — rules shade)
        private bool[] _mapOnly = new bool[0];        // P-42: revealed by the map charm and not seen since
        private bool[] _dirty = new bool[0];
        private string[] _basePiece = new string[0], _frontPiece = new string[0];
        private float[] _fogA = new float[0], _fogFromA = new float[0], _fogToA = new float[0], _fogAge = new float[0];
        private Color32[] _fogC = new Color32[0], _fogFromC = new Color32[0], _fogToC = new Color32[0];
        private bool[] _fogFresh = new bool[0];
        private readonly List<int> _fogMoving = new List<int>();
        private readonly Color32[] _fogBlock = new Color32[4];
        private readonly uint[] _px = new uint[CellPixels * CellPixels];
        private readonly Color32[] _block = new Color32[CellPixels * CellPixels];
        private readonly Color32[] _frontBlock = new Color32[CellPixels * CellPixels];
        private readonly Color32[] _shoreBlock = new Color32[CellPixels * CellPixels];
        private string _palette = "moss";
        private uint _runSeed;
        private bool _gridPainted, _fogSnap;
        private float _waterClock;
        private bool _hasWater;
        private readonly Sprite[] _ringSprites = new Sprite[RippleToAp + 1];
        private readonly SpriteRenderer[] _waterFrame = new SpriteRenderer[4];

        /// <summary>P-44 / P-42 (review 066 R-2): the black frame around the map over the water layer, in cells — wider than the water
        /// sheet's overhang (at most one sheet, 2 cells), so moving water is never seen outside the map.</summary>
        public const int WaterFrameCells = 3;

        // ------------------------------------------------------------------ queries (tests)

        /// <summary>The front (eave / lintel) texture of the current floor (null before the first floor).</summary>
        public Texture2D FrontTexture => _frontTex;

        /// <summary>
        /// P-44: the shore texture of the current floor (layer <see cref="BoardLayers.Decal"/> — above the base terrain, under the
        /// creatures): on water cells the shore piece, the contact shadows and the grid; transparent elsewhere. The base terrain keeps every
        /// water pixel transparent (P-44 AC-02), so the flowing water shows through.
        /// </summary>
        public Texture2D ShoreTexture => _shoreTex;

        /// <summary>P-42: the fog dot texture of the current floor ((2W + 2) × (2H + 2), bilinear; one per floor — IC-21l ④).</summary>
        public Texture2D FogTexture => _fogTex;

        /// <summary>IC-21l ④ (tests): fog dots written since construction (only changed cells rewrite their 2×2 dots).</summary>
        public int FogDotsWritten { get; private set; }

        /// <summary>P-44 (tests): the water sheet's offset in map ap (x right, y down) — (round(−4 t), round(2 t)) after t seconds.</summary>
        public Vector2Int WaterOffsetAp => new Vector2Int(Mathf.RoundToInt(WaterFlowXAp * _waterClock), Mathf.RoundToInt(WaterFlowYAp * _waterClock));

        /// <summary>P-44: the water layer is drawn (the floor has water).</summary>
        public bool WaterShown => _water != null && _water.enabled;

        /// <summary>P-44 (tests): ripples alive now.</summary>
        public int RippleCount => FxCount("ripple");

        /// <summary>
        /// P-42 / IC-21g: the fog alpha at a cell's centre now — 0 visible, 0.55 remembered, 0.60 map only, 1 unknown, in between during
        /// the 0.15 s change (a face wall takes the darker of itself and the cell below). Outside the map / no floor → 1.
        /// </summary>
        public float FogAlphaAt(Pos p)
        {
            if (_floor == null || !_floor.Grid.InBounds(p)) return FogUnknown;
            return _fogA[_floor.Grid.Index(p)];
        }

        /// <summary>P-42 (tests): the fog colour at a cell's centre now (black, or #1A2A55 for cells known only from the map charm).</summary>
        public Color32 FogColourAt(Pos p)
        {
            if (_floor == null || !_floor.Grid.InBounds(p)) return new Color32(0, 0, 0, 255);
            return _fogC[_floor.Grid.Index(p)];
        }

        /// <summary>
        /// IC-21g (P-43 tests): the DS-33 piece id (<c>tile_&lt;palette&gt;_&lt;name&gt;</c>) painted on a cell in a layer —
        /// <see cref="BoardLayers.Terrain"/> (the base piece: wall face / top, door, floor / grass variant, spring stone, shore of a water
        /// cell, or the legacy tile name) or <see cref="BoardLayers.Front"/> (eave or lintel). The id is the chosen piece even when its
        /// picture is missing and a fallback is drawn. Unknown cell, nothing in that layer or another layer → null.
        /// </summary>
        public string TilePieceAt(Pos p, int layer)
        {
            if (_floor == null || !_floor.Grid.InBounds(p)) return null;
            int i = _floor.Grid.Index(p);
            string name = layer == BoardLayers.Terrain ? _basePiece[i] : layer == BoardLayers.Front ? _frontPiece[i] : null;
            return name != null ? SpriteKeys.Tile(_palette, name) : null;
        }

        /// <summary>
        /// P-46: the floor variant drawn at a cell (0, 1, 2, or 3 = variant 0 with a decoration — <see cref="Autotile.FloorVariant"/> of the
        /// cell hash; the same run, floor and cell always give the same). Not a floor cell, outside, before a floor → 0.
        /// </summary>
        public int FloorVariant(Pos p)
        {
            if (_floor == null || !_floor.Grid.InBounds(p) || _floor.Grid[p] != Tile.Floor) return 0;
            return Autotile.FloorVariant(Autotile.CellHash(_runSeed, _floor.Number, p.X, p.Y));
        }

        // ------------------------------------------------------------------ P-42 map charm

        /// <summary>
        /// P-42 지도로만 앎: called when the map charm's reveal plays (MapRevealed), before the step's end sync — every cell the board
        /// does not know yet is marked; after the sync remembers it, it is drawn with the map fog (#1A2A55, 0.60) until it is seen.
        /// </summary>
        public void OnMapRevealed()
        {
            if (_floor == null) return;
            for (int i = 0; i < _shade.Length; i++)
            {
                if (_shade[i] == 0) _mapOnly[i] = true;
            }
        }

        // ------------------------------------------------------------------ floor set-up

        private void PrepareTerrain(World w)
        {
            FloorState f = w.Floor;
            _floor = f;
            _palette = PaletteOf(w);
            _runSeed = w.Run.Seed;
            int width = f.Grid.Width, height = f.Grid.Height;
            if (_tex == null || width != _w || height != _h)
            {
                ReleaseLayerTextures();
                _tex = NewTexture("BoardTerrain", width * CellPixels, height * CellPixels, FilterMode.Point);
                _terrainSprite = NewSprite(_tex, CellPixels);
                _terrain.sprite = _terrainSprite;
                _frontTex = NewTexture("BoardFront", width * CellPixels, height * CellPixels, FilterMode.Point);
                _frontSprite = NewSprite(_frontTex, CellPixels);
                _shoreTex = NewTexture("BoardShore", width * CellPixels, height * CellPixels, FilterMode.Point);
                _shoreSprite = NewSprite(_shoreTex, CellPixels);
                _fogTex = NewTexture("BoardFog", 2 * width + 2, 2 * height + 2, FilterMode.Bilinear);
                _fogSprite = Sprite.Create(_fogTex, new Rect(0, 0, _fogTex.width, _fogTex.height), new Vector2(0f, 1f), CellPixels / (float)FogDotAp);
                _fogSprite.hideFlags = HideFlags.HideAndDontSave;
            }
            EnsureLayerRenderers();
            _front.sprite = _frontSprite;
            _shore.sprite = _shoreSprite;
            _fog.sprite = _fogSprite;
            _fog.transform.localPosition = new Vector3(-0.5f, 0.5f, 0f);   // the dot band one dot outside the map (IC-21g)
            _w = width;
            _h = height;
            int n = width * height;
            _cellSig = new int[n];
            for (int i = 0; i < n; i++) _cellSig[i] = -1;
            _shade = new byte[n];
            _mapOnly = new bool[n];
            _dirty = new bool[n];
            _basePiece = new string[n];
            _frontPiece = new string[n];
            _fogA = new float[n];
            _fogFromA = new float[n];
            _fogToA = new float[n];
            _fogAge = new float[n];
            _fogC = new Color32[n];
            _fogFromC = new Color32[n];
            _fogToC = new Color32[n];
            _fogFresh = new bool[n];
            _fogMoving.Clear();
            var all = new Color32[_fogTex.width * _fogTex.height];
            for (int i = 0; i < all.Length; i++) all[i] = new Color32(0, 0, 0, 255);   // unknown (and the band outside the map)
            _fogTex.SetPixels32(all);
            _fogTex.Apply(false);
            for (int i = 0; i < n; i++)
            {
                _fogA[i] = FogUnknown;
                _fogC[i] = new Color32(0, 0, 0, 255);
            }
            _fogSnap = true;
            _waterClock = 0f;
            PrepareWater(f);
        }

        private void EnsureLayerRenderers()
        {
            if (_front != null) return;
            _front = NewRenderer("Front", BoardLayers.Front);
            _shore = NewRenderer("Shore", BoardLayers.Decal);
            _fog = NewRenderer("Fog", BoardLayers.Fog);
            _water = NewRenderer("Water", BoardLayers.Water);
            _water.enabled = false;
        }

        private static Texture2D NewTexture(string name, int w, int h, FilterMode filter) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

        private static Sprite NewSprite(Texture2D tex, float ppu)
        {
            Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0f, 1f), ppu);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        private void ReleaseLayerTextures()
        {
            if (_terrainSprite != null) UnityEngine.Object.Destroy(_terrainSprite);
            if (_tex != null) UnityEngine.Object.Destroy(_tex);
            if (_frontSprite != null) UnityEngine.Object.Destroy(_frontSprite);
            if (_frontTex != null) UnityEngine.Object.Destroy(_frontTex);
            if (_shoreSprite != null) UnityEngine.Object.Destroy(_shoreSprite);
            if (_shoreTex != null) UnityEngine.Object.Destroy(_shoreTex);
            if (_fogSprite != null) UnityEngine.Object.Destroy(_fogSprite);
            if (_fogTex != null) UnityEngine.Object.Destroy(_fogTex);
            ReleaseWater();
            _terrainSprite = null;
            _tex = null;
            _frontSprite = null;
            _frontTex = null;
            _shoreSprite = null;
            _shoreTex = null;
            _fogSprite = null;
            _fogTex = null;
        }

        private void ReleaseWater()
        {
            if (_waterSprite != null) UnityEngine.Object.Destroy(_waterSprite);
            if (_waterTex != null) UnityEngine.Object.Destroy(_waterTex);
            _waterSprite = null;
            _waterTex = null;
            _waterKey = null;
        }

        /// <summary>P-44: the water layer — the region sheet tiled over the map plus one sheet, only on floors with water.</summary>
        private void PrepareWater(FloorState f)
        {
            bool any = false;
            for (int i = 0; i < f.Grid.Width * f.Grid.Height && !any; i++) any = f.Grid[f.Grid.PosOf(i)] == Tile.Water;
            _hasWater = any;
            if (!any)
            {
                _water.enabled = false;
                ShowWaterFrame(false);
                return;
            }
            int tw = f.Grid.Width * CellPixels + WaterSheetAp, th = f.Grid.Height * CellPixels + WaterSheetAp;
            string key = _palette + ":" + tw + "x" + th;
            if (_waterKey != key)
            {
                ReleaseWater();
                uint[] sheet = WaterSheet();
                _waterTex = NewTexture("BoardWater", tw, th, FilterMode.Point);
                var px = new Color32[tw * th];
                for (int y = 0; y < th; y++)
                {
                    int row = (th - 1 - y) % WaterSheetAp;   // texture rows go up; the sheet's top row first
                    for (int x = 0; x < tw; x++) px[y * tw + x] = SpriteBank.Unpack(sheet[row * WaterSheetAp + x % WaterSheetAp] | 0xFFu);
                }
                _waterTex.SetPixels32(px);
                _waterTex.Apply(false);
                _waterSprite = NewSprite(_waterTex, CellPixels);
                _waterKey = key;
            }
            _water.sprite = _waterSprite;
            _water.enabled = true;
            PlaceWaterFrame(f.Grid.Width, f.Grid.Height);
            PlaceWater();
        }

        /// <summary>
        /// Review 066 R-2: four opaque black bars (<see cref="WaterFrameCells"/> wide) just above the water layer around the map — the
        /// water sheet is one 32 ap sheet larger than the map and scrolls, so without them it shows outside the map (P-42 "지도 밖은
        /// 모름(검정)", P-07). Everything else draws over them; the base terrain covers the map itself.
        /// </summary>
        private void PlaceWaterFrame(int w, int h)
        {
            Sprite px = _sprites.Pattern("board_black_px", 1, 1, "#");
            const float m = WaterFrameCells;
            for (int i = 0; i < 4; i++)
            {
                if (_waterFrame[i] == null)
                {
                    _waterFrame[i] = NewRenderer("WaterFrame", BoardLayers.Water + 1);
                    _waterFrame[i].color = Color.black;
                }
                _waterFrame[i].sprite = px;
                _waterFrame[i].enabled = true;
            }
            Bar(_waterFrame[0], -m, 0f, w + 2f * m, m);    // above the map
            Bar(_waterFrame[1], -m, -h - m, w + 2f * m, m);   // below it
            Bar(_waterFrame[2], -m, -h, m, h);              // left
            Bar(_waterFrame[3], w, -h, m, h);               // right
        }

        /// <summary>Places a 1 px centre-pivot sprite renderer over the world rectangle (x, y) – (x + w, y + h).</summary>
        private static void Bar(SpriteRenderer r, float x, float y, float w, float h)
        {
            r.transform.localPosition = new Vector3(x + w / 2f, y + h / 2f, 0f);
            r.transform.localScale = new Vector3(w * CellPixels, h * CellPixels, 1f);
        }

        private void ShowWaterFrame(bool on)
        {
            for (int i = 0; i < 4; i++)
            {
                if (_waterFrame[i] != null) _waterFrame[i].enabled = on;
            }
        }

        /// <summary>The 32×32 sheet (top row first): 069's <c>water_&lt;palette&gt;</c>, else the water tile's frames 0 and 1 as 2×2.</summary>
        private uint[] WaterSheet()
        {
            string key = SpriteKeys.WaterSheet(_palette);
            if (_sprites.Has(key))
            {
                uint[] art = _sprites.RenderPixels(key, 0, out int w, out int h);
                if (art != null && w == WaterSheetAp && h == WaterSheetAp) return art;
            }
            uint[] a = LegacyTile("water", Tile.Water, false, 0), b = LegacyTile("water", Tile.Water, false, 1);
            var sheet = new uint[WaterSheetAp * WaterSheetAp];
            for (int y = 0; y < WaterSheetAp; y++)
            {
                for (int x = 0; x < WaterSheetAp; x++)
                {
                    bool second = (x < CellPixels) != (y < CellPixels);
                    sheet[y * WaterSheetAp + x] = (second ? b : a)[(y % CellPixels) * CellPixels + x % CellPixels];
                }
            }
            return sheet;
        }

        private void PlaceWater()
        {
            if (_water == null || !_water.enabled) return;
            Vector2Int o = WaterOffsetAp;
            int mx = ((o.x % WaterSheetAp) + WaterSheetAp) % WaterSheetAp, my = ((o.y % WaterSheetAp) + WaterSheetAp) % WaterSheetAp;
            _water.transform.localPosition = new Vector3((mx - WaterSheetAp) / (float)CellPixels, (WaterSheetAp - my) / (float)CellPixels, 0f);
        }

        // ------------------------------------------------------------------ painting

        /// <summary>
        /// Repaints what changed: a cell's signature (tile, known, open door in view, visible trap) changing marks it and its 8 neighbours
        /// (P-39 3×3); the grid switch marks every cell. Then the fog targets follow the vision / memory.
        /// </summary>
        private void PaintTerrain(World w)
        {
            FloorState f = w.Floor;
            TileGrid g = f.Grid;
            int n = _cellSig.Length;
            for (int i = 0; i < n; i++)
            {
                Pos p = g.PosOf(i);
                Tile t = g[p];
                byte shade = w.IsPartyVisible(p) ? (byte)2 : f.IsRemembered(p) ? (byte)1 : (byte)0;
                if (shade == 2) _mapOnly[i] = false;
                _shade[i] = shade;
                int sig = 0;
                if (shade > 0)
                {
                    // Only a door in view shows the creature standing in it; a remembered door stays as remembered (R-004, review F3).
                    bool open = shade == 2 && t == Tile.Door && w.CreatureAt(p) != null;
                    TrapState trap = f.TrapAt(p);
                    int trapCode = trap != null && !trap.Hidden ? TrapCode(w.Content, trap.TrapId) : 0;
                    sig = (1 + (int)t) | (1 << 8) | (open ? 1 << 10 : 0) | (trapCode << 11);
                }
                if (_cellSig[i] == sig) continue;
                bool wasShapeWall = SigShapeWall(_cellSig[i]);
                _cellSig[i] = sig;
                MarkAround(p);
                // P-43 (review 066 R-3): a top two rows up reads this cell through its south neighbour (IsTop(South)) — repaint it
                // when this cell's wall shape changes (a secret door revealed, a wall becoming known).
                if (wasShapeWall != SigShapeWall(sig)) Mark(new Pos(p.X, p.Y - 2));
            }
            PaintDirty(w.Content);
            UpdateFog(g);
        }

        /// <summary>Paints the marked cells (every cell when the grid switch changed since the last paint) and uploads the textures once.</summary>
        private void PaintDirty(ContentDb content)
        {
            int n = _dirty.Length;
            if (_gridPainted != ShowGrid)
            {
                _gridPainted = ShowGrid;
                for (int i = 0; i < n; i++) _dirty[i] = true;
            }
            bool changed = false;
            for (int i = 0; i < n; i++)
            {
                if (!_dirty[i]) continue;
                _dirty[i] = false;
                PaintCell(_floor.Grid.PosOf(i), content);
                changed = true;
            }
            if (changed)
            {
                _tex.Apply(false);
                _frontTex.Apply(false);
                _shoreTex.Apply(false);
            }
        }

        /// <summary>The wall shape a cell signature stands for (E-4): unknown (0, or −1 before the first paint) or a wall / hidden secret door.</summary>
        private static bool SigShapeWall(int sig)
        {
            if (sig <= 0) return true;
            var t = (Tile)((sig & 0xFF) - 1);
            return t == Tile.Wall || t == Tile.SecretDoor;
        }

        private void Mark(Pos q)
        {
            if (_floor.Grid.InBounds(q)) _dirty[_floor.Grid.Index(q)] = true;
        }

        private void MarkAround(Pos p)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var q = new Pos(p.X + dx, p.Y + dy);
                    if (_floor.Grid.InBounds(q)) _dirty[_floor.Grid.Index(q)] = true;
                }
            }
        }

        private void PaintCell(Pos p, ContentDb content)
        {
            CellsPainted++;
            int i = _floor.Grid.Index(p);
            int sig = _cellSig[i];
            uint[] px = BasePixels(p, sig > 0, DrawTile(p), (sig & (1 << 10)) != 0, sig > 0 ? sig >> 11 : 0, content, out _basePiece[i]);
            for (int y = 0; y < CellPixels; y++)
            {
                for (int x = 0; x < CellPixels; x++) _block[(CellPixels - 1 - y) * CellPixels + x] = SpriteBank.Unpack(px[y * CellPixels + x]);
            }
            _tex.SetPixels32(p.X * CellPixels, (_h - 1 - p.Y) * CellPixels, CellPixels, CellPixels, _block);
            uint[] front = FrontPixels(p, out _frontPiece[i]);
            for (int y = 0; y < CellPixels; y++)
            {
                for (int x = 0; x < CellPixels; x++) _frontBlock[(CellPixels - 1 - y) * CellPixels + x] = SpriteBank.Unpack(front[y * CellPixels + x]);
            }
            _frontTex.SetPixels32(p.X * CellPixels, (_h - 1 - p.Y) * CellPixels, CellPixels, CellPixels, _frontBlock);
            uint[] shore = ShorePixels(p, sig > 0);
            for (int y = 0; y < CellPixels; y++)
            {
                for (int x = 0; x < CellPixels; x++) _shoreBlock[(CellPixels - 1 - y) * CellPixels + x] = SpriteBank.Unpack(shore[y * CellPixels + x]);
            }
            _shoreTex.SetPixels32(p.X * CellPixels, (_h - 1 - p.Y) * CellPixels, CellPixels, CellPixels, _shoreBlock);
        }

        /// <summary>
        /// P-44 물가 (the shore layer of a known water cell): the shore piece for the sides whose neighbour is not water (or its fallback),
        /// then the P-41 contact shadows and the P-40 grid over it — on a transparent picture, so the water layer shows through elsewhere.
        /// Not a known water cell → transparent.
        /// </summary>
        private uint[] ShorePixels(Pos p, bool known)
        {
            var px = new uint[CellPixels * CellPixels];
            if (!known || DrawTile(p) != Tile.Water) return px;
            int land = LandMask(p);
            if (land != 0)
            {
                uint[] src = PiecePixels(Autotile.ShorePiece(land), CellPixels) ?? ShoreFallback(land);
                Array.Copy(src, px, px.Length);
            }
            Shadow(px, p);
            if (ShowGrid && ((p.X + p.Y) & 1) == 0) Grid(px);
            return px;
        }

        /// <summary>P-44: the 4-bit mask of the sides whose neighbour is not (known) water.</summary>
        private int LandMask(Pos p) =>
            (IsWaterOrUnknownSide(North(p)) ? 0 : Autotile.North) | (IsWaterOrUnknownSide(East(p)) ? 0 : Autotile.East) |
            (IsWaterOrUnknownSide(South(p)) ? 0 : Autotile.South) | (IsWaterOrUnknownSide(West(p)) ? 0 : Autotile.West);

        /// <summary>
        /// The base picture of a cell (16×16 RGBA, top row first, a new array): its piece (or fallback), the visible trap, the contact
        /// shadows and the grid. Not <paramref name="known"/> → black. <paramref name="t"/> is the tile to draw (a cross-fade passes the
        /// new tile; hidden secret doors are walls).
        /// </summary>
        private uint[] BasePixels(Pos p, bool known, Tile t, bool open, int trapCode, ContentDb content, out string piece)
        {
            var px = new uint[CellPixels * CellPixels];
            piece = null;
            if (!known)
            {
                for (int k = 0; k < px.Length; k++) px[k] = Black;
                return px;
            }
            if (t == Tile.SecretDoor) t = Tile.Wall;
            uint hash = Autotile.CellHash(_runSeed, _floor.Number, p.X, p.Y);
            uint[] src;
            uint[] overlay = null;
            switch (t)
            {
                case Tile.Wall:
                {
                    if (!ShapeWall(South(p)))
                    {
                        piece = Autotile.WallPiece(false, IsFace(West(p)), IsFace(East(p)), 0, Autotile.Alt(hash));
                        src = PiecePixels(piece, CellPixels) ?? FaceFallback();
                        int deco = Autotile.WallDecoration(hash);
                        if (deco >= 0) overlay = PiecePixels("wall_deco_" + deco, CellPixels);
                    }
                    else
                    {
                        int mask = (IsTop(North(p)) ? 0 : Autotile.North) | (IsTop(East(p)) ? 0 : Autotile.East) |
                                   (IsTop(South(p)) ? 0 : Autotile.South) | (IsTop(West(p)) ? 0 : Autotile.West);
                        piece = Autotile.WallPiece(true, false, false, mask, Autotile.Alt(hash));
                        src = PiecePixels(piece, CellPixels) ?? TopFallback();
                    }
                    break;
                }
                case Tile.Door:
                {
                    bool lr = WallAt(West(p)) && WallAt(East(p)), ud = WallAt(North(p)) && WallAt(South(p));
                    piece = Autotile.DoorPiece(lr, ud, open ? 2 : 0);
                    src = PiecePixels(piece, CellPixels) ?? LegacyTile(open ? "door_open" : "door_closed", Tile.Door, open, 0);
                    break;
                }
                case Tile.Floor:
                {
                    if (SpringNear(p))
                    {
                        piece = "spring_stone";
                        src = PiecePixels(piece, CellPixels) ?? LegacyTile("floor_0", Tile.Floor, false, 0);
                        break;
                    }
                    int v = Autotile.FloorVariant(hash);
                    piece = v == 1 ? "floor_1" : v == 2 ? "floor_2" : "floor_0";
                    src = v == 2 ? PiecePixels(piece, CellPixels) ?? LegacyTile("floor_0", Tile.Floor, false, 0) : LegacyTile(piece, Tile.Floor, false, 0);
                    if (v == 3) overlay = PiecePixels("floor_deco_" + Autotile.FloorDecoration(hash), CellPixels);
                    break;
                }
                case Tile.TallGrass:
                case Tile.ShortGrass:
                {
                    string baseName = t == Tile.TallGrass ? "grass_tall" : "grass_short";
                    bool alt = Autotile.GrassVariant(hash) == 1;
                    piece = alt ? baseName + "_1" : baseName;
                    src = (alt ? PiecePixels(piece, CellPixels) : null) ?? LegacyTile(baseName, t, false, 0);
                    break;
                }
                case Tile.Water:
                    // P-44 AC-02: every water pixel of the base is transparent; the shore, shadows and grid are the shore layer's.
                    piece = Autotile.ShorePiece(LandMask(p));
                    return px;
                default:
                    piece = TileName(t);
                    src = LegacyTile(piece, t, false, 0);
                    break;
            }
            if (src != null) Array.Copy(src, px, px.Length);
            if (overlay != null) Over(px, overlay);
            if (trapCode > 0 && content != null)
            {
                uint[] trap = TrapPixels(content, trapCode);
                for (int k = 0; k < px.Length; k++)
                {
                    if ((trap[k] & 0xFF) != 0) px[k] = trap[k];
                }
            }
            for (int k = 0; k < px.Length; k++)
            {
                if ((px[k] & 0xFF) == 0) px[k] = Black;
                else px[k] |= 0xFFu;
            }
            if (t != Tile.Wall) Shadow(px, p);
            if (ShowGrid && Walkable(t) && ((p.X + p.Y) & 1) == 0) Grid(px);
            return px;
        }

        /// <summary>The front picture of a cell (16×16, transparent but for the eave's bottom 6 rows or the lintel's top 4 rows).</summary>
        private uint[] FrontPixels(Pos p, out string piece)
        {
            var px = new uint[CellPixels * CellPixels];
            piece = null;
            if (!Known(p)) return px;
            Tile t = DrawTile(p);
            if (t != Tile.Wall && KnownWall(South(p)))
            {
                piece = Autotile.EavePiece(IsEave(West(p)), IsEave(East(p)));
                uint[] eave = PiecePixels(piece, CellPixels, EaveAp) ?? EaveFallback();
                Array.Copy(eave, 0, px, (CellPixels - EaveAp) * CellPixels, eave.Length);
                return px;
            }
            if (t == Tile.Door && WallAt(West(p)) && WallAt(East(p)))
            {
                uint[] lintel = PiecePixels("door_lintel", CellPixels, LintelAp);
                if (lintel == null) return px;   // no lintel before 069's art (the fallback door is the whole tile)
                piece = "door_lintel";
                Array.Copy(lintel, 0, px, 0, lintel.Length);
            }
            return px;
        }

        // ------------------------------------------------------------------ neighbours

        private static Pos North(Pos p) => new Pos(p.X, p.Y - 1);
        private static Pos South(Pos p) => new Pos(p.X, p.Y + 1);
        private static Pos West(Pos p) => new Pos(p.X - 1, p.Y);
        private static Pos East(Pos p) => new Pos(p.X + 1, p.Y);

        /// <summary>The tile as drawn: outside the map and hidden secret doors are walls.</summary>
        private Tile DrawTile(Pos q)
        {
            if (!_floor.Grid.InBounds(q)) return Tile.Wall;
            Tile t = _floor.Grid[q];
            return t == Tile.SecretDoor ? Tile.Wall : t;
        }

        private bool Known(Pos q) => _floor.Grid.InBounds(q) && _shade[_floor.Grid.Index(q)] > 0;

        /// <summary>The real wall (piece shapes — the P-42 face rule keeps what is behind a wall dark).</summary>
        private bool WallAt(Pos q) => DrawTile(q) == Tile.Wall;

        /// <summary>A wall the party knows (or the map's edge): contact shadows and eaves.</summary>
        private bool KnownWall(Pos q) => !_floor.Grid.InBounds(q) || (Known(q) && WallAt(q));

        /// <summary>
        /// The wall shape of a cell for the P-43 face / top pieces and the P-42 face fog rule (ruling E-4, review 066): outside the map,
        /// a wall (hidden secret doors included) or a cell the party does not know yet — so an unexplored cell below a known wall reads
        /// as wall until it is known and the drawn pieces never tell what is there.
        /// </summary>
        private bool ShapeWall(Pos q) => !_floor.Grid.InBounds(q) || !Known(q) || WallAt(q);

        private bool IsFace(Pos q) => ShapeWall(q) && !ShapeWall(South(q));

        private bool IsTop(Pos q) => ShapeWall(q) && ShapeWall(South(q));

        private bool IsEave(Pos q) => Known(q) && !WallAt(q) && KnownWall(South(q));

        /// <summary>Shores: an unknown neighbour counts as land until it is known (the 3×3 repaint fixes it then).</summary>
        private bool IsWaterOrUnknownSide(Pos q) => Known(q) && DrawTile(q) == Tile.Water;

        private bool SpringNear(Pos p)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var q = new Pos(p.X + dx, p.Y + dy);
                    if ((dx != 0 || dy != 0) && Known(q) && (_floor.Grid[q] == Tile.Spring || _floor.Grid[q] == Tile.SpringDry)) return true;
                }
            }
            return false;
        }

        private static bool Walkable(Tile t) => t != Tile.Wall && t != Tile.SecretDoor;

        // ------------------------------------------------------------------ P-41 / P-40 overlays

        /// <summary>P-41: black over the cell by the walls the party knows above / left / right / at the upper corners (largest alpha wins).</summary>
        private void Shadow(uint[] px, Pos p)
        {
            bool n = KnownWall(North(p)), w = KnownWall(West(p)), e = KnownWall(East(p));
            bool nw = !n && !w && KnownWall(new Pos(p.X - 1, p.Y - 1)), ne = !n && !e && KnownWall(new Pos(p.X + 1, p.Y - 1));
            if (!n && !w && !e && !nw && !ne) return;
            for (int y = 0; y < CellPixels; y++)
            {
                for (int x = 0; x < CellPixels; x++)
                {
                    float a = 0f;
                    if (n && y < ShadowTopAlpha.Length) a = ShadowTopAlpha[y];
                    if (w && x < ShadowSideAlpha.Length) a = Math.Max(a, ShadowSideAlpha[x]);
                    if (e && CellPixels - 1 - x < ShadowSideAlpha.Length) a = Math.Max(a, ShadowSideAlpha[CellPixels - 1 - x]);
                    if (nw && x < 2 && y < 2) a = Math.Max(a, ShadowCornerAlpha);
                    if (ne && x >= CellPixels - 2 && y < 2) a = Math.Max(a, ShadowCornerAlpha);
                    if (a > 0f) px[y * CellPixels + x] = DarkOver(px[y * CellPixels + x], a);
                }
            }
        }

        /// <summary>P-40 "희미": the cell's four 1 ap edges under #000000 at <see cref="GridAlpha"/>.</summary>
        private static void Grid(uint[] px)
        {
            for (int y = 0; y < CellPixels; y++)
            {
                for (int x = 0; x < CellPixels; x++)
                {
                    if (x == 0 || y == 0 || x == CellPixels - 1 || y == CellPixels - 1) px[y * CellPixels + x] = DarkOver(px[y * CellPixels + x], GridAlpha);
                }
            }
        }

        /// <summary>Black at alpha <paramref name="a"/> over an RGBA pixel (straight alpha; an opaque pixel becomes colour × (1 − a)).</summary>
        private static uint DarkOver(uint c, float a)
        {
            float sa = (c & 0xFF) / 255f;
            float oa = a + sa * (1f - a);
            if (oa <= 0f) return 0u;
            float k = sa * (1f - a) / oa;
            uint r = (uint)Mathf.Clamp(Mathf.RoundToInt((c >> 24) * k), 0, 255), g = (uint)Mathf.Clamp(Mathf.RoundToInt(((c >> 16) & 0xFF) * k), 0, 255),
                 b = (uint)Mathf.Clamp(Mathf.RoundToInt(((c >> 8) & 0xFF) * k), 0, 255), al = (uint)Mathf.Clamp(Mathf.RoundToInt(oa * 255f), 0, 255);
            return (r << 24) | (g << 16) | (b << 8) | al;
        }

        private static void Over(uint[] px, uint[] top)
        {
            for (int k = 0; k < px.Length && k < top.Length; k++)
            {
                if ((top[k] & 0xFF) != 0) px[k] = top[k];
            }
        }

        // ------------------------------------------------------------------ pictures

        /// <summary>A DS-33 region piece of the floor's palette (<paramref name="w"/> × <paramref name="h"/>, top row first); missing or
        /// another size → null (the caller's fallback).</summary>
        private uint[] PiecePixels(string name, int w, int h = CellPixels)
        {
            string key = SpriteKeys.Tile(_palette, name);
            if (_tilePixels.TryGetValue(key, out uint[] cached)) return cached;
            uint[] px = null;
            if (_sprites.Has(key))
            {
                px = _sprites.RenderPixels(key, 0, out int pw, out int ph);
                if (px != null && (pw != w || ph != h)) px = null;
            }
            _tilePixels[key] = px;
            return px;
        }

        /// <summary>A DS-31 tile of the palette (frame <paramref name="frame"/>) with a baked grid stripped (walkable tiles, P-40); missing →
        /// the flat placeholder (no border).</summary>
        private uint[] LegacyTile(string name, Tile kind, bool open, int frame)
        {
            string key = SpriteKeys.Tile(_palette, name);
            string cacheKey = frame == 0 ? key : key + "#" + frame;
            if (_tilePixels.TryGetValue(cacheKey, out uint[] cached) && cached != null) return cached;
            uint[] px = null;
            if (_sprites.Has(key))
            {
                px = _sprites.RenderPixels(key, frame, out int w, out int h);
                if (px != null && (w != CellPixels || h != CellPixels)) px = null;
            }
            if (px == null) px = PlaceholderTile(kind, open);
            else if (Walkable(kind)) px = Autotile.WithoutBakedEdges(px, CellPixels, CellPixels);
            _tilePixels[cacheKey] = px;
            return px;
        }

        /// <summary>P-43 face fallback: the wall tile, its top 4 rows at 50 %, the 12 rows below at 115 %.</summary>
        private uint[] FaceFallback()
        {
            string cacheKey = "face_fallback:" + _palette;
            if (_tilePixels.TryGetValue(cacheKey, out uint[] cached) && cached != null) return cached;
            uint[] wall = LegacyTile("wall", Tile.Wall, false, 0);
            var px = new uint[wall.Length];
            for (int k = 0; k < px.Length; k++) px[k] = PixelArtLibrary.Shade(wall[k], k / CellPixels < FaceTopAp ? FaceEdgePercent : FaceFrontPercent);
            _tilePixels[cacheKey] = px;
            return px;
        }

        /// <summary>P-43 top fallback: the wall tile at 45 % (55 % darker).</summary>
        private uint[] TopFallback()
        {
            string cacheKey = "top_fallback:" + _palette;
            if (_tilePixels.TryGetValue(cacheKey, out uint[] cached) && cached != null) return cached;
            uint[] wall = LegacyTile("wall", Tile.Wall, false, 0);
            var px = new uint[wall.Length];
            for (int k = 0; k < px.Length; k++) px[k] = PixelArtLibrary.Shade(wall[k], TopPercent) | 0xFFu;
            _tilePixels[cacheKey] = px;
            return px;
        }

        /// <summary>P-43 eave fallback: 16×6 of the top colour (the top fallback's first rows).</summary>
        private uint[] EaveFallback()
        {
            uint[] top = TopFallback();
            var px = new uint[CellPixels * EaveAp];
            Array.Copy(top, px, px.Length);
            return px;
        }

        /// <summary>P-44 shore fallback: on every land side 2 ap of the floor picture, then a 1 ap foam line; the rest transparent.</summary>
        private uint[] ShoreFallback(int land)
        {
            string cacheKey = "shore_fallback:" + _palette + ":" + land;
            if (_tilePixels.TryGetValue(cacheKey, out uint[] cached) && cached != null) return cached;
            uint[] floor = LegacyTile("floor_0", Tile.Floor, false, 0);
            uint foam = SpriteBank.Pack(_palette == "kiln" ? KilnFoam : MossFoam);
            var px = new uint[CellPixels * CellPixels];
            const int last = CellPixels - 1;
            for (int y = 0; y < CellPixels; y++)
            {
                for (int x = 0; x < CellPixels; x++)
                {
                    int d = int.MaxValue;
                    if ((land & Autotile.North) != 0) d = Math.Min(d, y);
                    if ((land & Autotile.South) != 0) d = Math.Min(d, last - y);
                    if ((land & Autotile.West) != 0) d = Math.Min(d, x);
                    if ((land & Autotile.East) != 0) d = Math.Min(d, last - x);
                    if (d < 2) px[y * CellPixels + x] = floor[y * CellPixels + x] | 0xFFu;
                    else if (d == 2) px[y * CellPixels + x] = foam;
                }
            }
            _tilePixels[cacheKey] = px;
            return px;
        }

        private static string TileName(Tile t)
        {
            switch (t)
            {
                case Tile.Floor: return "floor_0";
                case Tile.Door: return "door_closed";
                case Tile.TallGrass: return "grass_tall";
                case Tile.ShortGrass: return "grass_short";
                case Tile.Water: return "water";
                case Tile.StairsUp: return "stairs_up";
                case Tile.StairsDown: return "stairs_down";
                case Tile.Spring: return "spring";
                case Tile.SpringDry: return "spring_dry";
                case Tile.Ash: return "ash";
                default: return "wall";
            }
        }

        /// <summary>A flat placeholder tile (no border — P-40; stairs keep their stripes).</summary>
        private static uint[] PlaceholderTile(Tile t, bool open)
        {
            uint body;
            switch (t)
            {
                case Tile.Floor: body = 0x5E5446FFu; break;
                case Tile.Door: body = open ? 0x5A3B1EFFu : 0x8A5A2BFFu; break;
                case Tile.TallGrass: body = 0x2F7A33FFu; break;
                case Tile.ShortGrass: body = 0x5C9A4CFFu; break;
                case Tile.Water: body = 0x2F6FB0FFu; break;
                case Tile.StairsUp: body = 0x9A8A60FFu; break;
                case Tile.StairsDown: body = 0xE0C860FFu; break;
                case Tile.Spring: body = 0x5EC4DEFFu; break;
                case Tile.SpringDry: body = 0x8A8070FFu; break;
                case Tile.Ash: body = 0x77716CFFu; break;
                default: body = 0x2E2838FFu; break;
            }
            uint edge = PixelArtLibrary.Shade(body, 75);
            var px = new uint[CellPixels * CellPixels];
            for (int y = 0; y < CellPixels; y++)
            {
                for (int x = 0; x < CellPixels; x++)
                {
                    bool stripe = (t == Tile.StairsDown || t == Tile.StairsUp) && y % 4 == 1;
                    px[y * CellPixels + x] = stripe ? edge : body;
                }
            }
            return px;
        }

        /// <summary>The cell's base picture with tile <paramref name="t"/> (P-34 cross-fades): opaque, black where transparent.</summary>
        private uint[] CellPicture(Pos cell, Tile t, bool open, bool withTrap)
        {
            int code = 0;
            if (withTrap && World?.Floor != null)
            {
                TrapState trap = World.Floor.TrapAt(cell);
                code = trap != null ? TrapCode(World.Content, trap.TrapId) : 0;
            }
            uint[] px = BasePixels(cell, true, t, open, code, World?.Content, out _);
            for (int k = 0; k < px.Length; k++)
            {
                if ((px[k] & 0xFF) == 0) px[k] = Black;
            }
            return px;
        }

        /// <summary>P-43 door picture of a door cell in a state (0 closed, 1 half, 2 open); a missing half picture → null.</summary>
        private uint[] DoorPicture(Pos cell, int state)
        {
            bool lr = WallAt(West(cell)) && WallAt(East(cell)), ud = WallAt(North(cell)) && WallAt(South(cell));
            uint[] art = PiecePixels(Autotile.DoorPiece(lr, ud, state), CellPixels);
            if (art == null && state == 1) return null;
            uint[] px = (uint[])(art ?? LegacyTile(state == 2 ? "door_open" : "door_closed", Tile.Door, state == 2, 0)).Clone();
            for (int k = 0; k < px.Length; k++)
            {
                if ((px[k] & 0xFF) == 0) px[k] = Black;
                else px[k] |= 0xFFu;
            }
            Shadow(px, cell);
            if (ShowGrid && ((cell.X + cell.Y) & 1) == 0) Grid(px);
            return px;
        }

        // ------------------------------------------------------------------ P-42 fog

        /// <summary>The fog targets of every cell (state, the map colour and the face rule); changed cells start their 0.15 s change.</summary>
        private void UpdateFog(TileGrid g)
        {
            int n = _shade.Length;
            for (int i = 0; i < n; i++)
            {
                Pos p = g.PosOf(i);
                FogState(i, out float a, out Color32 c);
                if (_shade[i] > 0 && IsFace(p))
                {
                    Pos below = South(p);
                    float ba = FogUnknown;
                    Color32 bc = new Color32(0, 0, 0, 255);
                    if (g.InBounds(below)) FogState(g.Index(below), out ba, out bc);
                    if (ba > a)
                    {
                        a = ba;
                        c = bc;
                    }
                }
                if (_fogSnap)
                {
                    _fogA[i] = _fogToA[i] = a;
                    _fogC[i] = _fogToC[i] = c;
                    WriteFog(p, a, c);
                    continue;
                }
                if (Mathf.Approximately(_fogToA[i], a) && _fogToC[i].Equals(c)) continue;
                _fogFromA[i] = _fogA[i];
                _fogFromC[i] = _fogC[i];
                _fogToA[i] = a;
                _fogToC[i] = c;
                _fogAge[i] = 0f;
                _fogFresh[i] = true;
                if (!_fogMoving.Contains(i)) _fogMoving.Add(i);
            }
            if (_fogSnap)
            {
                _fogMoving.Clear();
                _fogSnap = false;
                _fogTex.Apply(false);
            }
        }

        private void FogState(int i, out float a, out Color32 c)
        {
            c = new Color32(0, 0, 0, 255);
            switch (_shade[i])
            {
                case 2: a = FogVisible; break;
                case 1:
                    if (_mapOnly[i])
                    {
                        a = FogMapOnly;
                        c = FogMapColour;
                    }
                    else a = FogRemembered;
                    break;
                default: a = FogUnknown; break;
            }
        }

        private void TickFog(float dt)
        {
            if (_fogMoving.Count == 0 || _fogTex == null || _floor == null) return;   // review 066 W-1: a hidden board has no floor
            for (int k = _fogMoving.Count - 1; k >= 0; k--)
            {
                int i = _fogMoving[k];
                if (_fogFresh[i]) _fogFresh[i] = false;
                else _fogAge[i] += dt;
                float u = Mathf.Clamp01(_fogAge[i] / FogSeconds);
                if (_fogAge[i] + 1e-5f >= FogSeconds) u = 1f;
                _fogA[i] = Mathf.Lerp(_fogFromA[i], _fogToA[i], u);
                _fogC[i] = Color32.Lerp(_fogFromC[i], _fogToC[i], u);
                WriteFog(_floor.Grid.PosOf(i), _fogA[i], _fogC[i]);
                if (u >= 1f) _fogMoving.RemoveAt(k);
            }
            _fogTex.Apply(false);
        }

        /// <summary>Writes the cell's 2×2 fog dots (texture rows go up; the band of one dot around the map stays unknown).</summary>
        private void WriteFog(Pos p, float a, Color32 c)
        {
            var dot = new Color32(c.r, c.g, c.b, (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255));
            for (int k = 0; k < 4; k++) _fogBlock[k] = dot;
            int tx = 2 * p.X + 1, ty = _fogTex.height - 1 - (2 * p.Y + 2);
            _fogTex.SetPixels32(tx, ty, 2, 2, _fogBlock);
            FogDotsWritten += 4;
        }

        // ------------------------------------------------------------------ P-44 ripples

        private bool IsWaterCell(Pos p) => _floor != null && _floor.Grid.InBounds(p) && _floor.Grid[p] == Tile.Water;

        /// <summary>
        /// P-44 물결: a 1 ap foam ring on a visible water cell growing 6 → 14 ap while fading 0.8 → 0 over 0.50 s; an item adds 3 drops.
        /// </summary>
        public void Ripple(Pos cell, bool drops)
        {
            if (_floor == null || !IsWaterCell(cell) || ShadeAt(cell) != CellShade.Visible) return;
            Color32 foam = _palette == "kiln" ? KilnFoam : MossFoam;
            Vector2 c = CellCenter(cell);
            FxSprite f = AddFx("ripple", RingSprite(RippleFromAp), BoardLayers.Decal + 40, RippleSeconds, x =>
            {
                float u = Mathf.Clamp01(x.Age / RippleSeconds);
                Sprite ring = RingSprite(Mathf.RoundToInt(RippleFromAp + (RippleToAp - RippleFromAp) * u));
                if (x.R.sprite != ring) x.R.sprite = ring;
                x.R.color = new Color(foam.r / 255f, foam.g / 255f, foam.b / 255f, RippleAlpha * (1f - u));
                x.Go.transform.localPosition = new Vector3(c.x, c.y, 0f);
            });
            f.Cell = cell;
            if (drops) Particles.Burst(ParticleSpec.Drip.WithColor(foam).Named("ripple_drop"), c, RippleDrops);
        }

        /// <summary>A white 1 ap ring of a diameter (ap), made once per diameter (review 066 R-6: no allocation per frame).</summary>
        private Sprite RingSprite(int d)
        {
            d = Math.Max(2, Math.Min(RippleToAp, d));
            if (_ringSprites[d] != null) return _ringSprites[d];
            var px = new uint[d * d];
            float r = d / 2f;
            for (int y = 0; y < d; y++)
            {
                for (int x = 0; x < d; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r, dist = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * d + x] = dist <= r && dist > r - 1f ? 0xFFFFFFFFu : 0u;
                }
            }
            _ringSprites[d] = _sprites.FromPixels("ripple_ring_" + d, d, d, px);
            return _ringSprites[d];
        }

        // ------------------------------------------------------------------ tick / teardown

        private void TickLayers(float dt)
        {
            // P-40: the settings screen switches the grid between steps — the next frame repaints the board (no step needed).
            if (_tex != null && _floor != null && _dirty.Length == _floor.Grid.Width * _floor.Grid.Height && _gridPainted != ShowGrid)
                PaintDirty(World?.Content);
            _waterClock += dt;
            PlaceWater();
            TickFog(dt);
        }

        private void HideLayers()
        {
            _fogMoving.Clear();   // review 066 W-1: no fog change runs on without a floor
            if (_front != null) _front.enabled = false;
            if (_shore != null) _shore.enabled = false;
            if (_fog != null) _fog.enabled = false;
            if (_water != null) _water.enabled = false;
            ShowWaterFrame(false);
        }

        private void ShowLayers()
        {
            EnsureLayerRenderers();
            _front.enabled = true;
            _shore.enabled = true;
            _fog.enabled = true;
            if (_water.sprite != null) _water.enabled = _hasWater;   // a hidden board shown again (same floor)
            ShowWaterFrame(_hasWater && _water.sprite != null);
        }
    }
}
