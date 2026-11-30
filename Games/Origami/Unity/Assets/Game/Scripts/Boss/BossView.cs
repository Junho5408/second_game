using System;
using System.Collections.Generic;
using Origami.Core.Boss;
using Origami.Core.Catalog;
using Origami.Core.Economy;
using Origami.Core.Folding;
using Origami.Core.Game;
using Origami.Core.Geometry;
using Origami.Core.Screens;
using Origami.Runtime.Folding;
using Origami.Runtime.Systems;
using UnityEngine;

namespace Origami.Runtime.Boss
{
    /// <summary>
    /// The boss night in the room (C-399, F-016 AC-11, CONTENT §6.10; ORIGAMI-054 = v3 T12). A child of <c>WorkshopView</c> that
    /// knows only the <see cref="ScreenFlow"/> and the room's <see cref="NightLights"/> (it does not know Gameplay — the same rule as
    /// World and Audio). No <c>Update</c>: <c>WorkshopView.Tick</c> calls <see cref="Tick"/> every frame; it reads the flow's
    /// snapshot and only changes what is drawn (R-001).
    /// <list type="bullet">
    /// <item><b>Window silhouette</b> (<see cref="PlateCentre"/> 1.1 × 0.9 just outside the window hole): an unlit dark plate
    /// <see cref="PlateColor"/> with the current demand's reference outline (<c>ModelCatalog.ReferenceState</c> facets, their union)
    /// scaled to fit the plate <b>without rotation or mirroring</b> (paper x → world x, paper y → up, as the player sees the sheet
    /// from the chair), drawn as a moonlit rim <see cref="RimColor"/> of <see cref="RimWidth"/> around a dark fill. Shown in phase 1
    /// (<c>Phase Demands</c>) while the boss is not won. Phase 2: the demand shadow disappears (F-016 AC-11 "그림자가 사라지고") and
    /// the dragon waits in the window — <see cref="ShadowModelId"/> is then <c>dragon</c> (C-399) and the dragon's body (below) is
    /// what the window shows.</item>
    /// <item><b>HP scraps</b>: 12 paper scraps 0.06 × 0.04 <see cref="ScrapColor"/> on the inner window frame (top 5, west 3, east 3,
    /// bottom 1); <see cref="ScrapCount"/> = <c>Boss.Hp</c>. When the HP falls by ★ the last ★ attached scraps drop 0.5 s
    /// (<see cref="ScrapFallSeconds"/>) and disappear.</item>
    /// <item><b>Lamps</b>: <see cref="LampsLit"/> = <c>Boss.Lamps</c> (3 outside the boss). A lost lamp (fireplace → counter lantern →
    /// bedside candle) fades from 1 to 0 in <see cref="LampFadeSeconds"/> through <c>NightLights.SetLampLevel</c>; a new boss eve,
    /// a restored chapter or a new run puts every level back to 1 at once. No light is added or removed.</item>
    /// <item><b>Dragon body</b> (<see cref="BodyCentre"/>, about 2.4 × 1.2, in the sky well behind the plate): the meshes of the
    /// <c>Demands</c> models (the player's best sellers, <see cref="PaperMeshBuilder"/>) strung along a paper spine. Cut order 3 of the
    /// brief: <see cref="ForceFallbackBody"/> (or a failed build) replaces it with one big dragon outline plate = the window plate's
    /// dragon outline × <see cref="FallbackScale"/> (<see cref="UsesFallbackBody"/>). Shown while a boss night is on and not won.</item>
    /// <item><b>Dawn</b> (GOOD / TRUE = <c>EndReason BossWon</c>): an unlit door-light card <see cref="DawnColor"/> at opacity 0.6 at
    /// <see cref="DawnAt"/> and a floor light pool in front of the door — the first light that is not night.</item>
    /// </list>
    /// </summary>
    public sealed class BossView : MonoBehaviour
    {
        /// <summary>Window silhouette plate (CONTENT §6.10): centre (world), size, margin of the fitted outline, rim width (m).</summary>
        public static readonly Vector3 PlateCentre = new Vector3(-1.8f, 1.5f, 3.08f);

        public static readonly Vector2 PlateSize = new Vector2(1.1f, 0.9f);
        public const float PlateMargin = 0.08f, RimWidth = 0.014f;

