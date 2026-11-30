using System.Collections.Generic;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Room;
using Origami.Runtime.Boss;
using Origami.Runtime.Folding;
using Origami.Runtime.Systems;
using Origami.Runtime.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Origami.Runtime.Gameplay
{
    /// <summary>
    /// The night workshop room (C-193, CONTENT §6.1–6.6, D-130, ARCHITECTURE §7 and §14; desk corner ORIGAMI-025, whole room ORIGAMI-028).
    /// <para>
    /// <b>Closed room</b> (CONTENT §6.2): four full-height walls (brick band 0–1.0 m, old plaster above with <c>_Color</c>
    /// <see cref="PlasterTint"/>, a dark moulding at 1.0 m), a dark-wood ceiling at 2.5 m with four N–S beams, a real window hole in the
    /// north wall (dark-wood frame and mullions, the generated night sky with stars, moon and the evening band 0.6 m behind it,
    /// a faint moonlight shaft), the code-built door in the south wall and the <b>fireplace</b> recessed into the west wall
    /// (brick surround, stone hearth and mantel, sooty firebox, three logs on iron dogs, embers and three flickering flame cards).
    /// All parts are world-UV boxes on clones of the generated Standard templates (<see cref="RoomKit"/>, <c>Materials.Textured</c>),
    /// they overlap at the edges (no light leaks) and cast shadows.
    /// </para>
    /// <para>
    /// <b>Furniture and props</b> (ASSETS.md "Night workshop", all CC0 of ORIGAMI-024/026, no Kenney/Quaternius key): desk and stool
    /// (the Core table/chair), bookshelf (filled with code-built cloth books), counter (chest of drawers, top = the display slots),
    /// day bed, the iron waste bin (code), the hanging counter lantern, two crates, the oil lamp + brass jug, pocket watch, scissors and
    /// spectacles at the desk's back edge, the bedside candle on a wall shelf (code, brass maps), the chalkboard on the south wall
    /// (code; the chalk drawing is <see cref="WorldProps"/>' <c>BoardView</c>), the woven rug. Tints: desk <see cref="DeskTint"/>, bed <see cref="BedTint"/>, bookshelf
    /// <see cref="BookshelfTint"/> (MaterialPropertyBlock <c>_Color</c>, no new material). A model that cannot be loaded is drawn
    /// with the pre-019 code meshes instead (<see cref="LoadModels"/> = false in tests).
    /// </para>
    /// <para>
    /// <b>Light</b>: <see cref="NightLights"/> (6 lights, 2 shadowed at the desk, fire and candle flicker in <see cref="Tick"/>),
    /// HDR glow cards, the global <see cref="PostVolume"/> and one real-time reflection probe rendered <b>once</b> after the room is
    /// built (<see cref="ReflectionRenderCount"/>; brass and glass reflect the room instead of black).
    /// </para>
    /// <para>
    /// No primitives, colliders or physics — collision and interaction stay Core <c>RoomMotion</c>/<c>Interaction</c>; the art only
    /// changes what is drawn (new props follow the CONTENT §6.1 rule: inside/over a furniture box, ≤ 0.15 m off a wall, or above 2.0 m).
    /// <see cref="Refresh"/> shows the snapshot: display slot i shows <c>Display[i].Shape</c> (F-010 AC-06), the bin shows
    /// min(failures, 10) paper balls, the evening band behind the window fades with the sheets used today (0–5), and the contact
    /// shadow follows the sheet's outline box. The hero paper materials belong to <see cref="FoldTable"/> since ORIGAMI-028.
    /// <see cref="SetHighlight"/> brightens the target's renderers (+25 %, towards #FFC27A, property block). <see cref="Tick"/>
    /// advances the flicker clock (dt only, CODING_CONVENTION). No Update — <see cref="OrigamiApp"/> calls the view.
    /// ORIGAMI-029: the child <see cref="WorldProps"/> (calendar, paper stack, desk book, price tags, chalk drawing, C-195) is
    /// shown by <see cref="Refresh"/> and driven by <see cref="Tick"/> with the owning app's flow, table pointer and camera.
    /// </para>
    /// <para>
    /// v3 T12 (ORIGAMI-054, C-393/C-399): the room owns the <see cref="NightLamps"/> instance (lamp levels of the boss night: the
    /// fireplace, the counter lantern and the bedside candle with their glow and flame cards — the 6 lights stay), the child
    /// <see cref="Boss"/> view (window silhouette, HP scraps, dragon body, dawn; bound to the owning app's flow and ticked in
    /// <see cref="Tick"/>) and the window's lattice shutter: closed on days 1–12, open from the morning of day 13 (F-015 AC-07,
    /// CONTENT §6.1 "창문" — not an E target).
    /// </para>
    /// Placement and visual decisions: <c>Scripts/Gameplay/README.md</c>, lights: <c>Scripts/Systems/README.md</c>, <c>Art/ASSETS.md</c>.
    /// </summary>
    public sealed class WorkshopView : MonoBehaviour
    {
        /// <summary>
        /// Display slot x positions on the counter top: v3 six slots (CONTENT §6.1 "진열 칸 6"), the same x as the price tags
        /// (<see cref="PriceTagsView.FirstSlotX"/> + i · <see cref="PriceTagsView.SlotSpacing"/> = 1.75 … 3.25, CONTENT §6.7).
        /// </summary>
        internal static readonly float[] SlotX = { 1.75f, 2.05f, 2.35f, 2.65f, 2.95f, 3.25f };
        internal const float SlotZ = -2.3f, CounterTop = 1.0f, SlotScale = 0.1f;
        internal const int MaxTrashBalls = 10;

        /// <summary>Stool model (the Core chair, ASSETS.md <c>Props/Stool</c>, <c>Height(0.46)</c>): no backrest, so its whole height is the seat.</summary>
        internal const float ChairHeight = 0.46f, ChairSeatHeight = 0.46f;

        /// <summary>Desk top (= the Core table height and the FoldTable root, ARCHITECTURE §7).</summary>
        internal const float DeskTop = 0.75f;

        /// <summary>Wall bands (CONTENT §6.5): brick 0–1.0, moulding at 1.0, plaster above.</summary>
        internal const float BrickHeight = 1.0f, MouldingHeight = 0.05f, MouldingDepth = 0.02f;

        internal const float WallThickness = 0.1f;

        /// <summary>Ceiling beams (CONTENT §6.2): 0.15 wide × 0.2 high, bottom at 2.3, N–S at these x.</summary>
        internal static readonly float[] BeamX = { -2.7f, -0.9f, 0.9f, 2.7f };
        internal const float BeamWidth = 0.15f, BeamHeight = 0.2f, BeamBottom = 2.3f;

        /// <summary>Window hole in the north wall (CONTENT §6.2): x ∈ [−2.4, −1.2], y ∈ [1.0, 2.0]; frame strips 0.06.</summary>
        internal const float WindowMinX = -2.4f, WindowMaxX = -1.2f, WindowBottom = 1.0f, WindowHeight = 1.0f, WindowFrame = 0.06f;

        /// <summary>
        /// Night sky card behind the window: 0.6 m outside the wall (CONTENT §6.6) and larger than the §6.6 2.0 × 1.6 so the void
        /// never shows at grazing angles; the well between wall and card is dark sky colour.
        /// </summary>
        internal const float SkyDistance = 0.6f, SkyWidth = 3.2f, SkyHeight = 2.4f;

        /// <summary>Moon (world) seen through the upper right of the window (the sky texture's disc + an HDR card for the bloom).</summary>
        internal static readonly Vector3 MoonAt = new Vector3(-1.5f, 1.8f, 3.0f + WallThickness + SkyDistance - 0.01f);
        internal const float MoonCardSize = 0.26f;

        /// <summary>Fireplace (CONTENT §6.6): west wall, centre z −1.4, surround 1.4 × 1.2, opening 0.8 × 0.6, firebox 0.4 deep.</summary>
        internal const float FireZ = -1.4f, SurroundWidth = 1.4f, SurroundHeight = 1.2f, OpeningWidth = 0.8f, OpeningHeight = 0.6f;
        internal const float FireboxDepth = 0.4f, HearthTop = 0.06f, HearthDepth = 0.15f, MantelHeight = 1.2f, SurroundProud = 0.03f;

        /// <summary>Door in the south wall (CONTENT §6.1): x ∈ [−3.5, −2.5], 2.1 high, leaf 0.05 thick, dark-wood frame 0.06.</summary>
        internal const float DoorLeafDepth = 0.05f, DoorFrame = 0.06f, DoorFrameDepth = 0.06f;

        /// <summary>Chalkboard on the south wall over the counter (CONTENT §6.7): centre, board size, front face z (for ORIGAMI-029's drawing).</summary>
        internal static readonly Vector3 ChalkboardCentre = new Vector3(2.5f, 1.65f, -2.97f);
        internal static readonly Vector2 ChalkboardSize = new Vector2(0.80f, 0.55f);
        internal const float ChalkboardFaceZ = -2.98f;

        /// <summary>Rug (CONTENT §6.5): centre (0, 0), 2.0 × 1.4, a thin box on the floor; dark-wood border 0.06.</summary>
        internal static readonly Vector2 RugSize = new Vector2(2.0f, 1.4f);
        internal const float RugTop = 0.012f, RugBorder = 0.06f;

        /// <summary>Waste bin (code, iron): radius, height, rim.</summary>
        internal const float BinRadius = 0.17f, BinHeight = 0.42f;

        /// <summary>Bedside candle on its west-wall shelf (shelf top; the flame sits at <see cref="NightLights.CandlePosition"/> height).</summary>
        internal static readonly Vector3 CandleAt = new Vector3(-3.93f, 1.12f, 2.7f);

        private const float BallRadius = 0.07f;
        private const float WoodSmoothness = 0.2f, StoneSmoothness = 0.05f, FabricSmoothness = 0.05f, BrassSmoothness = 0.55f;

        /// <summary>Contact shadow under the sheet: margin around its outline box (m), peak opacity, height above the desk top (m).</summary>
        internal const float ContactMargin = 0.025f, ContactAlpha = 0.55f, ContactLift = 0.00005f;
        internal const string ColorProperty = "_Color";

        // Surface tints (multiplied with the graded CC0 albedo maps; ASSETS.md, CONTENT §6.5).
        internal static readonly Color PlasterTint = new Color(1.00f, 0.86f, 0.64f);   // DECISIONS 2026-11-29 (review 024 W-2)
        internal static readonly Color BrickTint = new Color(0.8f, 0.78f, 0.76f);       // "darker" brick
        internal static readonly Color FloorTint = new Color(1.0f, 0.86f, 0.72f);       // planks towards #57351C (review 028 F-1: was (0.95, 0.78, 0.62))
        internal static readonly Color MouldingTint = new Color(0.62f, 0.42f, 0.28f);   // dark wood #2E170A
        /// <summary>Ceiling, beams, frames: DarkWood is saturated red-brown (sat 0.76); pulled to neutral so the lamps do not turn it orange (review 026 N-1).</summary>
        internal static readonly Color DarkWoodTint = new Color(0.92f, 0.86f, 0.84f);
        internal static readonly Color DoorTint = new Color(0.80f, 0.80f, 0.88f);   // review 028 W-4: browner against the fire-lit plaster
        internal static readonly Color FireboxTint = new Color(0.35f, 0.33f, 0.30f);   // ASSETS.md: sooty, towards #090604
        internal static readonly Color LogTint = new Color(0.6f, 0.55f, 0.5f);         // review 028 N-3: logs looked bleached
        /// <summary>Door knob brass: darker and less glossy than the shared brass (review 028 N-4: read as a pale lump).</summary>
        internal static readonly Color KnobTint = new Color(0.7f, 0.6f, 0.45f);
        internal const float KnobSmoothness = 0.35f;
        internal static readonly Color IronTint = new Color(0.45f, 0.42f, 0.40f);      // blackened iron (ASSETS.md)
        internal static readonly Color RugTint = new Color(0.55f, 0.38f, 0.34f);       // dark red-brown (ASSETS.md)
        internal static readonly Color ChalkboardTint = new Color(0.77f, 0.90f, 0.82f);
        internal static readonly Color WaxColor = new Color(0xE9 / 255f, 0xE2 / 255f, 0xD0 / 255f);

        /// <summary>
        /// <c>_Color</c> of the desk model's materials (MaterialPropertyBlock, no new material): darker and less red than the graded
        /// CC0 albedo, which filled the seated view in saturated red-orange under the lamp (review ORIGAMI-025 F-2, 024 N-2 "×0.8").
        /// </summary>
        internal static readonly Color DeskTint = new Color(0.80f, 0.74f, 0.70f);

        /// <summary>Day bed: the brightest, coolest map → warmer and darker, the ASSETS.md upper value (review 026 W-1, 028 F-1).</summary>
        internal static readonly Color BedTint = new Color(0.75f, 0.67f, 0.58f);

        /// <summary>Bookshelf: cool grey wood → warm dark brown (ASSETS.md, review 026 W-2).</summary>
        internal static readonly Color BookshelfTint = new Color(0.75f, 0.62f, 0.50f);

        /// <summary>
        /// Highlight of the interaction target (CONTENT §6.3 "밝기 +25 %" towards <c>#FFC27A</c>, C-193): base tint × this gain
        /// (1.25 × lerp(white, #FFC27A, 0.35)).
        /// </summary>
        internal static readonly Color HighlightGain = new Color(1.25f, 1.145f, 1.02f, 1f);

        // Code-built fallback furniture colours (pre-019 meshes).
        private static readonly Color WoodColor = new Color(0.55f, 0.38f, 0.24f);
        private static readonly Color DarkWoodColor = new Color(0.4f, 0.27f, 0.17f);
        private static readonly Color BedColor = new Color(0.55f, 0.66f, 0.85f);
        private static readonly Color PillowColor = new Color(0.96f, 0.96f, 0.94f);
        private static readonly Color BallColor = new Color(0.95f, 0.94f, 0.9f);
        private static readonly Color PaperFront = new Color(0.2f, 0.5f, 0.93f);
        private static readonly Color PaperBack = new Color(0.97f, 0.96f, 0.93f);
        private static readonly Color PaperEdge = new Color(0.12f, 0.13f, 0.2f, 0.6f);
        private static readonly Color[] BookColors =
        {
            new Color(0.75f, 0.25f, 0.25f), new Color(0.25f, 0.5f, 0.3f), new Color(0.25f, 0.35f, 0.65f), new Color(0.8f, 0.65f, 0.25f),
        };

        // Desk-corner props (ASSETS.md): bottom centres (x, y, z) on the desk top.
        internal static readonly Vector3 OilLampAt = new Vector3(1.95f, DeskTop, 1.95f);
        internal const float OilLampHeight = 0.45f;
        private static readonly Vector3 BrassJugAt = new Vector3(2.17f, DeskTop, 1.95f);
        private static readonly Vector3 PocketWatchAt = new Vector3(2.40f, DeskTop, 1.95f);
        private static readonly Vector3 ScissorsAt = new Vector3(2.78f, DeskTop, 1.95f);
        private static readonly Vector3 SpectaclesAt = new Vector3(3.02f, DeskTop, 1.97f);

        // Rest-of-room props (ASSETS.md "rest of the room").
        private static readonly Vector3 BedAt = new Vector3(-3.07f, 0f, 2.0f);
        private const float BedYaw = 90f;
        internal static readonly Vector3 LanternAt = new Vector3(3.3f, 1.82f, -2.3f);
        private const float LanternHandleTop = 2.35f;
        private static readonly Vector3 CrateCornerAt = new Vector3(3.78f, 0f, -2.55f);
        private static readonly Vector3 CrateShelfAt = new Vector3(0.25f, 2.0f, 2.75f);

        /// <summary>Bookshelf shelf tops after the Box fit (ASSETS.md: 0.107 / 0.378 / 0.649 / 0.930 / 1.240 / 1.608 / 2.000).</summary>
        internal static readonly float[] ShelfTops = { 0.107f, 0.378f, 0.649f, 0.930f, 1.240f, 1.608f, 2.000f };
        private const float ShelfBoard = 0.03f, ShelfSide = 0.05f;

        // Glow cards (ARCHITECTURE §7: unlit HDR cards, colour × 2–6 → bloom).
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
        private static readonly Vector2 CandleFlameSize = new Vector2(0.012f, 0.03f);
        // Fire (CONTENT §6.4: three cards, outer #F57637 → centre #FDDD8E) and the embers under the logs.
        private static readonly Color FireOuter = new Color(0xF5 / 255f * 2.4f, 0x76 / 255f * 2.4f, 0x37 / 255f * 2.4f, 0.75f);
        private static readonly Color FireMiddle = new Color(2.9f, 1.6f, 0.6f, 0.8f);
        private static readonly Color FireCentre = new Color(0xFD / 255f * 3.6f, 0xDD / 255f * 3.6f, 0x8E / 255f * 3.6f, 0.9f);
        private static readonly Color EmberColor = new Color(2.2f, 0.7f, 0.18f, 0.9f);
        private static readonly Color MoonCardColor = new Color(0xDD / 255f * 2.2f, 0xE6 / 255f * 2.2f, 0xF5 / 255f * 2.2f, 0.9f);
        /// <summary>Moonlight shaft and floor pool (CONTENT §6.4: unlit, opacity ≤ 0.08, #8FA8D8).</summary>
        internal const float MoonShaftAlpha = 0.035f, MoonPoolAlpha = 0.05f;   // review 028 W-2 (was 0.06 / 0.08)

        private RoomKit _kit;
        private readonly GameObject[] _slots = new GameObject[SlotX.Length];
        private readonly Mesh[] _slotMeshes = new Mesh[SlotX.Length];
        private readonly GameObject[] _balls = new GameObject[MaxTrashBalls];
        private readonly Dictionary<string, List<GameObject>> _furniture = new Dictionary<string, List<GameObject>>();
        private readonly Dictionary<string, bool> _usesModel = new Dictionary<string, bool>();
        private readonly Dictionary<string, List<(Renderer renderer, Color baseTint)>> _tinted =
            new Dictionary<string, List<(Renderer, Color)>>();
        private readonly List<GameObject> _props = new List<GameObject>();
        private readonly List<string> _loadedKeys = new List<string>();
        private readonly List<Light> _lights = new List<Light>();
        private readonly List<NightLights.Spec> _lightSpecs = new List<NightLights.Spec>();
        private readonly List<GameObject> _glowCards = new List<GameObject>();
        private readonly List<(Transform card, Vector3 scale, int phase)> _fireCards = new List<(Transform, Vector3, int)>();
        private Transform _candleFlame;
        private Vector3 _candleFlameScale;
        private MaterialPropertyBlock _mpb;
        private Material _duskMat;
        private Material[] _paperMats;
        private Material _paperFront, _paperBack;
        private GameObject _contact;
        private Texture2D _softRound, _softSquare, _flameTex;
        private ReflectionProbe _probe;
        private float _duskAlpha = 1f;
        private float _flickerTime;
        private string _tintedTarget;
        private bool _built;
        private bool _flickerFrozen;

        private WorldProps _world;
        private OrigamiApp _app;
        private bool _worldBound;
        private NightLights _night;
        private BossView _boss;
        private bool _bossBound;
        private Transform _shutterWest, _shutterEast;
        private bool _shutterOpen;

        /// <summary>Lattice shutter leaves (CONTENT §6.1 "창살 덧문"): 2 leaves hinged at the outer window edges, just outside the wall.</summary>
        internal const float ShutterLeafWidth = 0.58f, ShutterBar = 0.04f, ShutterDepth = 0.03f, ShutterOpenYaw = 90f;

        /// <summary>Boss lamp indices (C-399): 0 fireplace, 1 counter lantern, 2 bedside candle.</summary>
        internal const int FireLamp = 0, LanternLamp = 1, CandleLamp = 2;

        /// <summary>The window's lattice shutter is open (day 13, F-015 AC-07); closed on days 1–12 and without a snapshot.</summary>
        internal bool ShutterOpen => _shutterOpen;

        /// <summary>The two shutter leaf pivots (west, east) — closed: yaw 0; open: ∓<see cref="ShutterOpenYaw"/> (swung outwards).</summary>
        internal Transform ShutterWest => _shutterWest;

        internal Transform ShutterEast => _shutterEast;

        /// <summary>The boss night's lamp levels over the room's lights (C-399 <c>NightLights</c> instance; levels 1 outside the boss).</summary>
        internal NightLights NightLamps
        {
            get
            {
                Build();
                return _night;
            }
        }

        /// <summary>The boss presentation (C-399): child of this view, bound to the owning app's flow and the <see cref="NightLamps"/>.</summary>
        internal BossView Boss
        {
            get
            {
                Build();
                return _boss;
            }
        }

        /// <summary>
        /// The room's information props (C-195, ORIGAMI-029): calendar, paper stack, desk book, price tags, chalk drawing — a child
        /// <c>WorldProps</c> object. <see cref="Refresh"/> shows the snapshot on them; <see cref="Tick"/> drives their frame (paper
        /// avoidance, desk-book click, tag pop-in) with the owning app's flow, table pointer and camera. Without an owning
        /// <see cref="OrigamiApp"/> (stand-alone view in tests) they only show snapshots.
        /// </summary>
        public WorldProps WorldProps
        {
            get
            {
                Build();
                return _world;
            }
        }

        /// <summary>Use the imported models (set before the component wakes, e.g. on an inactive GameObject; tests use false for the fallback).</summary>
        internal bool LoadModels { get; set; } = true;

        /// <summary>Display slots showing a piece after the last <see cref="Refresh"/>.</summary>
        public int DisplayedPieceCount { get; private set; }

        /// <summary>Paper balls visible in the waste bin (min(failures, 10)).</summary>
        public int TrashBallCount { get; private set; }

        /// <summary>Opacity of the evening band behind the window: 1 with no sheet used today → 0 after all 5 (CONTENT §6.6).</summary>
        internal float DuskAlpha => _duskAlpha;

        /// <summary>Slot GameObject (tests): active when it shows a piece.</summary>
        internal GameObject Slot(int i) => i >= 0 && i < _slots.Length ? _slots[i] : null;

        internal Mesh SlotMesh(int i) => i >= 0 && i < _slotMeshes.Length ? _slotMeshes[i] : null;

        internal GameObject Ball(int i) => i >= 0 && i < _balls.Length ? _balls[i] : null;

        /// <summary>All night lights (<see cref="NightLights.Lights"/> order).</summary>
        internal IReadOnlyList<Light> Lights => _lights;

        /// <summary>The shadowed desk-lamp spot on the paper.</summary>
        internal Light DeskLamp { get; private set; }

        /// <summary>The (unshadowed, flickering) fireplace point light.</summary>
        internal Light FireLight { get; private set; }

        /// <summary>The runtime global post-processing volume.</summary>
        internal PostVolume Post { get; private set; }

        /// <summary>The room's reflection probe (rendered once).</summary>
        internal ReflectionProbe Probe => _probe;

        /// <summary>How many times the reflection probe was rendered (1 after the build, never again).</summary>
        internal int ReflectionRenderCount { get; private set; }

        /// <summary>Unlit HDR glow cards (lamp flame first, chimney, lantern, candle flame + halo, moon, then embers and the fire cards).</summary>
        internal IReadOnlyList<GameObject> GlowCards => _glowCards;

        /// <summary>The three fire flame cards (flicker with the fire light).</summary>
        internal int FireCardCount => _fireCards.Count;

        internal Transform FireCard(int i) => i >= 0 && i < _fireCards.Count ? _fireCards[i].card : null;

        /// <summary>Paper-template materials (front = coloured side, back = white side) of the display slots.</summary>
        internal Material PaperFrontMaterial => _paperFront;

        internal Material PaperBackMaterial => _paperBack;

        /// <summary>The soft contact-shadow card under the sheet (active only while a sheet is on the table).</summary>
        internal GameObject ContactShadow => _contact;

        /// <summary>
        /// Flicker held at the base values (review 028 F-2): <see cref="Tick"/> does not advance the clock and fire/candle lights and flame
        /// cards show their steady base — set by <see cref="ShotTour"/> for the whole tour so every capture has the same light,
        /// independent of the frame timing. Setting it applies at once.
        /// </summary>
        internal bool FlickerFrozen
        {
            get => _flickerFrozen;
            set
            {
                Build();
                _flickerFrozen = value;
                ApplyFlicker();
            }
        }

        /// <summary>Accumulated flicker time (seconds of <see cref="Tick"/>).</summary>
        internal float FlickerTime => _flickerTime;

        /// <summary>Every Resources model key this view loaded (tests: no removed legacy set).</summary>
        internal IReadOnlyList<string> LoadedModelKeys => _loadedKeys;

        /// <summary>Code-built books on the bookshelf (0 without the bookshelf model).</summary>
        internal int BookCount { get; private set; }

        /// <summary>The interaction target highlighted by the last <see cref="SetHighlight"/> (null = none).</summary>
        public string Highlighted { get; private set; }

        /// <summary>
        /// Highlights <paramref name="target"/> (an <c>InteractTargets</c> id; null or unknown = none; C-193): the target's renderers get
        /// <c>_Color</c> = base tint × <see cref="HighlightGain"/> by MaterialPropertyBlock (no shared material changes); the previous
        /// target gets its base tint back. <c>table</c> means the table and the chair. Called every frame — only a change touches renderers.
        /// </summary>
        public void SetHighlight(string target)
        {
            Highlighted = target != null && InteractTargets.IsValid(target) ? target : null;
            if (Highlighted == _tintedTarget) return;
            Build();
            ApplyHighlight(_tintedTarget, false);
            ApplyHighlight(Highlighted, true);
            _tintedTarget = Highlighted;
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

        /// <summary>Core <c>RoomLayout</c> ids (internal there).</summary>
        internal const string ChairId = "chair", TrashId = "trash", WindowId = "window", DoorId = "door";

        /// <summary>Model props that loaded (oil lamp, jug, watch, scissors, spectacles, lantern, crates).</summary>
        internal int PropCount => _props.Count;

        /// <summary>Furniture <paramref name="id"/> (a <c>RoomLayout.Furniture</c> id) is drawn with its model (false = code meshes).</summary>
        internal bool UsesModel(string id)
        {
            Build();
            return id != null && _usesModel.TryGetValue(id, out var m) && m;
        }

        /// <summary>World bounds of everything drawn for furniture <paramref name="id"/> (window: frame and mullions, no sky).</summary>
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

        /// <summary>The <c>_Color</c> of the first renderer of furniture <paramref name="id"/> from its property block (tests; clear if none).</summary>
        internal Color TintOf(string id)
        {
            Build();
            if (id == null || !_tinted.TryGetValue(id, out var list) || list.Count == 0 || list[0].renderer == null) return Color.clear;
            var mpb = new MaterialPropertyBlock();
            list[0].renderer.GetPropertyBlock(mpb);
            return mpb.GetColor(ColorProperty);
        }

        /// <summary>The base (not highlighted) tint of furniture <paramref name="id"/>'s first renderer (tests).</summary>
        internal Color BaseTintOf(string id)
        {
            Build();
            return id != null && _tinted.TryGetValue(id, out var list) && list.Count > 0 ? list[0].baseTint : Color.clear;
        }

        /// <summary>The desk tint read back from the first desk renderer's property block (tests); clear when there is no desk model.</summary>
        internal Color DeskTintApplied => UsesModel(InteractTargets.Table) ? TintOf(InteractTargets.Table) : Color.clear;

        /// <summary>Shows display, bin and window of <paramref name="snapshot"/> (null → empty room).</summary>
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
            SetDusk(1f - used / (float)RuleConstants.DailySheets);

            UpdateContactShadow(snapshot?.Sheet?.State);
            SetShutter(snapshot != null && snapshot.Day == RuleConstants.BossDay);

            BindWorld();
            _world.Show(snapshot);
        }

        /// <summary>
        /// Advances the flicker clock by <paramref name="dt"/> seconds (negative/NaN → 0) and applies it: fire and candle light
        /// intensities (<see cref="NightLights.Spec.IntensityAt"/>), fire flame card heights/widths and the candle flame. Pure
        /// function of the accumulated time with fixed seeds (no rule state, R-001). The owner calls it once per frame, after the
        /// table (C-193 step 7); it then runs the <see cref="WorldProps"/> frame with the same dt (ORIGAMI-029).
        /// </summary>
        public void Tick(float dt)
        {
            Build();
            float worldDt = float.IsNaN(dt) || dt < 0f ? 0f : dt;   // the props move even while the flicker is frozen (shots)
            if (float.IsNaN(dt) || dt < 0f || float.IsInfinity(dt) || _flickerFrozen) dt = 0f;
            _flickerTime += dt;
            if (_flickerTime > 3600f) _flickerTime -= 3600f;
            ApplyFlicker();
            TickWorld(worldDt);
            BindWorld();
            _boss.Tick(worldDt);   // lamp fades, falling scraps (C-399 "WorkshopView.Tick 안에서"; the lights apply next frame)
        }

        /// <summary>
        /// Connects the world props to the owning app once its flow and table exist (World does not know Gameplay, ARCHITECTURE §2:
        /// the view passes the flow and the table, C-195 <c>Bind</c>).
        /// </summary>
        private void BindWorld()
        {
            if (_worldBound && _bossBound) return;
            if (_app == null) _app = GetComponentInParent<OrigamiApp>();
            if (_app == null) return;
            if (!_bossBound)
            {
                _boss.Bind(_app.Flow, _night);
                _bossBound = true;
            }
            if (_worldBound) return;
            var table = _app.Table;
            if (table == null) return;
            _world.Bind(_app.Flow, table);
            _worldBound = true;
        }

        /// <summary>World-prop frame (C-195 step 7, after the table): the table's pointer of this frame and the rig camera.</summary>
        private void TickWorld(float dt)
        {
            BindWorld();
            if (_worldBound && _app != null)
            {
                var table = _app.Table;
                var rig = _app.CameraRig;
                _world.Refresh(table != null ? table.LastPointer : default, rig != null ? rig.Camera : null, dt);
            }
            else
            {
                _world.Refresh(default, null, dt);
            }
        }

        /// <summary>
        /// Flicker × boss lamp level (C-399): every light through <see cref="NightLights.Apply"/>; the fire flame cards × lamp 0's level
        /// and the candle flame × lamp 2's level (hidden at 0).
        /// </summary>
        private void ApplyFlicker()
        {
            bool frozen = _flickerFrozen;
            _night.Apply(_flickerTime, frozen);
            float fireLevel = _night.LampLevel(FireLamp), candleLevel = _night.LampLevel(CandleLamp);
            for (int i = 0; i < _fireCards.Count; i++)
            {
                var (card, scale, phase) = _fireCards[i];
                float s = frozen ? 0f : Flicker.Sample(NightLights.FireSeed + phase, _flickerTime, NightLights.FireMinHz, NightLights.FireMaxHz);
                card.localScale = new Vector3(scale.x * (1f + 0.06f * s), scale.y * (1f + NightLights.FireFlicker * s), 1f) * fireLevel;
                SetActive(card.gameObject, fireLevel > 0f);
            }
            if (_candleFlame != null)
            {
                float s = frozen ? 0f : Flicker.Sample(NightLights.CandleSeed, _flickerTime, NightLights.CandleMinHz, NightLights.CandleMaxHz);
                _candleFlame.localScale = new Vector3(_candleFlameScale.x, _candleFlameScale.y * (1f + 2f * NightLights.CandleFlicker * s), 1f) *
                                          candleLevel;
                SetActive(_candleFlame.gameObject, candleLevel > 0f);
            }
        }

        private static void SetActive(GameObject go, bool on)
        {
            if (go.activeSelf != on) go.SetActive(on);
        }

        /// <summary>Opens (day 13) or closes (days 1–12) the lattice shutter at once (no animation: it is already open in the morning).</summary>
        private void SetShutter(bool open)
        {
            _shutterOpen = open;
            if (_shutterWest == null) return;
            _shutterWest.localRotation = Quaternion.Euler(0f, open ? -ShutterOpenYaw : 0f, 0f);
            _shutterEast.localRotation = Quaternion.Euler(0f, open ? ShutterOpenYaw : 0f, 0f);
        }

        /// <summary>
        /// The window's lattice shutter (CONTENT §6.1 "창살 덧문"): two dark-wood leaves outside the wall (frame + 2 vertical and 3
        /// horizontal bars, the night sky shows through the lattice), hinged at the outer window edges. Closed = flat over the hole;
        /// open = swung 90° outwards into the sky well. Not part of the "window" furniture (bounds/highlight unchanged).
        /// </summary>
        private void BuildShutter()
        {
            float zHinge = (float)RoomLayout.MaxZ + WallThickness + ShutterDepth * 0.5f + 0.005f;
            float h = WindowHeight, cy = WindowBottom + h * 0.5f;
            _shutterWest = ShutterLeaf("ShutterWest", new Vector3(WindowMinX, cy, zHinge), 1f, h);
            _shutterEast = ShutterLeaf("ShutterEast", new Vector3(WindowMaxX, cy, zHinge), -1f, h);
            SetShutter(false);
        }

        /// <summary>One leaf: a pivot at the hinge; its lattice runs along <paramref name="dir"/> · x from the hinge.</summary>
        private Transform ShutterLeaf(string name, Vector3 hinge, float dir, float h)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = hinge;
            float w = ShutterLeafWidth, b = ShutterBar, d = ShutterDepth;
            float cx = dir * w * 0.5f;
            var bars = new List<(Vector3 size, Vector3 centre)>
            {
                (new Vector3(b, h, d), new Vector3(dir * b * 0.5f, 0f, 0f)),
                (new Vector3(b, h, d), new Vector3(dir * (w - b * 0.5f), 0f, 0f)),
                (new Vector3(w, b, d), new Vector3(cx, h * 0.5f - b * 0.5f, 0f)),
                (new Vector3(w, b, d), new Vector3(cx, -h * 0.5f + b * 0.5f, 0f)),
            };
            for (int i = 1; i <= 2; i++) bars.Add((new Vector3(b * 0.5f, h, d * 0.6f), new Vector3(dir * w * i / 3f, 0f, 0f)));
            for (int i = 1; i <= 3; i++) bars.Add((new Vector3(w, b * 0.5f, d * 0.6f), new Vector3(cx, -h * 0.5f + h * i / 4f, 0f)));
            for (int i = 0; i < bars.Count; i++)
                _kit.Box(name + "Bar" + i, bars[i].size, bars[i].centre, _darkWood, ArtKeys.DarkWoodTile, pivot);
            return pivot;
        }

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
            _kit = new RoomKit(transform);

            BuildLights();
            Post = PostVolume.Create(transform);
            _softRound = _kit.Track(SoftTexture("SoftRound", false));
            _flameTex = _kit.Track(FlameTexture());
            _softSquare = _kit.Track(SoftTexture("SoftSquare", true));
            BuildGlowCards();   // first, so GlowCards[0] is the desk-lamp flame

            BuildShell();
            BuildWindow();
            BuildShutter();
            BuildDoor();
            BuildFireplace();

            var wood = _kit.Lit(WoodColor);
            var dark = _kit.Lit(DarkWoodColor);
            foreach (var f in RoomLayout.Furniture)
            {
                if (f.Id == TrashId || f.Id == WindowId || f.Id == DoorId) continue;   // code-built above / below in both modes
                var parts = new List<GameObject>();
                Color tint = Color.white;
                bool model = LoadModels && BuildFurnitureModel(f, parts, out tint);
                if (!model)
                {
                    foreach (var p in parts) ModelFit.DestroySafe(p);
                    parts.Clear();
                    BuildFurnitureCode(f, wood, dark, parts);
                }
                _furniture[f.Id] = parts;
                _usesModel[f.Id] = model;
                RegisterTint(f.Id, parts, model ? tint : (Color?)null);
            }
            _usesModel[TrashId] = _usesModel[WindowId] = _usesModel[DoorId] = false;
            BuildBin();
            BuildTrashBalls();
            BuildRug();
            BuildChalkboard();
            BuildCandle();
            if (LoadModels) BuildProps();
            BuildContactShadow();

            // Information props (C-195, ORIGAMI-029): own child, own meshes/materials/textures.
            var world = new GameObject("WorldProps");
            world.transform.SetParent(transform, false);
            _world = world.AddComponent<WorldProps>();

            // Boss night presentation (C-399, T12): own child, own meshes/materials; bound to the app's flow in BindWorld.
            var boss = new GameObject("Boss");
            boss.transform.SetParent(transform, false);
            _boss = boss.AddComponent<BossView>();

            // Display slots on the counter (paper scale 0.1, like the table), with the hero paper materials.
            _paperFront = _kit.Track(Materials.PaperSheet(PaperFront));
            _paperBack = _kit.Track(Materials.PaperSheet(PaperBack));
            _paperMats = new[] { _paperFront, _paperBack, _kit.Unlit(Color.white) };
            for (int i = 0; i < _slots.Length; i++)
            {
                var go = new GameObject("Slot" + (i + 1));
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(SlotX[i], CounterTop, SlotZ);
                go.transform.localScale = Vector3.one * SlotScale;
                var mesh = _kit.Track(PaperMeshBuilder.NewMesh("Display" + (i + 1)));
                _slotMeshes[i] = mesh;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = _paperMats;
                go.SetActive(false);
                _slots[i] = go;
            }
            SetDusk(1f);
            ApplyFlicker();

            // Reflections (ARCHITECTURE §7): one real-time probe, rendered once now that the room and its lights exist.
            _probe = NightLights.CreateReflectionProbe(transform);
            _probe.RenderProbe();
            ReflectionRenderCount++;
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
                _lightSpecs.Add(spec);
                if (spec.Name == NightLights.DeskLampName) DeskLamp = l;
                if (spec.Name == NightLights.FireplaceName) FireLight = l;
            }
            _night = new NightLights(_lights);   // C-399: boss lamp levels over these 6 lights (none added or removed)
        }

        // ---------------------------------------------------------------- room shell

        private Material _brick, _plaster, _moulding, _darkWood, _iron, _brass;

        /// <summary>Plaster texture offset (u, v) per wall: breaks the identical 2 m blotch rows between walls (review 028 N-1).</summary>
        internal static readonly Vector2 PlasterOffsetNorth = new Vector2(0.61f, 0.17f), PlasterOffsetEast = new Vector2(0.37f, 0.53f),
            PlasterOffsetSouth = new Vector2(0.13f, 0.71f), PlasterOffsetWest = new Vector2(0.83f, 0.29f);

        /// <summary>
        /// Floor (dark planks), ceiling and beams (dark wood), and the four walls as world-UV boxes (CONTENT §6.2/6.5): brick band
        /// 0–1.0 m, plaster 1.0–2.5 m (<see cref="ArtKeys.OldPlasterTile"/> 2.0 m), dark moulding at 1.0 m — split around the window
        /// hole (north) and the fireplace surround (west). North/south walls run past the corners (outer corners filled, no leaks).
        /// </summary>
        private void BuildShell()
        {
            float minX = (float)RoomLayout.MinX, maxX = (float)RoomLayout.MaxX, minZ = (float)RoomLayout.MinZ, maxZ = (float)RoomLayout.MaxZ;
            float w = maxX - minX, d = maxZ - minZ, h = (float)RoomLayout.WallHeight, t = WallThickness;
            var floor = _kit.Surface(MaterialTemplate.Normal, FloorTint, ArtKeys.DarkPlanksAlbedo, ArtKeys.DarkPlanksNormal, WoodSmoothness);
            _brick = _kit.Surface(MaterialTemplate.Normal, BrickTint, ArtKeys.RedBrickAlbedo, ArtKeys.RedBrickNormal, StoneSmoothness);
            _plaster = Plaster(PlasterOffsetNorth);
            var plasterEast = Plaster(PlasterOffsetEast);
            var plasterSouth = Plaster(PlasterOffsetSouth);
            var plasterWest = Plaster(PlasterOffsetWest);
            _moulding = _kit.Surface(MaterialTemplate.Normal, MouldingTint, ArtKeys.DarkPlanksAlbedo, ArtKeys.DarkPlanksNormal, WoodSmoothness);
            _darkWood = _kit.Surface(MaterialTemplate.Normal, DarkWoodTint, ArtKeys.DarkWoodAlbedo, ArtKeys.DarkWoodNormal, WoodSmoothness);
            _iron = _kit.Surface(MaterialTemplate.Normal, IronTint, ArtKeys.WroughtIronAlbedo, ArtKeys.WroughtIronNormal, BrassSmoothness * 0.5f);
            _brass = _kit.Surface(MaterialTemplate.MetalGloss, Color.white, ArtKeys.BrassAlbedo, ArtKeys.BrassNormal, BrassSmoothness,
                ArtKeys.BrassMetalGloss);

            _kit.Box("Floor", new Vector3(w, t, d), new Vector3(0f, -t * 0.5f, 0f), floor, ArtKeys.DarkPlanksTile);
            _kit.Box("Ceiling", new Vector3(w + 2f * t, t, d + 2f * t), new Vector3(0f, h + t * 0.5f, 0f), _darkWood, ArtKeys.DarkWoodTile);
            for (int i = 0; i < BeamX.Length; i++)
                _kit.BoxAlongZ("Beam" + (i + 1), new Vector3(BeamWidth, BeamHeight, d), new Vector3(BeamX[i], BeamBottom + BeamHeight * 0.5f, 0f),
                    _darkWood, ArtKeys.DarkWoodTile);

            float nIn = maxZ, nOut = maxZ + t, sIn = minZ, sOut = minZ - t, wIn = minX, wOut = minX - t, eIn = maxX, eOut = maxX + t;
            float xa = minX - t, xb = maxX + t;

            // North: window hole x ∈ [WindowMinX, WindowMaxX], y ∈ [1.0, 2.0].
            float wTop = WindowBottom + WindowHeight;
            WallX("WallNorthBrick", xa, xb, 0f, BrickHeight, nIn, nOut, _brick, ArtKeys.RedBrickTile);
            WallX("WallNorthPlaster", xa, WindowMinX, BrickHeight, h, nIn, nOut, _plaster, ArtKeys.OldPlasterTile);
            WallX("WallNorthPlasterEast", WindowMaxX, xb, BrickHeight, h, nIn, nOut, _plaster, ArtKeys.OldPlasterTile);
            WallX("WallNorthPlasterOverWindow", WindowMinX, WindowMaxX, wTop, h, nIn, nOut, _plaster, ArtKeys.OldPlasterTile);
            MouldingX("MouldingNorth", minX, WindowMinX, nIn);
            MouldingX("MouldingNorthEast", WindowMaxX, maxX, nIn);

            // South: full height (the door is set in front of it, BuildDoor).
            WallX("WallSouthBrick", xa, xb, 0f, BrickHeight, sOut, sIn, _brick, ArtKeys.RedBrickTile);
            WallX("WallSouthPlaster", xa, xb, BrickHeight, h, sOut, sIn, plasterSouth, ArtKeys.OldPlasterTile);
            MouldingX("MouldingSouth", minX, maxX, sIn);

            // East: plain.
            WallZ("WallEastBrick", eIn, eOut, 0f, BrickHeight, minZ, maxZ, _brick, ArtKeys.RedBrickTile);
            WallZ("WallEastPlaster", eIn, eOut, BrickHeight, h, minZ, maxZ, plasterEast, ArtKeys.OldPlasterTile);
            MouldingZ("MouldingEast", eIn, minZ, maxZ);

            // West: around the fireplace surround z ∈ [FireZ ± SurroundWidth/2], y ∈ [0, SurroundHeight].
            float s0 = FireZ - SurroundWidth * 0.5f, s1 = FireZ + SurroundWidth * 0.5f;
            WallZ("WallWestBrick", wOut, wIn, 0f, BrickHeight, minZ, s0, _brick, ArtKeys.RedBrickTile);
            WallZ("WallWestBrickNorth", wOut, wIn, 0f, BrickHeight, s1, maxZ, _brick, ArtKeys.RedBrickTile);
            WallZ("WallWestPlaster", wOut, wIn, BrickHeight, h, minZ, s0, plasterWest, ArtKeys.OldPlasterTile);
            WallZ("WallWestPlasterNorth", wOut, wIn, BrickHeight, h, s1, maxZ, plasterWest, ArtKeys.OldPlasterTile);
            WallZ("WallWestPlasterOverFire", wOut, wIn, SurroundHeight, h, s0, s1, plasterWest, ArtKeys.OldPlasterTile);
            MouldingZ("MouldingWest", wIn, minZ, s0);
            MouldingZ("MouldingWestNorth", wIn, s1, maxZ);
        }

        private Material Plaster(Vector2 offset)
        {
            var m = _kit.Surface(MaterialTemplate.Normal, PlasterTint, ArtKeys.OldPlasterAlbedo, ArtKeys.OldPlasterNormal, StoneSmoothness);
            m.mainTextureOffset = offset;
            return m;
        }

        /// <summary>A wall box spanning x0..x1, y0..y1, z0..z1 (world-UV).</summary>
        private GameObject WallX(string name, float x0, float x1, float y0, float y1, float z0, float z1, Material mat, float tile) =>
            _kit.Box(name, new Vector3(x1 - x0, y1 - y0, Mathf.Abs(z1 - z0)), new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), mat, tile);

        private GameObject WallZ(string name, float x0, float x1, float y0, float y1, float z0, float z1, Material mat, float tile) =>
            _kit.Box(name, new Vector3(Mathf.Abs(x1 - x0), y1 - y0, z1 - z0), new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), mat, tile);

        /// <summary>A moulding strip proud of a north/south wall face at <paramref name="face"/> z, from x0 to x1.</summary>
        private void MouldingX(string name, float x0, float x1, float face) =>
            _kit.BoxAlongX(name, new Vector3(x1 - x0, MouldingHeight, 2f * MouldingDepth), new Vector3((x0 + x1) * 0.5f, BrickHeight, face),
                _moulding, ArtKeys.DarkPlanksTile);

        private void MouldingZ(string name, float face, float z0, float z1) =>
            _kit.BoxAlongZ(name, new Vector3(2f * MouldingDepth, MouldingHeight, z1 - z0), new Vector3(face, BrickHeight, (z0 + z1) * 0.5f),
                _moulding, ArtKeys.DarkPlanksTile);

        // ---------------------------------------------------------------- window and night sky

        /// <summary>
        /// The window: dark-wood frame lining the hole (proud 0.03 m), a cross of mullions, an inside sill board (0.12 m); behind it a
        /// dark well and the unlit night sky card <see cref="SkyDistance"/> outside with the evening band card in front of it and the
        /// moon's HDR card; a faint moonlight shaft and floor pool in the room (unlit, CONTENT §6.4). Parts are furniture "window".
        /// </summary>
        private void BuildWindow()
        {
            float zIn = (float)RoomLayout.MaxZ, t = WallThickness, f = WindowFrame, y0 = WindowBottom, y1 = WindowBottom + WindowHeight;
            float x0 = WindowMinX, x1 = WindowMaxX, cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
            float depth = t + 0.03f, zc = zIn + t - depth * 0.5f;
            var parts = new List<GameObject>
            {
                _kit.Box("WindowJambWest", new Vector3(f, WindowHeight, depth), new Vector3(x0 + f * 0.5f, cy, zc), _darkWood, ArtKeys.DarkWoodTile),
                _kit.Box("WindowJambEast", new Vector3(f, WindowHeight, depth), new Vector3(x1 - f * 0.5f, cy, zc), _darkWood, ArtKeys.DarkWoodTile),
                _kit.BoxAlongX("WindowHead", new Vector3(x1 - x0, f, depth), new Vector3(cx, y1 - f * 0.5f, zc), _darkWood, ArtKeys.DarkWoodTile),
                _kit.BoxAlongX("WindowSill", new Vector3(x1 - x0, f, depth), new Vector3(cx, y0 + f * 0.5f, zc), _darkWood, ArtKeys.DarkWoodTile),
                _kit.Box("WindowMullion", new Vector3(0.04f, WindowHeight - 2f * f, 0.04f), new Vector3(cx, cy, zIn + t * 0.5f), _darkWood, ArtKeys.DarkWoodTile),
                _kit.BoxAlongX("WindowTransom", new Vector3(x1 - x0 - 2f * f, 0.04f, 0.04f), new Vector3(cx, cy + 0.1f, zIn + t * 0.5f), _darkWood, ArtKeys.DarkWoodTile),
                _kit.BoxAlongX("WindowSillBoard", new Vector3(x1 - x0 + 0.16f, 0.05f, 0.12f), new Vector3(cx, y0 - 0.025f, zIn - 0.06f), _darkWood, ArtKeys.DarkWoodTile),
            };
            _furniture[WindowId] = parts;

            // Outside: a well of dark sky colour from the wall's back face to the sky card, then the sky, the evening band and the moon.
            float zBack = zIn + t, zSky = zBack + SkyDistance;
            var well = NightSky.Top;
            _kit.Card("SkyWellWest", new Vector2(SkyDistance, SkyHeight), new Vector3(cx - SkyWidth * 0.5f, cy, zBack + SkyDistance * 0.5f),
                Quaternion.Euler(0f, 90f, 0f), well, null);
            _kit.Card("SkyWellEast", new Vector2(SkyDistance, SkyHeight), new Vector3(cx + SkyWidth * 0.5f, cy, zBack + SkyDistance * 0.5f),
                Quaternion.Euler(0f, 90f, 0f), well, null);
            _kit.Card("SkyWellTop", new Vector2(SkyWidth, SkyDistance), new Vector3(cx, cy + SkyHeight * 0.5f, zBack + SkyDistance * 0.5f),
                Quaternion.Euler(90f, 0f, 0f), well, null);
            _kit.Card("SkyWellBottom", new Vector2(SkyWidth, SkyDistance), new Vector3(cx, cy - SkyHeight * 0.5f, zBack + SkyDistance * 0.5f),
                Quaternion.Euler(90f, 0f, 0f), well, null);
            var moonUv = new Vector2(0.5f + (MoonAt.x - cx) / SkyWidth, 0.5f + (MoonAt.y - cy) / SkyHeight);
            var sky = _kit.Track(NightSky.CreateSky(moonUv));
            _kit.Card("NightSky", new Vector2(SkyWidth, SkyHeight), new Vector3(cx, cy, zSky), Quaternion.Euler(0f, 180f, 0f), Color.white, sky);
            var dusk = _kit.Card("DuskBand", new Vector2(SkyWidth, SkyHeight), new Vector3(cx, cy, zSky - 0.005f), Quaternion.Euler(0f, 180f, 0f),
                Color.white, _kit.Track(NightSky.CreateDuskBand()));
            _duskMat = dusk.GetComponent<MeshRenderer>().sharedMaterial;

            // The moonlight shaft (CONTENT §6.4): moon elevation 35° from the north → the light travels (0, −sin35, −cos35).
            float el = 35f * Mathf.Deg2Rad;
            var dir = new Vector3(0f, -Mathf.Sin(el), -Mathf.Cos(el));
            float floorZ = zIn - cy / Mathf.Tan(el);
            float length = cy / Mathf.Sin(el);
            var mid = new Vector3(cx, cy * 0.5f, (zIn + floorZ) * 0.5f);
            var perp = Vector3.Cross(dir, Vector3.right).normalized;
            var shaftRot = Quaternion.LookRotation(Vector3.right, perp);
            var shaftColor = new Color(NightLights.MoonColor.r, NightLights.MoonColor.g, NightLights.MoonColor.b, MoonShaftAlpha);
            // Local x of the card must follow the shaft: LookRotation(+x, perp) gives local y = perp, so local x = ±dir.
            _kit.Card("MoonShaft", new Vector2(length, WindowHeight * Mathf.Cos(el)), mid, shaftRot, shaftColor, _softSquare);
            float pool0 = zIn - y1 / Mathf.Tan(el), pool1 = zIn - y0 / Mathf.Tan(el);
            var poolColor = new Color(NightLights.MoonColor.r, NightLights.MoonColor.g, NightLights.MoonColor.b, MoonPoolAlpha);
            _kit.Card("MoonPool", new Vector2(x1 - x0, pool1 - pool0), new Vector3(cx, 0.002f, (pool0 + pool1) * 0.5f),
                Quaternion.Euler(-90f, 0f, 0f), poolColor, _softSquare);
        }

        private void SetDusk(float alpha)
        {
            _duskAlpha = Mathf.Clamp01(alpha);
            if (_duskMat != null) _duskMat.color = new Color(1f, 1f, 1f, _duskAlpha);
        }

        // ---------------------------------------------------------------- door

        /// <summary>
        /// The door (CONTENT §6.1/6.5): a pine leaf 1.0 × 2.1 set in the south wall (the PineDoor map once across the leaf), a dark-wood
        /// frame proud 0.06 m, a brass knob and two iron hinge straps. It never opens. Parts are furniture "door".
        /// </summary>
        private void BuildDoor()
        {
            FurnitureSpec spec = null;
            foreach (var f in RoomLayout.Furniture)
                if (f.Id == DoorId) spec = f;
            float cx = spec != null ? (float)spec.Center.X : -3.0f, w = spec != null ? (float)spec.Width : 1.0f, h = spec != null ? (float)spec.Height : 2.1f;
            float z = (float)RoomLayout.MinZ;
            var pine = _kit.Surface(MaterialTemplate.Normal, DoorTint, ArtKeys.PineDoorAlbedo, ArtKeys.PineDoorNormal, WoodSmoothness);
            pine.mainTextureScale = new Vector2(1f, 1f / h);   // Box UVs are metres / 1.0 → u 0..1 across, v 0..1 up the leaf
            var parts = new List<GameObject>
            {
                _kit.Box("DoorLeaf", new Vector3(w, h, DoorLeafDepth), new Vector3(cx, h * 0.5f, z + DoorLeafDepth * 0.5f), pine, 1.0f),
                _kit.Box("DoorJambWest", new Vector3(DoorFrame, h + DoorFrame, DoorFrameDepth),
                    new Vector3(cx - w * 0.5f - DoorFrame * 0.5f, (h + DoorFrame) * 0.5f, z + DoorFrameDepth * 0.5f), _darkWood, ArtKeys.DarkWoodTile),
                _kit.Box("DoorJambEast", new Vector3(DoorFrame, h + DoorFrame, DoorFrameDepth),
                    new Vector3(cx + w * 0.5f + DoorFrame * 0.5f, (h + DoorFrame) * 0.5f, z + DoorFrameDepth * 0.5f), _darkWood, ArtKeys.DarkWoodTile),
                _kit.BoxAlongX("DoorHead", new Vector3(w + 2f * DoorFrame, DoorFrame, DoorFrameDepth),
                    new Vector3(cx, h + DoorFrame * 0.5f, z + DoorFrameDepth * 0.5f), _darkWood, ArtKeys.DarkWoodTile),
            };
            float face = z + DoorLeafDepth;
            var knobBrass = _kit.Surface(MaterialTemplate.MetalGloss, KnobTint, ArtKeys.BrassAlbedo, ArtKeys.BrassNormal, KnobSmoothness,
                ArtKeys.BrassMetalGloss);
            if (knobBrass.HasProperty(Materials.GlossMapScaleProperty)) knobBrass.SetFloat(Materials.GlossMapScaleProperty, KnobSmoothness);
            parts.Add(_kit.Cylinder("DoorKnob", 0.028f, 0.05f, new Vector3(cx + w * 0.5f - 0.1f, 1.0f, face), knobBrass, 0.3f,
                Quaternion.Euler(90f, 0f, 0f), null, 16));
            parts.Add(_kit.Box("DoorKnobPlate", new Vector3(0.05f, 0.14f, 0.006f), new Vector3(cx + w * 0.5f - 0.1f, 1.0f, face + 0.003f), knobBrass, 0.3f));
            for (int i = 0; i < 2; i++)
                parts.Add(_kit.BoxAlongX("DoorHinge" + (i + 1), new Vector3(0.32f, 0.045f, 0.006f),
                    new Vector3(cx - w * 0.5f + 0.17f, i == 0 ? 0.35f : h - 0.35f, face + 0.003f), _iron, ArtKeys.WroughtIronTile));
            _furniture[DoorId] = parts;
        }

        // ---------------------------------------------------------------- fireplace

        /// <summary>
        /// The fireplace (CONTENT §6.6) recessed into the west wall at z = <see cref="FireZ"/>: red-brick surround 1.4 × 1.2 proud
        /// 0.03 m with the 0.8 × 0.6 opening; a sooty firebox 0.4 m behind the wall face (closed back, sides and top — no leak); the
        /// stone hearth slab (also the firebox floor) and mantel shelf at 1.2 m, both ≤ 0.15 m into the room; iron fire dogs, three
        /// bark logs, the ember card and three flame cards (outer → centre colours, flickering in <see cref="Tick"/>).
        /// </summary>
        private void BuildFireplace()
        {
            float face = (float)RoomLayout.MinX, back = face - WallThickness;
            float z0 = FireZ - SurroundWidth * 0.5f, z1 = FireZ + SurroundWidth * 0.5f;
            float o0 = FireZ - OpeningWidth * 0.5f, o1 = FireZ + OpeningWidth * 0.5f, oTop = HearthTop + OpeningHeight;
            float sx0 = back, sx1 = face + SurroundProud, fb = face - FireboxDepth, side = 0.05f;
            var stone = _kit.Surface(MaterialTemplate.Normal, Color.white, ArtKeys.HearthStoneAlbedo, ArtKeys.HearthStoneNormal, StoneSmoothness);
            var soot = _kit.Surface(MaterialTemplate.Normal, FireboxTint, ArtKeys.FireboxBrickAlbedo, ArtKeys.FireboxBrickNormal, StoneSmoothness);
            var bark = _kit.Surface(MaterialTemplate.Normal, LogTint, ArtKeys.LogBarkAlbedo, ArtKeys.LogBarkNormal, WoodSmoothness);

            // Surround (red brick): two jambs and the lintel over the opening.
            WallZ("FireSurroundSouth", sx0, sx1, 0f, SurroundHeight, z0, o0, _brick, ArtKeys.RedBrickTile);
            WallZ("FireSurroundNorth", sx0, sx1, 0f, SurroundHeight, o1, z1, _brick, ArtKeys.RedBrickTile);
            WallZ("FireSurroundLintel", sx0, sx1, oTop, SurroundHeight, o0, o1, _brick, ArtKeys.RedBrickTile);

            // Firebox behind the wall face: back, sides, top (sooty brick), floor = the hearth slab.
            WallZ("FireboxBack", fb - side, fb, 0f, oTop + 0.09f, o0 - side, o1 + side, soot, ArtKeys.FireboxBrickTile);
            WallZ("FireboxSouth", fb - side, back, 0f, oTop + 0.09f, o0 - side, o0, soot, ArtKeys.FireboxBrickTile);
            WallZ("FireboxNorth", fb - side, back, 0f, oTop + 0.09f, o1, o1 + side, soot, ArtKeys.FireboxBrickTile);
            WallZ("FireboxTop", fb - side, back, oTop, oTop + 0.09f, o0 - side, o1 + side, soot, ArtKeys.FireboxBrickTile);
            // The opening sides inside the wall thickness (the surround jambs' inner faces are brick; these darken the reveal).
            WallZ("FireboxRevealSouth", back, sx1 - 0.001f, HearthTop, oTop, o0 - 0.002f, o0 + 0.001f, soot, ArtKeys.FireboxBrickTile);
            WallZ("FireboxRevealNorth", back, sx1 - 0.001f, HearthTop, oTop, o1 - 0.001f, o1 + 0.002f, soot, ArtKeys.FireboxBrickTile);

            // Hearth slab (into the room ≤ 0.15) and mantel shelf at 1.2.
            WallZ("Hearth", fb - side, face + HearthDepth, 0f, HearthTop, o0 - 0.2f, o1 + 0.2f, stone, ArtKeys.HearthStoneTile);
            WallZ("Mantel", back, face + HearthDepth, MantelHeight, MantelHeight + 0.06f, z0 - 0.1f, z1 + 0.1f, stone, ArtKeys.HearthStoneTile);

            // Fire dogs (iron) and three logs (bark, lying along z).
            float dogTop = HearthTop + 0.07f;
            for (int i = 0; i < 2; i++)
                _kit.Box("FireDog" + (i + 1), new Vector3(0.36f, 0.07f, 0.03f), new Vector3(face - 0.2f, HearthTop + 0.035f, FireZ + (i == 0 ? -0.22f : 0.22f)),
                    _iron, ArtKeys.WroughtIronTile);
            const float logR = 0.05f, logLen = 0.5f;
            var logs = new[] { new Vector3(face - 0.27f, dogTop + logR, 0f), new Vector3(face - 0.13f, dogTop + logR, 0f), new Vector3(face - 0.2f, dogTop + 2.6f * logR, 0f) };
            float[] yaws = { 0f, 4f, -12f };
            for (int i = 0; i < logs.Length; i++)
            {
                var rot = Quaternion.Euler(0f, yaws[i], 0f) * Quaternion.Euler(90f, 0f, 0f);   // cylinder axis (y) → +z, then a little yaw
                var start = new Vector3(logs[i].x, logs[i].y, FireZ) - rot * new Vector3(0f, logLen * 0.5f, 0f);
                _kit.Cylinder("Log" + (i + 1), logR, logLen, start, bark, ArtKeys.LogBarkTile, rot, null, 12);
            }

            // Embers (flat, on the hearth under the logs) and the three flame cards (face +x into the room, double-sided shader).
            var embers = _kit.Card("FireEmbers", new Vector2(0.42f, 0.62f), new Vector3(face - 0.2f, HearthTop + 0.004f, FireZ),
                Quaternion.Euler(-90f, 0f, 0f), EmberColor, _softRound);
            _glowCards.Add(embers);
            _night.AddLampCard(FireLamp, embers.transform);
            AddFireCard("FireOuter", new Vector2(0.26f, 0.46f), face - 0.24f, dogTop + 0.02f, FireOuter, 0);
            AddFireCard("FireMiddle", new Vector2(0.19f, 0.38f), face - 0.21f, dogTop + 0.03f, FireMiddle, 1);
            AddFireCard("FireCentre", new Vector2(0.10f, 0.26f), face - 0.18f, dogTop + 0.04f, FireCentre, 2);
        }

        /// <summary>A flame card whose bottom edge stays at <paramref name="bottom"/> while it scales (pivot at the bottom).</summary>
        private void AddFireCard(string name, Vector2 size, float x, float bottom, Color color, int phase)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(transform, false);
            pivot.transform.localPosition = new Vector3(x, bottom, FireZ);
            pivot.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            pivot.transform.localScale = new Vector3(size.x, size.y, 1f);
            _kit.Card(name + "Quad", Vector2.one, new Vector3(0f, 0.5f, 0f), Quaternion.identity, color, _flameTex, pivot.transform);
            _fireCards.Add((pivot.transform, pivot.transform.localScale, phase));
            _glowCards.Add(pivot);
        }

        // ---------------------------------------------------------------- code-built props: bin, rug, chalkboard, candle

        /// <summary>The waste bin (code, blackened iron; CONTENT §6.1 trash box 0.4 × 0.4 × 0.5): body + rim, furniture "trash".</summary>
        private void BuildBin()
        {
            var f = Find(TrashId);
            var at = f != null ? new Vector3((float)f.Center.X, 0f, (float)f.Center.Y) : new Vector3(3.6f, 0f, 0.6f);
            var parts = new List<GameObject>
            {
                _kit.Cylinder("TrashCan", BinRadius, BinHeight - 0.02f, at, _iron, ArtKeys.WroughtIronTile),
                _kit.Cylinder("TrashRim", BinRadius + 0.01f, 0.02f, at + Vector3.up * (BinHeight - 0.02f), _iron, ArtKeys.WroughtIronTile),
            };
            _furniture[TrashId] = parts;
        }

        /// <summary>Paper balls in the bin: the first row sits just under the rim (their tops show), the rest heaped above.</summary>
        private void BuildTrashBalls()
        {
            var f = Find(TrashId);
            float cx = f != null ? (float)f.Center.X : 3.6f, cz = f != null ? (float)f.Center.Y : 0.6f;
            float baseY = BinHeight - BallRadius * 0.6f;
            var ballMesh = _kit.Track(MeshFactory.Sphere(BallRadius, 10));
            var ballMat = _kit.Track(Materials.FromTemplate(MaterialTemplate.Plain, BallColor));   // spheres have no UVs/tangents: no maps
            for (int i = 0; i < _balls.Length; i++)
            {
                float a = i * 2.4f;
                float rr = (i % 3) * 0.05f;
                var pos = new Vector3(cx + Mathf.Cos(a) * rr, baseY + (i / 3) * 0.07f, cz + Mathf.Sin(a) * rr);
                _balls[i] = _kit.Part("Ball" + i, ballMesh, ballMat, pos, Quaternion.identity);
                _balls[i].SetActive(false);
            }
        }

        /// <summary>The woven rug (CONTENT §6.5): weave box on a slightly larger dark-wood border, flat on the floor (walkable).</summary>
        private void BuildRug()
        {
            var weave = _kit.Surface(MaterialTemplate.Normal, RugTint, ArtKeys.RugWeaveAlbedo, ArtKeys.RugWeaveNormal, FabricSmoothness);
            _kit.Box("RugBorder", new Vector3(RugSize.x, RugTop - 0.004f, RugSize.y), new Vector3(0f, (RugTop - 0.004f) * 0.5f, 0f), _darkWood, ArtKeys.DarkWoodTile);
            _kit.Box("Rug", new Vector3(RugSize.x - 2f * RugBorder, RugTop, RugSize.y - 2f * RugBorder), new Vector3(0f, RugTop * 0.5f, 0f), weave,
                ArtKeys.RugWeaveTile);
        }

        /// <summary>
        /// The chalkboard (CONTENT §6.7, ORIGAMI-029 draws on it): slate board <see cref="ChalkboardSize"/> (map once), dark-wood frame,
        /// brass corners, on the south wall over the counter.
        /// </summary>
        private void BuildChalkboard()
        {
            var c = ChalkboardCentre;
            float wallZ = (float)RoomLayout.MinZ;
            var slate = _kit.Surface(MaterialTemplate.Normal, ChalkboardTint, ArtKeys.ChalkboardAlbedo, ArtKeys.ChalkboardNormal, 0.1f);
            slate.mainTextureScale = new Vector2(1f / ChalkboardSize.x, 1f / ChalkboardSize.y);
            float boardDepth = ChalkboardFaceZ - wallZ;
            _kit.Box("Chalkboard", new Vector3(ChalkboardSize.x, ChalkboardSize.y, boardDepth), new Vector3(c.x, c.y, wallZ + boardDepth * 0.5f), slate, 1.0f);
            const float fw = 0.04f, fd = 0.035f;
            float fz = wallZ + fd * 0.5f, hw = ChalkboardSize.x * 0.5f, hh = ChalkboardSize.y * 0.5f;
            _kit.BoxAlongX("ChalkboardFrameTop", new Vector3(ChalkboardSize.x + 2f * fw, fw, fd), new Vector3(c.x, c.y + hh + fw * 0.5f, fz), _darkWood, ArtKeys.DarkWoodTile);
            _kit.BoxAlongX("ChalkboardFrameBottom", new Vector3(ChalkboardSize.x + 2f * fw, fw, fd), new Vector3(c.x, c.y - hh - fw * 0.5f, fz), _darkWood, ArtKeys.DarkWoodTile);
            _kit.Box("ChalkboardFrameWest", new Vector3(fw, ChalkboardSize.y, fd), new Vector3(c.x - hw - fw * 0.5f, c.y, fz), _darkWood, ArtKeys.DarkWoodTile);
            _kit.Box("ChalkboardFrameEast", new Vector3(fw, ChalkboardSize.y, fd), new Vector3(c.x + hw + fw * 0.5f, c.y, fz), _darkWood, ArtKeys.DarkWoodTile);
            for (int i = 0; i < 4; i++)
            {
                float x = c.x + (i % 2 == 0 ? -1f : 1f) * (hw + fw * 0.5f), y = c.y + (i < 2 ? -1f : 1f) * (hh + fw * 0.5f);
                _kit.Box("ChalkboardCorner" + (i + 1), new Vector3(0.05f, 0.05f, 0.006f), new Vector3(x, y, wallZ + fd + 0.003f), _brass, 0.3f);
            }
        }

        /// <summary>
        /// The bedside candle (ASSETS.md "code-built roles"): dark-wood wall shelf 0.25 × 0.12, brass dish + socket (BrassJug maps,
        /// MetalGloss template), wax candle #E9E2D0, black wick; the flame and halo cards are added in <see cref="BuildGlowCards"/>.
        /// </summary>
        private void BuildCandle()
        {
            var a = CandleAt;
            float wallX = (float)RoomLayout.MinX;
            _kit.Box("CandleShelf", new Vector3(0.12f, 0.03f, 0.25f), new Vector3(wallX + 0.06f, a.y - 0.015f, a.z), _darkWood, ArtKeys.DarkWoodTile);
            _kit.Box("CandleShelfBracket", new Vector3(0.02f, 0.10f, 0.03f), new Vector3(wallX + 0.01f, a.y - 0.08f, a.z), _darkWood, ArtKeys.DarkWoodTile);
            _kit.Cylinder("CandleDish", 0.045f, 0.012f, a, _brass, 0.3f);
            _kit.Cylinder("CandleSocket", 0.015f, 0.03f, a + Vector3.up * 0.012f, _brass, 0.3f);
            var wax = _kit.Track(Materials.FromTemplate(MaterialTemplate.Plain, WaxColor));
            if (wax.HasProperty(Materials.GlossinessProperty)) wax.SetFloat(Materials.GlossinessProperty, 0.3f);
            _kit.Cylinder("Candle", 0.011f, 0.09f, a + Vector3.up * 0.042f, wax, 0.3f);
            _kit.Cylinder("CandleWick", 0.0015f, 0.012f, a + Vector3.up * 0.132f, _kit.Lit(new Color(0.05f, 0.04f, 0.03f)), 0.3f, null, null, 6);
        }

        /// <summary>World position of the candle flame (top of the wick).</summary>
        internal static Vector3 CandleFlameAt => CandleAt + Vector3.up * 0.15f;

        // ---------------------------------------------------------------- glow cards and contact shadow

        /// <summary>Unlit HDR cards (ARCHITECTURE §7): lamp flame and chimney halo, the counter lantern, the candle flame + halo, the moon.</summary>
        private void BuildGlowCards()
        {
            GlowCard("LampFlame", FlameAt, FlameSize, FlameColor);
            GlowCard("LampChimneyGlow", ChimneyGlowAt, ChimneyGlowSize, ChimneyGlowColor);
            _night.AddLampCard(LanternLamp, GlowCard("LanternGlow", NightLights.LanternPosition, LanternGlowSize, LanternGlowColor).transform);
            var flame = GlowCard("CandleFlame", CandleFlameAt, CandleFlameSize, FlameColor);
            _candleFlame = flame.transform;
            _candleFlameScale = flame.transform.localScale;
            _night.AddLampCard(CandleLamp, GlowCard("CandleGlow", CandleFlameAt, CandleGlowSize, CandleGlowColor).transform);
            var moon = _kit.Card("MoonGlow", new Vector2(MoonCardSize, MoonCardSize), MoonAt, Quaternion.Euler(0f, 180f, 0f), MoonCardColor, _softRound);
            _glowCards.Add(moon);
        }

        /// <summary>Two crossed quads (visible from every horizontal direction; the unlit shader draws both sides) with a soft round texture.</summary>
        private GameObject GlowCard(string name, Vector3 at, Vector2 size, Color color)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = at;
            for (int i = 0; i < 2; i++)
                _kit.Card(name + (i == 0 ? "Z" : "X"), size, Vector3.zero, Quaternion.Euler(0f, i * 90f, 0f), color, _softRound, root.transform);
            _glowCards.Add(root);
            return root;
        }

        /// <summary>A unit quad lying on the desk (scaled by <see cref="UpdateContactShadow"/>): black, soft-edged, alpha ≤ <see cref="ContactAlpha"/>.</summary>
        private void BuildContactShadow()
        {
            _contact = _kit.Card("PaperContactShadow", Vector2.one, Vector3.zero, Quaternion.Euler(-90f, 0f, 0f),   // the quad's +z normal → +y
                new Color(0f, 0f, 0f, ContactAlpha), _softSquare);
            _contact.SetActive(false);
        }

        /// <summary>
        /// Flame card texture (review 028 N-3): white, alpha a teardrop — rounded base at the bottom, narrowing to a point at the top,
        /// soft edges. Generated, no asset. <paramref name="keepReadable"/> keeps the CPU copy (tests read pixels); the game
        /// uploads it GPU-only (default).
        /// </summary>
        internal static Texture2D FlameTexture(bool keepReadable = false)
        {
            const int w = 32, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
            {
                name = "Flame", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                    // Half width: grows over the rounded base (v 0–0.25), then tapers to 0 at the tip (v = 1).
                    float half = 0.48f * Mathf.Sqrt(Mathf.Clamp01(v / 0.25f)) * Mathf.Pow(Mathf.Clamp01((1f - v) / 0.75f), 0.8f);
                    float d = Mathf.Abs(u - 0.5f);
                    float a = half > 1e-4f ? Mathf.Clamp01(1f - d / half) : 0f;
                    a = Mathf.SmoothStep(0f, 1f, a) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v / 0.08f));
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, !keepReadable);
            return tex;
        }

        /// <summary>
        /// White texture whose alpha falls off smoothly to 0 at the border: round (glow cards) or square with the outer 25 % of each
        /// side fading (contact shadow, moonlight). Generated, no asset.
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

        private static FurnitureSpec Find(string id)
        {
            foreach (var f in RoomLayout.Furniture)
                if (f.Id == id) return f;
            return null;
        }

        /// <summary>Loads <paramref name="key"/> through <see cref="ModelFit.Spawn"/> and records the key (tests: no legacy key).</summary>
        private GameObject Spawn(string key, string name, FitSpec fit, Vector3 at, float yaw)
        {
            _loadedKeys.Add(key);
            return ModelFit.Spawn(key, transform, name, fit, at, yaw);
        }

        /// <summary>Fits the models for <paramref name="f"/> into <paramref name="parts"/>; false if any is missing. <paramref name="tint"/> = base <c>_Color</c>.</summary>
        private bool BuildFurnitureModel(FurnitureSpec f, List<GameObject> parts, out Color tint)
        {
            float cx = (float)f.Center.X, cz = (float)f.Center.Y;
            float w = (float)f.Width, d = (float)f.Depth, h = (float)f.Height;
            var at = new Vector3(cx, 0f, cz);
            tint = Color.white;
            switch (f.Id)
            {
                case "table":
                    // The CC0 desk fills the Core box per axis (ASSETS.md: scale (1.235, 0.938, 1.275), top = 0.75), tinted by DeskTint.
                    tint = DeskTint;
                    return Add(parts, Spawn(ArtKeys.Desk, "Table", FitSpec.Box(new Vector3(w, h, d)), at, 0f));
                case "chair":
                    // The stool (no backrest, never blocks the seated view): uniform Height(0.46), inside the 0.5 × 0.5 Core box.
                    return Add(parts, Spawn(ArtKeys.Stool, "Chair", FitSpec.Height(ChairHeight), at, 0f));
                case "bookshelf":
                {
                    // Box(1.6, 2.0, 0.4) → scale (1.164, 0.969, 0.688); open front and back, filled with code-built books.
                    tint = BookshelfTint;
                    if (!Add(parts, Spawn(ArtKeys.Bookshelf, "Bookshelf", FitSpec.Box(new Vector3(w, h, d)), at, 0f))) return false;
                    BuildBooks(parts[0]);
                    return true;
                }
                case "counter":
                    // Chest of drawers, Box(2.0, 1.0, 0.6) → top = CounterTop (display slots), drawer fronts +z toward the room.
                    return Add(parts, Spawn(ArtKeys.Counter, "Counter", FitSpec.Box(new Vector3(w, h, d)), at, 0f));
                case "bed":
                    // Day bed, Scale(1), yaw 90° (backrest → west wall), bottom centre (−3.07, 0, 2.0): inside the Core box.
                    tint = BedTint;
                    return Add(parts, Spawn(ArtKeys.Bed, "Bed", FitSpec.Scale(1f), BedAt, BedYaw));
                default:
                    return false;
            }
        }

        private static bool Add(List<GameObject> parts, GameObject go)
        {
            if (go == null) return false;
            parts.Add(go);
            return true;
        }

        /// <summary>Records the renderers of furniture <paramref name="id"/> with their base tint and applies it (null = the material colour, no block).</summary>
        private void RegisterTint(string id, List<GameObject> parts, Color? tint)
        {
            var list = new List<(Renderer, Color)>();
            foreach (var p in parts)
                foreach (var r in p.GetComponentsInChildren<Renderer>(true))
                {
                    var baseTint = tint ?? (r.sharedMaterial != null ? r.sharedMaterial.color : Color.white);
                    list.Add((r, baseTint));
                    if (tint.HasValue) SetColor(r, baseTint);
                }
            _tinted[id] = list;
        }

        private void ApplyHighlight(string target, bool on)
        {
            if (target == null) return;
            foreach (var id in target == InteractTargets.Table ? new[] { InteractTargets.Table, ChairId } : new[] { target })
            {
                if (!_tinted.TryGetValue(id, out var list)) continue;
                foreach (var (r, baseTint) in list)
                    if (r != null) SetColor(r, on ? Highlight(baseTint) : baseTint);
            }
        }

        /// <summary>Base tint × <see cref="HighlightGain"/> (alpha kept).</summary>
        internal static Color Highlight(Color baseTint) =>
            new Color(baseTint.r * HighlightGain.r, baseTint.g * HighlightGain.g, baseTint.b * HighlightGain.b, baseTint.a);

        private void SetColor(Renderer r, Color c)
        {
            _mpb.Clear();
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor(ColorProperty, c);
            r.SetPropertyBlock(_mpb);
            _mpb.Clear();
        }

        /// <summary>
        /// Books on the bookshelf (ASSETS.md: code-built boxes with the BookCloth maps): rows on the six shelves inside the side
        /// boards, spines toward the room, a fixed pseudo-random pattern of widths, heights and gaps (seed 28), red and green cloth with
        /// two darker variants; all books of one material are one combined mesh (4 draw calls).
        /// </summary>
        private void BuildBooks(GameObject shelf)
        {
            if (!ModelFit.TryWorldBounds(shelf, out var b)) return;
            var origin = transform.position;
            float sy = b.size.y / ShelfTops[ShelfTops.Length - 1];
            float x0 = b.min.x - origin.x + ShelfSide, x1 = b.max.x - origin.x - ShelfSide, front = b.min.z - origin.z;
            var red = _kit.Surface(MaterialTemplate.Normal, Color.white, ArtKeys.BookClothRedAlbedo, ArtKeys.BookClothNormal, FabricSmoothness);
            var green = _kit.Surface(MaterialTemplate.Normal, Color.white, ArtKeys.BookClothGreenAlbedo, ArtKeys.BookClothNormal, FabricSmoothness);
            var redDark = _kit.Surface(MaterialTemplate.Normal, new Color(0.82f, 0.78f, 0.78f), ArtKeys.BookClothRedAlbedo, ArtKeys.BookClothNormal, FabricSmoothness);
            var greenDark = _kit.Surface(MaterialTemplate.Normal, new Color(0.8f, 0.82f, 0.78f), ArtKeys.BookClothGreenAlbedo, ArtKeys.BookClothNormal, FabricSmoothness);
            var mats = new[] { red, green, redDark, greenDark };
            var boxes = new List<(Vector3, Vector3, float)>[4];
            for (int i = 0; i < 4; i++) boxes[i] = new List<(Vector3, Vector3, float)>();

            uint s = 28u;
            int count = 0;
            for (int shelfIndex = 0; shelfIndex < ShelfTops.Length - 1; shelfIndex++)
            {
                float top = ShelfTops[shelfIndex] * sy + b.min.y - origin.y;
                float clear = (ShelfTops[shelfIndex + 1] - ShelfTops[shelfIndex]) * sy - ShelfBoard;
                float fill = shelfIndex == ShelfTops.Length - 2 ? 0.45f : 0.85f;   // the top shelf half empty (the crate is above)
                float x = x0 + 0.02f;
                bool infoShelf = shelfIndex == ShelfView.ShelfIndex;   // v3: the six information spines stand here (C-395)
                while (x < x1 - 0.03f)
                {
                    if (infoShelf && x + 0.05f > ShelfView.RowMinX && x < ShelfView.RowMaxX)
                    {
                        x = ShelfView.RowMaxX + 0.005f;
                        continue;
                    }
                    if (Flicker.Next(ref s) > fill)
                    {
                        x += 0.06f + 0.18f * Flicker.Next(ref s);   // a gap
                        continue;
                    }
                    int mat = (int)(Flicker.Next(ref s) * 4f) % 4;
                    int run = 2 + (int)(Flicker.Next(ref s) * 5f);
                    float groupH = clear * (0.62f + 0.28f * Flicker.Next(ref s));
                    for (int k = 0; k < run && x < x1 - 0.03f; k++)
                    {
                        float thick = 0.022f + 0.025f * Flicker.Next(ref s);
                        if (x + thick > x1) break;
                        if (infoShelf && x + thick > ShelfView.RowMinX && x < ShelfView.RowMaxX) break;
                        float hgt = Mathf.Min(groupH * (0.92f + 0.12f * Flicker.Next(ref s)), clear - 0.01f);
                        float depth = 0.15f + 0.05f * Flicker.Next(ref s);
                        var size = new Vector3(thick, hgt, depth);
                        var centre = new Vector3(x + thick * 0.5f, top + hgt * 0.5f, front + 0.035f + depth * 0.5f);
                        boxes[mat].Add((size, centre, 0f));
                        x += thick + 0.002f;
                        count++;
                    }
                }
            }
            for (int i = 0; i < 4; i++)
                if (boxes[i].Count > 0) _kit.CombinedBoxes("Books" + (i + 1), boxes[i], mats[i], ArtKeys.BookClothTile);
            BookCount = count;
        }

        // ---------------------------------------------------------------- props (decoration, not in Core)

        private void BuildProps()
        {
            BuildDeskProps();
            var lantern = Prop(ArtKeys.Lantern, "Lantern", FitSpec.Scale(1f), LanternAt, 0f, false);
            if (lantern != null)
                _kit.Cylinder("LanternRod", 0.006f, (float)RoomLayout.WallHeight - LanternHandleTop,
                    new Vector3(LanternAt.x, LanternHandleTop, LanternAt.z), _iron, ArtKeys.WroughtIronTile, null, null, 8);
            Prop(ArtKeys.Crate, "CrateCorner", FitSpec.Scale(1f), CrateCornerAt, 90f, true);
            Prop(ArtKeys.Crate, "CrateShelf", FitSpec.Scale(0.8f), CrateShelfAt, 0f, true);
        }

        /// <summary>
        /// Desk props (ASSETS.md): oil lamp at the back-left corner (chimney top 1.20 under the desk-lamp spot, casts no shadow so the
        /// spot inside it is not blocked — review ORIGAMI-024 N-3), brass jug next to it, and at the back edge (z ≥ 1.9) the pocket
        /// watch, the scissors and the spectacles. <c>PropsSmall/Pencils</c> and <c>PropsSmall/Notepads</c> stay unplaced (review
        /// ORIGAMI-025 F-1).
        /// </summary>
        private void BuildDeskProps()
        {
            Prop(ArtKeys.OilLamp, "OilLamp", FitSpec.Height(OilLampHeight), OilLampAt, 0f, false);
            Prop(ArtKeys.BrassJug, "BrassJug", FitSpec.Scale(1f), BrassJugAt, 180f, true);
            Prop(ArtKeys.PocketWatch, "PocketWatch", FitSpec.Scale(1f), PocketWatchAt, 180f, true);
            Prop(ArtKeys.Scissors, "Scissors", FitSpec.Scale(1f), ScissorsAt, 90f, true);
            Prop(ArtKeys.Spectacles, "Spectacles", FitSpec.Scale(1f), SpectaclesAt, 180f, true);
        }

        /// <summary>A prop by name (tests), null when it did not load.</summary>
        internal GameObject FindProp(string name)
        {
            Build();
            foreach (var p in _props)
                if (p != null && p.name == name) return p;
            return null;
        }

        private GameObject Prop(string key, string name, FitSpec fit, Vector3 at, float yaw, bool shadows)
        {
            var go = Spawn(key, name, fit, at, yaw);
            if (go == null) return null;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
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
                            var mat = _kit.Lit(BookColors[(row + i) % BookColors.Length]);
                            float bx = cx - w * 0.5f + 0.25f + i * 0.36f;
                            parts.Add(BoxPart("Book" + row + i, new Vector3(0.24f, 0.32f, 0.06f), new Vector3(bx, 0.35f + row * 0.6f, cz - d * 0.5f - 0.03f), mat));
                        }
                    break;
                case "counter":
                    parts.Add(BoxPart("Counter", new Vector3(w, h, d), new Vector3(cx, h * 0.5f, cz), wood));
                    break;
                case "bed":
                    parts.Add(BoxPart("BedBase", new Vector3(w, h * 0.6f, d), new Vector3(cx, h * 0.3f, cz), dark));
                    parts.Add(BoxPart("Blanket", new Vector3(w * 0.96f, h * 0.4f, d * 0.7f), new Vector3(cx, h * 0.8f, cz - d * 0.15f), _kit.Lit(BedColor)));
                    parts.Add(BoxPart("Pillow", new Vector3(w * 0.7f, h * 0.3f, d * 0.18f), new Vector3(cx, h * 0.75f, cz + d * 0.38f), _kit.Lit(PillowColor)));
                    break;
            }
        }

        private GameObject BoxPart(string name, Vector3 size, Vector3 center, Material mat) =>
            _kit.Part(name, _kit.Track(MeshFactory.Box(size)), mat, center, Quaternion.identity);

        private void OnDestroy()
        {
            _kit?.Dispose();
        }
    }
}
