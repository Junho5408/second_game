using System;
using System.Collections.Generic;
using SpiritDepths.Core.Media;
using SpiritDepths.Core.Util;
using SpiritDepths.Runtime.Fx;
using SpiritDepths.Runtime.Systems;
using UnityEngine;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>P-32 body transforms of a creature.</summary>
    public enum MorphKind
    {
        None,
        TeleportOut,
        TeleportIn,
        Place,
        Spawn,
        Summon,
        Release,
    }

    /// <summary>
    /// 064 moments on the board (PRESENTATION P-31 projectiles / beams / throws, P-32 teleport, place, spawn, summon, revive, release,
    /// dispel, P-33 growth): the playback calls these (EventPlayer.Moments), every timer follows the "fresh" rule (started in a frame's
    /// playback → 0 s in that frame). Projectiles are drawn only over cells that were visible when the step started (§1.6); a body
    /// transform only on shown creatures — one that appears at the end-of-step sync takes its pending transform then
    /// (<see cref="PendMorph"/>). A missing 065 orb picture (<c>fx_orb_*</c>) falls back to a code orb; the sparkles and hearts are
    /// <see cref="ParticlePool"/> particles, which draw 065's <c>fx_sparkle</c> / <c>fx_heart</c> when present and the code cross /
    /// heart patterns otherwise (077).
    /// </summary>
    public sealed partial class BoardView
    {
        /// <summary>P-31 orb: 4×4 ap, 2 frames at 20 fps; tail every 0.015 s; water squash every 0.05 s; electric zigzag every 0.03 s;
        /// the miss runs 1 cell on and fades over 0.08 s; beam fade 0.25 s; throw shadow 8×2 ap alpha 0.3.</summary>
        public const float OrbFps = 20f, OrbTailEvery = 0.015f, WaterSquashEvery = 0.05f, ZigzagEvery = 0.03f, MissRunSeconds = 0.08f,
                           BeamFadeSeconds = 0.25f, BeamZigzagEvery = 0.04f, ThrowSpinPerSecond = 12f;

        /// <summary>P-32 timings (place 0.20 InQuad from 6 ap, spawn 0.40, summon 0.30 from 4 ap below OutQuad, release hops 2 × 0.15 of
        /// 4 ap then 0.60 fade, dispel 0.30 fade).</summary>
        public const float PlaceSeconds = 0.20f, SpawnSeconds = 0.40f, SummonSeconds = 0.30f, ReleaseHopSeconds = 0.15f, ReleaseFadeSeconds = 0.60f,
                           DispelSeconds = 0.30f, PlaceDropAp = 6f, SummonDepthAp = 4f, ReleaseHopAp = 4f;

        private static readonly Color32 SoulYellow = FxColors.Hex(0xFFF4B0), Earth = FxColors.Hex(0xB5835A), HealOrb = FxColors.Hex(0x92C3F1),
                                        IceTail = FxColors.Hex(0xDDF4FF);

        private Flight _flight;
        private readonly List<FxSprite> _fx = new List<FxSprite>();
        private readonly Dictionary<int, MorphKind> _pendingMorph = new Dictionary<int, MorphKind>();

        // ------------------------------------------------------------------ queries (tests)

        /// <summary>P-31: the bolt / ally orb is drawn now.</summary>
        public bool OrbShown => _flight != null && _flight.Kind == FlightKind.Orb && _flight.R != null && _flight.R.enabled;

        /// <summary>P-31: the orb's world position now (also while hidden over a cell that is not visible); no orb → null.</summary>
        public Vector2? OrbPosition => _flight != null && _flight.Kind == FlightKind.Orb && _flight.Active ? _flight.Now : (Vector2?)null;

        /// <summary>P-31: the beam's alpha now (0 = none) and its drawn length in cells.</summary>
        public float BeamAlpha => _beam != null ? _beam.Alpha : 0f;

        public float BeamLengthCells => _beam != null ? _beam.Length : 0f;

        /// <summary>P-31: the thrown item is drawn now / its height above the ground in ap / its ground position.</summary>
        public bool ThrowShown => _flight != null && _flight.Kind == FlightKind.Throw && _flight.R != null && _flight.R.enabled;

        public float ThrowHeightAp => _flight != null && _flight.Kind == FlightKind.Throw && _flight.Active ? _flight.HeightAp : 0f;

        /// <summary>P-32: the transform a shown creature plays now.</summary>
        public MorphKind MorphOf(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) ? a.Morph : MorphKind.None;

        /// <summary>P-32: the body alpha now (1 when no transform; not shown → 0).</summary>
        public float BodyAlpha(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) ? MorphAlpha(a) : 0f;

        /// <summary>P-32: the body scale now (x, y).</summary>
        public Vector2 BodyScale(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) ? MorphScale(a) : Vector2.one;

        /// <summary>P-32: the body offset now in whole ap (place drop, summon rise, release hops, recruit-fail head shake).</summary>
        public Vector2Int MorphOffsetAp(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return Vector2Int.zero;
            Vector2 o = MorphOffset(a);
            return new Vector2Int(Mathf.RoundToInt(o.x), Mathf.RoundToInt(o.y));
        }

        /// <summary>P-33: the recruit outline pulse's alpha now (0 = none).</summary>
        public float RecruitOutlineAlpha(int creatureId) =>
            _actors.TryGetValue(creatureId, out Actor a) && a.Recruit != null && a.Recruit.enabled ? a.Recruit.color.a : 0f;

        /// <summary>P-32 / P-33: board overlay sprites alive now with that tag ("miss_orb", "beam", "spike", "drop", …).</summary>
        public int FxCount(string tag)
        {
            int n = 0;
            foreach (FxSprite f in _fx)
            {
                if (f.Tag == tag) n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ P-31 flights

        /// <summary>
        /// P-31 bolt / ally orb: flies from <paramref name="from"/> to <paramref name="to"/> (world centres) between clip times
        /// <paramref name="start"/> and <paramref name="arrive"/> (12 cells/s); drawn only while the cell under it is visible
        /// (<paramref name="cellVisible"/>; null → always). <paramref name="elementId"/> picks the colour and the flavour; an ally orb
        /// is light water. <paramref name="miss"/>: at the arrival it runs one more cell and fades (overlay).
        /// </summary>
        public void BeginOrb(Vector2 from, Vector2 to, string elementId, float start, float arrive, Func<Pos, bool> cellVisible, bool miss, bool ally)
        {
            EndFlight();
            Color32 light = ally ? HealOrb : ElementLight(elementId);
            _flight = new Flight
            {
                Kind = FlightKind.Orb,
                From = from,
                To = to,
                Start = start,
                End = Mathf.Max(start + 1e-4f, arrive),
                Element = ally ? "water" : elementId ?? "plain",
                Colour = light,
                Visible = cellVisible,
                Miss = miss,
                Now = from,
            };
            _flight.R = NewRenderer("Orb", BoardLayers.Effect + 5);
            _flight.R.sprite = OrbSprite(_flight.Element, light, 0);
            _flight.R.enabled = false;
        }

        /// <summary>
        /// P-31 throw: the item picture follows <paramref name="path"/> (cells after <paramref name="from"/>, the landing last) over
        /// <paramref name="seconds"/>, height h = min(12, 4 × cells) ap × 4u(1 − u), spinning in 90° steps 12 per second when
        /// <paramref name="spins"/> (dew, charm); a 8×2 ap shadow follows on the ground. Drawn only over visible cells.
        /// </summary>
        public void BeginThrow(Sprite item, Pos from, IReadOnlyList<Pos> path, float seconds, bool spins, Func<Pos, bool> cellVisible)
        {
            EndFlight();
            if (path == null || path.Count == 0 || seconds <= 0f) return;
            var pts = new List<Vector2> { CellCenter(from) };
            foreach (Pos p in path) pts.Add(CellCenter(p));
            _flight = new Flight
            {
                Kind = FlightKind.Throw,
                Points = pts,
                Start = 0f,
                End = seconds,
                Visible = cellVisible,
                Spins = spins,
                PeakAp = Mathf.Min(12f, 4f * path.Count),
                Now = pts[0],
            };
            _flight.R = NewRenderer("Thrown", BoardLayers.Effect + 5);
            _flight.R.sprite = item;
            _flight.R.enabled = false;
            _flight.Shadow = NewRenderer("ThrownShadow", BoardLayers.Item - 1);
            _flight.Shadow.sprite = _sprites.Pattern("shadow8x2", 8, 2, "################");
            _flight.Shadow.color = new Color(0f, 0f, 0f, 0.3f);
            _flight.Shadow.enabled = false;
        }

        /// <summary>The playing clip's time for the flight (orb position, tail, throw arc).</summary>
        public void SetFlightTime(float clipTime)
        {
            Flight f = _flight;
            if (f == null) return;
            float u = (clipTime - f.Start) / (f.End - f.Start);
            if (u < 0f || u > 1f + 1e-5f)
            {
                f.Active = false;
                f.R.enabled = false;
                if (f.Shadow != null) f.Shadow.enabled = false;
                return;
            }
            u = Mathf.Clamp01(u);
            f.Active = true;
            Vector2 ground;
            float lift = 0f;
            if (f.Kind == FlightKind.Orb)
            {
                ground = Vector2.Lerp(f.From, f.To, u);
                float dist = Vector2.Distance(f.From, f.To);
                Vector2 dir = dist > 1e-4f ? (f.To - f.From) / dist : Vector2.right;
                float since = clipTime - f.Start;
                switch (f.Element)
                {
                    case "earth":
                        lift = Mathf.Min(8f, 2f * dist) * 4f * u * (1f - u);
                        break;
                    case "electric":
                    {
                        float side = ((int)Math.Floor(since / ZigzagEvery + 1e-4)) % 2 == 0 ? 1f : -1f;
                        ground += new Vector2(-dir.y, dir.x) * side / CellPixels;
                        break;
                    }
                }
                bool squash = f.Element == "water" && ((int)Math.Floor(since / WaterSquashEvery + 1e-4)) % 2 == 1;
                f.R.transform.localScale = squash ? new Vector3(1.25f, 0.75f, 1f) : Vector3.one;
                f.R.sprite = OrbSprite(f.Element, f.Colour, ((int)Math.Floor(since * OrbFps + 1e-4)) % 2);
                while (f.TailClock + OrbTailEvery <= since + 1e-5f)
                {
                    f.TailClock += OrbTailEvery;
                    if (CellVisibleAt(f, ground)) Particles.Burst(ParticleSpec.OrbTail.WithColor(f.Element == "ice" ? IceTail : f.Colour), ground, 1);
                }
            }
            else
            {
                int n = f.Points.Count - 1;
                float along = u * n;
                int seg = Mathf.Min(n - 1, (int)Math.Floor(along));
                ground = Vector2.Lerp(f.Points[seg], f.Points[seg + 1], along - seg);
                lift = f.PeakAp * 4f * u * (1f - u);
                f.HeightAp = lift;
                if (f.Spins)
                {
                    int steps = (int)Math.Floor(clipTime * ThrowSpinPerSecond + 1e-4);
                    f.R.transform.localRotation = Quaternion.Euler(0f, 0f, -90f * (steps % 4));
                }
                f.Shadow.transform.localPosition = new Vector3(ground.x, ground.y - 6f / CellPixels, 0f);
                f.Shadow.enabled = CellVisibleAt(f, ground);
            }
            f.Now = ground;
            f.R.transform.localPosition = new Vector3(ground.x, ground.y + Mathf.Round(lift) / CellPixels, 0f);
            f.R.enabled = CellVisibleAt(f, ground);
        }

        /// <summary>The flight is over (the clip's impact / end): a missed bolt runs on one cell and fades over 0.08 s; a throw lands
        /// with 3 puffs (visible cell).</summary>
        public void EndFlight()
        {
            Flight f = _flight;
            if (f == null) return;
            _flight = null;
            if (f.Kind == FlightKind.Orb && f.Miss && f.Active)
            {
                float dist = Vector2.Distance(f.From, f.To);
                Vector2 dir = dist > 1e-4f ? (f.To - f.From) / dist : Vector2.right;
                Vector2 start = f.To, end = f.To + dir;
                Sprite s = f.R.sprite;
                Func<Pos, bool> vis = f.Visible;
                AddFx("miss_orb", s, BoardLayers.Effect + 5, MissRunSeconds, x =>
                {
                    float u = Mathf.Clamp01(x.Age / MissRunSeconds);
                    Vector2 p = Vector2.Lerp(start, end, u);
                    x.Go.transform.localPosition = p;
                    x.R.color = new Color(1f, 1f, 1f, 1f - u);
                    x.R.enabled = vis == null || vis(CellOf(p));
                });
            }
            if (f.Kind == FlightKind.Throw)
            {
                Vector2 land = f.Points[f.Points.Count - 1];
                if (f.Visible == null || f.Visible(CellOf(land))) Particles.Burst(ParticleSpec.Puff, land + new Vector2(0f, -0.3f), 3);
                Ripple(CellOf(land), true);   // review 066 R-5: P-44 a thrown item landing in (visible) water — ring + 3 drops
            }
            if (f.R != null) UnityEngine.Object.Destroy(f.R.gameObject);
            if (f.Shadow != null) UnityEngine.Object.Destroy(f.Shadow.gameObject);
        }

        private static bool CellVisibleAt(Flight f, Vector2 world) => f.Visible == null || f.Visible(CellOf(world));

        private static Pos CellOf(Vector2 world) => new Pos(Mathf.FloorToInt(world.x), Mathf.FloorToInt(-world.y));

        /// <summary>The orb picture: 065 <c>fx_orb_&lt;element&gt;</c> (2 frames), else a 4×4 code orb (light colour rim, 2×2 white centre).</summary>
        private Sprite OrbSprite(string element, Color32 light, int frame)
        {
            string key = SpriteKeys.FxOrb(element ?? "plain");
            if (_sprites.Has(key)) return _sprites.Get(key, frame);
            uint rim = SpriteBank.Pack(light), white = 0xFFFFFFFFu;
            var px = new uint[16];
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++) px[y * 4 + x] = x >= 1 && x <= 2 && y >= 1 && y <= 2 ? white : rim;
            }
            return _sprites.FromPixels("orb_code_" + (element ?? "plain"), 4, 4, px);
        }

        // ---- P-31 beam

        private BeamFx _beam;

        /// <summary>
        /// P-31 beam: from <paramref name="from"/> to <paramref name="to"/> (world centres) it extends over clip times
        /// [<paramref name="start"/>, <paramref name="full"/>] (Linear), holds, and after <see cref="FadeBeam"/> fades over 0.25 s.
        /// 3 ap wide: a 1 ap #FFFFFF core with 1 ap light element colour on each side; electric shifts ±1 ap every 0.04 s; fire and water
        /// leave embers / drops along it at full length.
        /// </summary>
        public void BeginBeam(Vector2 from, Vector2 to, string elementId, float start, float full)
        {
            EndBeam();
            _beam = new BeamFx { From = from, To = to, Start = start, Full = Mathf.Max(start + 1e-4f, full), Element = elementId ?? "plain", Alpha = 0f };
            _beam.Edge = NewRenderer("BeamEdge", BoardLayers.Effect + 3);
            _beam.Core = NewRenderer("BeamCore", BoardLayers.Effect + 4);
            _beam.Edge.sprite = Pixel();
            _beam.Core.sprite = Pixel();
            Color32 light = ElementLight(elementId);
            _beam.Edge.color = new Color(light.r / 255f, light.g / 255f, light.b / 255f, 1f);
            _beam.Core.color = Color.white;
            _beam.Edge.enabled = _beam.Core.enabled = false;
        }

        /// <summary>The playing clip's time for the beam.</summary>
        public void SetBeamTime(float clipTime)
        {
            BeamFx b = _beam;
            if (b == null || b.Fading) return;
            float u = Mathf.Clamp01((clipTime - b.Start) / (b.Full - b.Start));
            if (clipTime < b.Start - 1e-5f) u = 0f;
            bool wasFull = b.Length >= Vector2.Distance(b.From, b.To) - 1e-4f && b.Alpha > 0f;
            b.Length = u * Vector2.Distance(b.From, b.To);
            b.Alpha = u > 0f ? 1f : 0f;
            b.Clock = clipTime;
            DrawBeam(b);
            if (!wasFull && u >= 1f)
            {
                ParticleSpec along = b.Element == "fire" ? ParticleSpec.StatusEmber : b.Element == "water" ? ParticleSpec.StatusDrop : null;
                if (along != null)
                {
                    for (int i = 1; i <= 4; i++) Particles.Burst(along, Vector2.Lerp(b.From, b.To, i / 5f), 1);
                }
            }
        }

        /// <summary>The beam clip ended: the full beam fades out over 0.25 s (overlay).</summary>
        public void FadeBeam()
        {
            if (_beam == null) return;
            _beam.Length = Vector2.Distance(_beam.From, _beam.To);
            _beam.Fading = true;
            _beam.FadeAge = 0f;
            _beam.FadeFresh = true;
            _beam.Alpha = 1f;
            DrawBeam(_beam);
        }

        private void EndBeam()
        {
            if (_beam == null) return;
            if (_beam.Edge != null) UnityEngine.Object.Destroy(_beam.Edge.gameObject);
            if (_beam.Core != null) UnityEngine.Object.Destroy(_beam.Core.gameObject);
            _beam = null;
        }

        private void TickBeam(float dt)
        {
            BeamFx b = _beam;
            if (b == null || !b.Fading) return;
            if (b.FadeFresh) b.FadeFresh = false;
            else b.FadeAge += dt;
            b.Alpha = Mathf.Clamp01(1f - b.FadeAge / BeamFadeSeconds);
            if (b.FadeAge + 1e-5f >= BeamFadeSeconds)
            {
                EndBeam();
                return;
            }
            DrawBeam(b);
        }

        private static void DrawBeam(BeamFx b)
        {
            float dist = Vector2.Distance(b.From, b.To);
            Vector2 dir = dist > 1e-4f ? (b.To - b.From) / dist : Vector2.right;
            Vector2 side = new Vector2(-dir.y, dir.x);
            if (b.Element == "electric") side *= ((int)Math.Floor(b.Clock / BeamZigzagEvery + 1e-4)) % 2 == 0 ? 1f / CellPixels : -1f / CellPixels;
            else side = Vector2.zero;
            Vector2 mid = b.From + dir * (b.Length / 2f) + side;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            foreach (SpriteRenderer r in new[] { b.Edge, b.Core })
            {
                r.transform.localPosition = new Vector3(mid.x, mid.y, 0f);
                r.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                r.transform.localScale = new Vector3(Mathf.Max(0.01f, b.Length * CellPixels), r == b.Core ? 1f : 3f, 1f);
                Color c = r.color;
                c.a = b.Alpha;
                r.color = c;
                r.enabled = b.Alpha > 0f && b.Length > 0f;
            }
        }

        // ------------------------------------------------------------------ P-32 transforms

        /// <summary>P-32: a shown creature starts a transform now (teleport out / in, place, spawn, summon, release); not shown → nothing.</summary>
        public void BeginMorph(int creatureId, MorphKind kind, float seconds)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            StartMorph(a, kind, seconds);
        }

        /// <summary>
        /// P-32: the creature is not on the board yet (it appears at the end-of-step sync) — it takes <paramref name="kind"/> when the sync
        /// shows it. Already shown → the transform starts now.
        /// </summary>
        public void PendMorph(int creatureId, MorphKind kind)
        {
            if (_actors.TryGetValue(creatureId, out Actor a))
            {
                StartMorph(a, kind, DefaultMorphSeconds(kind));
                return;
            }
            _pendingMorph[creatureId] = kind;
        }

        /// <summary>P-32 teleport out end: the body leaves its cell; the arrival (0.30 s) plays on <paramref name="to"/> when that cell is
        /// visible, else the creature is gone until the sync.</summary>
        public void EndTeleportOut(int creatureId, Pos to, bool arrivalVisible)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            if (!arrivalVisible && a.Party == false)
            {
                Release(a);
                return;
            }
            a.Rest = CellCenter(to);
            a.Pos = a.Rest;
            a.Moving = false;
            Particles.Burst(ParticleSpec.Mote.WithColor(SoulYellow), a.Pos, 4);
            StartMorph(a, MorphKind.TeleportIn, ClipPlanner.TeleportArriveSeconds);
        }

        /// <summary>P-32 place: a shown creature stands on <paramref name="to"/> now (its place transform follows); not shown → nothing.</summary>
        public void Relocate(int creatureId, Pos to)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            a.Rest = CellCenter(to);
            a.Pos = a.Rest;
            a.Moving = false;
            ApplyTransform(a);
        }

        /// <summary>P-32 dispel (and any fade-out): the body leaves now and its picture fades out over <paramref name="seconds"/>;
        /// <paramref name="earth"/> = 5 earth puffs.</summary>
        public void FadeOut(int creatureId, float seconds, bool earth)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            if (earth) Particles.Burst(ParticleSpec.Puff.WithColor(Earth), a.Pos, 5);
            AddGhost(a, GhostKind.Fade, seconds, 1f, 0f, 0);
            Release(a);
        }

        /// <summary>P-33: the creature's picture becomes <paramref name="speciesId"/> now (evolve at 0.90 s; the sync agrees later).</summary>
        public void SetSpecies(int creatureId, string speciesId)
        {
            if (speciesId == null || !_actors.TryGetValue(creatureId, out Actor a)) return;
            a.SpeciesId = speciesId;
            if (World != null && World.Content.TryGetSpecies(speciesId, out Core.Content.SpeciesDef sp)) a.ElementId = sp.ElementId;
            ApplyActorSprite(a);
        }

        /// <summary>P-33 evolve: 8 souls in <paramref name="colour"/> start on a 16 ap circle and reach the picture's centre in
        /// <paramref name="seconds"/>.</summary>
        public void ConvergeSouls(int creatureId, Color32 colour, int count, float radiusAp, float seconds)
        {
            Vector2 c = SpriteCenter(creatureId);
            if (!_actors.ContainsKey(creatureId) || seconds <= 0f) return;
            for (int i = 0; i < count; i++)
            {
                float ang = 2f * Mathf.PI * i / count;
                var off = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radiusAp;
                Particles.EmitAt(ParticleSpec.Mote.WithColor(colour), c + off / CellPixels, -off / seconds, seconds);
            }
        }

        /// <summary>P-33 recruit: the target's outline in the party colour pulses alpha 1 → 0.3 → 1 twice (0.2 s each).</summary>
        public void RecruitPulse(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            a.RecruitAge = 0f;
            a.RecruitFresh = true;
            a.RecruitOn = true;
            DrawRecruit(a);
        }

        /// <summary>P-33 recruit failure: the target shakes its head ±1 ap every 0.05 s for <paramref name="seconds"/>.</summary>
        public void HeadShake(int creatureId, float seconds)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            a.ShakeAge = 0f;
            a.ShakeSeconds = seconds;
            a.ShakeFresh = true;
            ApplyTransform(a);
        }

        /// <summary>
        /// P-32 revive: the body plays its faint clip backwards (or the generated squash 50 → 75 → 100 %) over <paramref name="seconds"/>
        /// with a 0.10 s white flash and 8 #FFF4B0 sparkles rising; no ghost and no souls (it does not leave).
        /// </summary>
        public void BeginRevive(int creatureId, float seconds)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            a.Fainting = true;
            a.ReviveSeconds = Mathf.Max(1f / 60f, seconds);
            a.ReviveAge = 0f;
            a.ReviveFresh = true;
            a.ClipName = "faint";
            a.ClipSeconds = a.ReviveSeconds;
            a.ClipTime = a.ReviveSeconds;
            a.ClipHeld = true;
            Flash(creatureId, 0.10f);
            Particles.Burst(ParticleSpec.RiseSparkle.WithColor(SoulYellow), a.Pos, 8);
            ApplyActorSprite(a);
        }

        /// <summary>
        /// A pose outside a clip (P-34 search: the hero's cast pose 0.20 s): plays <paramref name="clip"/> over
        /// <paramref name="seconds"/>, then idle. Not shown → nothing.
        /// </summary>
        public void PlayPose(int creatureId, string clip, float seconds)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            PlayCreatureClip(creatureId, clip, seconds);
            a.PoseLeft = Mathf.Max(1f / 60f, seconds);
            a.PoseFresh = true;
        }

        /// <summary>The pose that <see cref="PlayPose"/> started is still on (tests).</summary>
        public bool InPose(int creatureId) => _actors.TryGetValue(creatureId, out Actor a) && a.PoseLeft > 0f;

        /// <summary>P-32 revive end: back to idle, the bar shows again.</summary>
        public void EndRevive(int creatureId)
        {
            if (!_actors.TryGetValue(creatureId, out Actor a)) return;
            a.ReviveSeconds = 0f;
            a.Fainting = false;
            PlayCreatureClip(creatureId, "idle", 0f);
            DrawBar(a);
        }

        // ------------------------------------------------------------------ internals

        private static float DefaultMorphSeconds(MorphKind kind)
        {
            switch (kind)
            {
                case MorphKind.TeleportOut: return ClipPlanner.TeleportSeconds;
                case MorphKind.TeleportIn: return ClipPlanner.TeleportArriveSeconds;
                case MorphKind.Place: return PlaceSeconds;
                case MorphKind.Spawn: return SpawnSeconds;
                case MorphKind.Summon: return SummonSeconds;
                case MorphKind.Release: return ClipPlanner.ReleaseSeconds;
                default: return 0f;
            }
        }

        private void StartMorph(Actor a, MorphKind kind, float seconds)
        {
            a.Morph = kind;
            a.MorphAge = 0f;
            a.MorphSeconds = Mathf.Max(1f / 60f, seconds);
            a.MorphFresh = true;
            a.MorphHearts = false;
            switch (kind)
            {
                case MorphKind.TeleportOut: Particles.Burst(ParticleSpec.Mote.WithColor(SoulYellow), a.Pos, 4); break;
                case MorphKind.Place: Particles.Burst(ParticleSpec.Puff, (Vector2)a.Pos + new Vector2(0f, -0.4f), 2); break;
                case MorphKind.Spawn: Particles.Burst(ParticleSpec.Puff, (Vector2)a.Pos + new Vector2(0f, -0.4f), 3); break;
                case MorphKind.Summon: Particles.Burst(ParticleSpec.Puff.WithColor(Earth), (Vector2)a.Pos + new Vector2(0f, -0.4f), 5); break;
            }
            ApplyMorph(a);
            ApplyTransform(a);
        }

        private void TickMorph(Actor a, float dt)
        {
            if (a.Morph != MorphKind.None)
            {
                if (a.MorphFresh) a.MorphFresh = false;
                else a.MorphAge += dt;
                if (a.Morph == MorphKind.Release && !a.MorphHearts && a.MorphAge + 1e-5f >= 2f * ReleaseHopSeconds * a.MorphSeconds / ClipPlanner.ReleaseSeconds)
                {
                    a.MorphHearts = true;
                    Particles.Burst(ParticleSpec.Heart, a.Pos, 4);
                }
                if (a.MorphAge + 1e-5f >= a.MorphSeconds && a.Morph != MorphKind.TeleportOut && a.Morph != MorphKind.Release) a.Morph = MorphKind.None;
            }
            if (a.ShakeSeconds > 0f)
            {
                if (a.ShakeFresh) a.ShakeFresh = false;
                else a.ShakeAge += dt;
                if (a.ShakeAge + 1e-5f >= a.ShakeSeconds) a.ShakeSeconds = 0f;
            }
            if (a.RecruitOn)
            {
                if (a.RecruitFresh) a.RecruitFresh = false;
                else a.RecruitAge += dt;
                DrawRecruit(a);
            }
            if (a.PoseLeft > 0f)
            {
                if (a.PoseFresh) a.PoseFresh = false;
                else a.PoseLeft -= dt;
                if (a.PoseLeft <= 1e-5f)
                {
                    a.PoseLeft = 0f;
                    if (a.ClipName != null && !a.ClipHeld) PlayCreatureClip(a.Id, "idle", 0f);
                }
            }
            if (a.ReviveSeconds > 0f)
            {
                if (a.ReviveFresh) a.ReviveFresh = false;
                else a.ReviveAge += dt;
                a.ClipTime = Mathf.Max(0f, a.ReviveSeconds - a.ReviveAge);   // the faint clip backwards
            }
            ApplyMorph(a);
        }

        private static float MorphU(Actor a) => a.MorphSeconds > 0f ? Mathf.Clamp01(a.MorphAge / a.MorphSeconds) : 1f;

        private static float MorphAlpha(Actor a)
        {
            float u = MorphU(a);
            switch (a.Morph)
            {
                case MorphKind.TeleportOut: return 1f - u;
                case MorphKind.TeleportIn: return u;
                case MorphKind.Spawn:
                case MorphKind.Summon: return u;
                case MorphKind.Release:
                {
                    float hops = 2f * ReleaseHopSeconds / ClipPlanner.ReleaseSeconds;
                    return u <= hops ? 1f : Mathf.Clamp01(1f - (u - hops) / (1f - hops));
                }
                default: return 1f;
            }
        }

        private static Vector2 MorphScale(Actor a)
        {
            float u = MorphU(a);
            switch (a.Morph)
            {
                case MorphKind.TeleportOut: return new Vector2(1f - 0.5f * u, 1f + 0.5f * u);
                case MorphKind.TeleportIn: return new Vector2(0.5f + 0.5f * u, 1.5f - 0.5f * u);
                default: return Vector2.one;
            }
        }

        /// <summary>Offset in ap (place drop, summon rise, release hops, head shake).</summary>
        private static Vector2 MorphOffset(Actor a)
        {
            float u = MorphU(a);
            Vector2 o = Vector2.zero;
            switch (a.Morph)
            {
                case MorphKind.Place: o.y = Mathf.Round(PlaceDropAp * (1f - Ease.Apply(EaseKind.InQuad, u))); break;
                case MorphKind.Summon: o.y = -Mathf.Round(SummonDepthAp * (1f - Ease.Apply(EaseKind.OutQuad, u))); break;
                case MorphKind.Release:
                {
                    float t = a.MorphAge * ClipPlanner.ReleaseSeconds / Mathf.Max(1e-4f, a.MorphSeconds);
                    if (t < 2f * ReleaseHopSeconds)
                    {
                        float h = (t % ReleaseHopSeconds) / ReleaseHopSeconds;
                        o.y = Mathf.Round(ReleaseHopAp * 4f * h * (1f - h));
                    }
                    break;
                }
            }
            if (a.ShakeSeconds > 0f) o.x += ((int)Math.Floor(a.ShakeAge / 0.05f + 1e-4)) % 2 == 0 ? 1f : -1f;
            return o;
        }

        private static void ApplyMorph(Actor a)
        {
            float alpha = MorphAlpha(a);
            Color c = a.Renderer.color;
            c.a = alpha;
            a.Renderer.color = c;
            Vector2 s = MorphScale(a);
            a.Go.transform.localScale = new Vector3(s.x, s.y, 1f);
        }

        private void DrawRecruit(Actor a)
        {
            const float pulse = 0.2f;
            if (a.RecruitAge + 1e-5f >= 2f * pulse)
            {
                a.RecruitOn = false;
                if (a.Recruit != null) a.Recruit.enabled = false;
                return;
            }
            Sprite body = a.Renderer.sprite;
            Sprite outline = body != null ? _sprites.OutlineOf(body) : null;
            if (outline == null) return;
            if (a.Recruit == null) a.Recruit = Child(a, "RecruitOutline");
            float t = (a.RecruitAge % pulse) / pulse;   // 1 → 0.3 → 1 within each 0.2 s
            float alpha = 1f - 0.7f * (1f - Mathf.Abs(2f * t - 1f));
            a.Recruit.sprite = outline;
            a.Recruit.flipX = a.Renderer.flipX;
            a.Recruit.sortingOrder = a.Renderer.sortingOrder;
            a.Recruit.color = new Color(0xF4 / 255f, 0xF1 / 255f, 0xE8 / 255f, alpha);
            a.Recruit.enabled = true;
        }

        private static void ResetMoments(Actor a)
        {
            a.Morph = MorphKind.None;
            a.MorphAge = 0f;
            a.ShakeSeconds = 0f;
            a.RecruitOn = false;
            if (a.Recruit != null) a.Recruit.enabled = false;
            a.ReviveSeconds = 0f;
            a.PoseLeft = 0f;
            if (a.Go != null) a.Go.transform.localScale = Vector3.one;
        }

        /// <summary>A pending P-32 transform of a creature the sync just showed.</summary>
        private void TakePendingMorph(Actor a)
        {
            if (!_pendingMorph.TryGetValue(a.Id, out MorphKind kind)) return;
            _pendingMorph.Remove(a.Id);
            StartMorph(a, kind, DefaultMorphSeconds(kind));
        }

        private SpriteRenderer NewRenderer(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            SpriteRenderer r = go.AddComponent<SpriteRenderer>();
            r.sortingOrder = order;
            return r;
        }

        /// <summary>A board overlay sprite that lives <paramref name="life"/> seconds (fresh rule) and is redrawn by <paramref name="draw"/>.</summary>
        private FxSprite AddFx(string tag, Sprite sprite, int order, float life, Action<FxSprite> draw)
        {
            SpriteRenderer r = NewRenderer("Fx " + tag, order);
            r.sprite = sprite;
            var f = new FxSprite { Tag = tag, Go = r.gameObject, R = r, Life = life, Fresh = true, Draw = draw };
            _fx.Add(f);
            draw?.Invoke(f);
            return f;
        }

        private void TickFx(float dt)
        {
            for (int i = _fx.Count - 1; i >= 0; i--)
            {
                FxSprite f = _fx[i];
                if (f.Fresh) f.Fresh = false;
                else f.Age += dt;
                if (f.Life >= 0f && f.Age + 1e-5f >= f.Life)
                {
                    _fx.RemoveAt(i);
                    f.OnEnd?.Invoke();
                    if (f.Go != null) UnityEngine.Object.Destroy(f.Go);
                    if (f.OwnedSprite != null) UnityEngine.Object.Destroy(f.OwnedSprite);
                    if (f.OwnedTexture != null) UnityEngine.Object.Destroy(f.OwnedTexture);
                    continue;
                }
                f.Draw?.Invoke(f);
            }
        }

        private void ClearMoments()
        {
            EndFlight();
            EndBeam();
            foreach (FxSprite f in _fx)
            {
                if (f.Go != null) UnityEngine.Object.Destroy(f.Go);
                if (f.OwnedSprite != null) UnityEngine.Object.Destroy(f.OwnedSprite);
                if (f.OwnedTexture != null) UnityEngine.Object.Destroy(f.OwnedTexture);
            }
            _fx.Clear();
            _pendingMorph.Clear();
        }

        private void AddGhost(Actor a, GhostKind kind, float life, float alphaScale, float sinkAp, int motes)
        {
            var go = new GameObject("Ghost " + a.Id);
            go.transform.SetParent(_root, false);
            SpriteRenderer r = go.AddComponent<SpriteRenderer>();
            r.sprite = a.Renderer.sprite;
            r.flipX = a.Renderer.flipX;
            r.sortingOrder = a.Renderer.sortingOrder;
            var g = new Ghost
            {
                Id = a.Id,
                Go = go,
                Renderer = r,
                Start = a.Pos + new Vector3(0f, a.LiftNow, 0f),   // 066: where the lifted picture is (P-49)
                Fresh = true,
                MoteColour = ElementLight(a.ElementId),
                Kind = kind,
                Life = life,
                AlphaScale = alphaScale,
                SinkAp = sinkAp,
                MoteCount = motes,
            };
            _ghosts.Add(g);
            DrawGhost(g);
        }

        private enum FlightKind
        {
            Orb,
            Throw,
        }

        private sealed class Flight
        {
            public FlightKind Kind;
            public Vector2 From, To, Now;
            public List<Vector2> Points;
            public float Start, End, TailClock, PeakAp, HeightAp;
            public string Element;
            public Color32 Colour;
            public Func<Pos, bool> Visible;
            public bool Miss, Spins, Active;
            public SpriteRenderer R, Shadow;
        }

        private sealed class BeamFx
        {
            public Vector2 From, To;
            public float Start, Full, Length, Alpha, Clock, FadeAge;
            public string Element;
            public bool Fading, FadeFresh;
            public SpriteRenderer Edge, Core;
        }

        private sealed class FxSprite
        {
            public string Tag;
            public GameObject Go;
            public SpriteRenderer R;
            public float Age, Life;
            public bool Fresh;
            public Pos Cell;
            public Action<FxSprite> Draw;
            public Action OnEnd;
            public Sprite OwnedSprite;
            public Texture2D OwnedTexture;
        }

        private sealed partial class Actor
        {
            public MorphKind Morph;
            public float MorphAge, MorphSeconds;
            public bool MorphFresh, MorphHearts;
            public float ShakeAge, ShakeSeconds;
            public bool ShakeFresh;
            public float RecruitAge;
            public bool RecruitFresh, RecruitOn;
            public SpriteRenderer Recruit;
            public float ReviveAge, ReviveSeconds;
            public bool ReviveFresh;
            public float PoseLeft;
            public bool PoseFresh;
        }
    }
}