        /// <summary>Plate #090604 (unlit, no light), outline rim #8FA8D8 (moonlight).</summary>
        public static readonly Color PlateColor = Hex(0x09, 0x06, 0x04), RimColor = Hex(0x8F, 0xA8, 0xD8);

        /// <summary>HP scraps: count, size, paper colour, fall time (s) and drop (m).</summary>
        public const int ScrapTotal = 12;

        public static readonly Vector2 ScrapSize = new Vector2(0.06f, 0.04f);
        public static readonly Color ScrapColor = Hex(0xE9, 0xE2, 0xD0);
        public const float ScrapFallSeconds = 0.5f, ScrapFallDistance = 0.45f;

        /// <summary>A lost lamp fades from 1 to 0 in this time (CONTENT §6.10 "1초 동안 세기 → 0").</summary>
        public const float LampFadeSeconds = 1f;

        /// <summary>Dragon body (CONTENT §6.10): centre (world), overall size, the fallback outline's scale over the window plate's.</summary>
        public static readonly Vector3 BodyCentre = new Vector3(-1.8f, 1.6f, 3.4f);

        public static readonly Vector2 BodySize = new Vector2(2.4f, 1.2f);
        public const float FallbackScale = 1.5f;

        /// <summary>Dawn light at the opened door (CONTENT §6.10): card centre, colour, opacity.</summary>
        public static readonly Vector3 DawnAt = new Vector3(-3.0f, 1.05f, -2.94f);

        public static readonly Color DawnColor = Hex(0xF3, 0xE6, 0xC8);
        public const float DawnAlpha = 0.6f, DawnPoolAlpha = 0.3f;

        // Window frame inner face (WorkshopView: hole x −2.4..−1.2, y 1.0..2.0, frame 0.06, its room face at z = 2.97).
        private const float HoleMinX = -2.4f, HoleMaxX = -1.2f, HoleBottom = 1.0f, HoleTop = 2.0f, Frame = 0.06f, FrameFaceZ = 2.965f;

        private static readonly Color BodyFront = Hex(0xB9, 0xC5, 0xDE), BodyBack = Hex(0x5C, 0x6C, 0x8E), Spine = Hex(0xD9, 0xD2, 0xBE);

        private RoomKit _kit;
        private bool _built;
        private ScreenFlow _flow;
        private NightLights _lights;

        private GameObject _plate;
        private GameObject _shadow;
        private Mesh _shadowMesh;
        private string _shadowMeshId;
        private readonly List<Vector2> _shadowFill = new List<Vector2>();
        private float _shadowScale;
        private Vector2 _shadowOffset;

        private readonly GameObject[] _scraps = new GameObject[ScrapTotal];
        private readonly Vector3[] _scrapHome = new Vector3[ScrapTotal];
        private readonly float[] _scrapFall = new float[ScrapTotal];   // < 0: attached or hidden; ≥ 0: seconds into the fall
        private int _hp = -1;

        private readonly float[] _levels = { 1f, 1f, 1f };

        private GameObject _body;
        private readonly List<Mesh> _bodyMeshes = new List<Mesh>();
        private string _bodyKey;
        private bool _forceFallback;

        private GameObject _dawn;
        private Material[] _silhouetteMats, _bodyMats;
        private Material _spineMat;

        private GameSnapshot _shown;
        private bool _hasShown;

        /// <summary>
        /// The model drawn as the window shadow (C-399): phase 1 = <c>CurrentDemandId</c>, phase 2 = <c>dragon</c> (the dragon waits
        /// in the window, its body is shown), no boss night (or won) = null.
        /// </summary>
        internal string ShadowModelId { get; private set; }

        /// <summary>The silhouette plate is drawn (phase 1 of a boss night that is not won).</summary>
        internal bool ShadowVisible => _plate != null && _plate.activeSelf;

        /// <summary>Scraps still attached to the frame = <c>Boss.Hp</c> (0 outside the boss night).</summary>
        internal int ScrapCount { get; private set; }

        /// <summary>Scraps falling right now (0.5 s after a hit).</summary>
        internal int FallingScraps
        {
            get
            {
                int n = 0;
                foreach (float t in _scrapFall)
                    if (t >= 0f) n++;
                return n;
            }
        }

        /// <summary>= <c>Boss.Lamps</c> (3 when there is no boss night).</summary>
        internal int LampsLit { get; private set; } = NightLights.LampCount;

        /// <summary>The dragon body is the big outline plate instead of the strung paper meshes (cut order 3).</summary>
        internal bool UsesFallbackBody { get; private set; }

