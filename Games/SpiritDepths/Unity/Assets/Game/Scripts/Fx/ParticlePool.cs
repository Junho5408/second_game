using System;
using System.Collections.Generic;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Fx
{
    /// <summary>One live particle as tests see it (IC-21b). Position in world units, velocity in ap per second; size = width,
    /// <see cref="HeightAp"/> its height (a drip is 1×2 ap, review 060 L-4).</summary>
    public readonly struct ParticleView
    {
        public ParticleView(string kind, Vector2 position, Vector2 velocity, float alpha, int sizeAp, bool ambient, Pos? sourceCell)
            : this(kind, position, velocity, alpha, sizeAp, sizeAp, ambient, sourceCell)
        {
        }

        public ParticleView(string kind, Vector2 position, Vector2 velocity, float alpha, int sizeAp, int heightAp, bool ambient, Pos? sourceCell)
        {
            HeightAp = heightAp;
            Kind = kind;
            Position = position;
            Velocity = velocity;
            Alpha = alpha;
            SizeAp = sizeAp;
            Ambient = ambient;
            SourceCell = sourceCell;
        }

        public string Kind { get; }
        public Vector2 Position { get; }
        public Vector2 Velocity { get; }
        public float Alpha { get; }
        public int SizeAp { get; }
        public int HeightAp { get; }
        public bool Ambient { get; }
        public Pos? SourceCell { get; }
    }

    /// <summary>
    /// P-10 particles on the board (IC-21b, 060): SpriteRenderers in world space (<c>BoardLayers.Effect</c>), pooled. Caps (§1.7):
    /// <see cref="CombatCap"/> combat/status, <see cref="AmbientCap"/> ambient — over the cap the oldest of that group goes. Direction,
    /// speed, size and life come from <see cref="FxRandom"/> (never a Core roll). A burst made during a frame's playback is not aged by
    /// the same frame's <see cref="Tick"/> (its first view is the start state).
    /// <para>
    /// Shapes (077, P-10 "065가 3×3 이상 모양을 그리면 그것을 쓴다"): a 3×3 cross particle draws 065's <c>fx_sparkle</c> when the bank has
    /// it — frame by the particle's age for the cross → dot fade (<see cref="SparkleFrameAt"/>: 0 cross, 1 dimmer cross, 2 dot) —
    /// and a 3×3 heart draws <c>fx_heart</c>; both pictures are white based and take the particle colour from the renderer (the
    /// use colour). Without them the code patterns (cross, heart, 1×1 dot) stay. Sprites are resolved once and cached (no per-frame
    /// lookup or allocation, CODING_CONVENTION §3); a torn-down bank makes them again.
    /// </para>
    /// </summary>
    public sealed class ParticlePool
    {
        public const int CombatCap = 96, AmbientCap = 48;
        public const int SortingOrder = 700;   // BoardLayers.Effect (Gameplay) — kept here so Fx needs no Gameplay reference

        private const float Ap = 1f / 16f;

        private readonly Transform _parent;
        private readonly SpriteBank _sprites;
        private readonly FxRandom _random;
        private readonly List<Particle> _live = new List<Particle>();
        private readonly List<SpriteRenderer> _free = new List<SpriteRenderer>();
        private readonly List<ParticleView> _views = new List<ParticleView>();
        private bool _viewsDirty = true;

        // 077: the shape sprites, resolved once (art from the bank or the code patterns); Unity "== null" → made again.
        private readonly int _sparkleArtFrames;
        private readonly bool _heartArt;
        private readonly Sprite[] _sparkle = new Sprite[3];
        private Sprite _heart, _cross3, _heart3, _px1;

        public ParticlePool(Transform parent, SpriteBank sprites, FxRandom random)
        {
            _parent = parent;
            _sprites = sprites ?? new SpriteBank(null);
            _random = random ?? new FxRandom(1UL);
            _sparkleArtFrames = Math.Min(_sparkle.Length, _sprites.FrameCount(SpriteKeys.FxSparkle));
            _heartArt = _sprites.Has(SpriteKeys.FxHeart);
        }

        /// <summary>
        /// 077 (DS-33 / DECISIONS 065 ruling, review 065 proposal): the <c>fx_sparkle</c> frame of a cross particle with the
        /// cross → dot fade at life fraction <paramref name="u"/> (age / life): 0 = cross for u &lt; 0.5, 1 = dimmer cross for
        /// 0.5 ≤ u &lt; 0.65, 2 = dot until 0.8 (then the particle is gone). Other fades keep frame 0.
        /// </summary>
        public static int SparkleFrameAt(ParticleFade fade, float u)
        {
            if (fade != ParticleFade.CrossToDot || u < 0.5f) return 0;
            return u < 0.65f ? 1 : 2;
        }

        public int CombatCount { get; private set; }

        public int AmbientCount { get; private set; }

        /// <summary>Particles made so far (also those a cap removed later) — P-47 AC-01 "생성 수".</summary>
        public int CombatSpawned { get; private set; }

        public int AmbientSpawned { get; private set; }

        /// <summary>Live particles (tests: start velocity, kind, count). <see cref="ParticleView.SizeAp"/> is the size drawn: on the
        /// <c>fx_sparkle</c> art path (081, review 077 W-G) 3 for frames 0 and 1 (the crosses) and 1 for frame 2 (the dot); otherwise the
        /// code pattern's size.</summary>
        public IReadOnlyList<ParticleView> Live
        {
            get
            {
                if (_viewsDirty)
                {
                    _views.Clear();
                    foreach (Particle p in _live)
                    {
                        int size = DrawnSize(p);
                        _views.Add(new ParticleView(p.Spec.Kind, p.Pos, p.Vel, p.Alpha, size, p.Spec.HeightOf(size), p.Ambient, p.Source));
                    }
                    _viewsDirty = false;
                }
                return _views;
            }
        }

        /// <summary>How many live particles of a kind (tests).</summary>
        public int CountOf(string kind)
        {
            int n = 0;
            foreach (Particle p in _live)
            {
                if (string.Equals(p.Spec.Kind, kind, StringComparison.Ordinal)) n++;
            }
            return n;
        }

        /// <summary>Spawned so far per kind (tests, P-15 AC-02).</summary>
        public int SpawnedOf(string kind) => _spawnedByKind.TryGetValue(kind, out int n) ? n : 0;

        private readonly Dictionary<string, int> _spawnedByKind = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>
        /// <paramref name="count"/> particles of <paramref name="spec"/> at <paramref name="worldPos"/>; directions in the spec's fan.
        /// Over the cap the oldest of the same group (combat / ambient) is removed. spec null or count ≤ 0 → nothing.
        /// </summary>
        public void Burst(ParticleSpec spec, Vector2 worldPos, int count, bool ambient = false, Pos? sourceCell = null)
        {
            if (spec == null || count <= 0) return;
            for (int i = 0; i < count; i++)
            {
                float speed = _random.Range(spec.SpeedMin, spec.SpeedMax);
                float half = spec.ArcWidthDeg / 2f;
                float deg = spec.ArcCenterDeg + (half > 0f ? _random.Range(-half, half) : 0f);
                if (spec.BothSides && _random.Range(0f, 1f) < 0.5f) deg = 180f - deg;   // leaf: east or west fan
                float rad = deg * Mathf.PI / 180f;
                int size = spec.SmallChance > 0f && _random.Range(0f, 1f) < spec.SmallChance ? spec.SmallSizeAp : spec.SizeAp;
                float life = _random.Range(spec.LifeMin, spec.LifeMax);
                Color32 colour = spec.AltColor.HasValue && (i & 1) == 1 ? spec.AltColor.Value : spec.Color;
                Particle p = NewParticle(spec, worldPos, new Vector2(Mathf.Cos(rad) * speed, Mathf.Sin(rad) * speed), size,
                    life > 0f ? life : 0.01f, colour, ambient, sourceCell);
                _live.Add(p);
                if (ambient)
                {
                    AmbientCount++;
                    AmbientSpawned++;
                }
                else
                {
                    CombatCount++;
                    CombatSpawned++;
                }
                _spawnedByKind[spec.Kind] = SpawnedOf(spec.Kind) + 1;
                Draw(p);
                Trim(ambient);
            }
            _viewsDirty = true;
        }

        /// <summary>
        /// 064: one combat particle of <paramref name="spec"/> at <paramref name="worldPos"/> with a given velocity (ap per second, y up)
        /// instead of the spec's fan — converging souls (P-33 evolve, P-35 warp), sparkles in a column (P-34). Same cap rules as
        /// <see cref="Burst"/>; <paramref name="life"/> ≤ 0 → the spec's life range.
        /// </summary>
        public void EmitAt(ParticleSpec spec, Vector2 worldPos, Vector2 velocity, float life = 0f)
        {
            if (spec == null) return;
            if (life <= 0f) life = _random.Range(spec.LifeMin, spec.LifeMax);
            Particle p = NewParticle(spec, worldPos, velocity, spec.SizeAp, life > 0f ? life : 0.01f, spec.Color, false, null);
            _live.Add(p);
            CombatCount++;
            CombatSpawned++;
            _spawnedByKind[spec.Kind] = SpawnedOf(spec.Kind) + 1;
            Draw(p);
            Trim(false);
            _viewsDirty = true;
        }

        /// <summary>066: ambient particles that came from <paramref name="cell"/> fade out over <paramref name="seconds"/> (P-47 0.20 s).</summary>
        public void FadeCell(Pos cell, float seconds)
        {
            foreach (Particle p in _live)
            {
                if (!p.Ambient || !p.Source.HasValue || p.Source.Value != cell || p.FadeOut > 0f) continue;
                p.FadeOut = seconds > 0f ? seconds : 1e-4f;
                p.FadeLeft = p.FadeOut;
            }
        }

        /// <summary>
        /// P-10 hit sparks: n = clamp(round(9 × √(damage / maxHp)), 2, 9), round half up; matchup &gt; 100 → +3 (≤ 12), &lt; 100 → −1
        /// (≥ 2). damage ≤ 0 or maxHp ≤ 0 → 2.
        /// </summary>
        public static int HitSparkCount(int damage, int maxHp, int matchup)
        {
            int n = 2;
            if (damage > 0 && maxHp > 0)
            {
                double v = 9.0 * Math.Sqrt(damage / (double)maxHp);
                n = (int)Math.Floor(v + 0.5 + 1e-9);
                n = Math.Max(2, Math.Min(9, n));
            }
            if (matchup > 100) n = Math.Min(12, n + 3);
            else if (matchup < 100) n = Math.Max(2, n - 1);
            return n;
        }

        public void Tick(float dt)
        {
            if (dt < 0f || float.IsNaN(dt)) dt = 0f;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Particle p = _live[i];
                if (p.Fresh)
                {
                    p.Fresh = false;
                    continue;
                }
                p.Age += dt;
                if (p.FadeOut > 0f) p.FadeLeft -= dt;
                if (p.Age >= p.Life || (p.FadeOut > 0f && p.FadeLeft <= 0f))
                {
                    RemoveAt(i);
                    continue;
                }
                p.Vel += p.Spec.Gravity * dt;
                p.Origin += p.Vel * (dt * Ap);
                float sway = p.Spec.SwayAp > 0f ? p.Spec.SwayAp * Mathf.Sin(2f * Mathf.PI * p.Spec.SwayHz * p.Age) * Ap : 0f;
                p.Pos = new Vector2(p.Origin.x + sway, p.Origin.y);
                float u = p.Age / p.Life;
                p.Alpha = AlphaOf(p.Spec, u, p.Age);
                if (p.FadeOut > 0f) p.Alpha *= Mathf.Clamp01(p.FadeLeft / p.FadeOut);
                p.Size = SizeOf(p.Spec, p.StartSize, u);
                if (p.Size <= 0)
                {
                    RemoveAt(i);
                    continue;
                }
                Draw(p);
            }
            _viewsDirty = true;
        }

        /// <summary>Floor change / screen change: every particle goes.</summary>
        public void Clear()
        {
            for (int i = _live.Count - 1; i >= 0; i--) RemoveAt(i);
            _viewsDirty = true;
        }

        private static float AlphaOf(ParticleSpec s, float u, float age)
        {
            float a;
            switch (s.Fade)
            {
                case ParticleFade.Linear: a = 1f - u; break;
                case ParticleFade.LateHalf: a = u < 0.5f ? 1f : Mathf.Clamp01((1f - u) / 0.5f); break;
                case ParticleFade.AtFloor: a = 1f; break;   // full until it lands; Tick removes it when its life (the fall) ends
                default: a = 1f; break;
            }
            if (s.PulsePeriod > 0f) a *= s.PulseMinAlpha + (1f - s.PulseMinAlpha) * Ease.Pulse(age, s.PulsePeriod);
            return Mathf.Clamp01(a);
        }

        private static int SizeOf(ParticleSpec s, int start, float u)
        {
            switch (s.Fade)
            {
                case ParticleFade.SizeSteps:
                    // 2 → 1 → 0 in thirds of the life (a 1 ap spark: 1 → 1 → 0).
                    if (u < 1f / 3f) return start;
                    return u < 2f / 3f ? Math.Max(1, start - 1) : 0;
                case ParticleFade.CrossToDot:
                    return u < 0.5f ? start : u < 0.8f ? 1 : 0;
                default:
                    return start;
            }
        }

        private void Draw(Particle p)
        {
            SpriteRenderer r = p.Renderer;
            if (r == null) return;
            ParticleShape shape = p.Spec.Shape;
            Sprite sprite;
            bool shaped;
            int artFrame = SparkleArtFrame(p);
            if (artFrame >= 0)
            {
                // 065 art: one 3×3 picture per fade stage (the dot is frame 2), so the size steps are in the frames
                sprite = SparkleSprite(artFrame);
                shaped = true;
            }
            else if (shape == ParticleShape.Heart3 && _heartArt && p.Size >= 3)
            {
                if (_heart == null) _heart = _sprites.Get(SpriteKeys.FxHeart);
                sprite = _heart;
                shaped = true;
            }
            else
            {
                shaped = p.Size >= 3 && (shape == ParticleShape.Cross3 || shape == ParticleShape.Heart3);
                if (!shaped)
                {
                    if (_px1 == null) _px1 = _sprites.Pattern("px1", 1, 1, "#");
                    sprite = _px1;
                }
                else if (shape == ParticleShape.Heart3)
                {
                    if (_heart3 == null) _heart3 = _sprites.Pattern("heart3", 3, 3, "#.####.#.");
                    sprite = _heart3;
                }
                else
                {
                    if (_cross3 == null) _cross3 = _sprites.Pattern("cross3", 3, 3, ".#.###.#.");
                    sprite = _cross3;
                }
            }
            if (r.sprite != sprite) r.sprite = sprite;
            float scale = shaped ? 1f : p.Size;
            r.transform.localPosition = new Vector3(p.Pos.x, p.Pos.y, 0f);
            r.transform.localScale = new Vector3(scale, shaped ? 1f : p.Spec.HeightOf(p.Size), 1f);
            r.color = new Color(p.Colour.r / 255f, p.Colour.g / 255f, p.Colour.b / 255f, p.Alpha);
        }

        /// <summary>The <c>fx_sparkle</c> frame a particle draws (a 3×3 cross particle while the bank has the picture), else −1.</summary>
        private int SparkleArtFrame(Particle p)
        {
            if (p.Spec.Shape != ParticleShape.Cross3 || _sparkleArtFrames <= 0 || p.StartSize < 3) return -1;
            return Math.Min(SparkleFrameAt(p.Spec.Fade, p.Age / p.Life), _sparkleArtFrames - 1);
        }

        /// <summary>081 (review 077 W-G): the size drawn — on the art path 3 (start size) for the cross frames 0 / 1 and 1 for the dot
        /// (frame 2); otherwise the particle's size (the code pattern or the scaled 1 ap pixel).</summary>
        private int DrawnSize(Particle p)
        {
            int f = SparkleArtFrame(p);
            if (f < 0) return p.Size;
            return f >= 2 ? 1 : p.StartSize;
        }

        private Sprite SparkleSprite(int frame)
        {
            Sprite s = _sparkle[frame];
            if (s == null)
            {
                s = _sprites.Get(SpriteKeys.FxSparkle, frame);
                _sparkle[frame] = s;
            }
            return s;
        }

        private void Trim(bool ambient)
        {
            int cap = ambient ? AmbientCap : CombatCap;
            while ((ambient ? AmbientCount : CombatCount) > cap)
            {
                int oldest = -1;
                for (int i = 0; i < _live.Count; i++)
                {
                    if (_live[i].Ambient == ambient)
                    {
                        oldest = i;
                        break;
                    }
                }
                if (oldest < 0) return;
                RemoveAt(oldest);
            }
        }

        private void RemoveAt(int i)
        {
            Particle p = _live[i];
            _live.RemoveAt(i);
            if (p.Ambient) AmbientCount--;
            else CombatCount--;
            if (p.Renderer != null)
            {
                p.Renderer.gameObject.SetActive(false);
                _free.Add(p.Renderer);
            }
            // 089: the particle object goes back to the spare list without what it pointed at (its renderer and spec).
            p.Renderer = null;
            p.Spec = null;
            _spare.Add(p);
            _viewsDirty = true;
        }

        // 089 (088 report, CODING_CONVENTION §3 "입자는 풀"): removed particle objects, reused by NewParticle — ambient emitters made a
        // new Particle every spawn (several per second on a moss floor).
        private readonly List<Particle> _spare = new List<Particle>();

        /// <summary>089: a particle at its start state (a spare one with every field set, or a new one) with a renderer from the pool —
        /// the same values the old object initialisers gave (age, fade, alpha 1, fresh).</summary>
        private Particle NewParticle(ParticleSpec spec, Vector2 pos, Vector2 vel, int size, float life, Color32 colour, bool ambient, Pos? source)
        {
            Particle p;
            if (_spare.Count > 0)
            {
                p = _spare[_spare.Count - 1];
                _spare.RemoveAt(_spare.Count - 1);
            }
            else
            {
                p = new Particle();
            }
            p.Spec = spec;
            p.Pos = pos;
            p.Origin = pos;
            p.Vel = vel;
            p.Size = size;
            p.StartSize = size;
            p.Life = life;
            p.Age = 0f;
            p.Alpha = 1f;
            p.FadeOut = 0f;
            p.FadeLeft = 0f;
            p.Colour = colour;
            p.Ambient = ambient;
            p.Fresh = true;
            p.Source = source;
            p.Renderer = Take();
            return p;
        }

        private SpriteRenderer Take()
        {
            if (_free.Count > 0)
            {
                SpriteRenderer r = _free[_free.Count - 1];
                _free.RemoveAt(_free.Count - 1);
                if (r != null)
                {
                    r.gameObject.SetActive(true);
                    return r;
                }
            }
            var go = new GameObject("Particle");
            if (_parent != null) go.transform.SetParent(_parent, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = SortingOrder;
            return sr;
        }

        private sealed class Particle
        {
            public ParticleSpec Spec;
            public Vector2 Pos, Origin, Vel;
            public int Size, StartSize;
            public float Life, Age, Alpha, FadeOut, FadeLeft;
            public Color32 Colour;
            public bool Ambient, Fresh;
            public Pos? Source;
            public SpriteRenderer Renderer;
        }
    }
}
