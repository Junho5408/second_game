using System.Collections.Generic;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Room;
using Origami.Runtime.Folding;
using Origami.Runtime.Systems;
using UnityEngine;
using UnityEngine.Rendering;

namespace Origami.Runtime.Gameplay
{
    /// <summary>
    /// The workshop room (C-193, CONTENT §6, D-130, ARCHITECTURE §7 and §14). ORIGAMI-025 turns the <b>desk corner</b> into the night
    /// workshop vertical slice: code-built walls with a red-brick band (0–1.0 m) under old plaster (1.0–2.5 m, <c>_Color</c>
    /// (1.00, 0.86, 0.64)) and a dark-wood moulding, a dark plank floor — all world-scaled UVs (<c>MeshFactory.Box(size, metresPerTile)</c>)
    /// on clones of the generated Standard templates (<c>Materials.FromTemplate</c>, no <c>Shader.Find</c>); the CC0 desk and stool
    /// (<see cref="ArtKeys.Desk"/>, <see cref="ArtKeys.Stool"/>) as the Core table/chair, the oil lamp (no shadow casting, review
    /// ORIGAMI-024 N-3) with HDR glow cards at its flame and chimney, and the brass jug (desk tinted by <c>DeskTint</c>); the night lights of
    /// <see cref="NightLights"/> (global quality/ambient settings included) and the global <see cref="PostVolume"/>.
    /// The hero paper (critique C2): Paper-template materials with the fibre maps on the FoldTable sheet (applied once from
    /// <see cref="Refresh"/>, see <see cref="ApplyPaperLook"/>) and the display pieces, and a soft contact-shadow card under the sheet.
    /// The rest of the room keeps the ORIGAMI-019 Kenney models (bed, bookshelf, counter, door, window, trash, small props) until
    /// 026b; the Kenney wainscot, potted plant and floor lamp are gone (the brick band and the desk corner replace them). The south
    /// wall is still the 0.5 m band of the third-person days and there is no ceiling yet — the closed room is ORIGAMI-028.
    /// No primitives, colliders or physics — collision and interaction stay Core <c>RoomMotion</c>/<c>Interaction</c>; the models
    /// only change what is drawn. A furniture model that cannot be loaded is drawn with the previous code meshes instead.
    /// <para>
    /// <see cref="Refresh"/> shows the snapshot: display slot i shows <c>Display[i].Shape</c> (the sheet as the player folded
    /// it, F-010 AC-06), the trash shows min(failures, 10) paper balls, the window sky goes from late evening to deep night with
    /// the sheets used today (0–5): the unlit sky pane behind the window and the model's <c>glass</c> slot (MaterialPropertyBlock),
    /// and the contact shadow follows the sheet's outline box.
    /// No Update — <see cref="OrigamiApp"/> calls it.
    /// </para>
    /// <para>
    /// First person (ORIGAMI-027, C-193): <see cref="TryGetTargetBounds"/> gives the world box of an interaction target from the
    /// Core numbers (for the centre-dot ray), <see cref="SetHighlight"/>/<see cref="Highlighted"/> keep the highlighted target
    /// (state only — its look belongs to the room task). The third-person door cut-away is gone.
    /// </para>
    /// Placement and visual decisions: <c>Scripts/Gameplay/README.md</c>, <c>Art/ASSETS.md</c> (desk-corner slice).
    /// </summary>
    public sealed class WorkshopView : MonoBehaviour
    {
        /// <summary>Display slot x positions on the counter top (D-130, view values).</summary>
        internal static readonly float[] SlotX = { 1.7f, 2.1f, 2.5f, 2.9f, 3.3f };
        internal const float SlotZ = -2.3f, CounterTop = 1.0f, SlotScale = 0.1f;
        internal const int MaxTrashBalls = 10;

        /// <summary>Stool model (the Core chair, ASSETS.md <c>Props/Stool</c>, <c>Height(0.46)</c>): no backrest, so its whole height is the seat.</summary>
        internal const float ChairHeight = 0.46f, ChairSeatHeight = 0.46f;

        /// <summary>Desk top (= the Core table height and the FoldTable root, ARCHITECTURE §7).</summary>
        internal const float DeskTop = 0.75f;

        /// <summary>Wall bands (CONTENT §6.5): brick 0–1.0, moulding at 1.0, plaster above.</summary>
        internal const float BrickHeight = 1.0f, MouldingHeight = 0.05f, MouldingDepth = 0.02f;

        /// <summary>Window: two casement models, bottom 1.0 m, in front of the north wall; the sky pane behind them.</summary>
        internal const float WindowBottom = 1.0f, WindowHeight = 1.0f, WindowFrameWidth = 0.564f, WindowInset = 0.03f;

        private const float WallThickness = 0.1f, SouthWallHeight = 0.5f;
        private const float BallRadius = 0.07f;
        private const float GlassAlpha = 0.55f;
        private const float PaperSmoothness = 0.1f, WoodSmoothness = 0.2f, StoneSmoothness = 0.05f;

        /// <summary>Contact shadow under the sheet: margin around its outline box (m), peak opacity, height above the desk top (m).</summary>
        internal const float ContactMargin = 0.025f, ContactAlpha = 0.55f, ContactLift = 0.00005f;
        private const string GlassColorProperty = "_Color";

        // Surface tints (multiplied with the graded CC0 albedo maps; ASSETS.md "Surfaces and paper", CONTENT §6.5).
        internal static readonly Color PlasterTint = new Color(1.00f, 0.86f, 0.64f);   // DECISIONS 2026-11-29 (review 024 W-2)
        internal static readonly Color BrickTint = new Color(0.8f, 0.78f, 0.76f);       // "darker" brick
        internal static readonly Color FloorTint = new Color(0.95f, 0.78f, 0.62f);      // planks towards #2E170A–#57351C
        internal static readonly Color MouldingTint = new Color(0.62f, 0.42f, 0.28f);   // dark wood #2E170A
        private static readonly Color ContactColor = new Color(0f, 0f, 0f, 1f);