        /// <summary>The dragon body (meshes or fallback) is shown.</summary>
        internal bool BodyVisible => _body != null && _body.activeSelf;

        /// <summary>The paper pieces strung on the body (0 for the fallback).</summary>
        internal int BodyPieceCount { get; private set; }

        /// <summary>The dawn light (GOOD / TRUE) is shown.</summary>
        internal bool DawnVisible => _dawn != null && _dawn.activeSelf;

        /// <summary>Lamp level this view last gave lamp <paramref name="lampIndex"/> (0..1).</summary>
        internal float LampLevel(int lampIndex) => lampIndex >= 0 && lampIndex < _levels.Length ? _levels[lampIndex] : 0f;

        /// <summary>
        /// Cut order 3 (brief §10, CONTENT §6.10): true → the dragon body is one big outline plate. Takes effect at once (the body is
        /// rebuilt on the next <see cref="Show"/>). Default false.
        /// </summary>
        internal bool ForceFallbackBody
        {
            get => _forceFallback;
            set
            {
                if (_forceFallback == value) return;
                _forceFallback = value;
                _bodyKey = null;
                if (_hasShown) Show(_shown);
            }
        }

        /// <summary>The fill polygon points of the shadow (plate-local metres, facet by facet, vertex by vertex) — tests.</summary>
        internal IReadOnlyList<Vector2> ShadowFillPoints => _shadowFill;

        /// <summary>Paper point → plate-local metres of the current shadow: <c>offset + scale · p</c> (no rotation, no mirror).</summary>
        internal Vector2 ShadowPoint(Vec2 paper) => _shadowOffset + _shadowScale * new Vector2((float)paper.X, (float)paper.Y);

        /// <summary>Scale (metres per paper unit) of the current shadow (0 when none).</summary>
        internal float ShadowScale => ShadowModelId != null ? _shadowScale : 0f;

        /// <summary>Scrap GameObject <paramref name="i"/> (tests).</summary>
        internal GameObject Scrap(int i) => i >= 0 && i < _scraps.Length ? _scraps[i] : null;

        /// <summary>
        /// Connects the flow (null = nothing shown) and the room's lights (null = no lamp levels are written). Shows the flow's
        /// current state at once, lamps at their final level (no fade on binding).
        /// </summary>
        public void Bind(ScreenFlow flow, NightLights lights)
        {
            Build();
            _flow = flow;
            _lights = lights;
            _hasShown = false;
            _hp = -1;
            if (flow != null) Show(flow.Snapshot, true);
        }

        /// <summary>One frame (dt seconds, NaN/negative/infinite → 0): shows a new snapshot, advances the lamp fades and the falling scraps.</summary>
        public void Tick(float dt)
        {
            Build();
            if (float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f) dt = 0f;
            if (_flow != null && !ReferenceEquals(_flow.Snapshot, _shown)) Show(_flow.Snapshot);
            TickLamps(dt);
            TickScraps(dt);
        }

        /// <summary>Shows <paramref name="s"/> (null = no boss night): plate, scraps, body, dawn, lamp targets. Lamps fade in <see cref="Tick"/>.</summary>
        internal void Show(GameSnapshot s) => Show(s, false);

        /// <summary>
        /// Debug/CI (<c>OrigamiApp.DebugApplyState</c>): shows the bound flow's state with no animation left — lamps at their final
        /// level, falling scraps gone — so a shot taken right after a debug jump is steady.
        /// </summary>
        internal void SettleNow()
        {
            Build();
            if (_flow != null) Show(_flow.Snapshot, true);
            for (int i = 0; i < ScrapTotal; i++)
                if (_scrapFall[i] >= 0f) Hide(i);
        }

