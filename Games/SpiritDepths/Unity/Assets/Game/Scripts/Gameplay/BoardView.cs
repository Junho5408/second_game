using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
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
    /// The board (ARCHITECTURE §9): one cell = one world unit, sprites 16 px (PPU 16), point filtered. Cell (x, y) spans world
    /// x ∈ [x, x+1], y ∈ [−y−1, −y] (map rows go down). Terrain is one Texture2D per floor painted cell by cell with the vision /
    /// memory shade; only changed cells are repainted. Creatures and items are SpriteRenderers sorted by <see cref="BoardLayers"/>
    /// (PRESENTATION §1.4: terrain &lt; items &lt; creatures — bosses at the front of the creature band, drawn behind — &lt; effects
    /// &lt; cursor). Missing art → placeholders (element-coloured square + letter; tiles in flat colours), never an exception.
    /// <para>058 (WP1): every creature has its own idle clock (P-06: phase frac(id × 0.6180340) × cycle, the default idle
    /// [0, 0, 0, 1] at 2 fps = 2.0 s), faces left or right (P-05: flipX, bosses never flip; party starts facing right, a wild with an
    /// even id right and an odd id left; reset on a new floor; the end-of-step sync keeps it), hops 1 ap (only without a run picture — 062) during 0.25 ≤ t &lt; 0.75 of
    /// a move (P-02) and can play the P-04 bump gesture. <see cref="SpriteCenter"/> is the drawn position without the hop/bump
    /// offsets (camera target, P-07 AC-05).</para>
    /// <para><see cref="SyncFromWorld"/> makes the picture exactly match the World (positions, visibility, memory); the playback
    /// API (<see cref="BeginMove"/>, <see cref="SetMoveProgress"/>, <see cref="Lunge"/>, <see cref="ShowNumber"/>) only animates
    /// creatures already on screen, so playback never reveals what the party cannot see. Plain class: GameApp calls
    /// <see cref="Tick"/>; <see cref="Destroy"/> releases the terrain texture (sprites belong to the SpriteBank).</para>
    /// </summary>
    public sealed partial class BoardView
    {
        public const int CellPixels = 16;
        /// <summary>P-06 default idle: frame order [0, 0, 0, 1] at 2 steps per second (one cycle 2.0 s).</summary>
        public const float IdleFps = 2f;

        /// <summary>P-06 phase constant (golden ratio fraction).</summary>
        public const float IdlePhaseFactor = 0.6180340f;

        /// <summary>P-02 hop height (1 ap) and P-04 bump distance (2 ap; 1 ap per axis diagonally), world units.</summary>
        public const float HopHeight = 1f / CellPixels, BumpDistance = 2f / CellPixels;

        /// <summary>P-04: out 0–0.04 s (OutQuad), back 0.04–0.08 s (InQuad).</summary>
        public const float BumpHalfSeconds = 0.04f;

        private static readonly int[] DefaultIdle = { 0, 0, 0, 1 };

        /// <summary>Remembered cells are drawn at this brightness (percent).</summary>
        public const int RememberedPercent = 45;

        private static readonly Color32 PartyOutline = new Color32(0xF4, 0xF1, 0xE8, 0xFF);
        private static readonly Color DimItem = new Color(0.55f, 0.55f, 0.6f, 1f);

        private readonly SpriteBank _sprites;
        private readonly Transform _root;
        private readonly SpriteRenderer _terrain;
        private readonly Dictionary<int, Actor> _actors = new Dictionary<int, Actor>();
        private readonly List<Actor> _actorPool = new List<Actor>();
        private readonly List<SpriteRenderer> _items = new List<SpriteRenderer>();
        private readonly Dictionary<string, uint[]> _tilePixels = new Dictionary<string, uint[]>(StringComparer.Ordinal);
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly Color32[] _block = new Color32[CellPixels * CellPixels];
        private Texture2D _tex;
        private Sprite _terrainSprite;
        private FloorState _floor;
        private int _w, _h;
        private int[] _cellSig = new int[0];
        private bool _resetFacing;
        private byte[] _variants = new byte[0];
        private int _itemsShown;

        /// <param name="random">Presentation randomness (particles, shake, dodge side); null → a private FxRandom(1).</param>
        public BoardView(Transform parent, SpriteBank sprites, FxRandom random = null)
        {
            _sprites = sprites ?? new SpriteBank(null);
            var root = new GameObject("Board");
            _root = root.transform;
            if (parent != null) _root.SetParent(parent, false);
            var terrain = new GameObject("Terrain");
            terrain.transform.SetParent(_root, false);
            _terrain = terrain.AddComponent<SpriteRenderer>();
            _terrain.sortingOrder = BoardLayers.Terrain;
            FxRandom = random ?? new FxRandom(1UL);
            Text = new FloatingTextLayer(_root, _sprites);
            Particles = new ParticlePool(_root, _sprites, FxRandom);
            Shake = new ShakeState();
        }

        /// <summary>The world of the last <see cref="SyncFromWorld"/> (null = nothing drawn).</summary>
        public World World { get; private set; }

        /// <summary>Used by <see cref="ScreenToCell"/>; set by GameApp.</summary>
        public Camera ViewCamera { get; set; }

        public Transform Root => _root;

        /// <summary>The terrain texture of the current floor (null before the first floor).</summary>
        public Texture2D TerrainTexture => _tex;

        /// <summary>Number of terrain cells painted since construction (tests: only changed cells are repainted).</summary>
        public int CellsPainted { get; private set; }

        public int ShownCreatureCount => _actors.Count;

        public int ShownItemCount => _itemsShown;

        /// <summary>Live floating texts (P-13 model, <see cref="Text"/>).</summary>
        public int FloatingNumberCount => Text.Count;

        /// <summary>Tests: the cell of the last floating text shown (P-05 / R-6), none yet → null.</summary>
        public Pos? LastNumberCell { get; private set; }

        /// <summary>Tests: floating texts shown so far (P-03 AC-02: the frame a number appears).</summary>
        public int NumbersShown { get; private set; }

        /// <summary>World position of a cell's centre.</summary>
        public static Vector3 CellCenter(Pos p) => new Vector3(p.X + 0.5f, -p.Y - 0.5f, 0f);

        /// <summary>The cell under a screen position (pixels, bottom-left origin) using <see cref="ViewCamera"/>; no camera →
        /// (−1, −1). May be outside the map — check bounds.</summary>
        public Vector2Int ScreenToCell(Vector3 screenPos)
        {
            if (ViewCamera == null) return new Vector2Int(-1, -1);
            Vector3 w = ViewCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -ViewCamera.transform.position.z));
            return new Vector2Int(Mathf.FloorToInt(w.x), Mathf.FloorToInt(-w.y));
        }

        public CellShade ShadeAt(Pos p)
        {
            if (_floor == null || !_floor.Grid.InBounds(p)) return CellShade.Unknown;
            int sig = _cellSig[_floor.Grid.Index(p)];
            if (sig <= 0) return CellShade.Unknown;
            return ((sig >> 8) & 3) == 2 ? CellShade.Visible : CellShade.Remembered;
        }

        public bool IsCreatureShown(int id) => _actors.ContainsKey(id);

        /// <summary>The sprite drawn for a creature; not shown → null.</summary>
        public Sprite CreatureSprite(int id) => _actors.TryGetValue(id, out Actor a) ? a.Renderer.sprite : null;

        /// <summary>Current (possibly animating) world position of a creature; not shown → null.</summary>
        public Vector3? CreaturePosition(int id) => _actors.TryGetValue(id, out Actor a) ? a.Go.transform.localPosition : (Vector3?)null;

        /// <summary>The camera target (P-07): the hero's <see cref="SpriteCenter"/>; no world/hero → the origin.</summary>
        public Vector2 FocusPoint()
        {
            Creature hero = World?.Hero;
            return hero == null ? Vector2.zero : SpriteCenter(hero.Id);
        }

        /// <summary>
        /// The creature picture's current centre in world units (IC-21g): moving during a move clip, without the hop/bump/lunge offsets.
        /// Not shown → its cell centre in <see cref="World"/>; unknown → the origin.
        /// </summary>
        public Vector2 SpriteCenter(int creatureId)
        {
            if (_actors.TryGetValue(creatureId, out Actor a)) return a.Pos;
            Creature c = World?.Get(creatureId);
            return c != null ? (Vector2)CellCenter(c.Pos) : Vector2.zero;
        }

        /// <summary>P-05: shown creature faces left (flipX unless a boss); not shown → nothing.</summary>
        public void SetFacing(int creatureId, bool faceLeft)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            a.FaceLeft = faceLeft;
            a.Renderer.flipX = faceLeft && !a.Boss;
            DrawOutline(a);
        }

        /// <summary>Tests: whether a shown creature faces left (the remembered facing; bosses are drawn unflipped); not shown → null.</summary>
        public bool? IsFacingLeft(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) ? a.FaceLeft : (bool?)null;

        /// <summary>Tests: whether the shown creature's renderer is flipped (P-05 AC-03: never for a boss).</summary>
        public bool? IsFlipped(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) ? a.Renderer.flipX : (bool?)null;

        /// <summary>One idle cycle in seconds (P-06, IC-21g): the idle picture's <see cref="PixelSprite.CycleSeconds"/> (steps / fps,
        /// IC-20a) — the default idle [0, 0, 0, 1] at 2 fps = 2.0 s; no picture → the default.</summary>
        public float IdleCycle(int creatureId)
        {
            PixelSprite idle = IdleSprite(creatureId);
            return idle != null ? (float)idle.CycleSeconds : DefaultIdle.Length / IdleFps;
        }

        /// <summary>The creature's idle picture data (phase 2 picture for a boss in phase 2); not shown / no art → null.</summary>
        private PixelSprite IdleSprite(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a) || a.SpeciesId == null) return null;
            return _sprites.Library.TryGet(BaseKey(a), out PixelSprite s) ? s : null;
        }

        /// <summary>
        /// 062 (P-24 phase 2): the boss picture switches to its phase picture at the clip's 0.30 s (the end-of-step sync sets the
        /// world's phase anyway). Not shown → nothing.
        /// </summary>
        public void SetBossPhase(int creatureId, int phase)
        {
            if (_actors.TryGetValue(creatureId, out Actor a)) a.Phase = phase;
        }

        /// <summary>062 (tests): the phase whose picture a shown creature is drawn with (0 = not a boss / not shown).</summary>
        public int ShownPhase(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) && a.Boss ? Math.Max(1, a.Phase) : 0;

        /// <summary>062 (tests): the sprite key of a shown creature's idle picture (phase picture included); not shown → null.</summary>
        public string ShownPictureKey(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) && a.SpeciesId != null ? BaseKey(a) : null;

        private string BaseKey(Actor a) =>
            a.Boss && a.Phase >= 2 && _sprites.Has(SpriteKeys.CreaturePhase2(a.SpeciesId)) ? SpriteKeys.CreaturePhase2(a.SpeciesId) : SpriteKeys.Creature(a.SpeciesId);

        /// <summary>P-06 start phase (seconds): frac(id × 0.6180340) × <see cref="IdleCycle"/>.</summary>
        public float IdlePhase(int creatureId)
        {
            double x = creatureId * (double)IdlePhaseFactor;
            float frac = (float)(x - Math.Floor(x));
            return frac * IdleCycle(creatureId);
        }

        /// <summary>The idle frame index a shown creature is drawn with now (tests, P-06); not shown → −1.</summary>
        public int IdleFrame(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) ? a.Frame : -1;

        /// <summary>Snapshot of what the board shows now (IC-21c, PRESENTATION §1.6) for <see cref="ClipPlanner"/>.</summary>
        public ClipVisibility Visibility() => new ClipVisibility(_actors.Keys, World);

        /// <summary>
        /// P-04 bump: the shown creature leans <see cref="BumpDistance"/> towards <paramref name="d"/> (1 ap per axis diagonally) over
        /// 0–0.04 s (OutQuad) and back over 0.04–0.08 s (InQuad). Time 0 = this frame: the first <see cref="Tick"/> after the call
        /// does not advance it. Overlay — it never holds playback.
        /// </summary>
        public void Bump(int creatureId, Dir d)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            int dx = Dirs.Dx(d), dy = Dirs.Dy(d);
            float k = dx != 0 && dy != 0 ? BumpDistance / 2f : BumpDistance;
            a.BumpDir = new Vector2(dx * k, -dy * k);
            a.BumpTime = 0f;
            a.BumpFresh = true;
            a.Bumping = true;
            BumpsStarted++;
            ApplyTransform(a);
        }

        /// <summary>Tests: number of bump gestures started (P-04 AC-02).</summary>
        public int BumpsStarted { get; private set; }

        public int MapWidth => _floor != null ? _floor.Grid.Width : 0;

        public int MapHeight => _floor != null ? _floor.Grid.Height : 0;

        // ------------------------------------------------------------------ sync

        /// <summary>Redraws from the world: terrain (changed cells only), creatures in view (party always), items in view and
        /// remembered items (dimmed). null → everything hidden.</summary>
        public void SyncFromWorld(World w)
        {
            World = w;
            if (w == null || w.Floor == null)
            {
                HideAll();
                return;
            }
            FloorState f = w.Floor;
            if (!ReferenceEquals(f, _floor) || f.Grid.Width != _w || f.Grid.Height != _h)
            {
                PrepareTerrain(f, w.Run.Seed);
                _resetFacing = true;   // P-05: a new floor starts from the initial facing
                ClearOverlays();       // §1.5: overlay effects end when the board draws a new floor
                ClearTerrainFx(true);  // 064: the used-trap marks and front leaves of the old floor go
            }
            _terrain.enabled = true;
            PaintTerrain(w);
            SyncCreatures(w);
            SyncItems(w);
            SyncLeaves(w);
        }

        public void Tick(float dt)
        {
            if (dt < 0f || float.IsNaN(dt)) dt = 0f;
            _markerClock += dt;
            foreach (Actor a in _actors.Values)
            {
                float tempo = Tempo(a);
                a.IdleTime += dt * tempo;   // P-29 tempo (frozen → 0)
                TickActorEffects(a, dt);
                TickStatus(a, dt);
                TickMorph(a, dt);
                int frame = tempo > 0f ? IdleFrameAt(a) : 0;
                if (frame != a.Frame)
                {
                    a.Frame = frame;
                    a.FrameChanges++;
                }
                if (a.Bumping)
                {
                    if (a.BumpFresh) a.BumpFresh = false;
                    else a.BumpTime += dt;
                    if (a.BumpTime + 1e-5f >= 2f * BumpHalfSeconds) a.Bumping = false;
                }
                ApplyActorSprite(a);
                ApplyTransform(a);
                UpdateBar(a, dt);
            }
            TickBoardEffects(dt);
            TickFx(dt);
            TickBeam(dt);
            TickTerrainFx(dt);
        }

        // ------------------------------------------------------------------ playback (EventPlayer)

        /// <summary>Starts a tween of a creature already on screen (others are ignored — they appear at the end-of-step sync).</summary>
        public void BeginMove(int id, Pos from, Pos to)
        {
            if (!_actors.TryGetValue(id, out Actor a)) return;
            if (a.Statuses.Contains("hasted") && Displays(a).Contains("hasted") && from != to)
                AddGhost(a, GhostKind.Afterimage, AfterimageSeconds, AfterimageAlpha, 0f, 0);   // P-29 hasted afterimage on the start cell
            PushLeaves(to, from);
            a.From = CellCenter(from);
            a.To = CellCenter(to);
            a.Moving = true;
            a.MoveT = 0f;
            a.Pos = a.From;
            ApplyTransform(a);
        }

        /// <summary>0..1 for every moving creature: Linear from → to, hop 1 ap for 0.25 ≤ t &lt; 0.75 (P-02).</summary>
        public void SetMoveProgress(float t)
        {
            t = Mathf.Clamp01(t);
            foreach (Actor a in _actors.Values)
            {
                if (!a.Moving) continue;
                a.MoveT = t;
                a.Pos = Vector3.Lerp(a.From, a.To, t);
                ApplyTransform(a);
            }
        }

        public void EndMoves()
        {
            foreach (Actor a in _actors.Values)
            {
                if (!a.Moving) continue;
                a.Moving = false;
                a.Rest = a.To;
                a.Pos = a.To;
                ApplyTransform(a);
            }
        }

        /// <summary>
        /// P-08 melee lunge at progress <paramref name="t"/> (0..1 of the 0.20 s clip; 1 = back at rest), whole ap towards the target
        /// (diagonal: each axis round(v × 0.707)). No attack picture: 0 → −2 ap (0–0.05 s), −2 → +5 (0.05–0.10, the impact), +5 → 0
        /// (0.10–0.20), each OutQuad. With an attack picture (P-17) only 0 → +2 → 0 — the picture does the motion.
        /// </summary>
        public void Lunge(int userId, Pos target, float t)
        {
            if (!_actors.TryGetValue(userId, out Actor a)) return;
            Vector3 c = CellCenter(target) - a.Rest;
            int sx = Math.Abs(c.x) < 0.25f ? 0 : Math.Sign(c.x), sy = Math.Abs(c.y) < 0.25f ? 0 : Math.Sign(c.y);
            float v = LungeAp(t, HasClip(a, "attack"));
            bool diagonal = sx != 0 && sy != 0;
            float axis = diagonal ? Mathf.Round(v * 0.707f) : Mathf.Round(v);
            a.Lunge = new Vector3(sx * axis / CellPixels, sy * axis / CellPixels, 0f);
            ApplyTransform(a);
        }

        /// <summary>P-08 lunge value (ap, towards the target) at progress t of the clip; see <see cref="Lunge"/>.</summary>
        public static float LungeAp(float t, bool withAttackPicture)
        {
            if (t >= 1f || t <= 0f) return 0f;
            EaseKind q = EaseKind.OutQuad;
            if (withAttackPicture)
                return t < 0.5f ? 2f * Ease.Apply(q, t / 0.5f) : 2f - 2f * Ease.Apply(q, (t - 0.5f) / 0.5f);
            if (t < 0.25f) return -2f * Ease.Apply(q, t / 0.25f);
            if (t < 0.5f) return -2f + 7f * Ease.Apply(q, (t - 0.25f) / 0.25f);
            return 5f - 5f * Ease.Apply(q, (t - 0.5f) / 0.5f);
        }

        private void ApplyTransform(Actor a)
        {
            Vector2 morph = MorphOffset(a);
            Vector3 p = a.Pos + a.Lunge + EffectOffset(a) + new Vector3((morph.x + JitterAp(a)) / CellPixels, morph.y / CellPixels, 0f);
            // P-02: the code hop is for creatures without a run picture only — a run clip's own frames carry the motion (063).
            if (a.Moving && a.MoveT >= 0.25f && a.MoveT < 0.75f && !HasClip(a, "run")) p.y += HopHeight;
            if (a.Bumping)
            {
                float t = a.BumpTime;
                float k = t <= BumpHalfSeconds
                    ? Ease.Apply(EaseKind.OutQuad, t / BumpHalfSeconds)
                    : 1f - Ease.Apply(EaseKind.InQuad, (t - BumpHalfSeconds) / BumpHalfSeconds);
                p.x += a.BumpDir.x * k;
                p.y += a.BumpDir.y * k;
            }
            a.Go.transform.localPosition = p;
        }

        private int IdleFrameAt(Actor a)
        {
            PixelSprite idle = a.SpeciesId != null && _sprites.Library.TryGet(BaseKey(a), out PixelSprite s) ? s : null;
            if (idle != null) return idle.FrameAt(a.IdleTime, IdlePhase(a.Id));
            float cycle = DefaultIdle.Length / IdleFps;
            double pos = (IdlePhase(a.Id) + (double)a.IdleTime) % cycle;
            int step = (int)Math.Floor(pos * IdleFps + 1e-6);
            if (step < 0) step = 0;
            if (step >= DefaultIdle.Length) step = DefaultIdle.Length - 1;
            return DefaultIdle[step];
        }

        /// <summary>Removes a creature's sprite now (fainted / removed during playback).</summary>
        public void HideCreature(int id)
        {
            if (_actors.TryGetValue(id, out Actor a)) Release(a);
        }

        /// <summary>
        /// Compatibility (058 callers): a floating text over a shown creature (<paramref name="creatureId"/> 0 → over the cell). The
        /// scale picks the P-13 size (≥ 2 Big, ≤ 1.2 Small, else Normal). New code uses <see cref="ShowText"/>.
        /// </summary>
        public void ShowNumber(Pos cell, string text, Color color, float scale, int creatureId = 0)
        {
            FloatSize size = scale >= 2f ? FloatSize.Big : scale <= 1.2f ? FloatSize.Small : FloatSize.Normal;
            ShowText(creatureId, cell, text, color, size);
        }

        // ------------------------------------------------------------------ attack target marker (059, F-028 "보드 표시", P-57)

        /// <summary>P-57 colours: bracket #FFB070, outline #1B1426.</summary>
        public static readonly Color32 MarkerColor = new Color32(0xFF, 0xB0, 0x70, 0xFF), MarkerOutline = new Color32(0x1B, 0x14, 0x26, 0xFF);

        /// <summary>P-57: one bracket leg is 4 ap; the gap g pulses 1 ↔ 2 ap over 0.8 s; a new target starts at g = 4 and closes to 1
        /// in 0.12 s (OutQuad).</summary>
        public const int MarkerLeg = 4, MarkerGapMin = 1, MarkerGapMax = 2, MarkerGapNew = 4;

        public const float MarkerPulseSeconds = 0.8f, MarkerCloseSeconds = 0.12f;

        private readonly GameObject[] _marker = new GameObject[4];
        private Texture2D _markerTex;
        private Sprite _markerSprite;
        private int? _markerId;
        private float _markerClock, _markerSince;

        /// <summary>059 (tests): the creature the visible attack target marker is on; hidden / none → null.</summary>
        public int? TargetMarkerId { get; private set; }

        /// <summary>059 (tests): the marker gap g in ap (P-57) of the last <see cref="SetTargetMarker"/>; hidden → 0.</summary>
        public int TargetMarkerGap { get; private set; }

        /// <summary>059 (tests): world centre of the marker's square (the target picture's <see cref="SpriteCenter"/>); hidden → null.</summary>
        public Vector2? TargetMarkerCenter { get; private set; }

        /// <summary>
        /// 059 (IC-21g, F-028 "보드 표시", P-57): frame step 6 after <see cref="Tick"/>. Four code-drawn corner brackets (#FFB070, 1 ap,
        /// outline #1B1426) around the picture of <paramref name="creatureId"/> on the cursor layer (<see cref="BoardLayers.Cursor"/>),
        /// following <see cref="SpriteCenter"/> every frame (also during a move clip). A new target moves the marker in that frame.
        /// <paramref name="hidden"/> (aim / examine cursor, cards, stages, modal windows) or no target / a creature not on the board
        /// → hidden at once; shown again the frame it is not.
        /// </summary>
        public void SetTargetMarker(int? creatureId, bool hidden)
        {
            if (creatureId != _markerId)
            {
                _markerId = creatureId;
                _markerSince = _markerClock;
            }
            if (hidden || !creatureId.HasValue || !_actors.TryGetValue(creatureId.Value, out Actor a))
            {
                ShowMarker(false);
                TargetMarkerId = null;
                TargetMarkerGap = 0;
                TargetMarkerCenter = null;
                return;
            }
            EnsureMarker();
            float age = _markerClock - _markerSince;
            int g;
            if (age < MarkerCloseSeconds)
                g = Mathf.RoundToInt(MarkerGapNew - (MarkerGapNew - MarkerGapMin) * Ease.Apply(EaseKind.OutQuad, age / MarkerCloseSeconds));
            else
                g = MarkerGapMin + Mathf.RoundToInt((MarkerGapMax - MarkerGapMin) * Ease.Pulse(age - MarkerCloseSeconds, MarkerPulseSeconds));
            Vector2 c = a.Pos;
            float half = ((a.Boss ? 2 * CellPixels : CellPixels) / 2f + g) / CellPixels;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -1f : 1f, sy = (i & 2) == 0 ? 1f : -1f;   // 0 top-left, 1 top-right, 2 bottom-left, 3 bottom-right
                _marker[i].transform.localPosition = new Vector3(c.x + sx * half, c.y + sy * half, 0f);
                _marker[i].transform.localScale = new Vector3(-sx, sy, 1f);
            }
            ShowMarker(true);
            TargetMarkerId = creatureId;
            TargetMarkerGap = g;
            TargetMarkerCenter = c;
        }

        private void ShowMarker(bool on)
        {
            for (int i = 0; i < 4; i++)
            {
                if (_marker[i] != null && _marker[i].activeSelf != on) _marker[i].SetActive(on);
            }
        }

        /// <summary>The bracket sprite: a top-left ㄱ of 4 ap legs, 1 ap thick, with a 1 ap outline (6×6 px); pivot = the outer corner.</summary>
        private void EnsureMarker()
        {
            if (_marker[0] != null) return;
            const int n = MarkerLeg + 2;
            var px = new Color32[n * n];
            bool Leg(int x, int y) => (y == n - 2 && x >= 1 && x <= MarkerLeg) || (x == 1 && y >= n - 1 - MarkerLeg && y <= n - 2);
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    if (Leg(x, y))
                    {
                        px[y * n + x] = MarkerColor;
                        continue;
                    }
                    bool near = false;
                    for (int dy = -1; dy <= 1 && !near; dy++)
                    {
                        for (int dx = -1; dx <= 1 && !near; dx++)
                        {
                            near = Leg(x + dx, y + dy);
                        }
                    }
                    px[y * n + x] = near ? MarkerOutline : new Color32(0, 0, 0, 0);
                }
            }
            _markerTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _markerTex.SetPixels32(px);
            _markerTex.Apply(false);
            _markerSprite = Sprite.Create(_markerTex, new Rect(0, 0, n, n), new Vector2(1f / n, (n - 1f) / n), CellPixels);
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("Target Marker " + i);
                go.transform.SetParent(_root, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _markerSprite;
                sr.sortingOrder = BoardLayers.Cursor;
                go.SetActive(false);
                _marker[i] = go;
            }
        }

        /// <summary>Destroys the terrain texture/sprite and the board objects.</summary>
        public void Destroy()
        {
            if (_markerSprite != null) UnityEngine.Object.Destroy(_markerSprite);
            if (_markerTex != null) UnityEngine.Object.Destroy(_markerTex);
            _markerSprite = null;
            _markerTex = null;
            if (_terrainSprite != null) UnityEngine.Object.Destroy(_terrainSprite);
            if (_tex != null) UnityEngine.Object.Destroy(_tex);
            _terrainSprite = null;
            _tex = null;
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
        }

        // ------------------------------------------------------------------ terrain

        /// <summary>Number of floor-tile variants (DS-31 floor_0, floor_1).</summary>
        public const int FloorVariantCount = 2;

        /// <summary>
        /// Floor-tile variant per cell (index y × width + x) from the cosmetic stream (runSeed, Cosmetic, a = floor, 0) —
        /// ARCHITECTURE §6.1, DS-31 "장식 흐름으로 고름". Drawn in (y, x) order, one Below(2) per cell, so the same run and floor
        /// always look the same. Runtime only; the rules never read it.
        /// </summary>
        public static byte[] FloorVariants(uint runSeed, int floor, int width, int height)
        {
            if (width < 0 || height < 0) throw new ArgumentOutOfRangeException(width < 0 ? nameof(width) : nameof(height));
            Pcg32 rng = Seeds.Create(runSeed, StreamKind.Cosmetic, floor, 0);
            var v = new byte[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++) v[y * width + x] = (byte)rng.NextBelow(FloorVariantCount);
            }
            return v;
        }

        /// <summary>The floor variant drawn at a cell of the current floor (0 outside / before a floor).</summary>
        public int FloorVariant(Pos p)
        {
            if (_floor == null || !_floor.Grid.InBounds(p)) return 0;
            int i = _floor.Grid.Index(p);
            return i < _variants.Length ? _variants[i] : 0;
        }

        private void PrepareTerrain(FloorState f, uint runSeed)
        {
            _floor = f;
            _variants = FloorVariants(runSeed, f.Number, f.Grid.Width, f.Grid.Height);
            int w = f.Grid.Width, h = f.Grid.Height;
            if (_tex == null || w != _w || h != _h)
            {
                if (_terrainSprite != null) UnityEngine.Object.Destroy(_terrainSprite);
                if (_tex != null) UnityEngine.Object.Destroy(_tex);
                _tex = new Texture2D(w * CellPixels, h * CellPixels, TextureFormat.RGBA32, false)
                {
                    name = "BoardTerrain",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                _terrainSprite = Sprite.Create(_tex, new Rect(0, 0, w * CellPixels, h * CellPixels), new Vector2(0f, 1f), CellPixels);
                _terrainSprite.hideFlags = HideFlags.HideAndDontSave;
                _terrain.sprite = _terrainSprite;
            }
            _w = w;
            _h = h;
            _cellSig = new int[w * h];
            for (int i = 0; i < _cellSig.Length; i++) _cellSig[i] = -1;
        }

        private void PaintTerrain(World w)
        {
            FloorState f = w.Floor;
            TileGrid g = f.Grid;
            string palette = PaletteOf(w);
            bool changed = false;
            for (int i = 0; i < _cellSig.Length; i++)
            {
                Pos p = g.PosOf(i);
                Tile t = g[p];
                int shade = w.IsPartyVisible(p) ? 2 : f.IsRemembered(p) ? 1 : 0;
                int sig = 0;
                if (shade > 0)
                {
                    // Only a door in view shows the creature standing in it; a remembered door stays as remembered (R-004, review F3).
                    bool open = shade == 2 && t == Tile.Door && w.CreatureAt(p) != null;
                    TrapState trap = f.TrapAt(p);
                    int trapCode = trap != null && !trap.Hidden ? TrapCode(w.Content, trap.TrapId) : 0;
                    sig = (1 + (int)t) | (shade << 8) | (open ? 1 << 10 : 0) | (trapCode << 11);
                }
                if (_cellSig[i] == sig) continue;
                _cellSig[i] = sig;
                PaintCell(p, sig, palette, w.Content, f);
                changed = true;
            }
            if (changed) _tex.Apply(false);
        }

        private void PaintCell(Pos p, int sig, string palette, ContentDb content, FloorState f)
        {
            CellsPainted++;
            if (sig == 0)
            {
                for (int i = 0; i < _block.Length; i++) _block[i] = new Color32(0, 0, 0, 255);
            }
            else
            {
                var t = (Tile)((sig & 0xFF) - 1);
                bool remembered = ((sig >> 8) & 3) == 1;
                bool open = (sig & (1 << 10)) != 0;
                int trapCode = sig >> 11;
                uint[] px = TilePixels(palette, t, open, FloorVariant(p));
                uint[] trap = trapCode > 0 ? TrapPixels(content, trapCode) : null;
                for (int y = 0; y < CellPixels; y++)
                {
                    for (int x = 0; x < CellPixels; x++)
                    {
                        int src = y * CellPixels + x;
                        uint c = px[src];
                        if (trap != null && (trap[src] & 0xFF) != 0) c = trap[src];
                        if ((c & 0xFF) == 0) c = 0x000000FFu;
                        if (remembered) c = PixelArtLibrary.Shade(c, RememberedPercent);
                        _block[(CellPixels - 1 - y) * CellPixels + x] = SpriteBank.Unpack(c | 0xFFu);
                    }
                }
            }
            _tex.SetPixels32(p.X * CellPixels, (_h - 1 - p.Y) * CellPixels, CellPixels, CellPixels, _block);
        }

        private static string PaletteOf(World w)
        {
            string region = w.Floor.RegionId;
            if (region != null && w.Content.TryGetRegion(region, out RegionDef def) && def.PaletteId != null) return def.PaletteId;
            return region ?? "moss";
        }

        private static string TileName(Tile t, bool open, int variant)
        {
            switch (t)
            {
                case Tile.Floor: return variant == 0 ? "floor_0" : "floor_1";
                case Tile.Door: return open ? "door_open" : "door_closed";
                case Tile.TallGrass: return "grass_tall";
                case Tile.ShortGrass: return "grass_short";
                case Tile.Water: return "water";
                case Tile.StairsUp: return "stairs_up";
                case Tile.StairsDown: return "stairs_down";
                case Tile.Spring: return "spring";
                case Tile.SpringDry: return "spring_dry";
                case Tile.Ash: return "ash";
                default: return "wall";   // Wall, SecretDoor (hidden = wall)
            }
        }

        private uint[] TilePixels(string palette, Tile t, bool open, int variant)
        {
            string key = SpriteKeys.Tile(palette, TileName(t, open, variant));
            if (_tilePixels.TryGetValue(key, out uint[] cached)) return cached;
            uint[] px = _sprites.RenderPixels(key, 0, out int w, out int h);
            if (px == null || w != CellPixels || h != CellPixels) px = PlaceholderTile(t, open);
            _tilePixels[key] = px;
            return px;
        }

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
                    bool border = x == CellPixels - 1 || y == CellPixels - 1;
                    bool stripe = (t == Tile.StairsDown || t == Tile.StairsUp) && y % 4 == 1;
                    px[y * CellPixels + x] = border || stripe ? edge : body;
                }
            }
            return px;
        }

        /// <summary>1 + index of the trap in traps.json (0 = none / unknown id).</summary>
        private static int TrapCode(ContentDb content, string trapId)
        {
            IReadOnlyList<TrapDef> traps = content.TrapList;
            for (int i = 0; i < traps.Count; i++)
            {
                if (string.Equals(traps[i].Id, trapId, StringComparison.Ordinal)) return Math.Min(i + 1, 15);
            }
            return 0;
        }

        private uint[] TrapPixels(ContentDb content, int code)
        {
            string trapId = content.TrapList[code - 1].Id;
            string key = SpriteKeys.Trap(trapId);
            if (_tilePixels.TryGetValue(key, out uint[] cached)) return cached;
            uint[] px = _sprites.RenderPixels(key, 0, out int w, out int h);
            if (px == null || w != CellPixels || h != CellPixels)
            {
                // Placeholder: a red diamond outline.
                px = new uint[CellPixels * CellPixels];
                for (int y = 0; y < CellPixels; y++)
                {
                    for (int x = 0; x < CellPixels; x++)
                    {
                        int d = Math.Abs(x - 7) + Math.Abs(y - 7);
                        if (d == 5 || d == 6) px[y * CellPixels + x] = 0xD8453AFFu;
                    }
                }
            }
            _tilePixels[key] = px;
            return px;
        }

        // ------------------------------------------------------------------ creatures

        private void SyncCreatures(World w)
        {
            _seen.Clear();
            IReadOnlyList<Creature> all = w.Creatures;
            for (int i = 0; i < all.Count; i++)
            {
                Creature c = all[i];
                bool party = c.Side != Side.Wild;
                if (!party && !w.IsPartyVisible(c.Pos)) continue;
                bool fresh = !_actors.TryGetValue(c.Id, out Actor a);
                if (fresh) a = Acquire(c.Id);
                a.SpeciesId = c.SpeciesId;
                a.ElementId = c.ElementId;
                a.Boss = c.IsBoss;
                a.Phase = c.BossPhase;
                a.Party = party;
                a.Moving = false;
                a.Rest = CellCenter(c.Pos);
                a.Pos = a.Rest;
                a.Lunge = Vector3.zero;
                a.Lifted = false;
                a.Fainting = false;
                SyncBarHp(a, c.Hp, c.MaxHp);
                if (fresh || _resetFacing) SetFacing(c.Id, !party && (c.Id & 1) == 1);
                else a.Renderer.flipX = a.FaceLeft && !a.Boss;
                ApplyTransform(a);
                // Bosses at the front of the creature band (drawn behind the others), then row order (P-49, lower rows in front).
                a.Renderer.sortingOrder = c.IsBoss ? BoardLayers.Creature : BoardLayers.Creature + 1 + Mathf.Clamp(c.Pos.Y, 0, 98);
                a.Renderer.color = Color.white;
                if (fresh) a.Frame = IdleFrameAt(a);
                SyncStatus(a, c, fresh);   // 064 P-29 / P-30
                if (fresh) TakePendingMorph(a);
                ApplyMorph(a);
                ApplyActorSprite(a);
                ApplyTransform(a);
                _seen.Add(c.Id);
            }
            var gone = new List<int>();
            foreach (KeyValuePair<int, Actor> kv in _actors)
            {
                if (!_seen.Contains(kv.Key)) gone.Add(kv.Key);
            }
            foreach (int id in gone) Release(_actors[id]);
            _resetFacing = false;
        }

        private void ApplyActorSprite(Actor a)
        {
            if (a.SpeciesId == null) return;
            // UnityEngine.Object: compare with != null (a destroyed sprite is "null" only to Unity's operator, not to ??).
            Sprite s = ClipSprite(a);
            if (s == null) s = _sprites.Get(BaseKey(a), a.Frame);
            if (s == null)
            {
                Color32 fill = World != null && a.ElementId != null && World.Content.TryGetElement(a.ElementId, out ElementDef e)
                    ? SpriteBank.ColorOf(e.ColorHex)
                    : SpriteBank.ColorOf(null);
                char letter = a.SpeciesId.Length > 0 ? char.ToUpperInvariant(a.SpeciesId[0]) : '?';
                s = _sprites.Placeholder(a.Boss ? 32 : 14, fill, letter, a.Party ? PartyOutline : (Color32?)null);
            }
            a.BaseSprite = s;
            a.Renderer.sprite = DecorateSprite(a, s);
            DrawOutline(a);
            RefreshStatusLook(a);
        }

        private Actor Acquire(int id)
        {
            Actor a;
            if (_actorPool.Count > 0)
            {
                a = _actorPool[_actorPool.Count - 1];
                _actorPool.RemoveAt(_actorPool.Count - 1);
                a.Go.SetActive(true);
            }
            else
            {
                var go = new GameObject("Creature");
                go.transform.SetParent(_root, false);
                a = new Actor { Go = go, Renderer = go.AddComponent<SpriteRenderer>() };
            }
            a.Id = id;
            a.Go.name = "Creature " + id;
            a.IdleTime = 0f;   // P-06: a creature that appears starts at its own phase
            a.Frame = 0;
            a.Bumping = false;
            a.Lunge = Vector3.zero;
            ResetEffects(a);
            ResetStatus(a);
            ResetMoments(a);
            _actors.Add(id, a);
            return a;
        }

        private void Release(Actor a)
        {
            _actors.Remove(a.Id);
            a.Moving = false;
            a.SpeciesId = null;
            ResetEffects(a);
            ResetStatus(a);
            ResetMoments(a);
            HideBar(a);
            a.Go.SetActive(false);
            _actorPool.Add(a);
        }

        // ------------------------------------------------------------------ items

        private void SyncItems(World w)
        {
            FloorState f = w.Floor;
            int used = 0;
            IReadOnlyList<ItemPile> piles = f.Piles;
            for (int i = 0; i < piles.Count; i++)
            {
                ItemPile pile = piles[i];
                if (pile.Top == null || !w.IsPartyVisible(pile.Cell)) continue;
                PlaceItem(used++, w, pile.Top.ItemId, pile.Cell, false);
                DecorateItem(used - 1, pile.Cell, pile.Top.ItemId, pile.Stacks.Count);
            }
            IReadOnlyList<string> remembered = f.RememberedTopItem;
            for (int i = 0; i < remembered.Count; i++)
            {
                string id = remembered[i];
                if (id == null) continue;
                Pos p = f.Grid.PosOf(i);
                if (w.IsPartyVisible(p) || !f.IsRemembered(p)) continue;
                PlaceItem(used++, w, id, p, true);
                DecorateItem(used - 1, p, id, 1);
            }
            for (int i = used; i < _items.Count; i++)
            {
                _items[i].gameObject.SetActive(false);
                HideItemDecor(i);
            }
            _itemsShown = used;
        }

        private void PlaceItem(int index, World w, string itemId, Pos cell, bool dim)
        {
            while (_items.Count <= index)
            {
                var go = new GameObject("Item");
                go.transform.SetParent(_root, false);
                SpriteRenderer r = go.AddComponent<SpriteRenderer>();
                r.sortingOrder = BoardLayers.Item;
                _items.Add(r);
            }
            SpriteRenderer sr = _items[index];
            sr.gameObject.SetActive(true);
            sr.transform.localPosition = CellCenter(cell);
            sr.sprite = ItemSprite(w, itemId);
            sr.color = dim ? DimItem : Color.white;
        }

        /// <summary>
        /// Item picture (CONTENT §14): unidentified kinds use the category template with the run's assigned colour (dew) or glyph
        /// (charm) only — never anything that depends on the real kind; identified-from-start items use item_&lt;id&gt;.
        /// </summary>
        public Sprite ItemSprite(World w, string itemId)
        {
            if (!w.Content.TryGetItem(itemId, out ItemDef def)) return _sprites.Placeholder(10, SpriteBank.ColorOf(null), '?');
            if (def.Unidentified)
            {
                w.Identify.AssignedName.TryGetValue(itemId, out string assigned);
                if (def.Category == ItemCategory.Dew)
                {
                    string hex = ColourOf(w.Content.Names.DewColors, assigned);
                    uint colour = hex != null ? PixelArtLibrary.ParseColor(hex) : 0xC8C8C8FFu;
                    var recolor = new Dictionary<char, uint> { { '1', colour }, { '2', PixelArtLibrary.Shade(colour, 60) } };
                    Sprite dew = _sprites.GetRecolored(SpriteKeys.DewTemplate, 0, recolor, "dew:" + (assigned ?? "-"));
                    return dew != null ? dew : _sprites.Placeholder(10, SpriteBank.Unpack(colour), '\0');
                }
                Sprite charm = _sprites.GetComposite(SpriteKeys.CharmTemplate, assigned != null ? SpriteKeys.Glyph(assigned) : null);
                if (charm != null) return charm;
                char glyphLetter = assigned != null && assigned.Length > 0 ? char.ToUpperInvariant(assigned[0]) : '?';
                return _sprites.Placeholder(10, new Color32(0xE8, 0xE0, 0xC8, 0xFF), glyphLetter);
            }
            Sprite s = _sprites.Get(SpriteKeys.Item(itemId));
            return s != null ? s : _sprites.Placeholder(10, CategoryColour(def.Category), CategoryLetter(def.Category));
        }

        private static string ColourOf(IReadOnlyList<NamePoolEntry> pool, string id)
        {
            if (id == null) return null;
            for (int i = 0; i < pool.Count; i++)
            {
                if (string.Equals(pool[i].Id, id, StringComparison.Ordinal)) return pool[i].ColorHex;
            }
            return null;
        }

        private static Color32 CategoryColour(ItemCategory c)
        {
            switch (c)
            {
                case ItemCategory.Fruit: return new Color32(0xF2, 0xD7, 0x4A, 0xFF);
                case ItemCategory.Ribbon: return new Color32(0xE8, 0x6A, 0x9A, 0xFF);
                case ItemCategory.Knot: return new Color32(0xB5, 0x83, 0x5A, 0xFF);
                case ItemCategory.Special: return new Color32(0xF2, 0x6B, 0x3A, 0xFF);
                default: return new Color32(0xC8, 0xC8, 0xC8, 0xFF);
            }
        }

        private static char CategoryLetter(ItemCategory c)
        {
            switch (c)
            {
                case ItemCategory.Fruit: return 'F';
                case ItemCategory.Ribbon: return 'R';
                case ItemCategory.Knot: return 'K';
                case ItemCategory.Special: return 'S';
                case ItemCategory.Dew: return 'D';
                default: return 'C';
            }
        }

        private void HideAll()
        {
            var ids = new List<int>(_actors.Keys);
            foreach (int id in ids) Release(_actors[id]);
            for (int i = 0; i < _items.Count; i++) _items[i].gameObject.SetActive(false);
            _itemsShown = 0;
            _terrain.enabled = false;
            _floor = null;
            ClearOverlays();
            ClearTerrainFx(true);
        }

        private sealed partial class Actor
        {
            public GameObject Go;
            public SpriteRenderer Renderer;
            public int Id;
            public string SpeciesId;
            public string ElementId;
            public bool Boss;
            public bool Party;
            public int Phase;
            public bool Moving;
            public float MoveT;
            public Vector3 Rest, From, To;
            public Vector3 Pos;
            public Vector3 Lunge;
            public bool FaceLeft;
            public float IdleTime;
            public int Frame;
            public int FrameChanges;
            public bool Bumping, BumpFresh;
            public float BumpTime;
            public Vector2 BumpDir;

            // 060 effects (BoardView.Effects.cs)
            public Sprite BaseSprite;
            public string ClipName;
            public float ClipTime, ClipSeconds;
            public bool ClipFresh, ClipHeld;
            public float RunBase, RunLinger = -1f;   // P-02 AC-07 run clock carried across move clips; linger after a move clip
            public float[] FlashWindows;
            public float FlashTime;
            public bool FlashFresh;
            public Vector2 FlinchAp;
            public float FlinchTime = -1f;
            public bool FlinchFresh;
            public Vector2 DodgeAp;
            public float DodgeTime = -1f;
            public bool DodgeFresh;
            public bool Lifted;
            public SpriteRenderer Outline;   // P-16 / P-17 cast fallback outline (child of Go), made on first use
            public bool Fainting;
            public int BarHp = -1, BarMax;
            public int LostHp;
            public float LostTime = -1f;
            public bool LostFresh;
            public SpriteRenderer BarBack, BarFill, BarLost;
        }
    }
}