        /// <summary>
        /// <c>_Color</c> of the desk model's materials (MaterialPropertyBlock, no new material): darker and less red than the graded
        /// CC0 albedo, which filled the seated view in saturated red-orange under the lamp (review ORIGAMI-025 F-2, 024 N-2 "×0.8").
        /// </summary>
        internal static readonly Color DeskTint = new Color(0.80f, 0.74f, 0.70f);

        // Code-built fallback furniture colours (pre-019 meshes).
        private static readonly Color WoodColor = new Color(0.55f, 0.38f, 0.24f);
        private static readonly Color DarkWoodColor = new Color(0.4f, 0.27f, 0.17f);
        private static readonly Color BedColor = new Color(0.55f, 0.66f, 0.85f);
        private static readonly Color PillowColor = new Color(0.96f, 0.96f, 0.94f);
        private static readonly Color TrashColor = new Color(0.45f, 0.48f, 0.5f);
        private static readonly Color BallColor = new Color(0.95f, 0.94f, 0.9f);
        private static readonly Color DoorColor = new Color(0.47f, 0.32f, 0.2f);
        // Window sky (CONTENT §6.6 night palette): late evening (0 sheets used, horizon #3A2A3F over #1C2A4A) → deep night #070B16.
        private static readonly Color WindowEvening = new Color(0.17f, 0.15f, 0.25f);
        private static readonly Color WindowNight = new Color(0x07 / 255f, 0x0B / 255f, 0x16 / 255f);
        private static readonly Color PaperFront = new Color(0.2f, 0.5f, 0.93f);
        private static readonly Color PaperBack = new Color(0.97f, 0.96f, 0.93f);
        private static readonly Color PaperEdge = new Color(0.12f, 0.13f, 0.2f, 0.6f);
        private static readonly Color[] BookColors =
        {
            new Color(0.75f, 0.25f, 0.25f), new Color(0.25f, 0.5f, 0.3f), new Color(0.25f, 0.35f, 0.65f), new Color(0.8f, 0.65f, 0.25f),
        };

        // Desk-corner props (ASSETS.md "Night workshop: desk-corner slice"): bottom centres (x, y, z) on the desk top.
        internal static readonly Vector3 OilLampAt = new Vector3(1.95f, DeskTop, 1.95f);
        internal const float OilLampHeight = 0.45f;
        private static readonly Vector3 BrassJugAt = new Vector3(2.17f, DeskTop, 1.95f);

        // Glow cards (ARCHITECTURE §7: unlit HDR cards, colour × 2–6 → bloom): flame at the burner (y ≈ 1.03–1.05), chimney glass halo.
        internal static readonly Vector3 FlameAt = new Vector3(1.95f, 1.045f, 1.95f);
        private static readonly Vector2 FlameSize = new Vector2(0.022f, 0.045f);
        private static readonly Color FlameColor = new Color(3.0f, 1.9f, 0.9f, 1f);
        private static readonly Vector3 ChimneyGlowAt = new Vector3(1.95f, 1.10f, 1.95f);
        private static readonly Vector2 ChimneyGlowSize = new Vector2(0.09f, 0.17f);
        private static readonly Color ChimneyGlowColor = new Color(1.6f, 1.0f, 0.5f, 0.35f);
        private static readonly Vector2 LanternGlowSize = new Vector2(0.14f, 0.2f);
        private static readonly Color LanternGlowColor = new Color(2.0f, 1.5f, 0.9f, 0.8f);
        private static readonly Vector2 CandleGlowSize = new Vector2(0.1f, 0.1f);
        private static readonly Color CandleGlowColor = new Color(1.8f, 1.2f, 0.6f, 0.6f);

        // Rest-of-room props (ASSETS.md legacy "Props"): positions are bottom centres (x, y, z).
        private static readonly Vector3 NightstandAt = new Vector3(-2.2f, 0f, 2.78f);
        private static readonly Vector3 RugAt = new Vector3(0f, 0f, 0.3f);
        private static readonly Vector3 PaperBoxAt = new Vector3(3.75f, 0f, -2.75f);
        private static readonly Vector3 CoatRackAt = new Vector3(-3.7f, 0f, -1.2f);
        private const float SmallPlantX = 0.55f, BooksZ = 2.70f;

        // Bookshelf shelf tops as fractions of the model height (native y 0.7 / 3.1 / 5.5 of 7.9) and the 3 bay centres.
        private static readonly float[] ShelfFractions = { 0.7f / 7.9f, 3.1f / 7.9f, 5.5f / 7.9f };
        private static readonly float[] BayOffsets = { -0.53f, 0f, 0.53f };

        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<Material> _materials = new List<Material>();
        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private readonly GameObject[] _slots = new GameObject[5];
        private readonly Mesh[] _slotMeshes = new Mesh[5];
        private readonly GameObject[] _balls = new GameObject[MaxTrashBalls];
        private readonly Dictionary<string, List<GameObject>> _furniture = new Dictionary<string, List<GameObject>>();
        private readonly Dictionary<string, bool> _usesModel = new Dictionary<string, bool>();
        private readonly List<GameObject> _props = new List<GameObject>();
        private readonly List<(Renderer renderer, int index)> _glass = new List<(Renderer, int)>();
        private readonly List<Light> _lights = new List<Light>();
        private readonly List<GameObject> _glowCards = new List<GameObject>();
        private MaterialPropertyBlock _mpb;
        private Material _windowMat;
        private Material[] _paperMats;
        private Material _paperFront, _paperBack;
        private GameObject _contact;
        private Texture2D _softRound, _softSquare;
        private Color _windowColor = WindowEvening;
        private bool _built;
        private bool _paperLookApplied;

        /// <summary>Use the imported models (set before the component wakes, e.g. on an inactive GameObject; tests use false for the fallback).</summary>
        internal bool LoadModels { get; set; } = true;

        /// <summary>Display slots showing a piece after the last <see cref="Refresh"/>.</summary>
        public int DisplayedPieceCount { get; private set; }

        /// <summary>Paper balls visible in the trash can (min(failures, 10)).</summary>
        public int TrashBallCount { get; private set; }

        /// <summary>Window colour of the last Refresh (tests).</summary>
        internal Color WindowColor => _windowColor;