        private void Show(GameSnapshot s, bool snapLamps)
        {
            Build();
            _shown = s;
            _hasShown = true;
            var boss = s?.Boss;
            bool won = boss != null && boss.Won;
            bool night = boss != null && !won;

            // Window shadow (phase 1) / dragon (phase 2).
            ShadowModelId = !night ? null : boss.Phase == BossPhase.Demands ? boss.CurrentDemandId : ModelIds.Dragon;
            bool plate = night && boss.Phase == BossPhase.Demands && ShadowModelId != null;
            if (plate) DrawShadow(ShadowModelId);
            _plate.SetActive(plate);
            _shadow.SetActive(plate);

            // HP scraps.
            ShowScraps(night ? boss.Hp : boss != null ? Mathf.Max(0, boss.Hp) : -1);

            // Lamps.
            LampsLit = boss != null ? boss.Lamps : NightLights.LampCount;
            if (boss == null || snapLamps)
            {
                for (int i = 0; i < _levels.Length; i++) SetLevel(i, i < NightLights.LampCount - LampsLit ? 0f : 1f);
            }
            else
            {
                // A lamp that is lit again (restore) comes back at once; going out is the fade in TickLamps.
                for (int i = 0; i < _levels.Length; i++)
                    if (i >= NightLights.LampCount - LampsLit && _levels[i] < 1f) SetLevel(i, 1f);
            }

            // Dragon body.
            if (night) EnsureBody(boss.Demands);
            if (_body != null) _body.SetActive(night);

            // Dawn (GOOD / TRUE).
            _dawn.SetActive(s != null && s.EndReason == RunEndReason.BossWon);
        }

        // ------------------------------------------------------------------ lamps

        private void TickLamps(float dt)
        {
            int off = NightLights.LampCount - LampsLit;
            for (int i = 0; i < _levels.Length; i++)
            {
                if (i >= off || _levels[i] <= 0f) continue;
                float next = LampFadeSeconds <= 0f ? 0f : Mathf.Max(0f, _levels[i] - dt / LampFadeSeconds);
                SetLevel(i, next);
            }
        }

        private void SetLevel(int lamp, float level)
        {
            _levels[lamp] = level;
            _lights?.SetLampLevel(lamp, level);
        }

        // ------------------------------------------------------------------ scraps

        /// <summary>
        /// Attached = index &lt; hp. A fall starts for the scraps between the new and the previous HP; a higher HP (new boss night)
        /// re-attaches at once. hp −1 = no boss night (all hidden).
        /// </summary>
        private void ShowScraps(int hp)
        {
            if (hp < 0)
            {
                for (int i = 0; i < ScrapTotal; i++) Hide(i);
                ScrapCount = 0;
                _hp = -1;
                return;
            }
            hp = Mathf.Clamp(hp, 0, ScrapTotal);
            if (_hp < 0 || hp > _hp)
            {
                for (int i = 0; i < ScrapTotal; i++)
                {
                    if (i < hp) Attach(i);
                    else Hide(i);
                }
            }
            else if (hp < _hp)
            {
                for (int i = hp; i < _hp; i++) _scrapFall[i] = 0f;   // keeps drawing while it falls
            }
            _hp = hp;
            ScrapCount = hp;
        }

        private void TickScraps(float dt)
        {
            for (int i = 0; i < ScrapTotal; i++)
            {
                if (_scrapFall[i] < 0f) continue;
                _scrapFall[i] += dt;
                float u = Mathf.Clamp01(_scrapFall[i] / ScrapFallSeconds);
                if (u >= 1f)
                {
                    Hide(i);
                    continue;
                }
                var go = _scraps[i];
                if (!go.activeSelf) go.SetActive(true);
                go.transform.localPosition = _scrapHome[i] + new Vector3(0f, -ScrapFallDistance * u * u, -0.08f * u);
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 160f * u);
            }
        }

        private void Attach(int i)
        {
            _scrapFall[i] = -1f;
            var go = _scraps[i];
            go.transform.localPosition = _scrapHome[i];
            go.transform.localRotation = Quaternion.Euler(0f, 180f, ScrapTilt(i));
            go.SetActive(true);
        }

        private void Hide(int i)
        {
            _scrapFall[i] = -1f;
            _scraps[i].SetActive(false);
        }

        private static float ScrapTilt(int i) => (i * 37 % 11 - 5) * 2f;   // a few degrees each, fixed

        /// <summary>Home of scrap i on the inner window frame: 0–4 top, 5–7 west, 8–10 east, 11 bottom.</summary>
        internal static Vector3 ScrapHome(int i)
        {
            float midX = (HoleMinX + HoleMaxX) * 0.5f;
            if (i < 5) return new Vector3(Mathf.Lerp(HoleMinX + 0.16f, HoleMaxX - 0.16f, i / 4f), HoleTop - Frame * 0.5f, FrameFaceZ);
            if (i < 8) return new Vector3(HoleMinX + Frame * 0.5f, Mathf.Lerp(HoleTop - 0.25f, HoleBottom + 0.25f, (i - 5) / 2f), FrameFaceZ);
            if (i < 11) return new Vector3(HoleMaxX - Frame * 0.5f, Mathf.Lerp(HoleTop - 0.25f, HoleBottom + 0.25f, (i - 8) / 2f), FrameFaceZ);
            return new Vector3(midX, HoleBottom + Frame * 0.5f, FrameFaceZ);
        }

