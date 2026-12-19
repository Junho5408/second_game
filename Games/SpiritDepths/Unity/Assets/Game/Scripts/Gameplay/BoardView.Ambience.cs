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
    /// 066 (WP5): what lives on top of the terrain —
    /// <list type="bullet">
    /// <item>P-49 creature stance: every picture stands <see cref="LiftAp"/> above its cell's bottom (floating species 2 ap more and a 1 ap
    /// bob over 1.2 s) on a black ellipse shadow that stays on the ground (moves, place drops, hops); lower rows in front, the same row by
    /// id (the actor's z), a boss behind every creature and item.</item>
    /// <item>P-47 ambient particles from visible source cells (moss: tall grass and water → spores, drip wall decorations → drops; kiln:
    /// ash → embers, vent wall decorations → dust), each source on its own clock; a source leaving the view fades its particles in 0.20 s.</item>
    /// <item>P-48 light: the hero's halo by light band (1.0 s change, flicker when dim / out), the screen edge darkness, and small halos of
    /// shown fire creatures and known springs.</item>
    /// </list>
    /// Presentation only: <see cref="FxRandom"/> and <see cref="Autotile.CellHash"/>, never a Core stream.
    /// </summary>
    public sealed partial class BoardView
    {
        // ------------------------------------------------------------------ P-49 constants

        /// <summary>P-49: the picture's bottom = the cell's bottom + 3 ap; floating species 2 ap higher with a 1 ap bob (Pulse 1.2 s).</summary>
        public const int LiftAp = 3, FloatLiftAp = 2, FloatBobAp = 1;

        public const float FloatBobSeconds = 1.2f;

        /// <summary>P-49 shadow: centre 3 ap above the cell's bottom; 10×3 ap (boss 20×5) at 0.45, floating 8×2 ap at 0.30.</summary>
        public const int ShadowCentreAp = 3;

        public const float CreatureShadowAlpha = 0.45f, FloatShadowAlpha = 0.30f;

        /// <summary>The species that float (P-49: 우레해파리, 도깨비불).</summary>
        public static readonly IReadOnlyList<string> FloatingSpecies = Array.AsReadOnly(new[] { "stormjelly", "foxfire" });

        /// <summary>P-49 / CONTENT §14: a boss is drawn behind every creature and item (inside steps 4–6 of §1.4).</summary>
        private const int BossOrder = BoardLayers.Item - 5;

        // ------------------------------------------------------------------ P-47 / P-48 constants

        /// <summary>P-47 mean seconds between two particles of one source: moss spore 4.0 (3–5), drip 1.5–2.5, kiln ember 1.2, vent 2.0;
        /// a source leaving the view fades its particles over 0.20 s.</summary>
        public const float SporeEvery = 4.0f, DripEveryMin = 1.5f, DripEveryMax = 2.5f, AshEmberEvery = 1.2f, VentEvery = 2.0f, AmbientFadeSeconds = 0.20f;

        /// <summary>P-48: the halo radius (cells), colour, centre alpha, flicker and corner darkness per light band; 1.0 s linear change;
        /// a new flicker value every 1/6 s; the edge darkness starts at 45 % of min(width, height) from the screen centre.</summary>
        public const float LightChangeSeconds = 1.0f, FlickerEvery = 1f / 6f, EdgeStart = 0.45f;

        /// <summary>P-48 small halos: fire creatures r 1.5 cells #FFB070 a 0.12, springs r 1.5 cells #9FE8FF a 0.15.</summary>
        public const float SmallHaloCells = 1.5f, FireHaloAlpha = 0.12f, SpringHaloAlpha = 0.15f;

        /// <summary>P-48: the phase-2 boss that glows like a fire creature (2페이즈 벼락종게).</summary>
        public const string GlowingPhase2Boss = "bellcrab";

        private static readonly Color32 FireGlow = FxColors.Hex(0xFFB070), SpringGlow = FxColors.Hex(0x9FE8FF);

        private struct HaloLook
        {
            public float Radius, Alpha, Edge, Flicker;
            public Color32 Colour;

            public static HaloLook Of(LightBand band)
            {
                switch (band)
                {
                    case LightBand.Dim: return new HaloLook { Radius = 2.5f, Colour = FxColors.Hex(0xE8C080), Alpha = 0.12f, Flicker = 0.03f, Edge = 0.25f };
                    case LightBand.Out: return new HaloLook { Radius = 1.5f, Colour = FxColors.Hex(0xC89060), Alpha = 0.08f, Flicker = 0.04f, Edge = 0.45f };
                    default: return new HaloLook { Radius = 3.5f, Colour = FxColors.Hex(0xFFE8B0), Alpha = 0.18f, Flicker = 0f, Edge = 0f };
                }
            }

            public static HaloLook Lerp(HaloLook a, HaloLook b, float u) => new HaloLook
            {
                Radius = Mathf.Lerp(a.Radius, b.Radius, u),
                Alpha = Mathf.Lerp(a.Alpha, b.Alpha, u),
                Edge = Mathf.Lerp(a.Edge, b.Edge, u),
                Flicker = Mathf.Lerp(a.Flicker, b.Flicker, u),
                Colour = Color32.Lerp(a.Colour, b.Colour, u),
            };
        }

        private enum AmbientKind
        {
            Spore,
            Drip,
            Ember,
            Vent,
        }

        private sealed class Emitter
        {
            public Pos Cell;
            public AmbientKind Kind;
            public float Left;
        }

        private readonly Dictionary<Pos, Emitter> _emitters = new Dictionary<Pos, Emitter>();
        private readonly HashSet<Pos> _emitterSeen = new HashSet<Pos>();
        private readonly List<Pos> _emitterGone = new List<Pos>();
        private readonly Dictionary<int, SpriteRenderer> _fireHalos = new Dictionary<int, SpriteRenderer>();
        private readonly Dictionary<Pos, SpriteRenderer> _springHalos = new Dictionary<Pos, SpriteRenderer>();
        private readonly List<int> _haloGone = new List<int>();
        private SpriteRenderer _heroHalo, _vignette;
        private Texture2D _vignetteTex;
        private Sprite _vignetteSprite;
        private float _vignetteAspect;
        private LightBand _band;
        private bool _bandKnown, _haloFresh;
        private HaloLook _haloFrom, _haloTo, _halo;
        private float _haloAge = LightChangeSeconds, _flickerClock, _flicker;

        // ------------------------------------------------------------------ queries (tests)

        /// <summary>P-48: the light band the halo is moving to (the last band set).</summary>
        public LightBand LightBandShown => _band;

        /// <summary>P-48: the hero halo's radius in cells now.</summary>
        public float HaloRadiusCells => _halo.Radius;

        /// <summary>P-48: the hero halo's centre alpha now (the band's a with the flicker).</summary>
        public float HaloAlpha => Mathf.Max(0f, _halo.Alpha + _flicker);

        /// <summary>P-48: the hero halo's colour now.</summary>
        public Color32 HaloColour => _halo.Colour;

        /// <summary>P-48: the screen edge darkness at the corners now (0 normal, 0.25 dim, 0.45 out).</summary>
        public float EdgeDarkAlpha => _halo.Edge;

        /// <summary>
        /// P-48: the edge darkness alpha at a screen point (pixels) of a screen <paramref name="screenSize"/>: 0 inside 45 % of
        /// min(width, height) from the centre, rising linearly to <see cref="EdgeDarkAlpha"/> at the corners.
        /// </summary>
        public float EdgeDarkAt(Vector2 screenPoint, Vector2 screenSize) => _halo.Edge * EdgeRamp(screenPoint, screenSize);

        /// <summary>P-48: a small halo is drawn on a shown creature (fire creatures, the phase-2 bell crab).</summary>
        public bool HaloShownFor(int creatureId) => _fireHalos.TryGetValue(creatureId, out SpriteRenderer r) && r.enabled;

        /// <summary>P-48: a spring halo is drawn on a known spring cell.</summary>
        public bool SpringHaloAt(Pos cell) => _springHalos.TryGetValue(cell, out SpriteRenderer r) && r.enabled;

        /// <summary>P-47: ambient sources (visible cells) running now.</summary>
        public int AmbientSourceCount => _emitters.Count;

        /// <summary>P-49: the creature's shadow centre (world units); not shown → null.</summary>
        public Vector2? ShadowCentre(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a) || a.ShadowR == null || !a.ShadowR.enabled) return null;
            return a.ShadowR.transform.localPosition;
        }

        /// <summary>P-49: creature shadows drawn now.</summary>
        public int CreatureShadowCount
        {
            get
            {
                int n = 0;
                foreach (Actor a in _actors.Values)
                {
                    if (a.ShadowR != null && a.ShadowR.enabled) n++;
                }
                return n;
            }
        }

        /// <summary>
        /// P-49: the lift of a shown creature's picture above its cell's bottom-aligned rest, in ap (3, floating 5–6) — the lift the
        /// picture was last <b>drawn</b> with (the cached <c>LiftNow</c> of its last placement, the one the P-57 marker and the halos use);
        /// not shown → 0. Read-only (093, review 093 F-1): it does not recompute the bob, so a read after <see cref="Tick"/> advanced the
        /// board clock still matches the transform placed earlier in that frame, and it never changes the board state.
        /// </summary>
        public float LiftOf(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) ? a.LiftNow * CellPixels : 0f;

        // ------------------------------------------------------------------ P-49

        /// <summary>A floating species (P-49), cached on the actor per species id (review 066 R-6: no enumerator per frame).</summary>
        private static bool Floats(Actor a)
        {
            if (ReferenceEquals(a.FloatsFor, a.SpeciesId)) return a.FloatsCached;
            bool floats = false;
            for (int i = 0; a.SpeciesId != null && i < FloatingSpecies.Count && !floats; i++)
                floats = string.Equals(FloatingSpecies[i], a.SpeciesId, StringComparison.Ordinal);
            a.FloatsFor = a.SpeciesId;
            a.FloatsCached = floats;
            return floats;
        }

        /// <summary>The picture's lift in ap (whole ap): 3, a floating species 5 + the 1 ap bob.</summary>
        private float PictureLift(Actor a)
        {
            float lift = LiftAp;
            if (Floats(a))
            {
                double x = a.Id * 0.37;
                float phase = (float)(x - Math.Floor(x)) * FloatBobSeconds;
                lift += FloatLiftAp + Mathf.Round(FloatBobAp * Ease.Pulse(_boardClock + phase, FloatBobSeconds));
            }
            a.LiftNow = lift / CellPixels;
            return lift;
        }

        /// <summary>Same row: the larger id in front (P-49) — a slightly nearer z (sprites of one sorting order sort by depth).</summary>
        private static float ActorZ(int id) => -(id & 0x3FFF) * 0.0001f;

        private void PlaceShadow(Actor a)
        {
            if (a.ShadowR == null)
            {
                a.ShadowR = NewRenderer("CreatureShadow", BoardLayers.CreatureShadow);
                a.ShadowR.color = new Color(0f, 0f, 0f, CreatureShadowAlpha);
            }
            bool floats = Floats(a);
            Sprite shape = a.Boss ? ShadowSprite(2, 20, 5) : floats ? ShadowSprite(1, 8, 2) : ShadowSprite(0, 10, 3);
            if (a.ShadowR.sprite != shape) a.ShadowR.sprite = shape;   // review 066 R-6: made once, assigned when it changes
            int order = a.Boss ? BossOrder - 1 : BoardLayers.CreatureShadow;
            if (a.ShadowR.sortingOrder != order) a.ShadowR.sortingOrder = order;
            float alpha = (floats ? FloatShadowAlpha : CreatureShadowAlpha) * (a.Renderer != null ? a.Renderer.color.a : 1f);
            a.ShadowR.color = new Color(0f, 0f, 0f, alpha);
            // On the ground: the move's position (a.Pos), never the hop, lunge, flinch, place drop or lift.
            a.ShadowR.transform.localPosition = new Vector3(a.Pos.x, a.Pos.y - 0.5f + ShadowCentreAp / (float)CellPixels, 0f);
            a.ShadowR.enabled = a.Go.activeSelf;
        }

        /// <summary>Review 066 R-4: a released actor's fire halo goes out at once (the end-of-step sync then drops it).</summary>
        private void HideHalo(int id)
        {
            if (_fireHalos.TryGetValue(id, out SpriteRenderer r) && r != null) r.enabled = false;
        }

        private void HideShadow(Actor a)
        {
            if (a.ShadowR != null) a.ShadowR.enabled = false;
        }

        private readonly Sprite[] _shadowSprites = new Sprite[3];

        /// <summary>The shadow ellipse of a kind (0 standing, 1 floating, 2 boss), made once (review 066 R-6).</summary>
        private Sprite ShadowSprite(int kind, int w, int h)
        {
            if (_shadowSprites[kind] == null) _shadowSprites[kind] = Ellipse(w, h);
            return _shadowSprites[kind];
        }

        /// <summary>A white ellipse w × h (shadows), cached by the sprite bank.</summary>
        private Sprite Ellipse(int w, int h)
        {
            var px = new uint[w * h];
            float rx = w / 2f, ry = h / 2f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - rx) / rx, dy = (y + 0.5f - ry) / ry;
                    px[y * w + x] = dx * dx + dy * dy <= 1f ? 0xFFFFFFFFu : 0u;
                }
            }
            return _sprites.FromPixels("shadow_" + w + "x" + h, w, h, px);
        }

        // ------------------------------------------------------------------ sync

        /// <summary>The end-of-step part: the light band (snap on the first world), ambient sources, small halos.</summary>
        private void SyncAmbience(World w)
        {
            LightBand band = w.Light <= 0 ? LightBand.Out : w.Light <= w.Content.Balance.Get("lightDim") ? LightBand.Dim : LightBand.Normal;
            SetLightBand(band);
            SyncEmitters(w);
            SyncHalos(w);
        }

        /// <summary>
        /// P-48: the hero's halo moves to the band's radius, colour, alpha and edge darkness over 1.0 s (Linear) from what it shows now; the
        /// first band after a hidden board snaps. Called by the light event's playback (LightChanged) and by the end-of-step sync.
        /// </summary>
        public void SetLightBand(LightBand band)
        {
            if (_bandKnown && band == _band) return;
            HaloLook target = HaloLook.Of(band);
            if (!_bandKnown)
            {
                _halo = _haloFrom = _haloTo = target;
                _haloAge = LightChangeSeconds;
            }
            else
            {
                _haloFrom = _halo;
                _haloTo = target;
                _haloAge = 0f;
                _haloFresh = true;
            }
            _band = band;
            _bandKnown = true;
        }

        private void SyncEmitters(World w)
        {
            _emitterSeen.Clear();
            FloorState f = w.Floor;
            bool kiln = _palette == "kiln";
            for (int i = 0; i < _shade.Length; i++)
            {
                if (_shade[i] != 2) continue;
                Pos p = f.Grid.PosOf(i);
                Tile t = f.Grid[p];
                AmbientKind kind;
                if (!kiln && (t == Tile.TallGrass || t == Tile.Water)) kind = AmbientKind.Spore;
                else if (kiln && t == Tile.Ash) kind = AmbientKind.Ember;
                else if (DrawTile(p) == Tile.Wall && IsFace(p) && Autotile.WallDecoration(Autotile.CellHash(_runSeed, f.Number, p.X, p.Y)) ==
                         (kiln ? Autotile.KilnVentDecoration : Autotile.MossDripDecoration))
                    kind = kiln ? AmbientKind.Vent : AmbientKind.Drip;
                else continue;
                _emitterSeen.Add(p);
                if (_emitters.TryGetValue(p, out Emitter e) && e.Kind == kind) continue;
                uint h = Autotile.CellHash(_runSeed, f.Number, p.X, p.Y);
                _emitters[p] = new Emitter { Cell = p, Kind = kind, Left = (h % 1000u) / 1000f * Period(kind, 0.5f) };
            }
            _emitterGone.Clear();
            foreach (Pos p in _emitters.Keys)
            {
                if (!_emitterSeen.Contains(p)) _emitterGone.Add(p);
            }
            foreach (Pos p in _emitterGone)
            {
                _emitters.Remove(p);
                Particles.FadeCell(p, AmbientFadeSeconds);
            }
        }

        private static float Period(AmbientKind kind, float u)
        {
            switch (kind)
            {
                case AmbientKind.Spore: return SporeEvery - 1f + 2f * u;
                case AmbientKind.Drip: return DripEveryMin + (DripEveryMax - DripEveryMin) * u;
                case AmbientKind.Ember: return AshEmberEvery;
                default: return VentEvery;
            }
        }

        private readonly HashSet<Pos> _springSeen = new HashSet<Pos>();
        private readonly List<Pos> _springGone = new List<Pos>();

        private void SyncHalos(World w)
        {
            _haloGone.Clear();
            foreach (KeyValuePair<int, SpriteRenderer> kv in _fireHalos)
            {
                if (!_actors.TryGetValue(kv.Key, out Actor a) || !Glows(a)) _haloGone.Add(kv.Key);
            }
            foreach (int id in _haloGone)
            {
                UnityEngine.Object.Destroy(_fireHalos[id].gameObject);
                _fireHalos.Remove(id);
            }
            foreach (Actor a in _actors.Values)
            {
                if (!Glows(a) || _fireHalos.ContainsKey(a.Id)) continue;
                SpriteRenderer r = NewRenderer("FireHalo", BoardLayers.AboveFog + 1);
                r.sprite = HaloSprite();
                _fireHalos[a.Id] = r;
            }
            FloorState f = w.Floor;
            HashSet<Pos> springs = _springSeen;
            springs.Clear();
            for (int i = 0; i < _shade.Length; i++)
            {
                if (_shade[i] == 0) continue;
                Pos p = f.Grid.PosOf(i);
                if (f.Grid[p] != Tile.Spring) continue;
                springs.Add(p);
                if (_springHalos.ContainsKey(p)) continue;
                SpriteRenderer r = NewRenderer("SpringHalo", BoardLayers.AboveFog + 1);
                r.sprite = HaloSprite();
                r.color = new Color(SpringGlow.r / 255f, SpringGlow.g / 255f, SpringGlow.b / 255f, SpringHaloAlpha);
                Size(r, CellCenter(p), SmallHaloCells);
                _springHalos[p] = r;
            }
            List<Pos> dry = _springGone;
            dry.Clear();
            foreach (Pos p in _springHalos.Keys)
            {
                if (!springs.Contains(p)) dry.Add(p);
            }
            foreach (Pos p in dry)
            {
                UnityEngine.Object.Destroy(_springHalos[p].gameObject);
                _springHalos.Remove(p);
            }
        }

        private static bool Glows(Actor a) =>
            string.Equals(a.ElementId, "fire", StringComparison.Ordinal) ||
            (a.Boss && a.Phase >= 2 && string.Equals(a.SpeciesId, GlowingPhase2Boss, StringComparison.Ordinal));

        // ------------------------------------------------------------------ tick

        private void TickAmbience(float dt)
        {
            TickHalo(dt);
            TickEmitters(dt);
        }

        private void TickEmitters(float dt)
        {
            if (_emitters.Count == 0 || World?.Floor == null) return;
            foreach (Emitter e in _emitters.Values)
            {
                e.Left -= dt;
                for (int guard = 0; e.Left <= 0f && guard < 8; guard++)
                {
                    Emit(e);
                    e.Left += Period(e.Kind, FxRandom.Range(0f, 1f));
                }
            }
        }

        private void Emit(Emitter e)
        {
            Vector2 c = CellCenter(e.Cell);
            switch (e.Kind)
            {
                case AmbientKind.Spore:
                    Particles.Burst(ParticleSpec.Spore, c + new Vector2(FxRandom.Range(-0.4f, 0.4f), FxRandom.Range(-0.35f, 0.2f)), 1, true, e.Cell);
                    break;
                case AmbientKind.Ember:
                    Particles.Burst(ParticleSpec.KilnEmber, c + new Vector2(FxRandom.Range(-0.35f, 0.35f), FxRandom.Range(-0.3f, 0f)), 1, true, e.Cell);
                    break;
                case AmbientKind.Vent:
                    Particles.Burst(ParticleSpec.VentDust, c + new Vector2(FxRandom.Range(-0.2f, 0.2f), 0.1f), 1, true, e.Cell);
                    break;
                case AmbientKind.Drip:
                {
                    // A drop from the face's foot falls 6 ap (WallDrip: gravity 80 ap/s², 0.39 s) onto the cell below; water there ripples.
                    Particles.Burst(ParticleSpec.WallDrip, new Vector2(c.x + FxRandom.Range(-0.3f, 0.3f), c.y - 0.5f + 6f / CellPixels), 1, true, e.Cell);
                    Pos below = South(e.Cell);
                    if (IsWaterCell(below)) RippleAfterDrip(below);
                    break;
                }
            }
        }

        /// <summary>
        /// The drop's ripple when it lands on water (P-44). 089 (CODING_CONVENTION §3): its own method, so the lambda's closure is made
        /// only for a drop over water — inside <see cref="Emit"/> the compiler made the closure at the method's start, on every ambient
        /// spawn (32 bytes each, spores too).
        /// </summary>
        private void RippleAfterDrip(Pos below)
        {
            AddFx("drip_fall", null, BoardLayers.Effect, ParticleSpec.WallDrip.LifeMax, null).OnEnd = () => Ripple(below, false);
        }

        private void TickHalo(float dt)
        {
            if (_haloFresh) _haloFresh = false;
            else if (_haloAge < LightChangeSeconds) _haloAge += dt;
            float u = _haloAge + 1e-5f >= LightChangeSeconds ? 1f : Mathf.Clamp01(_haloAge / LightChangeSeconds);
            _halo = HaloLook.Lerp(_haloFrom, _haloTo, u);
            _flickerClock += dt;
            if (_flickerClock >= FlickerEvery)
            {
                _flickerClock -= FlickerEvery * Mathf.Floor(_flickerClock / FlickerEvery);
                _flicker = _halo.Flicker > 0f ? FxRandom.Range(-_halo.Flicker, _halo.Flicker) : 0f;
            }
            if (_halo.Flicker <= 0f) _flicker = 0f;
            Creature hero = World?.Hero;
            bool show = _bandKnown && hero != null && _actors.ContainsKey(hero.Id);
            if (show && _heroHalo == null)
            {
                _heroHalo = NewRenderer("HeroHalo", BoardLayers.AboveFog);
                _heroHalo.sprite = HaloSprite();
            }
            if (_heroHalo != null)
            {
                _heroHalo.enabled = show;
                if (show)
                {
                    Actor a = _actors[hero.Id];
                    Size(_heroHalo, (Vector2)a.Pos + new Vector2(0f, a.LiftNow), _halo.Radius);
                    _heroHalo.color = new Color(_halo.Colour.r / 255f, _halo.Colour.g / 255f, _halo.Colour.b / 255f, HaloAlpha);
                }
            }
            foreach (KeyValuePair<int, SpriteRenderer> kv in _fireHalos)
            {
                if (kv.Value == null) continue;
                if (!_actors.TryGetValue(kv.Key, out Actor a))
                {
                    kv.Value.enabled = false;   // review 066 R-4: released mid-step (faint, fade, teleport out) — no glow left behind
                    continue;
                }
                Size(kv.Value, (Vector2)a.Pos + new Vector2(0f, a.LiftNow), SmallHaloCells);
                kv.Value.color = new Color(FireGlow.r / 255f, FireGlow.g / 255f, FireGlow.b / 255f, FireHaloAlpha * a.Renderer.color.a);
                kv.Value.enabled = a.Go.activeSelf;
            }
            TickVignette();
        }

        private const int HaloPixels = 48;

        /// <summary>A white disc whose alpha falls linearly from 1 at the centre to 0 at its edge (tinted by the renderer).</summary>
        private Sprite _haloSprite;

        private Sprite HaloSprite()
        {
            if (_haloSprite != null) return _haloSprite;
            var px = new uint[HaloPixels * HaloPixels];
            float r = HaloPixels / 2f;
            for (int y = 0; y < HaloPixels; y++)
            {
                for (int x = 0; x < HaloPixels; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float k = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / r);
                    px[y * HaloPixels + x] = 0xFFFFFF00u | (uint)Mathf.RoundToInt(k * 255f);
                }
            }
            _haloSprite = _sprites.FromPixels("halo_disc", HaloPixels, HaloPixels, px);
            return _haloSprite;
        }

        /// <summary>Places a halo renderer at a centre with a radius in cells.</summary>
        private static void Size(SpriteRenderer r, Vector2 centre, float radiusCells)
        {
            float k = 2f * radiusCells / (HaloPixels / (float)CellPixels);
            r.transform.localPosition = new Vector3(centre.x, centre.y, 0f);
            r.transform.localScale = new Vector3(k, k, 1f);
        }

        private static float EdgeRamp(Vector2 p, Vector2 size)
        {
            if (size.x <= 0f || size.y <= 0f) return 0f;
            float start = EdgeStart * Mathf.Min(size.x, size.y), corner = 0.5f * Mathf.Sqrt(size.x * size.x + size.y * size.y);
            float d = Vector2.Distance(p, size / 2f);
            return corner <= start ? 0f : Mathf.Clamp01((d - start) / (corner - start));
        }

        /// <summary>The edge darkness: a bilinear ramp texture under the board camera (a child of it), alpha = <see cref="EdgeDarkAlpha"/>.</summary>
        private void TickVignette()
        {
            Camera cam = ViewCamera;
            if (cam == null || !cam.orthographic) return;
            float h = 2f * cam.orthographicSize, aspect = cam.aspect > 0f ? cam.aspect : 16f / 9f, w = h * aspect;
            if (_vignette == null)
            {
                var go = new GameObject("EdgeDarkness");
                go.transform.SetParent(cam.transform, false);
                go.transform.localPosition = new Vector3(0f, 0f, 10f);
                _vignette = go.AddComponent<SpriteRenderer>();
                _vignette.sortingOrder = BoardLayers.AboveFog + 5;
            }
            if (_vignetteTex == null || Mathf.Abs(_vignetteAspect - aspect) > 0.01f)
            {
                if (_vignetteSprite != null) UnityEngine.Object.Destroy(_vignetteSprite);
                if (_vignetteTex != null) UnityEngine.Object.Destroy(_vignetteTex);
                const int th = 36;
                int tw = Mathf.Clamp(Mathf.RoundToInt(th * aspect), 8, 128);
                _vignetteTex = NewTexture("EdgeDarkness", tw, th, FilterMode.Bilinear);
                var px = new Color32[tw * th];
                var size = new Vector2(tw, th);
                for (int y = 0; y < th; y++)
                {
                    for (int x = 0; x < tw; x++) px[y * tw + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(255f * EdgeRamp(new Vector2(x + 0.5f, y + 0.5f), size)));
                }
                _vignetteTex.SetPixels32(px);
                _vignetteTex.Apply(false);
                _vignetteSprite = Sprite.Create(_vignetteTex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), 1f);
                _vignetteSprite.hideFlags = HideFlags.HideAndDontSave;
                _vignette.sprite = _vignetteSprite;
                _vignetteAspect = aspect;
            }
            _vignette.transform.localScale = new Vector3(w / _vignetteTex.width, h / _vignetteTex.height, 1f);
            _vignette.color = new Color(1f, 1f, 1f, _halo.Edge);
            _vignette.enabled = _bandKnown && World != null && _halo.Edge > 0f;
        }

        // ------------------------------------------------------------------ teardown

        private void HideAmbience()
        {
            foreach (Pos p in _emitters.Keys) Particles.FadeCell(p, AmbientFadeSeconds);
            _emitters.Clear();
            foreach (SpriteRenderer r in _fireHalos.Values) if (r != null) UnityEngine.Object.Destroy(r.gameObject);
            _fireHalos.Clear();
            foreach (SpriteRenderer r in _springHalos.Values) if (r != null) UnityEngine.Object.Destroy(r.gameObject);
            _springHalos.Clear();
            if (_heroHalo != null) _heroHalo.enabled = false;
            if (_vignette != null) _vignette.enabled = false;
            _bandKnown = false;
        }

        private void ReleaseAmbience()
        {
            HideAmbience();
            if (_vignette != null) UnityEngine.Object.Destroy(_vignette.gameObject);
            if (_vignetteSprite != null) UnityEngine.Object.Destroy(_vignetteSprite);
            if (_vignetteTex != null) UnityEngine.Object.Destroy(_vignetteTex);
            _vignette = null;
            _vignetteSprite = null;
            _vignetteTex = null;
        }

        private sealed partial class Actor
        {
            // 066 (P-49)
            public SpriteRenderer ShadowR;
            public float LiftNow;
            public string FloatsFor;
            public bool FloatsCached;
        }
    }
}