        /// <summary>Slot GameObject (tests): active when it shows a piece.</summary>
        internal GameObject Slot(int i) => i >= 0 && i < _slots.Length ? _slots[i] : null;

        internal Mesh SlotMesh(int i) => i >= 0 && i < _slotMeshes.Length ? _slotMeshes[i] : null;

        internal GameObject Ball(int i) => i >= 0 && i < _balls.Length ? _balls[i] : null;

        /// <summary>All night lights (<see cref="NightLights.Lights"/> order).</summary>
        internal IReadOnlyList<Light> Lights => _lights;

        /// <summary>The shadowed desk-lamp spot on the paper.</summary>
        internal Light DeskLamp { get; private set; }

        /// <summary>The runtime global post-processing volume.</summary>
        internal PostVolume Post { get; private set; }

        /// <summary>Unlit HDR glow cards (flame, chimney, lantern, candle).</summary>
        internal IReadOnlyList<GameObject> GlowCards => _glowCards;

        /// <summary>Paper-template materials (front = coloured side, back = white side) shared by the FoldTable sheet and the display.</summary>
        internal Material PaperFrontMaterial => _paperFront;

        internal Material PaperBackMaterial => _paperBack;

        /// <summary>The soft contact-shadow card under the sheet (active only while a sheet is on the table).</summary>
        internal GameObject ContactShadow => _contact;

        /// <summary>The FoldTable sheet renderers use the paper materials (after the first <see cref="Refresh"/> next to a FoldTable).</summary>
        internal bool PaperLookApplied => _paperLookApplied;

        /// <summary>Glass material slots of the window models tinted by <see cref="Refresh"/>.</summary>
        internal int GlassSlotCount => _glass.Count;

        /// <summary>The interaction target highlighted by the last <see cref="SetHighlight"/> (null = none).</summary>
        public string Highlighted { get; private set; }

        /// <summary>
        /// Highlights <paramref name="target"/> (an <c>InteractTargets</c> id; null or unknown = none). <c>table</c> means the table
        /// and the chair. State only in ORIGAMI-027 — the warm look (C-193: MaterialPropertyBlock, no shared material edits) is the
        /// room task's.
        /// </summary>
        public void SetHighlight(string target)
        {
            Highlighted = target != null && InteractTargets.IsValid(target) ? target : null;
        }

        /// <summary>
        /// World box of an interaction target from the Core numbers (<c>RoomLayout.Furniture</c> floor box × 0..<c>Height</c>, not the
        /// renderers, so it does not change with the models). <c>table</c> = the table box ∪ the chair box. Null or unknown → false.
        /// </summary>
        public bool TryGetTargetBounds(string target, out Bounds bounds)
        {
            bounds = default;
            if (target == null || !InteractTargets.IsValid(target)) return false;
            bool any = false;
            foreach (var f in RoomLayout.Furniture)
            {
                if (f.Id != target && !(target == InteractTargets.Table && f.Id == ChairId)) continue;
                var b = new Bounds(new Vector3((float)f.Center.X, (float)f.Height * 0.5f, (float)f.Center.Y),
                    new Vector3((float)f.Width, (float)f.Height, (float)f.Depth));
                if (!any) bounds = b;
                else bounds.Encapsulate(b);
                any = true;
            }
            return any;
        }

        /// <summary>Core <c>RoomLayout</c> id of the chair (internal there).</summary>
        internal const string ChairId = "chair";

        /// <summary>Decoration props that loaded (rug, lamps, plants, …).</summary>
        internal int PropCount => _props.Count;

        /// <summary>Furniture <paramref name="id"/> (a <c>RoomLayout.Furniture</c> id) is drawn with its model (false = code meshes).</summary>
        internal bool UsesModel(string id)
        {
            Build();
            return id != null && _usesModel.TryGetValue(id, out var m) && m;
        }

        /// <summary>World bounds of everything drawn for furniture <paramref name="id"/> (window: frames only, no sky pane).</summary>
        internal bool TryFurnitureBounds(string id, out Bounds bounds)
        {
            Build();
            bounds = default;
            if (id == null || !_furniture.TryGetValue(id, out var parts)) return false;
            bool any = false;
            foreach (var p in parts)
            {
                if (!ModelFit.TryWorldBounds(p, out var b)) continue;
                if (!any) bounds = b;
                else bounds.Encapsulate(b);
                any = true;
            }
            return any;
        }

        /// <summary>Current glass tint of slot <paramref name="i"/> (from its MaterialPropertyBlock; tests).</summary>
        internal Color GlassTint(int i)
        {
            if (i < 0 || i >= _glass.Count || _glass[i].renderer == null) return Color.clear;
            var mpb = new MaterialPropertyBlock();
            _glass[i].renderer.GetPropertyBlock(mpb, _glass[i].index);
            return mpb.GetColor(GlassColorProperty);
        }

        /// <summary>Shows display, trash and window of <paramref name="snapshot"/> (null → empty room).</summary>
        public void Refresh(GameSnapshot snapshot)
        {
            Build();
            int shown = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                var piece = snapshot != null && i < snapshot.Display.Count ? snapshot.Display[i] : null;
                bool on = piece != null && piece.Shape != null;
                if (on)
                {
                    PaperMeshBuilder.Build(_slotMeshes[i], piece.Shape.Facets, null, false, true, 0f, PaperEdge);
                    shown++;
                }
                _slots[i].SetActive(on);
            }
            DisplayedPieceCount = shown;

            int balls = snapshot == null ? 0 : Mathf.Clamp(snapshot.FailureCount, 0, MaxTrashBalls);
            for (int i = 0; i < _balls.Length; i++) _balls[i].SetActive(i < balls);
            TrashBallCount = balls;

            int used = snapshot == null ? 0 : Mathf.Clamp(RuleConstants.DailySheets - snapshot.SheetsLeft, 0, RuleConstants.DailySheets);
            SetWindowColor(Color.Lerp(WindowEvening, WindowNight, used / (float)RuleConstants.DailySheets));

            UpdateContactShadow(snapshot?.Sheet?.State);
            if (!_paperLookApplied && transform.parent != null)
                ApplyPaperLook(transform.parent.GetComponentInChildren<FoldTable>(true));
        }