        // ------------------------------------------------------------------ window shadow

        private void DrawShadow(string modelId)
        {
            if (modelId == _shadowMeshId) return;
            _shadowMeshId = modelId;
            var state = ModelCatalog.ReferenceState(modelId);
            Fit(state, PlateSize, PlateMargin, out _shadowScale, out _shadowOffset);
            BuildSilhouette(_shadowMesh, state, _shadowScale, _shadowOffset, RimWidth, _shadowFill);
        }

        /// <summary>
        /// Uniform scale + offset (plate-local metres) that fit the bounding box of <paramref name="state"/>'s facets into
        /// <paramref name="size"/> minus <paramref name="margin"/> on each side, centred. Empty state → scale 0.
        /// </summary>
        internal static void Fit(PaperState state, Vector2 size, float margin, out float scale, out Vector2 offset)
        {
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            foreach (var f in state.Facets)
                foreach (var p in f.World)
                {
                    minX = Math.Min(minX, p.X);
                    maxX = Math.Max(maxX, p.X);
                    minY = Math.Min(minY, p.Y);
                    maxY = Math.Max(maxY, p.Y);
                }
            if (!(maxX > minX) || !(maxY > minY))
            {
                scale = 0f;
                offset = Vector2.zero;
                return;
            }
            float w = (float)(maxX - minX), h = (float)(maxY - minY);
            scale = Mathf.Min((size.x - 2f * margin) / w, (size.y - 2f * margin) / h);
            offset = new Vector2(-(float)(minX + maxX) * 0.5f * scale, -(float)(minY + maxY) * 0.5f * scale);
        }

        /// <summary>
        /// Silhouette mesh in the xy plane (local, facing −z = the room): submesh 0 = every facet grown by <paramref name="rim"/> (the
        /// moonlit rim, z 0), submesh 1 = every facet as is (the dark fill, z −0.002, in front). Convex facets → fans; their union is
        /// the outline, so the rim shows only around the outer edge.
        /// </summary>
        internal static void BuildSilhouette(Mesh mesh, PaperState state, float scale, Vector2 offset, float rim, List<Vector2> fillOut)
        {
            var verts = new List<Vector3>();
            var cols = new List<Color>();
            var rimTris = new List<int>();
            var fillTris = new List<int>();
            fillOut?.Clear();
            foreach (var f in state.Facets)
            {
                int n = f.World.Count;
                if (n < 3) continue;
                var pts = new Vector2[n];
                for (int i = 0; i < n; i++) pts[i] = offset + scale * new Vector2((float)f.World[i].X, (float)f.World[i].Y);
                var grown = Grow(pts, rim);
                AddFan(verts, cols, rimTris, grown, 0f);
                AddFan(verts, cols, fillTris, pts, -0.002f);
                if (fillOut != null) fillOut.AddRange(pts);
            }
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(rimTris, 0, false);
            mesh.SetTriangles(fillTris, 1, false);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private static void AddFan(List<Vector3> verts, List<Color> cols, List<int> tris, Vector2[] pts, float z)
        {
            int b = verts.Count;
            foreach (var p in pts)
            {
                verts.Add(new Vector3(p.x, p.y, z));
                cols.Add(Color.white);
            }
            for (int i = 1; i < pts.Length - 1; i++)
            {
                tris.Add(b);
                tris.Add(b + i);
                tris.Add(b + i + 1);
            }
        }

        /// <summary>A convex polygon grown outwards by <paramref name="d"/> (mitred corners, the miter limited to 3 d).</summary>
        internal static Vector2[] Grow(Vector2[] pts, float d)
        {
            int n = pts.Length;
            float area = 0f;
            for (int i = 0; i < n; i++)
            {
                var a = pts[i];
                var b = pts[(i + 1) % n];
                area += a.x * b.y - b.x * a.y;
            }
            float sign = area >= 0f ? 1f : -1f;   // CCW: the outward normal of edge a→b is (dy, −dx)
            var outp = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                var prev = pts[(i + n - 1) % n];
                var cur = pts[i];
                var next = pts[(i + 1) % n];
                var n1 = OutNormal(prev, cur, sign);
                var n2 = OutNormal(cur, next, sign);
                var m = n1 + n2;
                if (m.sqrMagnitude < 1e-12f) m = n1.sqrMagnitude > 0f ? n1 : n2;
                m.Normalize();
                float cos = Vector2.Dot(m, n1.sqrMagnitude > 0f ? n1 : m);
                float len = d / Mathf.Max(1f / 3f, cos);
                outp[i] = cur + m * len;
            }
            return outp;
        }