        /// <summary>
        /// Gives the <paramref name="table"/>'s sheet renderers (FoldTable children "Static" and "Flap": submesh 0 = coloured front,
        /// 1 = white back, 2 = edge shade) the Paper-template materials with the fibre maps, keeping the colours FoldTable chose
        /// (critique C2). FoldTable itself is outside ORIGAMI-025's file scope, so the workshop swaps the two submesh materials once;
        /// the swapped-out Lit materials stay owned (and destroyed) by FoldTable. Returns false (and changes nothing) when the table
        /// or its renderers are missing.
        /// </summary>
        internal bool ApplyPaperLook(FoldTable table)
        {
            Build();
            if (table == null) return false;
            bool any = false;
            Material front = null, back = null;   // one pair shared by the static sheet and the folding flap
            foreach (var r in table.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name != SheetRendererStatic && r.name != SheetRendererFlap) continue;
                var mats = r.sharedMaterials;
                if (mats.Length < 3) continue;
                if (front == null) front = PaperMaterial(mats[0] != null ? mats[0].color : PaperFront);
                if (back == null) back = PaperMaterial(mats[1] != null ? mats[1].color : PaperBack);
                r.sharedMaterials = new[] { front, back, mats[2] };
                any = true;
            }
            if (any)
            {
                TablePaperFront = front;
                TablePaperBack = back;
            }
            _paperLookApplied = any;
            return any;
        }

        /// <summary>The paper materials given to the FoldTable sheet by <see cref="ApplyPaperLook"/> (null before).</summary>
        internal Material TablePaperFront { get; private set; }

        internal Material TablePaperBack { get; private set; }

        /// <summary>Names of FoldTable's sheet renderers (FoldTable.EnsureBuilt).</summary>
        internal const string SheetRendererStatic = "Static", SheetRendererFlap = "Flap";

        /// <summary>Contact shadow = the sheet's outline box (table coordinates) + <see cref="ContactMargin"/>; hidden without a sheet.</summary>
        private void UpdateContactShadow(PaperState sheet)
        {
            if (_contact == null) return;
            if (sheet == null || sheet.Facets.Count == 0)
            {
                _contact.SetActive(false);
                return;
            }
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            foreach (var f in sheet.Facets)
                foreach (var p in f.World)
                {
                    if (p.X < minX) minX = p.X;
                    if (p.X > maxX) maxX = p.X;
                    if (p.Y < minY) minY = p.Y;
                    if (p.Y > maxY) maxY = p.Y;
                }
            float s = FoldTable.PaperScale;
            var centre = NightLights.PaperCentre;
            float w = (float)(maxX - minX) * s + 2f * ContactMargin, d = (float)(maxY - minY) * s + 2f * ContactMargin;
            _contact.transform.localPosition = new Vector3(centre.x + (float)(minX + maxX) * 0.5f * s, DeskTop + ContactLift,
                centre.z + (float)(minY + maxY) * 0.5f * s);
            _contact.transform.localScale = new Vector3(w, d, 1f);
            _contact.SetActive(true);
        }

        private void Awake() => Build();

        private void Build()
        {
            if (_built) return;
            _built = true;
            _mpb = new MaterialPropertyBlock();

            BuildLights();
            Post = PostVolume.Create(transform);
            _softRound = Track(SoftTexture("SoftRound", false));
            _softSquare = Track(SoftTexture("SoftSquare", true));

            var wood = Lit(WoodColor);
            var dark = Lit(DarkWoodColor);
            BuildShell();

            foreach (var f in RoomLayout.Furniture)
            {
                var parts = new List<GameObject>();
                bool model = LoadModels && BuildFurnitureModel(f, parts);
                if (!model)
                {
                    foreach (var p in parts) ModelFit.DestroySafe(p);
                    parts.Clear();
                    BuildFurnitureCode(f, wood, dark, parts);
                }
                _furniture[f.Id] = parts;
                _usesModel[f.Id] = model;
            }
            BuildTrashBalls();
            if (LoadModels) BuildProps();
            BuildGlowCards();
            BuildContactShadow();

            // Display slots on the counter (paper scale 0.1, like the table), with the hero paper materials.
            _paperFront = PaperMaterial(PaperFront);
            _paperBack = PaperMaterial(PaperBack);
            _paperMats = new[] { _paperFront, _paperBack, Unlit(Color.white) };
            for (int i = 0; i < _slots.Length; i++)
            {
                var go = new GameObject("Slot" + (i + 1));
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(SlotX[i], CounterTop, SlotZ);
                go.transform.localScale = Vector3.one * SlotScale;
                var mesh = PaperMeshBuilder.NewMesh("Display" + (i + 1));
                _slotMeshes[i] = mesh;
                _meshes.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = _paperMats;
                go.SetActive(false);
                _slots[i] = go;
            }
            SetWindowColor(WindowEvening);
        }

        /// <summary>The night lights (<see cref="NightLights"/>) and the global quality/ambient settings (written only when they differ).</summary>
        private void BuildLights()
        {
            NightLights.ApplyGlobalSettings();
            foreach (var spec in NightLights.Lights)
            {
                var l = NightLights.Create(spec, transform);
                // The table is world metres; keep the light where the table says if the workshop root is moved.
                l.transform.localPosition = spec.Position;
                l.transform.localRotation = spec.Rotation;
                _lights.Add(l);
                if (spec.Name == NightLights.DeskLampName) DeskLamp = l;
            }
        }

        // ---------------------------------------------------------------- room shell (walls, floor)

        /// <summary>
        /// Floor (dark planks, 2.0 m per repeat) and walls: brick band 0–1.0 m (2.0 m per repeat), plaster 1.0–2.5 m (2.23 m), a dark
        /// moulding at 1.0 m on the three tall walls. The south wall is a 0.5 m brick band (third-person camera side).
        /// Boxes overlap at the corners (outer corners filled, no light leaks).
        /// </summary>
        private void BuildShell()
        {
            float w = (float)(RoomLayout.MaxX - RoomLayout.MinX), d = (float)(RoomLayout.MaxZ - RoomLayout.MinZ);
            float h = (float)RoomLayout.WallHeight;
            float t = WallThickness;
            var floor = Surface(ArtKeys.DarkPlanksAlbedo, ArtKeys.DarkPlanksNormal, FloorTint, WoodSmoothness);
            var brick = Surface(ArtKeys.RedBrickAlbedo, ArtKeys.RedBrickNormal, BrickTint, StoneSmoothness);
            var plaster = Surface(ArtKeys.OldPlasterAlbedo, ArtKeys.OldPlasterNormal, PlasterTint, StoneSmoothness);
            var moulding = Surface(ArtKeys.DarkPlanksAlbedo, ArtKeys.DarkPlanksNormal, MouldingTint, WoodSmoothness);

            UvBoxPart("Floor", new Vector3(w, t, d), new Vector3(0f, -t * 0.5f, 0f), floor, ArtKeys.DarkPlanksTile);

            float upper = h - BrickHeight;
            float north = (float)RoomLayout.MaxZ + t * 0.5f, south = (float)RoomLayout.MinZ - t * 0.5f;
            float west = (float)RoomLayout.MinX - t * 0.5f, east = (float)RoomLayout.MaxX + t * 0.5f;
            var ns = new Vector3(w + 2 * t, 1f, t);
            var ew = new Vector3(t, 1f, d);
            WallBands("WallNorth", new Vector3(0f, 0f, north), ns, brick, plaster, upper);
            WallBands("WallWest", new Vector3(west, 0f, 0f), ew, brick, plaster, upper);
            WallBands("WallEast", new Vector3(east, 0f, 0f), ew, brick, plaster, upper);
            UvBoxPart("WallSouth", new Vector3(w + 2 * t, SouthWallHeight, t), new Vector3(0f, SouthWallHeight * 0.5f, south), brick, ArtKeys.RedBrickTile);

            // Mouldings: a thin dark strip proud of the wall face at the brick/plaster line.
            float my = BrickHeight;
            float depth = t + 2f * MouldingDepth;
            UvBoxPart("MouldingNorth", new Vector3(w, MouldingHeight, depth), new Vector3(0f, my, north), moulding, ArtKeys.DarkPlanksTile);
            UvBoxPart("MouldingWest", new Vector3(depth, MouldingHeight, d), new Vector3(west, my, 0f), moulding, ArtKeys.DarkPlanksTile);
            UvBoxPart("MouldingEast", new Vector3(depth, MouldingHeight, d), new Vector3(east, my, 0f), moulding, ArtKeys.DarkPlanksTile);
        }

        /// <summary>One tall wall: brick box 0–<see cref="BrickHeight"/> and plaster box above (size.y ignored).</summary>
        private void WallBands(string name, Vector3 at, Vector3 size, Material brick, Material plaster, float upper)
        {
            UvBoxPart(name + "Brick", new Vector3(size.x, BrickHeight, size.z), new Vector3(at.x, BrickHeight * 0.5f, at.z), brick, ArtKeys.RedBrickTile);
            UvBoxPart(name + "Plaster", new Vector3(size.x, upper, size.z), new Vector3(at.x, BrickHeight + upper * 0.5f, at.z), plaster, ArtKeys.OldPlasterTile);
        }

        /// <summary>A Normal-template clone with the albedo + OpenGL normal maps of a surface set (missing maps are skipped).</summary>
        private Material Surface(string albedoKey, string normalKey, Color tint, float smoothness)
        {
            var m = TrackMat(Materials.FromTemplate(MaterialTemplate.Normal, tint));
            var albedo = Resources.Load<Texture2D>(albedoKey);
            if (albedo != null) m.mainTexture = albedo;
            var normal = Resources.Load<Texture2D>(normalKey);
            if (normal != null && m.HasProperty(BumpMapProperty)) m.SetTexture(BumpMapProperty, normal);
            if (m.HasProperty(GlossinessProperty)) m.SetFloat(GlossinessProperty, smoothness);
            return m;
        }

        /// <summary>A Paper-template clone (C-190/C-191): fibre detail albedo (mean 0.97) × <paramref name="color"/>, fibre normal map, smoothness 0.1.</summary>
        private Material PaperMaterial(Color color)
        {
            var m = TrackMat(Materials.FromTemplate(MaterialTemplate.Paper, color));
            m.name = "Paper " + ColorUtility.ToHtmlStringRGB(color);
            var albedo = Resources.Load<Texture2D>(ArtKeys.PaperFibreAlbedo);
            if (albedo != null) m.mainTexture = albedo;
            var normal = Resources.Load<Texture2D>(ArtKeys.PaperFibreNormal);
            if (normal != null && m.HasProperty(BumpMapProperty)) m.SetTexture(BumpMapProperty, normal);
            if (m.HasProperty(GlossinessProperty)) m.SetFloat(GlossinessProperty, PaperSmoothness);
            return m;
        }

        internal const string BumpMapProperty = "_BumpMap", GlossinessProperty = "_Glossiness";

        // ---------------------------------------------------------------- glow cards and contact shadow

        /// <summary>Unlit HDR cards (ARCHITECTURE §7): the lamp flame and chimney halo, the counter lantern and the bedside candle.</summary>
        private void BuildGlowCards()
        {
            GlowCard("LampFlame", FlameAt, FlameSize, FlameColor);
            GlowCard("LampChimneyGlow", ChimneyGlowAt, ChimneyGlowSize, ChimneyGlowColor);
            foreach (var spec in NightLights.Lights)
            {
                if (spec.Name == NightLights.LanternName) GlowCard("LanternGlow", spec.Position, LanternGlowSize, LanternGlowColor);
                if (spec.Name == NightLights.CandleName) GlowCard("CandleGlow", spec.Position, CandleGlowSize, CandleGlowColor);
            }
        }

        /// <summary>Two crossed quads (visible from every horizontal direction; the unlit shader draws both sides) with a soft round texture.</summary>
        private void GlowCard(string name, Vector3 at, Vector2 size, Color color)
        {
            var mat = Unlit(color);
            mat.mainTexture = _softRound;
            var mesh = Track(MeshFactory.Quad(size));
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = at;
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject(name + (i == 0 ? "Z" : "X"));
                go.transform.SetParent(root.transform, false);
                go.transform.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            _glowCards.Add(root);
        }

        /// <summary>A unit quad lying on the desk (scaled by <see cref="UpdateContactShadow"/>): black, soft-edged, alpha ≤ <see cref="ContactAlpha"/>.</summary>
        private void BuildContactShadow()
        {
            var mat = Unlit(new Color(ContactColor.r, ContactColor.g, ContactColor.b, ContactAlpha));
            mat.mainTexture = _softSquare;
            var go = new GameObject("PaperContactShadow");
            go.transform.SetParent(transform, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // the quad's +z normal → +y
            go.AddComponent<MeshFilter>().sharedMesh = Track(MeshFactory.Quad(Vector2.one));
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            _contact = go;
        }

        /// <summary>
        /// White texture whose alpha falls off smoothly to 0 at the border: round (glow cards) or square with the outer 25 % of each
        /// side fading (contact shadow). Generated, no asset.
        /// </summary>
        private static Texture2D SoftTexture(string name, bool square)
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false, true)
            {
                name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    float a;
                    if (square)
                    {
                        float eu = Mathf.Min(u, 1f - u), ev = Mathf.Min(v, 1f - v);
                        a = Mathf.SmoothStep(0f, 1f, eu / 0.25f) * Mathf.SmoothStep(0f, 1f, ev / 0.25f);
                    }
                    else
                    {
                        float r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
                        a = Mathf.Clamp01(1f - r);
                        a *= a;
                    }
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        // ---------------------------------------------------------------- furniture models

        /// <summary>Fits the models for <paramref name="f"/> into <paramref name="parts"/>; false if any is missing.</summary>
        private bool BuildFurnitureModel(FurnitureSpec f, List<GameObject> parts)
        {
            float cx = (float)f.Center.X, cz = (float)f.Center.Y;
            float w = (float)f.Width, d = (float)f.Depth, h = (float)f.Height;
            var at = new Vector3(cx, 0f, cz);
            switch (f.Id)
            {
                case "table":
                {
                    // The CC0 desk fills the Core box per axis (ASSETS.md: scale (1.235, 0.938, 1.275), top = 0.75), tinted by DeskTint.
                    if (!Add(parts, ModelFit.Spawn(ArtKeys.Desk, transform, "Table", FitSpec.Box(new Vector3(w, h, d)), at, 0f))) return false;
                    TintRenderers(parts[0], DeskTint);
                    return true;
                }
                case "chair":
                    // The stool (no backrest, never blocks the seated view): uniform Height(0.46), inside the 0.5 × 0.5 Core box.
                    return Add(parts, ModelFit.Spawn(ArtKeys.Stool, transform, "Chair", FitSpec.Height(ChairHeight), at, 0f));
                case "bookshelf":
                {
                    if (!Add(parts, ModelFit.Spawn(ArtKeys.Bookshelf, transform, "Bookshelf", FitSpec.Box(new Vector3(w, h, d)), at, 0f)))
                        return false;
                    BuildBooks(f, parts[0]);
                    return true;
                }
                case "counter":
                {
                    // Two open display shelves side by side (ASSETS.md), each half the counter width; top = CounterTop.
                    var size = new Vector3(w * 0.5f, h, d);
                    return Add(parts, ModelFit.Spawn(ArtKeys.DisplayShelf, transform, "CounterWest", FitSpec.Box(size), new Vector3(cx - w * 0.25f, 0f, cz), 0f))
                        && Add(parts, ModelFit.Spawn(ArtKeys.DisplayShelf, transform, "CounterEast", FitSpec.Box(size), new Vector3(cx + w * 0.25f, 0f, cz), 0f));
                }
                case "bed":
                    // Uniform (ASSETS.md): footprint width 1.0, length 1.97; headboard at native +z = the north wall.
                    return Add(parts, ModelFit.Spawn(ArtKeys.Bed, transform, "Bed", FitSpec.Inside(new Vector3(w, 0f, d)), at, 0f));
                case "trash":
                    // Uniform (DECISIONS 2026-11-28: the bin is not work furniture): 0.36 × 0.73 × 0.40.
                    return Add(parts, ModelFit.Spawn(ArtKeys.TrashCan, transform, "TrashCan", FitSpec.Inside(new Vector3(w, 0f, d)), at, 0f));
                case "window":
                {
                    float z = cz - WindowInset;
                    for (int i = 0; i < 2; i++)
                    {
                        float x = cx + (i == 0 ? -0.5f : 0.5f) * WindowFrameWidth;
                        if (!Add(parts, ModelFit.Spawn(ArtKeys.Window, transform, "Window" + (i + 1), FitSpec.Height(WindowHeight),
                                new Vector3(x, WindowBottom, z), 0f)))
                            return false;
                    }
                    BuildSkyPane(cx, cz, 2f * WindowFrameWidth);
                    CollectGlass(parts);
                    return true;
                }
                case "door":
                    // Uniform, width 1.0 → 2.08 m high; depth centred on the south wall plane.
                    return Add(parts, ModelFit.Spawn(ArtKeys.Door, transform, "Door", FitSpec.Inside(new Vector3(w, 0f, 0f)), at, 0f));
                default:
                    return false;
            }
        }

        /// <summary>Sets <c>_Color</c> = <paramref name="tint"/> on every material slot of every renderer under <paramref name="root"/> (property block).</summary>
        private void TintRenderers(GameObject root, Color tint)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                _mpb.Clear();
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(GlassColorProperty, tint);
                r.SetPropertyBlock(_mpb);
            }
            _mpb.Clear();
        }

        /// <summary>The desk tint read back from the first desk renderer's property block (tests); clear when there is no desk model.</summary>
        internal Color DeskTintApplied
        {
            get
            {
                Build();
                if (!UsesModel("table") || !_furniture.TryGetValue("table", out var parts) || parts.Count == 0) return Color.clear;
                var r = parts[0].GetComponentInChildren<Renderer>(true);
                if (r == null) return Color.clear;
                var mpb = new MaterialPropertyBlock();
                r.GetPropertyBlock(mpb);
                return mpb.GetColor(GlassColorProperty);
            }
        }

        private static bool Add(List<GameObject> parts, GameObject go)
        {
            if (go == null) return false;
            parts.Add(go);
            return true;
        }

        /// <summary>Books on the three lower shelves: one set per bay, a fixed pattern of gaps, turns and offsets.</summary>
        private void BuildBooks(FurnitureSpec f, GameObject shelf)
        {
            if (!ModelFit.TryWorldBounds(shelf, out var b)) return;
            var prefab = ModelFit.Load(ArtKeys.Books);
            if (prefab == null) return;
            float cx = (float)f.Center.X;
            int n = 0;
            for (int s = 0; s < ShelfFractions.Length; s++)
            {
                float y = b.min.y + ShelfFractions[s] * b.size.y - transform.position.y;
                for (int bay = 0; bay < BayOffsets.Length; bay++)
                {
                    int k = s * BayOffsets.Length + bay;
                    if (k % 4 == 3) continue;   // a gap now and then
                    float x = cx + BayOffsets[bay] + ((k * 7) % 5 - 2) * 0.03f;
                    var go = ModelFit.Place(prefab, transform, "Books" + (++n), FitSpec.Scale(0.2f), new Vector3(x, y, BooksZ), (k % 2) * 180f);
                    AddProp(go);
                }
            }
        }

        private void BuildSkyPane(float cx, float cz, float width)
        {
            _windowMat = Unlit(WindowEvening);
            // Just in front of the north wall, behind the glass (z = wall − 0.005).
            BoxPart("WindowSky", new Vector3(width, WindowHeight, 0.005f), new Vector3(cx, WindowBottom + WindowHeight * 0.5f, cz - 0.005f), _windowMat);
        }

        private void CollectGlass(List<GameObject> windows)
        {
            foreach (var wgo in windows)
                foreach (var r in wgo.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var m = mats[i];
                        if (m != null && m.name.IndexOf(ArtKeys.WindowGlassMaterial, System.StringComparison.OrdinalIgnoreCase) >= 0)
                            _glass.Add((r, i));
                    }
                }
        }

        private void SetWindowColor(Color c)
        {
            _windowColor = c;
            if (_windowMat != null) _windowMat.color = c;
            if (_glass.Count == 0) return;
            var tint = new Color(c.r, c.g, c.b, GlassAlpha);
            foreach (var (r, index) in _glass)
            {
                if (r == null) continue;
                _mpb.Clear();
                _mpb.SetColor(GlassColorProperty, tint);
                r.SetPropertyBlock(_mpb, index);
            }
        }

        /// <summary>Trash balls on top of whatever trash is drawn (model rim or code cylinder top).</summary>
        private void BuildTrashBalls()
        {
            float cx = 0f, cz = 0f, top = 0.5f;
            foreach (var f in RoomLayout.Furniture)
                if (f.Id == "trash")
                {
                    cx = (float)f.Center.X;
                    cz = (float)f.Center.Y;
                    top = (float)f.Height;
                }
            bool model = UsesModel("trash");
            if (model && TryFurnitureBounds("trash", out var b)) top = b.max.y - transform.position.y;
            // Model (open bin): the first row sits just inside the rim. Code cylinder (closed top): on the lid, as before 019.
            float baseY = model ? top - BallRadius * 0.6f : top + 0.03f;
            var ballMesh = Track(MeshFactory.Sphere(BallRadius, 10));
            var ballMat = Lit(BallColor);
            for (int i = 0; i < _balls.Length; i++)
            {
                float a = i * 2.4f;
                float rr = (i % 3) * 0.05f;
                var pos = new Vector3(cx + Mathf.Cos(a) * rr, baseY + (i / 3) * 0.07f, cz + Mathf.Sin(a) * rr);
                _balls[i] = MeshPart("Ball" + i, ballMesh, pos, ballMat);
                _balls[i].SetActive(false);
            }
        }

        // ---------------------------------------------------------------- props (decoration, not in Core)

        private void BuildProps()
        {
            var nightstand = Prop(ArtKeys.Nightstand, "Nightstand", FitSpec.Scale(0.175f), NightstandAt, 0f);
            float standTop = nightstand != null && ModelFit.TryWorldBounds(nightstand, out var nb) ? nb.max.y - transform.position.y : 0.46f;
            var lampAt = new Vector3(NightstandAt.x, standTop, NightstandAt.z);
            // The bedside lamp model stays (the bedside candle light of NightLights sits on it).
            Prop(ArtKeys.LampTable, "LampTable", FitSpec.Scale(0.12f), lampAt, 0f);
            Prop(ArtKeys.Rug, "Rug", FitSpec.Scale(0.15f), RugAt, 0f);
            Prop(ArtKeys.Box, "PaperBox", FitSpec.Scale(0.15f), PaperBoxAt, 0f);
            Prop(ArtKeys.CoatRack, "CoatRack", FitSpec.Height(1.7f), CoatRackAt, 0f);
            if (UsesModel("bookshelf") && TryFurnitureBounds("bookshelf", out var sb))
                Prop(ArtKeys.PlantSmall, "PlantSmall", FitSpec.Scale(0.2f), new Vector3(SmallPlantX, sb.max.y - transform.position.y, sb.center.z - transform.position.z), 0f);
            BuildDeskProps();
        }

        /// <summary>
        /// Desk-corner props of the slice (ASSETS.md): oil lamp at the back-left corner (chimney top 1.20 under the desk-lamp spot,
        /// casts no shadow so the spot inside it is not blocked — review ORIGAMI-024 N-3) and the brass jug next to it.
        /// <c>PropsSmall/Pencils</c> (modern ballpoint pens) and <c>PropsSmall/Notepads</c> (yellow sticky block) are not placed:
        /// both are single meshes whose out-of-period parts cannot be hidden (review ORIGAMI-025 F-1; period replacements in 024b).
        /// Their keys and assets stay.
        /// </summary>
        private void BuildDeskProps()
        {
            var lamp = Prop(ArtKeys.OilLamp, "OilLamp", FitSpec.Height(OilLampHeight), OilLampAt, 0f);
            if (lamp != null)
                foreach (var r in lamp.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
            Prop(ArtKeys.BrassJug, "BrassJug", FitSpec.Scale(1f), BrassJugAt, 180f);
        }

        /// <summary>A desk-corner prop by name (tests), null when it did not load.</summary>
        internal GameObject FindProp(string name)
        {
            Build();
            foreach (var p in _props)
                if (p != null && p.name == name) return p;
            return null;
        }

        private GameObject Prop(string key, string name, FitSpec fit, Vector3 at, float yaw) =>
            AddProp(ModelFit.Spawn(key, transform, name, fit, at, yaw));

        private GameObject AddProp(GameObject go)
        {
            if (go == null) return null;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            _props.Add(go);
            return go;
        }

        // ---------------------------------------------------------------- code-built fallback (pre-019 meshes)

        private void BuildFurnitureCode(FurnitureSpec f, Material wood, Material dark, List<GameObject> parts)
        {
            float cx = (float)f.Center.X, cz = (float)f.Center.Y;
            float w = (float)f.Width, d = (float)f.Depth, h = (float)f.Height;
            switch (f.Id)
            {
                case "table":
                    parts.Add(BoxPart("TableTop", new Vector3(w, 0.05f, d), new Vector3(cx, h - 0.025f, cz), wood));
                    for (int i = 0; i < 4; i++)
                    {
                        float lx = cx + (i % 2 == 0 ? -1 : 1) * (w * 0.5f - 0.06f);
                        float lz = cz + (i < 2 ? -1 : 1) * (d * 0.5f - 0.06f);
                        parts.Add(BoxPart("TableLeg" + i, new Vector3(0.06f, h - 0.05f, 0.06f), new Vector3(lx, (h - 0.05f) * 0.5f, lz), dark));
                    }
                    break;
                case "chair":
                    parts.Add(BoxPart("ChairSeat", new Vector3(w, 0.06f, d), new Vector3(cx, h - 0.03f, cz), wood));
                    parts.Add(BoxPart("ChairBase", new Vector3(w * 0.8f, h - 0.06f, d * 0.8f), new Vector3(cx, (h - 0.06f) * 0.5f, cz), dark));
                    parts.Add(BoxPart("ChairBack", new Vector3(w, 0.5f, 0.05f), new Vector3(cx, h + 0.25f, cz - d * 0.5f + 0.025f), wood));
                    break;
                case "bookshelf":
                    parts.Add(BoxPart("Bookshelf", new Vector3(w, h, d), new Vector3(cx, h * 0.5f, cz), dark));
                    for (int row = 0; row < 3; row++)
                        for (int i = 0; i < 4; i++)
                        {
                            var mat = Lit(BookColors[(row + i) % BookColors.Length]);
                            float bx = cx - w * 0.5f + 0.25f + i * 0.36f;
                            parts.Add(BoxPart("Book" + row + i, new Vector3(0.24f, 0.32f, 0.06f), new Vector3(bx, 0.35f + row * 0.6f, cz - d * 0.5f - 0.03f), mat));
                        }
                    break;
                case "counter":
                    parts.Add(BoxPart("Counter", new Vector3(w, h, d), new Vector3(cx, h * 0.5f, cz), wood));
                    break;
                case "bed":
                    parts.Add(BoxPart("BedBase", new Vector3(w, h * 0.6f, d), new Vector3(cx, h * 0.3f, cz), dark));
                    parts.Add(BoxPart("Blanket", new Vector3(w * 0.96f, h * 0.4f, d * 0.7f), new Vector3(cx, h * 0.8f, cz - d * 0.15f), Lit(BedColor)));
                    parts.Add(BoxPart("Pillow", new Vector3(w * 0.7f, h * 0.3f, d * 0.18f), new Vector3(cx, h * 0.75f, cz + d * 0.38f), Lit(PillowColor)));
                    break;
                case "trash":
                    parts.Add(CylPart("Trash", w * 0.5f, h, new Vector3(cx, 0f, cz), Lit(TrashColor)));
                    break;
                case "window":
                    parts.Add(BoxPart("WindowFrame", new Vector3(w + 0.1f, h + 0.1f, 0.04f), new Vector3(cx, WindowBottom + h * 0.5f, cz - 0.02f), dark));
                    _windowMat = Unlit(WindowEvening);
                    BoxPart("Window", new Vector3(w, h, 0.02f), new Vector3(cx, WindowBottom + h * 0.5f, cz - 0.05f), _windowMat);
                    break;
                case "door":
                    parts.Add(BoxPart("Door", new Vector3(w, h, 0.06f), new Vector3(cx, h * 0.5f, cz + 0.03f), Lit(DoorColor)));
                    break;
            }
        }

        private Material Lit(Color c) => TrackMat(Materials.Lit(c));

        private Material Unlit(Color c) => TrackMat(Materials.Unlit(c));

        private Material TrackMat(Material m)
        {
            _materials.Add(m);
            return m;
        }

        private Mesh Track(Mesh m)
        {
            _meshes.Add(m);
            return m;
        }

        private Texture2D Track(Texture2D t)
        {
            _textures.Add(t);
            return t;
        }

        private GameObject BoxPart(string name, Vector3 size, Vector3 center, Material mat) =>
            MeshPart(name, Track(MeshFactory.Box(size)), center, mat);

        private GameObject UvBoxPart(string name, Vector3 size, Vector3 center, Material mat, float metresPerTile) =>
            MeshPart(name, Track(MeshFactory.Box(size, metresPerTile)), center, mat);

        private GameObject CylPart(string name, float radius, float height, Vector3 bottom, Material mat) =>
            MeshPart(name, Track(MeshFactory.Cylinder(radius, height)), bottom, mat);

        private GameObject MeshPart(string name, Mesh mesh, Vector3 pos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            return go;
        }

        private void OnDestroy()
        {
            foreach (var m in _meshes)
                if (m != null) Destroy(m);
            foreach (var m in _materials)
                if (m != null) Destroy(m);
            foreach (var t in _textures)
                if (t != null) Destroy(t);
            _meshes.Clear();
            _materials.Clear();
            _textures.Clear();
        }
    }
}