        /// <summary>
        /// The window plate as a picture (ORIGAMI-054 fix, review W-1 — the boss HUD inset): <paramref name="width"/> ×
        /// <paramref name="height"/> pixels (row 0 = bottom, x right = the plate seen from the room) of the same
        /// <c>ModelCatalog.ReferenceState</c> outline the plate shows — the facets fitted by <see cref="Fit"/> (margin
        /// <paramref name="marginPx"/>, no rotation), the plate colour <see cref="PlateColor"/> everywhere except the moonlit rim
        /// (<see cref="RimColor"/>: the facets grown by <paramref name="rimPx"/> minus the facets, as <see cref="BuildSilhouette"/>).
        /// 3 × 3 samples per pixel. Unknown / empty model or a non-positive size → only the plate colour (or an empty array).
        /// </summary>
        internal static Color32[] RasterPlate(string modelId, int width, int height, float marginPx, float rimPx)
        {
            if (width <= 0 || height <= 0) return new Color32[0];
            var px = new Color32[width * height];
            Color32 plate = PlateColor, rimCol = RimColor;
            for (int i = 0; i < px.Length; i++) px[i] = plate;
            PaperState state = null;
            try { state = modelId != null ? ModelCatalog.ReferenceState(modelId) : null; }
            catch (Exception) { state = null; }
            if (state == null) return px;
            Fit(state, new Vector2(width, height), marginPx, out float scale, out Vector2 offset);
            if (!(scale > 0f)) return px;
            var fills = new List<Vector2[]>();
            var rims = new List<Vector2[]>();
            foreach (var f in state.Facets)
            {
                int n = f.World.Count;
                if (n < 3) continue;
                var pts = new Vector2[n];
                for (int i = 0; i < n; i++) pts[i] = offset + scale * new Vector2((float)f.World[i].X, (float)f.World[i].Y);
                fills.Add(pts);
                rims.Add(Grow(pts, rimPx));
            }
            const int S = 3;
            float hx = width * 0.5f, hy = height * 0.5f;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int rimHits = 0;
                    for (int sy = 0; sy < S; sy++)
                        for (int sx = 0; sx < S; sx++)
                        {
                            var p = new Vector2(x + (sx + 0.5f) / S - hx, y + (sy + 0.5f) / S - hy);
                            if (InsideAny(rims, p) && !InsideAny(fills, p)) rimHits++;
                        }
                    if (rimHits > 0) px[y * width + x] = Color32.Lerp(plate, rimCol, rimHits / (float)(S * S));
                }
            return px;
        }

        private static bool InsideAny(List<Vector2[]> polys, Vector2 p)
        {
            foreach (var poly in polys)
                if (InsideConvex(poly, p)) return true;
            return false;
        }

        /// <summary>Point in a convex polygon of either winding (edges count as inside).</summary>
        internal static bool InsideConvex(Vector2[] poly, Vector2 p)
        {
            int n = poly.Length, sign = 0;
            for (int i = 0; i < n; i++)
            {
                var a = poly[i];
                var b = poly[(i + 1) % n];
                float c = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
                if (c > 1e-6f) { if (sign < 0) return false; sign = 1; }
                else if (c < -1e-6f) { if (sign > 0) return false; sign = -1; }
            }
            return true;
        }

        private static Vector2 OutNormal(Vector2 a, Vector2 b, float sign)
        {
            var e = b - a;
            if (e.sqrMagnitude < 1e-14f) return Vector2.zero;
            e.Normalize();
            return new Vector2(e.y, -e.x) * sign;
        }

        // ------------------------------------------------------------------ dragon body

        private void EnsureBody(IReadOnlyList<string> demands)
        {
            string key = (demands != null ? string.Join(",", demands) : "") + (_forceFallback ? "|fallback" : "");
            if (key == _bodyKey && _body != null) return;
            _bodyKey = key;
            if (_body != null) Destroy(_body);
            foreach (var m in _bodyMeshes)
                if (m != null) Destroy(m);
            _bodyMeshes.Clear();
            BodyPieceCount = 0;

            _body = new GameObject("DragonBody");
            _body.transform.SetParent(transform, false);
            _body.transform.localPosition = BodyCentre;
            bool built = false;
            if (!_forceFallback)
            {
                try
                {
                    built = BuildStrungBody(demands);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[BossView] dragon body meshes failed, using the outline plate (cut order 3): " + e.Message);
                    built = false;
                }
            }
            if (!built)
            {
                for (int i = _body.transform.childCount - 1; i >= 0; i--) Destroy(_body.transform.GetChild(i).gameObject);
                BodyPieceCount = 0;
                BuildFallbackBody();
            }
            UsesFallbackBody = !built;
        }

        /// <summary>
        /// The spine (a thin paper strip along a gentle S, <see cref="BodySize"/> wide) and one paper piece per demand model from the
        /// head (first demand, largest, at the west end) to the tail. False when there is no model to string.
        /// </summary>
        private bool BuildStrungBody(IReadOnlyList<string> demands)
        {
            if (demands == null || demands.Count == 0) return false;
            var mats = _bodyMats;

            // Spine: 24 segments, y = 0.22 sin(…), 0.05 m wide, a little in front of the pieces' backs.
            const int segs = 24;
            var spine = new Mesh { name = "DragonSpine" };
            _bodyMeshes.Add(spine);
            var sv = new List<Vector3>();
            var sc = new List<Color>();
            var st = new List<int>();
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                var c = SpinePoint(t);
                float half = Mathf.Lerp(0.035f, 0.012f, t);
                sv.Add(new Vector3(c.x, c.y + half, 0.02f));
                sv.Add(new Vector3(c.x, c.y - half, 0.02f));
                sc.Add(Color.white);
                sc.Add(Color.white);
                if (i == segs) continue;
                int b = i * 2;
                st.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
            }
            spine.SetVertices(sv);
            spine.SetColors(sc);
            spine.SetTriangles(st, 0);
            spine.RecalculateBounds();
            _kit.Part("Spine", spine, _spineMat, Vector3.zero, Quaternion.identity, _body.transform, false);

            int count = Mathf.Min(demands.Count, 4);
            for (int i = 0; i < count; i++)
            {
                var model = ModelCatalog.Find(demands[i]);
                if (model == null) continue;
                var mesh = PaperMeshBuilder.NewMesh("DragonPiece" + i);
                _bodyMeshes.Add(mesh);
                float size = i == 0 ? 0.24f : 0.18f - 0.015f * i;   // half size (m) per paper unit
                float lean = (i % 2 == 0 ? 1f : -1f) * 12f;
                // Paper (x, y) → body plane (x, y); the layer height → towards the room (−z), so the top layer faces the window.
                PaperMeshBuilder.Build(mesh, model.ReferenceState.Facets, (x, z, y) => new Vector3((float)x * size, (float)z * size, -y * size),
                    false, true, 0f, new Color(0.12f, 0.13f, 0.2f, 0.6f));
                var at = SpinePoint(i / (float)Mathf.Max(1, count) * 0.85f);
                var go = _kit.Part("Piece" + i + "_" + model.Id, mesh, mats[0], new Vector3(at.x, at.y, 0f), Quaternion.Euler(0f, 0f, lean),
                    _body.transform, false);
                go.GetComponent<MeshRenderer>().sharedMaterials = mats;
                BodyPieceCount++;
            }
            return BodyPieceCount > 0;
        }

        /// <summary>Spine centre line in body-local metres for t ∈ [0, 1] (head west, tail east).</summary>
        internal static Vector2 SpinePoint(float t)
        {
            float x = Mathf.Lerp(-BodySize.x * 0.5f + 0.15f, BodySize.x * 0.5f - 0.05f, t);
            float y = 0.22f * Mathf.Sin(t * Mathf.PI * 2.2f + 0.4f) * (BodySize.y / 1.2f);
            return new Vector2(x, y);
        }

        /// <summary>Cut order 3: one plate = the window plate's dragon outline × <see cref="FallbackScale"/> (rim + dark fill).</summary>
        private void BuildFallbackBody()
        {
            var state = ModelCatalog.ReferenceState(ModelIds.Dragon);
            Fit(state, PlateSize, PlateMargin, out float scale, out _);
            scale *= FallbackScale;
            double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
            foreach (var f in state.Facets)
                foreach (var p in f.World)
                {
                    minX = Math.Min(minX, p.X);
                    maxX = Math.Max(maxX, p.X);
                    minY = Math.Min(minY, p.Y);
                    maxY = Math.Max(maxY, p.Y);
                }
            var offset = new Vector2(-(float)(minX + maxX) * 0.5f * scale, -(float)(minY + maxY) * 0.5f * scale);
            var mesh = new Mesh { name = "DragonOutline" };
            _bodyMeshes.Add(mesh);
            BuildSilhouette(mesh, state, scale, offset, RimWidth * FallbackScale, null);
            var go = _kit.Part("DragonOutline", mesh, _silhouetteMats[0], Vector3.zero, Quaternion.identity, _body.transform, false);
            go.GetComponent<MeshRenderer>().sharedMaterials = _silhouetteMats;
        }

        // ------------------------------------------------------------------ build

        private void Awake() => Build();

        private void Build()
        {
            if (_built) return;
            _built = true;
            _kit = new RoomKit(transform);
            for (int i = 0; i < ScrapTotal; i++) _scrapFall[i] = -1f;

            // Window plate + silhouette (unlit, no shadows).
            _plate = _kit.Card("SilhouettePlate", PlateSize, PlateCentre, Quaternion.identity, PlateColor, null);
            _shadowMesh = _kit.Track(new Mesh { name = "WindowSilhouette" });
            _silhouetteMats = new[] { _kit.Unlit(RimColor), _kit.Unlit(PlateColor) };
            _bodyMats = new[] { _kit.Unlit(BodyFront), _kit.Unlit(BodyBack), _kit.Unlit(Color.white) };
            _spineMat = _kit.Unlit(Spine);
            _shadow = _kit.Part("Silhouette", _shadowMesh, _silhouetteMats[0], PlateCentre + new Vector3(0f, 0f, -0.006f), Quaternion.identity,
                null, false);
            _shadow.GetComponent<MeshRenderer>().sharedMaterials = _silhouetteMats;

            _plate.SetActive(false);
            _shadow.SetActive(false);

            // HP scraps: lit paper quads facing the room (the quad's front is +z → turned 180°).
            var paper = _kit.Lit(ScrapColor);
            var quad = _kit.Track(MeshFactory.Quad(ScrapSize));
            for (int i = 0; i < ScrapTotal; i++)
            {
                _scrapHome[i] = ScrapHome(i);
                _scraps[i] = _kit.Part("Scrap" + (i + 1), quad, paper, _scrapHome[i], Quaternion.Euler(0f, 180f, ScrapTilt(i)), null, false);
                _scraps[i].SetActive(false);
            }

            // Dawn: the door light card (in front of the door leaf) and a soft pool on the floor in front of the door.
            _dawn = new GameObject("Dawn");
            _dawn.transform.SetParent(transform, false);
            var soft = _kit.Track(SoftPool());
            _kit.Card("DawnDoor", new Vector2(0.9f, 2.0f), DawnAt, Quaternion.identity, new Color(DawnColor.r, DawnColor.g, DawnColor.b, DawnAlpha),
                null, _dawn.transform);
            _kit.Card("DawnPool", new Vector2(1.3f, 1.8f), new Vector3(DawnAt.x, 0.004f, -2.1f), Quaternion.Euler(90f, 0f, 0f),
                new Color(DawnColor.r, DawnColor.g, DawnColor.b, DawnPoolAlpha), soft, _dawn.transform);
            _dawn.SetActive(false);
        }

        /// <summary>White texture, alpha strongest at the door edge (v = 0) and fading into the room (v = 1), soft at the sides.</summary>
        private static Texture2D SoftPool()
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false, true)
            {
                name = "DawnPool", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    float side = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.5f - Mathf.Abs(u - 0.5f)) / 0.3f));
                    float a = side * Mathf.SmoothStep(0f, 1f, 1f - v);   // the card's v runs away from the door (+z) after its 90° tilt
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private void OnDestroy()
        {
            foreach (var m in _bodyMeshes)
                if (m != null) Destroy(m);
            _bodyMeshes.Clear();
            _kit?.Dispose();
        }

        private static Color Hex(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
    }
}
